namespace Mic_Sample_Demo_01.Services.Navigation;

public interface INavigationService
{
    void NavigateToAppShell(AppShell appShell);
}

public class NavigationService : INavigationService
{
    public void NavigateToAppShell(AppShell appShell)
    {
        System.Diagnostics.Debug.WriteLine("NavigationService.NavigateToAppShell: Starting");
        System.Diagnostics.Debug.WriteLine($"NavigationService.NavigateToAppShell: Windows count = {Application.Current?.Windows.Count}");
        System.Diagnostics.Debug.WriteLine($"NavigationService.NavigateToAppShell: Current page before = {Application.Current?.Windows[0]?.Page?.GetType().Name}");

        try
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                System.Diagnostics.Debug.WriteLine("NavigationService.NavigateToAppShell: On MainThread");

                if (Application.Current?.Windows.Count > 0)
                {
                    var window = Application.Current.Windows[0];
                    System.Diagnostics.Debug.WriteLine($"NavigationService.NavigateToAppShell: Setting page to {appShell.GetType().Name}");

                    window.Page = appShell;

                    System.Diagnostics.Debug.WriteLine($"NavigationService.NavigateToAppShell: Current page after = {window.Page?.GetType().Name}");
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine("NavigationService.NavigateToAppShell: ERROR - No windows!");
                }
            });
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"NavigationService.NavigateToAppShell: Exception - {ex.Message}\n{ex.StackTrace}");
        }
    }
}
