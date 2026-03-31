namespace Mic_Sample_Demo_01.Core.Audio.Pipeline
{
    public interface IVoiceFilterSelectionService
    {
        VoiceFilterProviderKind SelectedKind { get; set; }
    }
}
