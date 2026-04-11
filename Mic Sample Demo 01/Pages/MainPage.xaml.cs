using Mic_Sample_Demo_01.Core.Audio;
using Mic_Sample_Demo_01.Core.Audio.Pipeline;
using Mic_Sample_Demo_01.Core.Audio.Pipeline.Models;
using Mic_Sample_Demo_01.Controls;
using Mic_Sample_Demo_01.Pages.Services;
using Mic_Sample_Demo_01.Services;
using Mic_Sample_Demo_01.Services.Ui;
using System.Collections.ObjectModel;
using System.Diagnostics;

namespace Mic_Sample_Demo_01.Pages;

public partial class MainPage : ContentPage
{
    private static readonly TimeSpan SampleDuration = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan ProgressTick = TimeSpan.FromMilliseconds(100);
    private static readonly TimeSpan ReplayVisualTick = TimeSpan.FromMilliseconds(65);
    private const int VisualBarCount = 24;
    private const double VisualBarMinHeight = 10d;
    private const double VisualBarMaxHeight = 64d;

    private readonly AudioSessionService _audio;
    private readonly IAudioSamplePipelineService _pipeline;
    private readonly IAudioReplayBufferService _replayBuffer;
    private readonly IWavExportService _wavExport;
    private readonly IAudioPlaybackService _playback;
    private readonly List<string> _diagnosticLines = new();
    private readonly DiagnosticsVisibilityService _diagnosticsUI;
    private readonly List<string> _backendLogLines = new();
    private readonly List<BoxView> _recordingLevelBars = new();
    private readonly List<BoxView> _replayLevelBars = new();
    private readonly Queue<double> _recordingLevelHistory = new();
    private readonly ObservableCollection<BackendEventRow> _backendResponseRows = new();

    private Stopwatch? _diagnosticStopwatch;
    private CancellationTokenSource? _recordCts;
    private CancellationTokenSource? _replayAnimationCts;
    private CapturedAudioSample? _recordedSample;
    private bool _isRecording;
    private string? _lastBackendResponsePayload;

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

        InitializeLevelBars(RecordLevelBarsHost, _recordingLevelBars);
        InitializeLevelBars(ReplayLevelBarsHost, _replayLevelBars);
        BackendResponseCollection.ItemsSource = _backendResponseRows;

        SetSessionUiState(false);
        ResetRecordingUiState();
        ClearBackendResponsePresentation();
        UpdateReplayUiState();
    }

    private void SetSessionUiState(bool isRunning)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            StartBtn.IsEnabled = !isRunning;
            StopBtn.IsEnabled = isRunning;
            ProcessBtn.IsEnabled = !isRunning && _recordedSample is not null;
            DirectSubmitBtn.IsEnabled = !isRunning && _recordedSample is not null;

            StatusLbl.Text = isRunning ? "Recording" : "Idle";
            StatusLbl.TextColor = isRunning
                ? Color.FromArgb("#3F6F68")
                : Color.FromArgb("#6B7280");

            StatusDot.Color = isRunning
                ? Color.FromArgb("#22C55E")
                : Color.FromArgb("#9CA3AF");
        });
    }

    private async void OnStartClicked(object sender, EventArgs e)
    {
        if (_isRecording)
            return;

        CancelReplayAnimation();
        ResetRecordedSampleState();
        ResetDiagnostics();
        ClearBackendResponsePresentation();
        AppendDiagnostic("Record sample requested.");
        PipelineDiagLbl.Text = "Pipeline diagnostics: record sample first, then voice filter if desired";
        BackendDiagLbl.Text = "Backend diagnostics: record sample first, then submit if desired";

        SetSessionUiState(true);
        SetRecordingProgress(0d, "Record sample: starting 10-second capture...");

        _recordCts?.Cancel();
        _recordCts?.Dispose();
        _recordCts = new CancellationTokenSource();
        _isRecording = true;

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

                    UpdateRecordingLevelBars(tick.Diagnostics.RmsLinear, tick.Diagnostics.PeakLinear);
                });
            }, _recordCts.Token);

            await RunRecordingWorkflowAsync(_recordCts.Token);
        }
        catch (OperationCanceledException)
        {
            await SafeStopAudioAsync();
            ResetRecordedSampleState();
            SetSessionUiState(false);
            SetRecordingProgress(0d, "Record sample: canceled and reset");
            DiagLbl.Text = "Diagnostics: canceled";
        }
        catch (Exception ex)
        {
            await SafeStopAudioAsync();
            ResetRecordedSampleState();
            SetSessionUiState(false);
            SetRecordingProgress(0d, "Record sample: failed");
            DiagLbl.Text = $"Diagnostics: start failed - {ex.Message}";
        }
        finally
        {
            _isRecording = false;
            SetSessionUiState(false);
            UpdateReplayUiState();
        }
    }

    private async Task RunRecordingWorkflowAsync(CancellationToken ct)
    {
        var startedAt = Stopwatch.StartNew();

        while (startedAt.Elapsed < SampleDuration)
        {
            ct.ThrowIfCancellationRequested();

            double progress = startedAt.Elapsed.TotalMilliseconds / SampleDuration.TotalMilliseconds;
            if (progress > 1d)
                progress = 1d;

            SetRecordingProgress(progress, $"Record sample: {startedAt.Elapsed.TotalSeconds:F1}s / {SampleDuration.TotalSeconds:F0}s");
            await Task.Delay(ProgressTick, ct);
        }

        SetRecordingProgress(1d, "Record sample: capturing recent 10-second sample...");
        AppendDiagnostic("Record window completed. Capturing recent audio sample.");

        var raw = await _audio.CaptureSampleAsync(SampleDuration, ct);

        _recordedSample = new CapturedAudioSample(
            SampleId: Guid.NewGuid().ToString("N"),
            TimestampUtc: DateTimeOffset.UtcNow,
            SampleRate: raw.SampleRate,
            ChannelCount: raw.ChannelCount,
            BitsPerSample: raw.BitsPerSample,
            InterleavedPcm: raw.InterleavedPcm,
            Duration: raw.Duration,
            SourceProvider: string.IsNullOrWhiteSpace(raw.SourceProvider) ? "unknown" : raw.SourceProvider);

        var replayClip = new ReplayAudioClip
        {
            Pcm16Bytes = AudioMath.FloatToPcm16Bytes(_recordedSample.InterleavedPcm),
            SampleRate = _recordedSample.SampleRate,
            Channels = _recordedSample.ChannelCount,
            Duration = _recordedSample.Duration,
            Kind = "record"
        };

        _replayBuffer.StoreLatestRecorded(replayClip);

        await SafeStopAudioAsync();
        SetRecordingProgress(1d, "Record sample: 10-second sample ready");

        PipelineDiagLbl.Text =
            $"Pipeline diagnostics: record ready - {_recordedSample.Duration.TotalMilliseconds:F0} ms, " +
            $"{_recordedSample.SampleRate} Hz, {_recordedSample.ChannelCount} ch";
        AppendDiagnostic("Record sample completed and stored for replay / pipeline use.");
        UpdateReplayUiState();
    }

    private async void OnStopClicked(object sender, EventArgs e)
    {
        StopBtn.IsEnabled = false;

        try
        {
            _recordCts?.Cancel();
            await SafeStopAudioAsync();
            ResetRecordedSampleState();
            SetSessionUiState(false);
            SetRecordingProgress(0d, "Record sample: canceled and reset");
            PipelineDiagLbl.Text = "Pipeline diagnostics: canceled and reset";
            BackendDiagLbl.Text = "Backend diagnostics: canceled and reset";
            DiagLbl.Text = "Diagnostics: canceled";
            UpdateReplayUiState();
        }
        catch (Exception ex)
        {
            SetSessionUiState(_isRecording);
            DiagLbl.Text = $"Diagnostics: cancel failed - {ex.Message}";
        }
    }

    private async void OnProcessSampleClicked(object sender, EventArgs e)
    {
        try
        {
            if (_recordedSample is null)
            {
                PipelineDiagLbl.Text = "Pipeline diagnostics: record sample first before voice filtering";
                return;
            }

            _backendLogLines.Clear();
            DiagnosticsLogLbl.Text = string.Empty;

            ReplayProcessedBtn.IsEnabled = false;
            PipelineDiagLbl.Text = "Pipeline diagnostics: running voice filtering on recorded sample...";

            var filtered = await _pipeline.FilterRecordedSampleAsync(
                _recordedSample,
                report: AppendBackendLog,
                ct: CancellationToken.None);

            _recordedSample = new CapturedAudioSample(
                SampleId: filtered.SampleId,
                TimestampUtc: filtered.TimestampUtc,
                SampleRate: filtered.SampleRate,
                ChannelCount: filtered.ChannelCount,
                BitsPerSample: 16,
                InterleavedPcm: filtered.MaskedWaveform,
                Duration: filtered.Duration,
                SourceProvider: string.IsNullOrWhiteSpace(filtered.SourceProvider) ? "voice_filtered" : filtered.SourceProvider);

            var clip = _replayBuffer.GetLatestProcessed();

            PipelineDiagLbl.Text =
                $"Pipeline diagnostics: voice filter ok - {_recordedSample.Duration.TotalMilliseconds:F0} ms, " +
                $"{_recordedSample.SampleRate} Hz, {_recordedSample.ChannelCount} ch, " +
                $"replay bytes={(clip?.Pcm16Bytes?.Length ?? 0)}";

            BackendDiagLbl.Text = "Backend diagnostics: filtered sample ready for submit";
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
                ? $"Pipeline diagnostics: voice filter failed, previous sample still available - {ex.Message}"
                : $"Pipeline diagnostics: voice filter failed before replay was available - {ex}";
        }
    }

    private async void OnDirectSubmitClicked(object sender, EventArgs e)
    {
        try
        {
            if (_recordedSample is null)
            {
                BackendDiagLbl.Text = "Backend diagnostics: record sample first before submit";
                return;
            }

            _backendLogLines.Clear();
            DiagnosticsLogLbl.Text = string.Empty;

            BackendDiagLbl.Text = "Backend diagnostics: submitting last available sample...";

            var result = await _pipeline.RunDirectSubmitAsync(
                _recordedSample,
                deviceId: DeviceInfo.Name,
                report: AppendBackendLog);

            if (!result.HasOutput || result.Sample is null)
            {
                BackendDiagLbl.Text =
                    $"Backend diagnostics: submit finished without output ({result.Reason ?? "no reason"})";
                PresentBackendResponse(result.ResponsePayload);
                UpdateReplayUiState();
                return;
            }

            await DisplayAlertAsync(
                "Infer Response",
                string.IsNullOrWhiteSpace(result.ResponsePayload) ? "<null>" : result.ResponsePayload,
                "OK");

            PresentBackendResponse(result.ResponsePayload);

            var clip = _replayBuffer.GetLatestProcessed();

            BackendDiagLbl.Text =
                $"Backend diagnostics: submit ok - {result.Sample.Duration.TotalMilliseconds:F0} ms, " +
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
                ? $"Backend diagnostics: submit failed, previous replay still available - {ex.Message}"
                : $"Backend diagnostics: submit failed before replay was available - {ex.Message}";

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

            PresentBackendResponse(result.ResponsePayload);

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
            var clip = _replayBuffer.GetLatestAvailable();
            if (clip is null || clip.Pcm16Bytes is null || clip.Pcm16Bytes.Length == 0)
            {
                PipelineDiagLbl.Text = "Diagnostics: no replay clip available";
                UpdateReplayUiState();
                return;
            }

            string filePath = await _wavExport.ExportAsync(
                clip,
                $"{clip.Kind}_{DateTime.UtcNow:yyyyMMdd_HHmmss_fff}.wav");

            _ = AnimateReplayLevelBarsAsync(clip);

            await _playback.PlayFileAsync(filePath);

            PipelineDiagLbl.Text = $"Diagnostics: replaying {clip.Kind} clip ({clip.SampleRate} Hz, {clip.Channels} ch)";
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
            DiagnosticsLogLbl.Text = string.Join(Environment.NewLine, _backendLogLines);
        });
    }

    private void UpdateReplayUiState()
    {
        var clip = _replayBuffer.GetLatestAvailable();

        bool hasReplay =
            clip is not null &&
            clip.Pcm16Bytes is not null &&
            clip.Pcm16Bytes.Length > 0;

        ReplayProcessedBtn.IsEnabled = hasReplay;
        ReplayProcessedBtn.Text = hasReplay
            ? $"Replay {GetReplayTitle(clip.Kind)}"
            : "Replay";

        ProcessBtn.IsEnabled = !_isRecording && _recordedSample is not null;
        DirectSubmitBtn.IsEnabled = !_isRecording && _recordedSample is not null;

        if (hasReplay && clip is not null)
        {
            ShowReplayPreview(clip);
        }
        else
        {
            ResetReplayLevelBars();
        }
    }

    private static string GetReplayTitle(string? kind)
    {
        return kind switch
        {
            "record" => "Record",
            "voice_filtered" => "Voice Filtered",
            "direct_submit" => "Actual Submitted",
            "test_waveform_submit" => "Test Waveform",
            _ => "Sample"
        };
    }

    private void ResetRecordedSampleState()
    {
        _recordedSample = null;
        _replayBuffer.Clear();
        ResetReplayLevelBars();
        UpdateReplayUiState();
    }

    private void ResetRecordingUiState()
    {
        RecordProgressBar.Progress = 0;
        RecordProgressLbl.Text = "Record sample: ready";
        ResetRecordingLevelBars();
    }

    private void SetRecordingProgress(double progress, string statusText)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            RecordProgressBar.Progress = progress;
            RecordProgressLbl.Text = statusText;
        });
    }

    private async Task SafeStopAudioAsync()
    {
        try
        {
            await _audio.StopAsync();
        }
        catch
        {
        }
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

    private void InitializeLevelBars(HorizontalStackLayout host, List<BoxView> bars)
    {
        host.Children.Clear();
        bars.Clear();

        for (int i = 0; i < VisualBarCount; i++)
        {
            var bar = new BoxView
            {
                WidthRequest = 6,
                HeightRequest = VisualBarMinHeight,
                CornerRadius = 3,
                Color = Color.FromArgb("#5F8F88"),
                Opacity = 0.35,
                VerticalOptions = LayoutOptions.End
            };

            bars.Add(bar);
            host.Children.Add(bar);
        }
    }

    private void UpdateRecordingLevelBars(double rmsLinear, double peakLinear)
    {
        double level = Math.Max(rmsLinear * 1.8d, peakLinear);
        level = Math.Clamp(level, 0d, 1d);

        _recordingLevelHistory.Enqueue(level);
        while (_recordingLevelHistory.Count > VisualBarCount)
            _recordingLevelHistory.Dequeue();

        var padded = new double[VisualBarCount];
        int offset = VisualBarCount - _recordingLevelHistory.Count;
        int index = offset;

        foreach (double value in _recordingLevelHistory)
        {
            padded[index] = value;
            index++;
        }

        RenderLevelBars(_recordingLevelBars, padded);
    }

    private void ResetRecordingLevelBars()
    {
        _recordingLevelHistory.Clear();
        RenderLevelBars(_recordingLevelBars, Enumerable.Repeat(0d, VisualBarCount).ToArray());
    }

    private void ResetReplayLevelBars()
    {
        CancelReplayAnimation();
        RenderLevelBars(_replayLevelBars, Enumerable.Repeat(0d, VisualBarCount).ToArray());
    }

    private void ShowReplayPreview(ReplayAudioClip clip)
    {
        CancelReplayAnimation();

        var buckets = BuildReplayBuckets(clip, VisualBarCount);
        if (buckets.Count == 0)
        {
            ResetReplayLevelBars();
            return;
        }

        RenderLevelBars(_replayLevelBars, buckets);
    }

    private async Task AnimateReplayLevelBarsAsync(ReplayAudioClip clip)
    {
        CancelReplayAnimation();

        _replayAnimationCts = new CancellationTokenSource();
        CancellationToken ct = _replayAnimationCts.Token;

        var buckets = BuildReplayBuckets(clip, Math.Max(VisualBarCount * 4, 64));
        if (buckets.Count == 0)
        {
            ResetReplayLevelBars();
            return;
        }

        try
        {
            int frameCount = Math.Max(1, (int)(clip.Duration.TotalMilliseconds / ReplayVisualTick.TotalMilliseconds));
            int maxStart = Math.Max(0, buckets.Count - VisualBarCount);

            for (int frame = 0; frame < frameCount; frame++)
            {
                ct.ThrowIfCancellationRequested();

                int startIndex = maxStart == 0
                    ? 0
                    : (int)Math.Round((double)frame / Math.Max(1, frameCount - 1) * maxStart);

                var window = new double[VisualBarCount];
                for (int i = 0; i < VisualBarCount; i++)
                {
                    int sourceIndex = Math.Min(startIndex + i, buckets.Count - 1);
                    window[i] = buckets[sourceIndex];
                }

                MainThread.BeginInvokeOnMainThread(() =>
                {
                    RenderLevelBars(_replayLevelBars, window);
                });

                await Task.Delay(ReplayVisualTick, ct);
            }
        }
        catch (OperationCanceledException)
        {
        }
        finally
        {
            if (!ct.IsCancellationRequested)
            {
                MainThread.BeginInvokeOnMainThread(() => ShowReplayPreview(clip));
            }
        }
    }

    private void CancelReplayAnimation()
    {
        try
        {
            _replayAnimationCts?.Cancel();
            _replayAnimationCts?.Dispose();
        }
        catch
        {
        }
        finally
        {
            _replayAnimationCts = null;
        }
    }

    private static IReadOnlyList<double> BuildReplayBuckets(ReplayAudioClip clip, int bucketCount)
    {
        if (clip.Pcm16Bytes is null || clip.Pcm16Bytes.Length < 2 || bucketCount <= 0)
            return Array.Empty<double>();

        int sampleCount = clip.Pcm16Bytes.Length / 2;
        if (sampleCount <= 0)
            return Array.Empty<double>();

        var values = new double[bucketCount];
        int samplesPerBucket = Math.Max(1, sampleCount / bucketCount);

        for (int bucket = 0; bucket < bucketCount; bucket++)
        {
            int startSample = bucket * samplesPerBucket;
            if (startSample >= sampleCount)
                break;

            int endSample = Math.Min(sampleCount, startSample + samplesPerBucket);
            double peak = 0d;

            for (int sampleIndex = startSample; sampleIndex < endSample; sampleIndex++)
            {
                int byteIndex = sampleIndex * 2;
                short pcm = BitConverter.ToInt16(clip.Pcm16Bytes, byteIndex);
                double normalized = Math.Abs(pcm / 32768d);
                if (normalized > peak)
                    peak = normalized;
            }

            values[bucket] = Math.Clamp(peak * 1.4d, 0d, 1d);
        }

        return values;
    }

    private static void RenderLevelBars(List<BoxView> bars, IReadOnlyList<double> normalizedValues)
    {
        int count = Math.Min(bars.Count, normalizedValues.Count);

        for (int i = 0; i < count; i++)
        {
            double value = Math.Clamp(normalizedValues[i], 0d, 1d);
            bars[i].HeightRequest = VisualBarMinHeight + ((VisualBarMaxHeight - VisualBarMinHeight) * value);
            bars[i].Opacity = 0.25 + (value * 0.75);
            bars[i].Color = value >= 0.72
                ? Color.FromArgb("#3F6F68")
                : Color.FromArgb("#5F8F88");
        }

        for (int i = count; i < bars.Count; i++)
        {
            bars[i].HeightRequest = VisualBarMinHeight;
            bars[i].Opacity = 0.25;
            bars[i].Color = Color.FromArgb("#5F8F88");
        }
    }

    private void PresentBackendResponse(string? responsePayload)
    {
        _lastBackendResponsePayload = responsePayload;

        var presentation = BackendResponsePresenter.Parse(responsePayload);

        MainThread.BeginInvokeOnMainThread(() =>
        {
            BackendResponseCard.IsVisible = true;
            BackendResponseSummaryLbl.Text = presentation.Summary;
            BackendResponseRawLbl.Text = presentation.RawPreview;

            _backendResponseRows.Clear();
            foreach (var row in presentation.Events)
                _backendResponseRows.Add(row);
        });
    }

    private void ClearBackendResponsePresentation()
    {
        _lastBackendResponsePayload = null;

        MainThread.BeginInvokeOnMainThread(() =>
        {
            BackendResponseCard.IsVisible = false;
            BackendResponseSummaryLbl.Text = "No backend response yet.";
            BackendResponseRawLbl.Text = string.Empty;
            _backendResponseRows.Clear();
        });
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        CancelReplayAnimation();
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