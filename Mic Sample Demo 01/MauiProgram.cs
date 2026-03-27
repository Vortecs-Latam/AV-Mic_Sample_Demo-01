using Mic_Sample_Demo_01;
using Mic_Sample_Demo_01.Core.Audio;
using Mic_Sample_Demo_01.PlatformsShared.Audio;
using Mic_Sample_Demo_01.Services;
using Mic_Sample_Demo_01.Pages;
using Microsoft.Extensions.Logging;
using CommunityToolkit.Maui;
using Syncfusion.Maui.Toolkit.Hosting;
using Mic_Sample_Demo_01.Core.Audio.Pipeline;
using Mic_Sample_Demo_01.Core.Audio.Pipeline.Models;
using Mic_Sample_Demo_01.Services.Backend;





#if ANDROID
using Mic_Sample_Demo_01.Android.Audio;

#endif
#if WINDOWS
using Mic_Sample_Demo_01.Platforms.Windows.Audio;
#endif



namespace Mic_Sample_Demo_01
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            

            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .UseMauiCommunityToolkit()
                .ConfigureSyncfusionToolkit()
                .ConfigureMauiHandlers(handlers =>
                {
#if WINDOWS
    				//Microsoft.Maui.Controls.Handlers.Items.CollectionViewHandler.Mapper.AppendToMapping("KeyboardAccessibleCollectionView", (handler, view) =>
    				//{
    				//	handler.PlatformView.SingleSelectionFollowsFocus = false;
    				//});

    				//Microsoft.Maui.Handlers.ContentViewHandler.Mapper.AppendToMapping(nameof(Pages.Controls.CategoryChart), (handler, view) =>
    				//{
    				//	if (view is Pages.Controls.CategoryChart && handler.PlatformView is Microsoft.Maui.Platform.ContentPanel contentPanel)
    				//	{
    				//		contentPanel.IsTabStop = true;
    				//	}
    				//});
#endif
                })
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                    fonts.AddFont("SegoeUI-Semibold.ttf", "SegoeSemibold");
                    //fonts.AddFont("FluentSystemIcons-Regular.ttf", FluentUI.FontFamily);
                });

#if DEBUG
            builder.Logging.AddDebug();
            builder.Services.AddLogging(configure => configure.AddDebug());
#endif

            // Providers (Fall back to mock if none platform detected)
#if ANDROID
            builder.Services.AddSingleton<IAudioEngineProvider, AndroidAudioEngineProvider>();
            builder.Services.AddSingleton<ISpeechDetectionService, AndroidWebRtcSpeechDetectionService>();
            builder.Services.AddSingleton<IAudioPlaybackService, AndroidAudioPlaybackService>();
#endif
#if WINDOWS
            builder.Services.AddSingleton<IAudioEngineProvider, WindowsAudioEngineProvider>();
#endif
            builder.Services.AddSingleton<IAudioEngineProvider, MockAudioEngineProvider>();

            // Factory + session service
            builder.Services.AddSingleton<AudioEngineFactory>();
            builder.Services.AddSingleton<AudioSessionService>();
            builder.Services.AddSingleton<IAudioSampleCaptureService, AudioSampleCaptureService>();
            builder.Services.AddSingleton<IAudioFilteringService, AudioFilteringService>();
            builder.Services.AddSingleton<IAudioSamplePipelineService, AudioSamplePipelineService>();
            builder.Services.AddSingleton<IAvecionDiscoveryService, AvecionDiscoveryService>();
            builder.Services.AddSingleton<IAvecionInferenceClient, AvecionInferenceClient>();
            builder.Services.AddSingleton<IAudioReplayBufferService, AudioReplayBufferService>();
            builder.Services.AddSingleton<IWavExportService, WavExportService>();
            builder.Services.AddSingleton(new HttpClient());
            builder.Services.AddSingleton<AudioUploadService>();
            

            // Pages
            builder.Services.AddSingleton<MainPage>();


            return builder.Build();
        }
    }
}
