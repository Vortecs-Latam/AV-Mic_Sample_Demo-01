using Mic_Sample_Demo_01.Pages;

namespace Mic_Sample_Demo_01
{
    public partial class AppShell : Shell
    {
        public AppShell(MainPage mainPage, DiagnosticsSettingsPage diagnosticsSettingsPage)
        {
            InitializeComponent();

            HomeShellContent.Content = mainPage;
            DiagnosticsShellContent.Content = diagnosticsSettingsPage;
        }
    }
}
