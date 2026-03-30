using Mic_Sample_Demo_01.Core.Audio;
using Mic_Sample_Demo_01.Core.Audio.Pipeline;
using Mic_Sample_Demo_01.Core.Audio.Pipeline.Models;
using Mic_Sample_Demo_01.Services;
using Mic_Sample_Demo_01.Services.Ui;
using System.Diagnostics;
using Microsoft.Maui.Devices;

namespace Mic_Sample_Demo_01.Pages;

public partial class MainPage : ContentPage
{
    private readonly AudioSessionService _audio;
    private readonly IAudioSamplePipelineService _pipeline;
    private readonly IAudioReplayBufferService _replayBuffer;
    private readonly IWavExportService _wavExport;
    private readonly IAudioPlaybackService _playback;
    private readonly DiagnosticsVisibilityService _visibility;

    private readonly List<string> _diagnosticLines = new();
    private readonly List<string> _backendLogLines = new();
    private Stopwatch? _diagnosticStopwatch;

    public MainPage(
        AudioSessionService audio,
        IAudioSamplePipelineService pipeline,
        IAudioReplayBufferService replayBuffer,
        IWavExportService wavExport,
        IAudioPlaybackService playback,
        DiagnosticsVisibilityService visibility)
    {
        InitializeComponent();

        _audio = audio;
        _pipeline = pipeline;
        _replayBuffer = replayBuffer;
        _wavExport = wavExport;
        _playback = playback;
        _visibility = visibility;

        SetSessionUiState(false);
        UpdateReplayUiState();
        ApplyDiagnosticsVisibility();
    }

    protected override void OnNavigatedTo(NavigatedToEventArgs args)
    {
        base.OnNavigatedTo(args);
        _visibility.Changed -= OnVisibilityChanged;
        _visibility.Changed += OnVisibilityChanged;
        ApplyDiagnosticsVisibility();
    }

    protected override void OnNavigatedFrom(NavigatedFromEventArgs args)
    {
        _visibility.Changed -= OnVisibilityChanged;
        base.OnNavigatedFrom(args);
    }

    private void SetSessionUiState(bool isRunning)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            StartBtn.IsEnabled = !isRunning;
            StopBtn.IsEnabled = isRunning;
            ProcessBtn.IsEnabled = isRunning;
            DirectSubmitBtn.IsEnabled = isRunning;

            StatusLbl.Text = isRunning ? "Running" : "Idle";
            StatusLbl.TextColor = isRunning
                ? Color.FromArgb("#3F6F68")
                : Color.FromArgb("#6B7280");

            StatusDot.Color = isRunning
                ? Color.FromArgb("#5F8F88")
                : Color.FromArgb("#9CA3AF");
        });
    }

    private async void OnStartClicked(object sender, EventArgs e)
    {
        SetSessionUiState(false);

        try
        {
#if ANDROID || IOS || MACCATALYST
            var status = await Permissions.RequestAsync<Permissions.Microphone>();
            if (status != PermissionStatus.Granted)
                throw new InvalidOperationException("Microphone permission not granted.");
#endif

            var cfg = new AudioEngineConfig(
                TargetSampleRateHz: 16000,
                WindowSeconds: 1.0,
                Overlap: 0.5,
                FftSize: 512,
                RequestedChannels: 2,
                Mode: AudioRunMode.DemoWithLocalPreview,
                Level: ProcessingLevel.GccPhatDoa
            );

            await _audio.StartAsync(cfg, tick =>
            {
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    ProviderLbl.Text = $"Provider: {_audio.Engine?.GetType().Name ?? "-"}";
                    CapsLbl.Text = _audio.Engine is null
                        ? "Capabilities: -"
                        : $"DoA={_audio.Engine.Capabilities.SupportsDoa}, 2ch={_audio.Engine.Capabilities.SupportsTwoChannelCapture}, Reality={_audio.Engine.Capabilities.ChannelReality}";

                    if (tick.Doa is null)
                    {
                        AzimuthLbl.Text = "Azimuth: (DOA not available)";
                        UncLbl.Text = "Uncertainty: -";
                    }
                    else
                    {
                        AzimuthLbl.Text = $"Azimuth: {tick.Doa.AzimuthDeg:F1}°";
                        UncLbl.Text = $"Uncertainty: {tick.Doa.Uncertainty:F1}";
                    }

                    DiagLbl.Text =
                        $"Diagnostics: SR={tick.Diagnostics.ActualSampleRateHz}, CH={tick.Diagnostics.ActualChannels}, " +
                        $"Proc={tick.Diagnostics.ProcessingMs:F1}ms, RMS={tick.Diagnostics.RmsLinear:F3}, Peak={tick.Diagnostics.PeakLinear:F3}";
                });
            });

            SetSessionUiState(true);
        }
        catch (Exception ex)
        {
            SetSessionUiState(false);
            DiagLbl.Text = $"Diagnostics: start failed - {ex.Message}";
        }
    }

    private async void OnStopClicked(object sender, EventArgs e)
    {
        StopBtn.IsEnabled = false;
        UpdateReplayUiState();

        try
        {
            await _audio.StopAsync();
            SetSessionUiState(false);
            DiagLbl.Text = "Diagnostics: stopped";
        }
        catch (Exception ex)
        {
            SetSessionUiState(true);
            DiagLbl.Text = $"Diagnostics: stop failed - {ex.Message}";
        }
    }

    private async void OnProcessSampleClicked(object sender, EventArgs e)
    {
        try
        {
            if (_audio.Engine is null)
            {
                PipelineDiagLbl.Text = "Pipeline diagnostics: start session first before processing sample";
                return;
            }

            ReplayProcessedBtn.IsEnabled = false;
            PipelineDiagLbl.Text = "Pipeline diagnostics: running capture/filter pipeline...";

            var result = await _pipeline.RunAsync(
                TimeSpan.FromSeconds(6),
                deviceId: DeviceInfo.Name);

            if (!result.HasOutput || result.Sample is null)
            {
                PipelineDiagLbl.Text =
                    $"Pipeline diagnostics: pipeline finished without output ({result.Reason ?? "no reason"})";
                UpdateReplayUiState();
                return;
            }

            PipelineDiagLbl.Text =
                $"Pipeline diagnostics: pipeline ok - processed {result.Sample.Duration.TotalMilliseconds:F0} ms, " +
                $"{result.Sample.SampleRate} Hz, {result.Sample.ChannelCount} ch";

            UpdateReplayUiState();
        }
        catch (Exception ex)
        {
            UpdateReplayUiState();

            var clip = _replayBuffer.GetLatestProcessed();
            bool hasReplay = clip is not null &&
                             clip.Pcm16Bytes is not null &&
                             clip.Pcm16Bytes.Length > 0;

            PipelineDiagLbl.Text = hasReplay
                ? $"Pipeline diagnostics: pipeline failed after replay became available - {ex}"
                : $"Pipeline diagnostics: pipeline failed before replay was available - {ex}";
        }
    }

    private async void OnDirectSubmitClicked(object sender, EventArgs e)
    {
        try
        {
            if (_audio.Engine is null)
            {
                DiagnosticsLogLbl.Text = "Backend diagnostics: start session first before direct submit";
                return;
            }

            _backendLogLines.Clear();
            DiagnosticsLogLbl.Text = string.Empty;

            BackendDiagLbl.Text = "Backend diagnostics: running direct submit (no VAD)...";

            var result = await _pipeline.RunDirectSubmitAsync(
                TimeSpan.FromSeconds(10),
                deviceId: DeviceInfo.Name,
                report: AppendBackendLog);

            if (!result.HasOutput || result.Sample is null)
            {
                BackendDiagLbl.Text =
                    $"Backend diagnostics: direct submit finished without output ({result.Reason ?? "no reason"})";
                UpdateReplayUiState();
                return;
            }

            await DisplayAlertAsync(
                "Infer Response",
                string.IsNullOrWhiteSpace(result.ResponsePayload) ? "<null>" : result.ResponsePayload,
                "OK");

            var clip = _replayBuffer.GetLatestProcessed();

            BackendDiagLbl.Text =
                $"Backend diagnostics: direct submit ok - {result.Sample.Duration.TotalMilliseconds:F0} ms, " +
                $"{result.Sample.SampleRate} Hz, {result.Sample.ChannelCount} ch, " +
                $"replay bytes={(clip?.Pcm16Bytes?.Length ?? 0)}";

            UpdateReplayUiState();
        }
        catch (Exception ex)
        {
            var clip = _replayBuffer.GetLatestProcessed();
            bool hasReplay =
                clip is not null &&
                clip.Pcm16Bytes is not null &&
                clip.Pcm16Bytes.Length > 0;

            BackendDiagLbl.Text = hasReplay
                ? $"Backend diagnostics: direct submit failed after replay became available - {ex.Message}"
                : $"Backend diagnostics: direct submit failed before replay was available - {ex.Message}";

            UpdateReplayUiState();
        }
    }

    private async void OnTestWaveformSubmitClicked(object sender, EventArgs e)
    {
        try
        {
            TestWaveformSubmitBtn.IsEnabled = false;

            _backendLogLines.Clear();
            DiagnosticsLogLbl.Text = string.Empty;

            BackendDiagLbl.Text = "Backend diagnostics: running synthetic test waveform submit...";

            var result = await _pipeline.RunTestWaveformSubmitAsync(
                deviceId: DeviceInfo.Name,
                report: AppendBackendLog,
                ct: CancellationToken.None);

            await DisplayAlertAsync(
                "Infer Response",
                string.IsNullOrWhiteSpace(result.ResponsePayload)
                    ? "<null>"
                    : result.ResponsePayload,
                "OK");

            var clip = _replayBuffer.GetLatestProcessed();

            BackendDiagLbl.Text =
                $"Backend diagnostics: synthetic submit ok - " +
                $"{result.Sample?.Duration.TotalMilliseconds:F0} ms, " +
                $"{result.Sample?.SampleRate} Hz, " +
                $"{result.Sample?.ChannelCount} ch, " +
                $"replay bytes={(clip?.Pcm16Bytes?.Length ?? 0)}";

            UpdateReplayUiState();
        }
        catch (Exception ex)
        {
            BackendDiagLbl.Text = $"Backend diagnostics: synthetic submit failed - {ex.Message}";
            UpdateReplayUiState();
        }
        finally
        {
            TestWaveformSubmitBtn.IsEnabled = true;
        }
    }

    private async void OnReplayProcessedClicked(object sender, EventArgs e)
    {
        try
        {
            var clip = _replayBuffer.GetLatestProcessed();
            if (clip is null || clip.Pcm16Bytes is null || clip.Pcm16Bytes.Length == 0)
            {
                PipelineDiagLbl.Text = "Diagnostics: no processed clip available";
                UpdateReplayUiState();
                return;
            }

            string filePath = await _wavExport.ExportAsync(
                clip,
                $"processed_{DateTime.UtcNow:yyyyMMdd_HHmmss_fff}.wav");

            await _playback.PlayFileAsync(filePath);

            PipelineDiagLbl.Text = $"Diagnostics: replaying processed clip ({clip.SampleRate} Hz, {clip.Channels} ch)";
        }
        catch (Exception ex)
        {
            PipelineDiagLbl.Text = $"Diagnostics: replay failed - {ex.Message}";
        }
    }

    private void AppendBackendLog(string message)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            _backendLogLines.Add(message);

            const int maxLines = 20;
            if (_backendLogLines.Count > maxLines)
                _backendLogLines.RemoveAt(0);

            DiagnosticsLogLbl.Text = string.Join(Environment.NewLine, _backendLogLines);
        });
    }

    private void UpdateReplayUiState()
    {
        var processed = _replayBuffer.GetLatestProcessed();

        bool hasReplay =
            processed is not null &&
            processed.Pcm16Bytes is not null &&
            processed.Pcm16Bytes.Length > 0;

        ReplayProcessedBtn.IsEnabled = hasReplay;
    }

    private void ResetDiagnostics()
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            _diagnosticLines.Clear();
            DiagnosticsLogLbl.Text = string.Empty;
            _diagnosticStopwatch = Stopwatch.StartNew();
        });
    }

    private void AppendDiagnostic(string message)
    {
        var sw = _diagnosticStopwatch ??= Stopwatch.StartNew();
        string line = $"[{sw.Elapsed:mm\\:ss\\.fff}] {message}";

        MainThread.BeginInvokeOnMainThread(() =>
        {
            _diagnosticLines.Add(line);
            DiagnosticsLogLbl.Text = string.Join(Environment.NewLine, _diagnosticLines);
        });
    }

    private void OnVisibilityChanged()
    {
        MainThread.BeginInvokeOnMainThread(ApplyDiagnosticsVisibility);
    }

    private void ApplyDiagnosticsVisibility()
    {
        SessionDiagnosticsCard.IsVisible = _visibility.Current.ShowSessionDiagnostics;
        PipelineDiagnosticsCard.IsVisible = _visibility.Current.ShowPipelineDiagnostics;
        BackendDiagnosticsCard.IsVisible = _visibility.Current.ShowBackendDiagnostics;
        BackendLogCard.IsVisible = _visibility.Current.ShowBackendLog;
    }
}
