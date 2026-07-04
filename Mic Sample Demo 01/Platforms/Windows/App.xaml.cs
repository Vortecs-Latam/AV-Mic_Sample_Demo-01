using Microsoft.UI.Xaml;
using Microsoft.Windows.AppLifecycle;
using Windows.ApplicationModel.Activation;

namespace Mic_Sample_Demo_01.WinUI
{
    /// <summary>
    /// Provides application-specific behavior to supplement the default Application class.
    /// </summary>
    public partial class App : MauiWinUIApplication
    {
        public App()
        {
            this.InitializeComponent();
            AppInstance.GetCurrent().Activated += OnAppActivated;
        }

        protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();

        protected override void OnLaunched(Microsoft.UI.Xaml.LaunchActivatedEventArgs args)
        {
            base.OnLaunched(args);
            HandleActivation(AppInstance.GetCurrent().GetActivatedEventArgs());
        }

        private static void OnAppActivated(object? sender, AppActivationArguments args)
        {
            HandleActivation(args);
        }

        private static void HandleActivation(AppActivationArguments args)
        {
            if (args.Kind != ExtendedActivationKind.Protocol)
                return;

            if (args.Data is not ProtocolActivatedEventArgs protocolArgs)
                return;

            _ = MauiProgram.HandleOAuthCallbackAsync(protocolArgs.Uri);
        }
    }
}
