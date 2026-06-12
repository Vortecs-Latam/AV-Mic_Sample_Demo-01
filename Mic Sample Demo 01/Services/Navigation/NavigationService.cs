namespace Mic_Sample_Demo_01.Services.Navigation;

public interface INavigationService
{
    void NavigateToAppShell(AppShell appShell);

    void NavigateToLogin(Pages.Login login);
}

public class NavigationService : INavigationService
{
    public void NavigateToAppShell(AppShell appShell)
    {
        System.Diagnostics.Debug.WriteLine("[NAV] NavigateToAppShell requested.");
        NavigateToRootPage(appShell);
    }

    public void NavigateToLogin(Pages.Login login)
    {
        System.Diagnostics.Debug.WriteLine("[NAV] NavigateToLogin requested.");
        NavigateToRootPage(login);
    }

    private static void NavigateToRootPage(Page page)
    {
        try
        {
            if (page is null)
            {
                System.Diagnostics.Debug.WriteLine("[NAV] BLOCKED: Target page is null.");
                return;
            }

            if (MainThread.IsMainThread)
            {
                SetRootPage(page);
                return;
            }

            MainThread.BeginInvokeOnMainThread(() =>
            {
                System.Diagnostics.Debug.WriteLine("[NAV] Switched to MAUI main thread.");
                SetRootPage(page);
            });
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[NAV] EXCEPTION: {ex}");
        }
    }

    private static void SetRootPage(Page page)
    {
        var application = Application.Current;

        if (application is null)
        {
            System.Diagnostics.Debug.WriteLine("[NAV] BLOCKED: Application.Current is null.");
            return;
        }

        if (application.Windows.Count <= 0)
        {
            System.Diagnostics.Debug.WriteLine("[NAV] BLOCKED: No active MAUI window found.");
            return;
        }

        var window = application.Windows[0];

        System.Diagnostics.Debug.WriteLine($"[NAV] Current root before: {window.Page?.GetType().FullName ?? "<null>"}");
        System.Diagnostics.Debug.WriteLine($"[NAV] New root target: {page.GetType().FullName}");

        window.Page = page;

        System.Diagnostics.Debug.WriteLine($"[NAV] Current root after: {window.Page?.GetType().FullName ?? "<null>"}");

        if (ReferenceEquals(window.Page, page))
        {
            System.Diagnostics.Debug.WriteLine("[NAV] Root switch confirmed.");
            return;
        }

        System.Diagnostics.Debug.WriteLine("[NAV] WARNING: Window.Page assignment did not take effect.");

#if WINDOWS
        TryReplaceWindow(application, window, page);
#endif
    }

#if WINDOWS
    private static void TryReplaceWindow(Application application, Window oldWindow, Page page)
    {
        try
        {
            System.Diagnostics.Debug.WriteLine("[NAV] WINDOWS fallback: opening replacement window.");

            var newWindow = new Window(page);

            application.OpenWindow(newWindow);

            System.Diagnostics.Debug.WriteLine("[NAV] WINDOWS fallback: replacement window opened.");

            application.CloseWindow(oldWindow);

            System.Diagnostics.Debug.WriteLine("[NAV] WINDOWS fallback: old window closed.");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[NAV] WINDOWS fallback exception: {ex}");
        }
    }
#endif
}