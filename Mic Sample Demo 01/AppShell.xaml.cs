using Mic_Sample_Demo_01.Pages;
using Mic_Sample_Demo_01.Services.Auth;
using Mic_Sample_Demo_01.Services.Navigation;

namespace Mic_Sample_Demo_01
{
    public partial class AppShell : Shell
    {
        private readonly IAuthService _authService;
        private readonly INavigationService _navigationService;
        private readonly IServiceProvider _serviceProvider;

        public AppShell(
            MainPage mainPage,
            DiagnosticsSettingsPage diagnosticsSettingsPage,
            IAuthService authService,
            INavigationService navigationService,
            IServiceProvider serviceProvider)
        {
            InitializeComponent();

            _authService = authService;
            _navigationService = navigationService;
            _serviceProvider = serviceProvider;

            HomeShellContent.Content = mainPage;
            DiagnosticsShellContent.Content = diagnosticsSettingsPage;

            _ = LoadCurrentUserAsync();
        }

        private async Task LoadCurrentUserAsync()
        {
            try
            {
                var session = await _authService.GetCurrentSessionAsync();

                var displayName = session?.User.DisplayName;
                var email = session?.User.Email;

                UserDisplayNameLabel.Text = string.IsNullOrWhiteSpace(displayName)
                    ? "User"
                    : displayName;

                UserEmailLabel.Text = string.IsNullOrWhiteSpace(email)
                    ? session?.User.UserId ?? ""
                    : email;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[APP_SHELL] Failed to load current user: {ex}");
                UserDisplayNameLabel.Text = "User";
                UserEmailLabel.Text = "";
            }
        }

        private async void OnLogoutMenuItemClicked(object sender, EventArgs e)
        {
            try
            {
                System.Diagnostics.Debug.WriteLine("[APP_SHELL] Logout requested.");

                await _authService.SignOutAsync();

                var login = _serviceProvider.GetRequiredService<Login>();

                _navigationService.NavigateToLogin(login);

                System.Diagnostics.Debug.WriteLine("[APP_SHELL] Logout navigation requested.");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[APP_SHELL] Logout failed: {ex}");
            }
        }
    }
}