using Mic_Sample_Demo_01.Core.Audio;
using Mic_Sample_Demo_01.Core.Audio.Pipeline;
using Mic_Sample_Demo_01.Core.Audio.Pipeline.Models;
using Mic_Sample_Demo_01.Controls;
using Mic_Sample_Demo_01.Pages.Services;
using Mic_Sample_Demo_01.Services;
using Mic_Sample_Demo_01.Services.Ui;
using Mic_Sample_Demo_01.Services.Backend;
using System.Collections.ObjectModel;
using System.Diagnostics;

namespace Mic_Sample_Demo_01.Pages;

public partial class MainPage : ContentPage
{
    private static readonly TimeSpan SampleDuration = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan ProgressTick = TimeSpan.FromMilliseconds(100);
    private static readonly TimeSpan ReplayVisualTick = TimeSpan.FromMilliseconds(33);
    private const int VisualBarCount = 56;
    private const int BackendTopEventCount = 3;

    private enum WorkflowStep
    {
        Record,
        FilterVoices,
        Submit,
        Completed
    }

    private readonly AudioSessionService _audio;
    private readonly IAudioSamplePipelineService _pipeline;
    private readonly IAudioReplayBufferService _replayBuffer;
    private readonly IWavExportService _wavExport;
    private readonly IAudioPlaybackService _playback;
    private readonly List<string> _diagnosticLines = new();
    private readonly DiagnosticsVisibilityService _diagnosticsUI;
    private readonly List<string> _backendLogLines = new();
    private readonly Queue<float> _recordingLevelHistory = new();
    private readonly ObservableCollection<BackendEventRow> _backendResponseRows = new();
    private float[] _latestReplayLevels = Array.Empty<float>();

    private Stopwatch? _diagnosticStopwatch;
    private CancellationTokenSource? _recordCts;
    private CancellationTokenSource? _replayAnimationCts;
    private CapturedAudioSample? _recordedSample;
    private bool _isRecording;
    private string? _lastBackendResponsePayload;
    private WorkflowStep _workflowStep = WorkflowStep.Record;
    private bool _isBackendBusy;
    private readonly Style _currentActionStyle;
    private readonly Style _secondaryActionStyle;

    public MainPage(
        AudioSessionService audio,
        IAudioSamplePipelineService pipeline,
        IAudioReplayBufferService replayBuffer,
        IWavExportService wavExport,
        IAudioPlaybackService playback,
        DiagnosticsVisibilityService diagnosticsUI)
    {
        InitializeComponent();

        _currentActionStyle = StartBtn.Style;
        _secondaryActionStyle = ProcessBtn.Style;

        _audio = audio;
        _pipeline = pipeline;
        _replayBuffer = replayBuffer;
        _wavExport = wavExport;
        _playback = playback;
        _diagnosticsUI = diagnosticsUI;
        _diagnosticsUI.Changed += OnDiagnosticsUIChanged;
        ApplyDiagnosticsUI();

        InitializeWaveformViews();
        BackendResponseCollection.ItemsSource = _backendResponseRows;

        SetSessionUiState(false);
        ResetRecordingUiState();
        ClearBackendResponsePresentation();
        UpdateReplayUiState();
    }

    private void InitializeWaveformViews()
    {
        var empty = CreateEmptyLevels();

        RecordLevelBarsView.Levels = empty;
        RecordLevelBarsView.Progress = 1d;

        ReplayLevelBarsView.Levels = empty;
        ReplayLevelBarsView.Progress = 0d;

        ReplayMarkedWaveformView.Levels = empty;
        ReplayMarkedWaveformView.Markers = Array.Empty<EventWaveformMarker>();
    }

    private void SetSessionUiState(bool isRunning)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            StartBtn.IsVisible = !isRunning;
            StopBtn.IsEnabled = isRunning;
            StopBtn.IsVisible = isRunning;

            StatusLbl.Text = isRunning ? "Recording" : "Ready";
            StatusLbl.TextColor = isRunning
                ? Color.FromArgb("#3F6F68")
                : Color.FromArgb("#6B7280");

            StatusDot.Color = isRunning
                ? Color.FromArgb("#22C55E")
                : Color.FromArgb("#9CA3AF");

            UpdateWorkflowUiState();
        });
    }

    private void SetWorkflowStep(WorkflowStep step)
    {
        _workflowStep = step;
        UpdateWorkflowUiState();
    }

    private void UpdateWorkflowUiState()
    {
        if (!MainThread.IsMainThread)
        {
            MainThread.BeginInvokeOnMainThread(UpdateWorkflowUiState);
            return;
        }

        StartBtn.Style = _workflowStep == WorkflowStep.Record
            ? _currentActionStyle
            : _secondaryActionStyle;
        ProcessBtn.Style = _workflowStep == WorkflowStep.FilterVoices
            ? _currentActionStyle
            : _secondaryActionStyle;
        DirectSubmitBtn.Style = _workflowStep == WorkflowStep.Submit
            ? _currentActionStyle
            : _secondaryActionStyle;

        UpdateWorkflowStepIndicators();

        StartBtn.IsEnabled = !_isRecording && !_isBackendBusy;
        ProcessBtn.IsEnabled =
            !_isRecording &&
            !_isBackendBusy &&
            _recordedSample is not null &&
            _workflowStep == WorkflowStep.FilterVoices;
        DirectSubmitBtn.IsEnabled =
            !_isRecording &&
            !_isBackendBusy &&
            _recordedSample is not null &&
            _workflowStep == WorkflowStep.Submit;
    }

    private void UpdateWorkflowStepIndicators()
    {
        bool recordComplete = _workflowStep is WorkflowStep.FilterVoices or WorkflowStep.Submit or WorkflowStep.Completed;
        bool filterComplete = _workflowStep is WorkflowStep.Submit or WorkflowStep.Completed;

        ApplyStepIndicator(
            RecordStepLbl,
            stepNumber: 1,
            title: "Capture sound",
            isCurrent: _workflowStep == WorkflowStep.Record,
            isComplete: recordComplete);

        ApplyStepIndicator(
            FilterStepLbl,
            stepNumber: 2,
            title: "Filter voices",
            isCurrent: _workflowStep == WorkflowStep.FilterVoices,
            isComplete: filterComplete);

        ApplyStepIndicator(
            SubmitStepLbl,
            stepNumber: 3,
            title: "Submit sample",
            isCurrent: _workflowStep == WorkflowStep.Submit,
            isComplete: _workflowStep == WorkflowStep.Completed);
    }

    private static void ApplyStepIndicator(
        Label label,
        int stepNumber,
        string title,
        bool isCurrent,
        bool isComplete)
    {
        string marker = isComplete ? "✓" : isCurrent ? "●" : "○";
        label.Text = $"{marker}  {stepNumber}   {title}";
        label.FontAttributes = isCurrent || isComplete
            ? FontAttributes.Bold
            : FontAttributes.None;
        label.Opacity = isCurrent || isComplete ? 1d : 0.62d;
    }

    private async void OnStartClicked(object sender, EventArgs e)
    {
        if (_isRecording)
            return;

        CancelReplayAnimation();
        SetWorkflowStep(WorkflowStep.Record);
        ResetRecordedSampleState();
        ResetDiagnostics();
        ClearBackendResponsePresentation();
        AppendDiagnostic("Record sample requested.");
        PipelineDiagLbl.Text = "Pipeline diagnostics: record sample first, then filter voices";
        BackendDiagLbl.Text = "Backend diagnostics: filter voices before backend submission";

        SetSessionUiState(true);
        SetRecordingProgress(0d, "Starting recording...");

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
            SetWorkflowStep(WorkflowStep.Record);
            SetSessionUiState(false);
            SetRecordingProgress(0d, "Recording canceled");
            DiagLbl.Text = "Diagnostics: canceled";
        }
        catch (Exception ex)
        {
            await SafeStopAudioAsync();
            ResetRecordedSampleState();
            SetWorkflowStep(WorkflowStep.Record);
            SetSessionUiState(false);
            SetRecordingProgress(0d, "Recording failed");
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

            SetRecordingProgress(progress, $"Recording {startedAt.Elapsed.TotalSeconds:F1}s / {SampleDuration.TotalSeconds:F0}s");
            await Task.Delay(ProgressTick, ct);
        }

        SetRecordingProgress(1d, "Finalizing recording...");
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
        SetRecordingProgress(1d, "Recording ready");

        PipelineDiagLbl.Text =
            $"Pipeline diagnostics: record ready - {_recordedSample.Duration.TotalMilliseconds:F0} ms, " +
            $"{_recordedSample.SampleRate} Hz, {_recordedSample.ChannelCount} ch";
        AppendDiagnostic("Record sample completed and stored for replay / pipeline use.");
        SetWorkflowStep(WorkflowStep.FilterVoices);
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
            SetWorkflowStep(WorkflowStep.Record);
            SetSessionUiState(false);
            SetRecordingProgress(0d, "Recording canceled");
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
                PipelineDiagLbl.Text = "Pipeline diagnostics: record sample first before filtering voices";
                return;
            }

            _backendLogLines.Clear();
            DiagnosticsLogLbl.Text = string.Empty;

            ReplayProcessedBtn.IsEnabled = false;
            PipelineDiagLbl.Text = "Pipeline diagnostics: filtering voices from recorded sample...";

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
                $"Pipeline diagnostics: voice filtering complete - {_recordedSample.Duration.TotalMilliseconds:F0} ms, " +
                $"{_recordedSample.SampleRate} Hz, {_recordedSample.ChannelCount} ch, " +
                $"replay bytes={(clip?.Pcm16Bytes?.Length ?? 0)}";

            BackendDiagLbl.Text = "Backend diagnostics: filtered sample ready for submit";
            SetWorkflowStep(WorkflowStep.Submit);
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
                ? $"Pipeline diagnostics: voice filtering failed, previous sample still available - {ex.Message}"
                : $"Pipeline diagnostics: voice filtering failed before replay was available - {ex}";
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

            SetBackendBusy(true);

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

                // No actual backend answer: keep Submit as the current action.
                SetWorkflowStep(WorkflowStep.Submit);
                UpdateReplayUiState();
                return;
            }

            if (_diagnosticsUI.Current.ShowBackendResponsePayload)
            {
                await DisplayAlertAsync(
                    "Infer Response",
                    string.IsNullOrWhiteSpace(result.ResponsePayload)
                        ? "<null>"
                        : result.ResponsePayload,
                    "OK");
            }

            PresentBackendResponse(result.ResponsePayload);

            var clip = _replayBuffer.GetLatestProcessed();

            BackendDiagLbl.Text =
                $"Backend diagnostics: submit ok - {result.Sample.Duration.TotalMilliseconds:F0} ms, " +
                $"{result.Sample.SampleRate} Hz, {result.Sample.ChannelCount} ch, " +
                $"replay bytes={(clip?.Pcm16Bytes?.Length ?? 0)}";

            // Only begin a new cycle after receiving a real backend response.
            if (!string.IsNullOrWhiteSpace(result.ResponsePayload))
            {
                SetWorkflowStep(WorkflowStep.Record);
            }
            else
            {
                SetWorkflowStep(WorkflowStep.Submit);
            }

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
        finally
        {
            SetBackendBusy(false);
        }
    }

    private async void OnTestWaveformSubmitClicked(object sender, EventArgs e)
    {
        try
        {
            TestWaveformSubmitBtn.IsEnabled = false;

            SetBackendBusy(true);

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
            SetBackendBusy(false);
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

        UpdateWorkflowUiState();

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
        RecordProgressLbl.Text = "Ready to record";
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
            //BackendResponseRawLbl.IsVisible = options.ShowBackendResponsePayload
                //&& !string.IsNullOrWhiteSpace(_lastBackendResponsePayload);
        });
    }

    private void UpdateRecordingLevelBars(double rmsLinear, double peakLinear)
    {
        double level = Math.Max(rmsLinear * 2.2d, peakLinear * 1.15d);
        level = Math.Clamp(level, 0d, 1d);

        float shaped = (float)Math.Pow(level, 0.72d);

        if (_recordingLevelHistory.Count > 0)
        {
            float previous = _recordingLevelHistory.Last();
            shaped = (previous * 0.28f) + (shaped * 0.72f);
        }

        _recordingLevelHistory.Enqueue(shaped);
        while (_recordingLevelHistory.Count > VisualBarCount)
            _recordingLevelHistory.Dequeue();

        var padded = CreateEmptyLevels();
        int offset = VisualBarCount - _recordingLevelHistory.Count;
        int index = offset;

        foreach (float value in _recordingLevelHistory)
        {
            padded[index] = value;
            index++;
        }

        padded = SmoothLevels(padded);

        MainThread.BeginInvokeOnMainThread(() =>
        {
            RecordLevelBarsView.Levels = padded;
            RecordLevelBarsView.Progress = 1d;
        });
    }

    private void ResetRecordingLevelBars()
    {
        _recordingLevelHistory.Clear();

        MainThread.BeginInvokeOnMainThread(() =>
        {
            RecordLevelBarsView.Levels = CreateEmptyLevels();
            RecordLevelBarsView.Progress = 1d;
        });
    }

    private void ResetReplayLevelBars()
    {
        CancelReplayAnimation();

        _latestReplayLevels = Array.Empty<float>();

        MainThread.BeginInvokeOnMainThread(() =>
        {
            var empty = CreateEmptyLevels();
            ReplayLevelBarsView.Levels = empty;
            ReplayLevelBarsView.Progress = 0d;
            ReplayMarkedWaveformView.Levels = empty;
            ReplayMarkedWaveformView.Markers = Array.Empty<EventWaveformMarker>();
        });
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

        var levels = SmoothLevels(buckets.ToArray());
        _latestReplayLevels = levels;

        MainThread.BeginInvokeOnMainThread(() =>
        {
            ReplayLevelBarsView.Levels = levels;
            ReplayLevelBarsView.Progress = 1d;
            ReplayMarkedWaveformView.Levels = levels;
        });
    }

    private async Task AnimateReplayLevelBarsAsync(ReplayAudioClip clip)
    {
        CancelReplayAnimation();

        _replayAnimationCts = new CancellationTokenSource();
        CancellationToken ct = _replayAnimationCts.Token;

        var buckets = BuildReplayBuckets(clip, Math.Max(VisualBarCount * 6, 180));
        if (buckets.Count == 0)
        {
            ResetReplayLevelBars();
            return;
        }

        try
        {
            int frameCount = Math.Max(1, (int)Math.Ceiling(clip.Duration.TotalMilliseconds / ReplayVisualTick.TotalMilliseconds));
            int maxStart = Math.Max(0, buckets.Count - VisualBarCount);

            for (int frame = 0; frame < frameCount; frame++)
            {
                ct.ThrowIfCancellationRequested();

                int startIndex = maxStart == 0
                    ? 0
                    : (int)Math.Round((double)frame / Math.Max(1, frameCount - 1) * maxStart);

                var window = new float[VisualBarCount];
                for (int i = 0; i < VisualBarCount; i++)
                {
                    int sourceIndex = Math.Min(startIndex + i, buckets.Count - 1);
                    window[i] = buckets[sourceIndex];
                }

                window = SmoothLevels(window);

                MainThread.BeginInvokeOnMainThread(() =>
                {
                    ReplayLevelBarsView.Levels = window;
                    ReplayLevelBarsView.Progress = 1d;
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

    private static IReadOnlyList<float> BuildReplayBuckets(ReplayAudioClip clip, int bucketCount)
    {
        if (clip.Pcm16Bytes is null || clip.Pcm16Bytes.Length < 2 || bucketCount <= 0)
            return Array.Empty<float>();

        int sampleCount = clip.Pcm16Bytes.Length / 2;
        if (sampleCount <= 0)
            return Array.Empty<float>();

        var values = new float[bucketCount];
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

            double boosted = Math.Clamp(peak * 1.75d, 0d, 1d);
            values[bucket] = (float)Math.Pow(boosted, 0.72d);
        }

        return values;
    }

     private void PresentBackendResponse(string? responsePayload)
    {
        _lastBackendResponsePayload = responsePayload;

        var presentation = BackendResponsePresenter.Parse(responsePayload);
        var topRows = presentation.Events
            .OrderByDescending(row => row.Confidence ?? double.MinValue)
            .ThenBy(row => row.StartSeconds ?? double.MaxValue)
            .ThenBy(row => row.Title)
            .Take(BackendTopEventCount)
            .ToArray();

        string summaryText = topRows.Length > 0
            ? $"Top {topRows.Length} event(s) by confidence"
            : "No parsed events found in the backend response.";

        MainThread.BeginInvokeOnMainThread(() =>
        {
            BackendResponseCard.IsVisible = true;
            BackendResponseSummaryLbl.Text = summaryText;
            //BackendResponseRawLbl.Text = string.IsNullOrWhiteSpace(responsePayload) ? string.Empty : responsePayload;
            //BackendResponseRawLbl.IsVisible = _diagnosticsUI.Current.ShowBackendResponsePayload
                //&& !string.IsNullOrWhiteSpace(responsePayload);

            _backendResponseRows.Clear();
            foreach (var row in topRows)
                _backendResponseRows.Add(row);
        });

        UpdateReplayEventOverlay(topRows);
    }

    private void ClearBackendResponsePresentation()
    {
        _lastBackendResponsePayload = null;

        MainThread.BeginInvokeOnMainThread(() =>
        {
            BackendResponseCard.IsVisible = false;
            BackendResponseSummaryLbl.Text = "No backend response yet.";
            //BackendResponseRawLbl.Text = string.Empty;
            //BackendResponseRawLbl.IsVisible = false;
            _backendResponseRows.Clear();
            ReplayMarkedWaveformView.Markers = Array.Empty<EventWaveformMarker>();
        });
    }


    private void UpdateReplayEventOverlay(IReadOnlyList<BackendEventRow> rows)
    {
        var clip = _replayBuffer.GetLatestAvailable();
        var levels = _latestReplayLevels.Length > 0 ? _latestReplayLevels : CreateEmptyLevels();
        var markers = BuildReplayMarkerEvents(rows, clip?.Duration ?? TimeSpan.Zero);

        MainThread.BeginInvokeOnMainThread(() =>
        {
            ReplayMarkedWaveformView.Levels = levels;
            ReplayMarkedWaveformView.Markers = markers;
        });
    }

    private static EventWaveformMarker[] BuildReplayMarkerEvents(IReadOnlyList<BackendEventRow> rows, TimeSpan clipDuration)
    {
        if (rows.Count == 0 || clipDuration <= TimeSpan.Zero)
            return Array.Empty<EventWaveformMarker>();

        double durationSeconds = clipDuration.TotalSeconds;
        if (durationSeconds <= 0d)
            return Array.Empty<EventWaveformMarker>();

        return rows
            .Select(row =>
            {
                double startSeconds = Math.Clamp(row.StartSeconds ?? row.EndSeconds ?? 0d, 0d, durationSeconds);
                double startRatio = startSeconds / durationSeconds;

                return new EventWaveformMarker
                {
                    StartRatio = startRatio,
                    EndRatio = startRatio,
                    Label = row.Title,
                    Confidence = row.Confidence
                };
            })
            .OrderBy(marker => marker.StartRatio)
            .ToArray();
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

    private static float[] CreateEmptyLevels()
    {
        return Enumerable.Repeat(0.04f, VisualBarCount).ToArray();
    }

    private static float[] SmoothLevels(IReadOnlyList<float> values)
    {
        if (values.Count == 0)
            return Array.Empty<float>();

        var smoothed = new float[values.Count];

        for (int i = 0; i < values.Count; i++)
        {
            float prev = i > 0 ? values[i - 1] : values[i];
            float curr = values[i];
            float next = i < values.Count - 1 ? values[i + 1] : values[i];

            float blended = (prev * 0.2f) + (curr * 0.6f) + (next * 0.2f);
            smoothed[i] = Math.Clamp(blended, 0.04f, 1f);
        }

        return smoothed;
    }

    private void SetBackendBusy(bool isBusy)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            _isBackendBusy = isBusy;
            BackendBusyIndicator.IsRunning = isBusy;
            BackendBusyIndicator.IsVisible = isBusy;
            TestWaveformSubmitBtn.IsEnabled = !isBusy;
            UpdateWorkflowUiState();
        });
    }
}