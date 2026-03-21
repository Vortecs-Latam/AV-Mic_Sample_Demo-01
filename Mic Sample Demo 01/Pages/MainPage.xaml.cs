using Mic_Sample_Demo_01.Core.Audio;
using Mic_Sample_Demo_01.Services;
using Microsoft.Maui.ApplicationModel;


namespace Mic_Sample_Demo_01.Pages;

public partial class MainPage : ContentPage
{
    private readonly AudioSessionService _audio;

    public MainPage(AudioSessionService audio)
    {
        InitializeComponent();
        _audio = audio;
    }

    private async void OnStartClicked(object sender, EventArgs e)
    {
        StartBtn.IsEnabled = false;

        try
        {
        #if ANDROID || IOS || MACCATALYST
            var status = await Permissions.RequestAsync<Permissions.Microphone>();
            if (status != PermissionStatus.Granted)
                throw new InvalidOperationException("Microphone permission not granted.");
        #endif
        }
        catch
        {
            StartBtn.IsEnabled = true;
            StopBtn.IsEnabled = false;
            throw;
        }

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

        StopBtn.IsEnabled = true;
        StartBtn.IsEnabled = false;
    }

    private async void OnStopClicked(object sender, EventArgs e)
    {
        StopBtn.IsEnabled = false;
        await _audio.StopAsync();
        StartBtn.IsEnabled = true;
    }
}