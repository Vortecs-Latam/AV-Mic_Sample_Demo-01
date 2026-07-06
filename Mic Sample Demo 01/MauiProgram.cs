using Mic_Sample_Demo_01;
using Mic_Sample_Demo_01.Core.Audio;
using Mic_Sample_Demo_01.PlatformsShared.Audio;
using Mic_Sample_Demo_01.Services;
using Mic_Sample_Demo_01.Pages;
using Mic_Sample_Demo_01.Services.Navigation;
using Microsoft.Extensions.Logging;
using CommunityToolkit.Maui;
using Syncfusion.Maui.Toolkit.Hosting;
using Mic_Sample_Demo_01.Core.Audio.Pipeline;
using Mic_Sample_Demo_01.Core.Audio.Pipeline.Models;
using Mic_Sample_Demo_01.Services.Backend;
using Mic_Sample_Demo_01.Services.Ui;
using Mic_Sample_Demo_01.Services.Auth;
using Mic_Sample_Demo_01.Services.Auth.Providers;
using Mic_Sample_Demo_01.Services.Auth.Storage;
using Mic_Sample_Demo_01.Services.Auth.OAuth;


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
        private static IServiceProvider? _services;

        public static MauiApp CreateMauiApp()
        {
            const bool UseMockAuthProvider = false;
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .UseMauiCommunityToolkit()
                .ConfigureSyncfusionToolkit()
                .ConfigureMauiHandlers(handlers =>
                {
#if WINDOWS
#endif
                })
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                    fonts.AddFont("SegoeUI-Semibold.ttf", "SegoeSemibold");
                });

#if DEBUG
            builder.Logging.AddDebug();
            builder.Services.AddLogging(configure => configure.AddDebug());
#endif

#if ANDROID
            builder.Services.AddSingleton<IAudioEngineProvider, AndroidAudioEngineProvider>();
            builder.Services.AddSingleton<ISpeechDetectionService, AndroidWebRtcSpeechDetectionService>();
            builder.Services.AddSingleton<IVoiceFilterProvider, AndroidOnnxVoiceFilterProvider>();
            builder.Services.AddSingleton<IVoiceFilterProvider, AndroidNativeVoiceFilterProvider>();
            builder.Services.AddSingleton<IAudioPlaybackService, AndroidAudioPlaybackService>();
#endif
#if WINDOWS
            builder.Services.AddSingleton<IAudioEngineProvider, WindowsAudioEngineProvider>();
            builder.Services.AddSingleton<IAudioPlaybackService, WindowsAudioPlaybackService>();
#endif
            builder.Services.AddSingleton<IAudioEngineProvider, MockAudioEngineProvider>();

            builder.Services.AddSingleton<IVoiceFilterSelectionService, VoiceFilterSelectionService>();
            builder.Services.AddSingleton<IVoiceFilterProvider, PassthroughVoiceFilterProvider>();
            builder.Services.AddSingleton<IVoiceFilterProvider, SoftwareAlgo1VoiceFilterProvider>();
            builder.Services.AddSingleton<IVoiceFilterProvider, SoftwareAlgo2VoiceFilterProvider>();
            builder.Services.AddSingleton<VoiceFilterProviderFactory>();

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

            builder.Services.AddSingleton(new SupabaseAuthOptions
            {
                SupabaseUrl = "https://cycbsntmfjxkcckdqyti.supabase.co",
                SupabaseAnonKey = "sb_publishable_MQg6Jqvh5OhJ-UqHF_Maog_F6W5r6i3",
                RedirectUri = "com.avecion.micsampledemo://auth-callback"
            });
#if DEBUG
            builder.Services.AddSingleton<IAuthTokenStore, InMemoryAuthTokenStore>();
#else
            builder.Services.AddSingleton<IAuthTokenStore, SecureAuthTokenStore>();
#endif
            if (UseMockAuthProvider)
            {
                builder.Services.AddSingleton<IAuthProvider, MockAuthProvider>();
            }
            else
            {
                builder.Services.AddSingleton<IAuthProvider, SupabaseAuthProvider>();
            }

            builder.Services.AddSingleton<IAuthService, AuthService>();
            builder.Services.AddSingleton<AuthGateService>();
            builder.Services.AddSingleton<IOAuthCallbackService, OAuthCallbackService>();

            builder.Services.AddSingleton<DiagnosticsVisibilityService>();
            builder.Services.AddSingleton<IThemeService, ThemeService>();
            builder.Services.AddSingleton<INavigationService, NavigationService>();

            builder.Services.AddTransient<DiagnosticsSettingsPage>();
            builder.Services.AddTransient<MainPage>();

            builder.Services.AddTransient<AppShell>();
            builder.Services.AddTransient<Login>();
            builder.Services.AddTransient<SplashIntroPage>();
            

            var app = builder.Build();
            _services = app.Services;
            return app;
        }

        public static async Task HandleOAuthCallbackAsync(Uri callbackUri)
        {
            try
            {
                if (_services is null)
                {
                    System.Diagnostics.Debug.WriteLine("[OAUTH] BLOCKED: Maui services are not ready.");
                    return;
                }

                var callbackService = _services.GetService<IOAuthCallbackService>();
                if (callbackService is null)
                {
                    System.Diagnostics.Debug.WriteLine("[OAUTH] BLOCKED: IOAuthCallbackService is not registered.");
                    return;
                }

                await callbackService.HandleCallbackAsync(callbackUri);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[OAUTH] Callback dispatch exception: {ex}");
            }
        }
    }
}