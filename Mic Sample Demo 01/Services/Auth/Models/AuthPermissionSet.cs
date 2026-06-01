namespace Mic_Sample_Demo_01.Services.Auth.Models;

public sealed record AuthPermissionSet(
    bool CanRecord,
    bool CanSubmitInference,
    bool CanViewDiagnostics,
    bool CanConfigureBackend,
    bool CanAccessAdminPanel)
{
    public static AuthPermissionSet Anonymous { get; } = new(
        CanRecord: true,
        CanSubmitInference: false,
        CanViewDiagnostics: false,
        CanConfigureBackend: false,
        CanAccessAdminPanel: false);

    public static AuthPermissionSet StandardUser { get; } = new(
        CanRecord: true,
        CanSubmitInference: true,
        CanViewDiagnostics: false,
        CanConfigureBackend: false,
        CanAccessAdminPanel: false);

    public static AuthPermissionSet DiagnosticsUser { get; } = new(
        CanRecord: true,
        CanSubmitInference: true,
        CanViewDiagnostics: true,
        CanConfigureBackend: false,
        CanAccessAdminPanel: false);
}
