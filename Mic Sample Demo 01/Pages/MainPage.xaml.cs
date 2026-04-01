using Mic_Sample_Demo_01.Core.Audio;
using Mic_Sample_Demo_01.Core.Audio.Pipeline;
using Mic_Sample_Demo_01.Core.Audio.Pipeline.Models;
using Mic_Sample_Demo_01.Services;
using Mic_Sample_Demo_01.Services.Ui;
using System.Diagnostics;

namespace Mic_Sample_Demo_01.Pages;

public partial class MainPage : ContentPage
{
    private readonly AudioSessionService _audio;
    private readonly IAudioSamplePipelineService _pipeline;    
    private readonly IAudioReplayBufferService _replayBuffer;
    private readonly IWavExportService _wavExport;
    private readonly IAudioPlaybackService _playback;
    private readonly List<string> _diagnosticLines = new();
    private Stopwatch? _diagnosticStopwatch;
    private readonly DiagnosticsVisibilityService _diagnosticsUI;

    public MainPage(
                    AudioSessionService audio,
                    IAudioSamplePipelineService pipeline,
                    IAudioReplayBufferService replayBuffer,
                    IWavExportService wavExport,
                    IAudioPlaybackService playback,
                    DiagnosticsVisibilityService diagnosticsUI)
    {
        InitializeComponent();
        _audio = audio;
        _pipeline = pipeline;
        _replayBuffer = replayBuffer;
        _wavExport = wavExport;
        _playback = playback;
        _diagnosticsUI = diagnosticsUI;
        _diagnosticsUI.Changed += OnDiagnosticsUIChanged; 
        ApplyDiagnosticsUI();

        SetSessionUiState(false);
        UpdateReplayUiState();
    }

    

    private void SetSessionUiState(bool isRunning)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            // Buttons
            StartBtn.IsEnabled = !isRunning;
            StopBtn.IsEnabled = isRunning;
            ProcessBtn.IsEnabled = isRunning;
            DirectSubmitBtn.IsEnabled = isRunning;

            // Status text
            StatusLbl.Text = isRunning ? "Running" : "Idle";
            StatusLbl.TextColor = isRunning
                ? Color.FromArgb("#3F6F68")
                : Color.FromArgb("#6B7280");

            // Status dot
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

            _backendLogLines.Clear();
            DiagnosticsLogLbl.Text = string.Empty;

            ReplayProcessedBtn.IsEnabled = false;
            PipelineDiagLbl.Text = "Pipeline diagnostics: running capture/filter pipeline...";

            var result = await _pipeline.RunAsync(
                TimeSpan.FromSeconds(10),
                deviceId: DeviceInfo.Name,
                report: AppendBackendLog,
                ct: CancellationToken.None);

            if (!result.HasOutput || result.Sample is null)
            {
                PipelineDiagLbl.Text =
                    $"Pipeline diagnostics: filtered submit finished without output ({result.Reason ?? "no reason"})";
                UpdateReplayUiState();
                return;
            }

            await DisplayAlertAsync(
                "Infer Response",
                string.IsNullOrWhiteSpace(result.ResponsePayload) ? "<null>" : result.ResponsePayload,
                "OK");

            var clip = _replayBuffer.GetLatestProcessed();

            PipelineDiagLbl.Text =
                $"Pipeline diagnostics: filtered submit ok - {result.Sample.Duration.TotalMilliseconds:F0} ms, " +
                $"{result.Sample.SampleRate} Hz, {result.Sample.ChannelCount} ch, " +
                $"replay bytes={(clip?.Pcm16Bytes?.Length ?? 0)}";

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
                ? $"Pipeline diagnostics: filtered submit failed after replay became available - {ex.Message}"
                : $"Pipeline diagnostics: filtered submit failed before replay was available - {ex.Message}";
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

    private readonly List<string> _backendLogLines = new();
    private void AppendBackendLog(string message)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            _backendLogLines.Add(message);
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

    private void OnDiagnosticsUIChanged()
    {
        ApplyDiagnosticsUI();
    }

    private void ApplyDiagnosticsUI()
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            var options = _diagnosticsUI.Current;

            SessionDiagnosticsCard.IsVisible = options.ShowSessionDiagnostics;
            PipelineDiagnosticsCard.IsVisible = options.ShowPipelineDiagnostics;
            BackendDiagnosticsCard.IsVisible = options.ShowBackendDiagnostics;
            BackendLogCard.IsVisible = options.ShowBackendLog;
        });
    }
    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _diagnosticsUI.Changed -= OnDiagnosticsUIChanged;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _diagnosticsUI.Changed -= OnDiagnosticsUIChanged;
        _diagnosticsUI.Changed += OnDiagnosticsUIChanged;
        ApplyDiagnosticsUI();
    }
}