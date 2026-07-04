using Foundation;
using UIKit;

namespace Mic_Sample_Demo_01
{
    [Register("AppDelegate")]
    public class AppDelegate : MauiUIApplicationDelegate
    {
        protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();

        public override bool OpenUrl(
            UIApplication app,
            NSUrl url,
            NSDictionary options)
        {
            HandleOAuthCallback(url);
            return true;
        }

        private static void HandleOAuthCallback(NSUrl? url)
        {
            var rawUri = url?.AbsoluteString;
            if (string.IsNullOrWhiteSpace(rawUri))
                return;

            if (!Uri.TryCreate(rawUri, UriKind.Absolute, out var callbackUri))
                return;

            _ = MauiProgram.HandleOAuthCallbackAsync(callbackUri);
        }
    }
}
