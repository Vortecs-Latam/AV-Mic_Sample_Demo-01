using Mic_Sample_Demo_01.Core.Audio;
using Mic_Sample_Demo_01.Core.Audio.Pipeline.Models;
using Mic_Sample_Demo_01.Services;
using Microsoft.Maui.ApplicationModel;


namespace Mic_Sample_Demo_01.Pages;

public partial class MainPage : ContentPage
{
    private readonly AudioSessionService _audio;
    private readonly AudioReplayBufferService _replayBuffer = new();
    private readonly WavExportService _wavExport = new();
    private readonly AudioPlaybackService _playback = new();

    public MainPage(AudioSessionService audio)
    {
        InitializeComponent();
        _audio = audio;
    }

    private void SetSessionUiState(bool isRunning)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            // Buttons
            StartBtn.IsEnabled = !isRunning;
            StopBtn.IsEnabled = isRunning;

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
        ReplayProcessedBtn.IsEnabled = false;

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

}