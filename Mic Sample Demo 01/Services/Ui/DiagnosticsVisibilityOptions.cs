namespace Mic_Sample_Demo_01.Services.Ui;

public sealed class DiagnosticsVisibilityOptions
{
    public bool ShowSessionDiagnostics { get; set; } = true;
    public bool ShowPipelineDiagnostics { get; set; } = true;
    public bool ShowBackendDiagnostics { get; set; } = true;
    public bool ShowBackendLog { get; set; } = true;
}
