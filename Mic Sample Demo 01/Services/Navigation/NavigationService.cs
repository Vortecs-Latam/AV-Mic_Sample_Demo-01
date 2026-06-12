namespace Mic_Sample_Demo_01.Services.Navigation;

public interface INavigationService
{
    void NavigateToAppShell(AppShell appShell);
}

public class NavigationService : INavigationService
{
    public void NavigateToAppShell(AppShell appShell)
    {
        System.Diagnostics.Debug.WriteLine("[NAV] NavigateToAppShell requested.");

        try
        {
            if (appShell is null)
            {
                System.Diagnostics.Debug.WriteLine("[NAV] BLOCKED: AppShell instance is null.");
                return;
            }

            if (MainThread.IsMainThread)
            {
                SetAppShell(appShell);
                return;
            }

            MainThread.BeginInvokeOnMainThread(() =>
            {
                System.Diagnostics.Debug.WriteLine("[NAV] Switched to MAUI main thread.");
                SetAppShell(appShell);
            });
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[NAV] EXCEPTION: {ex}");
        }
    }

    private static void SetAppShell(AppShell appShell)
    {
        var application = Application.Current;

        if (application is null)
        {
            System.Diagnostics.Debug.WriteLine("[NAV] BLOCKED: Application.Current is null.");
            return;
        }

        var windowsCount = application.Windows.Count;
        System.Diagnostics.Debug.WriteLine($"[NAV] Windows count: {windowsCount}");

        if (windowsCount <= 0)
        {
            System.Diagnostics.Debug.WriteLine("[NAV] BLOCKED: No active MAUI window found.");
            return;
        }

        var window = application.Windows[0];

        System.Diagnostics.Debug.WriteLine($"[NAV] Current root before: {window.Page?.GetType().FullName ?? "<null>"}");
        System.Diagnostics.Debug.WriteLine($"[NAV] New root target: {appShell.GetType().FullName}");

        window.Page = appShell;

        System.Diagnostics.Debug.WriteLine($"[NAV] Current root after: {window.Page?.GetType().FullName ?? "<null>"}");
    }
}