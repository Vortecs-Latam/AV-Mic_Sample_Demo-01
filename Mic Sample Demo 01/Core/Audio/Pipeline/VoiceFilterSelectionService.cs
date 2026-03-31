namespace Mic_Sample_Demo_01.Core.Audio.Pipeline
{
    public sealed class VoiceFilterSelectionService : IVoiceFilterSelectionService
    {
        public VoiceFilterProviderKind SelectedKind { get; set; } = VoiceFilterProviderKind.NativePreferred;
    }
}
