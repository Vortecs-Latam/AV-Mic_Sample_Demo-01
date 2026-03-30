using Microsoft.Maui.Storage;

namespace Mic_Sample_Demo_01.Services.Ui;

public sealed class DiagnosticsVisibilityService
{
    private const string ShowSessionDiagnosticsKey = "show_session_diagnostics";
    private const string ShowPipelineDiagnosticsKey = "show_pipeline_diagnostics";
    private const string ShowBackendDiagnosticsKey = "show_backend_diagnostics";
    private const string ShowBackendLogKey = "show_backend_log";

    public event Action? Changed;

    public DiagnosticsVisibilityOptions Current { get; } = new();

    public DiagnosticsVisibilityService()
    {
        Load();
    }

    public void Load()
    {
        Current.ShowSessionDiagnostics = Preferences.Default.Get(ShowSessionDiagnosticsKey, true);
        Current.ShowPipelineDiagnostics = Preferences.Default.Get(ShowPipelineDiagnosticsKey, true);
        Current.ShowBackendDiagnostics = Preferences.Default.Get(ShowBackendDiagnosticsKey, true);
        Current.ShowBackendLog = Preferences.Default.Get(ShowBackendLogKey, true);
    }

    public void SetShowSessionDiagnostics(bool value)
    {
        if (Current.ShowSessionDiagnostics == value)
            return;

        Current.ShowSessionDiagnostics = value;
        Preferences.Default.Set(ShowSessionDiagnosticsKey, value);
        Changed?.Invoke();
    }

    public void SetShowPipelineDiagnostics(bool value)
    {
        if (Current.ShowPipelineDiagnostics == value)
            return;

        Current.ShowPipelineDiagnostics = value;
        Preferences.Default.Set(ShowPipelineDiagnosticsKey, value);
        Changed?.Invoke();
    }

    public void SetShowBackendDiagnostics(bool value)
    {
        if (Current.ShowBackendDiagnostics == value)
            return;

        Current.ShowBackendDiagnostics = value;
        Preferences.Default.Set(ShowBackendDiagnosticsKey, value);
        Changed?.Invoke();
    }

    public void SetShowBackendLog(bool value)
    {
        if (Current.ShowBackendLog == value)
            return;

        Current.ShowBackendLog = value;
        Preferences.Default.Set(ShowBackendLogKey, value);
        Changed?.Invoke();
    }
}
