using Mic_Sample_Demo_01.Services.Ui;

namespace Mic_Sample_Demo_01.Pages;

public partial class DiagnosticsSettingsPage : ContentPage
{
    private readonly DiagnosticsVisibilityService _visibility;
    private bool _isBinding;

    public DiagnosticsSettingsPage(DiagnosticsVisibilityService visibility)
    {
        InitializeComponent();
        _visibility = visibility;
        BindFromService();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        BindFromService();
    }

    private void BindFromService()
    {
        _isBinding = true;

        ShowSessionDiagnosticsCheckBox.IsChecked = _visibility.Current.ShowSessionDiagnostics;
        ShowPipelineDiagnosticsCheckBox.IsChecked = _visibility.Current.ShowPipelineDiagnostics;
        ShowBackendDiagnosticsCheckBox.IsChecked = _visibility.Current.ShowBackendDiagnostics;
        ShowBackendLogCheckBox.IsChecked = _visibility.Current.ShowBackendLog;
        ShowBackendResponsePayloadCheckBox.IsChecked = _visibility.Current.ShowBackendResponsePayload;

        _isBinding = false;
    }

    private void OnShowSessionDiagnosticsCheckedChanged(object? sender, CheckedChangedEventArgs e)
    {
        if (_isBinding) return;
        _visibility.SetShowSessionDiagnostics(e.Value);
    }

    private void OnShowPipelineDiagnosticsCheckedChanged(object? sender, CheckedChangedEventArgs e)
    {
        if (_isBinding) return;
        _visibility.SetShowPipelineDiagnostics(e.Value);
    }

    private void OnShowBackendDiagnosticsCheckedChanged(object? sender, CheckedChangedEventArgs e)
    {
        if (_isBinding) return;
        _visibility.SetShowBackendDiagnostics(e.Value);
    }

    private void OnShowBackendLogCheckedChanged(object? sender, CheckedChangedEventArgs e)
    {
        if (_isBinding) return;
        _visibility.SetShowBackendLog(e.Value);
    }

    private void OnShowBackendResponsePayloadCheckedChanged(object? sender, CheckedChangedEventArgs e)
    {
        if (_isBinding) return;
        _visibility.SetShowBackendResponsePayload(e.Value);
    }
}
