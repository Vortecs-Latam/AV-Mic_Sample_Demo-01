using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;

namespace Mic_Sample_Demo_01
{
    [Activity(
        Theme = "@style/Maui.SplashTheme",
        MainLauncher = true,
        LaunchMode = LaunchMode.SingleTop,
        ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
    [IntentFilter(
        new[] { Intent.ActionView },
        Categories = new[] { Intent.CategoryDefault, Intent.CategoryBrowsable },
        DataScheme = "com.avecion.micsampledemo",
        DataHost = "auth-callback")]
    public class MainActivity : MauiAppCompatActivity
    {
        protected override void OnCreate(Bundle? savedInstanceState)
        {
            base.OnCreate(savedInstanceState);
            HandleOAuthIntent(Intent);
        }

        protected override void OnNewIntent(Intent? intent)
        {
            base.OnNewIntent(intent);
            HandleOAuthIntent(intent);
        }

        private static void HandleOAuthIntent(Intent? intent)
        {
            var rawUri = intent?.Data?.ToString();
            if (string.IsNullOrWhiteSpace(rawUri))
                return;

            if (!Uri.TryCreate(rawUri, UriKind.Absolute, out var callbackUri))
                return;

            _ = MauiProgram.HandleOAuthCallbackAsync(callbackUri);
        }
    }
}
