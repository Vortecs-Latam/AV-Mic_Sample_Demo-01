namespace Mic_Sample_Demo_01.Services.Ui;

public sealed class DiagnosticsVisibilityOptions
{
    public bool ShowSessionDiagnostics { get; set; } = false;
    public bool ShowPipelineDiagnostics { get; set; } = false;
    public bool ShowBackendDiagnostics { get; set; } = false;
    public bool ShowBackendLog { get; set; } = false;
    public bool ShowBackendResponsePayload { get; set; } = false;
}
