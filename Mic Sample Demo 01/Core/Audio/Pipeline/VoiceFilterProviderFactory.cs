using Microsoft.Extensions.Logging;

namespace Mic_Sample_Demo_01.Core.Audio.Pipeline
{
    public sealed class VoiceFilterProviderFactory
    {
        private readonly IReadOnlyDictionary<VoiceFilterProviderKind, IVoiceFilterProvider> _providers;
        private readonly ILogger<VoiceFilterProviderFactory> _log;

        public VoiceFilterProviderFactory(
            IEnumerable<IVoiceFilterProvider> providers,
            ILogger<VoiceFilterProviderFactory> log)
        {
            _providers = providers.ToDictionary(x => x.Kind);
            _log = log;
        }

        public IVoiceFilterProvider Resolve(VoiceFilterProviderKind kind)
        {
            if (kind == VoiceFilterProviderKind.NativePreferred)
            {
#if ANDROID
                if (TryGet(VoiceFilterProviderKind.MLalgo1_ONNX, out var androidOnnx) && androidOnnx.IsAvailable)
                    return androidOnnx;

                if (TryGet(VoiceFilterProviderKind.NativeAndroid, out var android) && android.IsAvailable)
                    return android;
#endif
#if WINDOWS
                if (TryGet(VoiceFilterProviderKind.NativeWindows, out var windows) && windows.IsAvailable)
                    return windows;
#endif
#if MACCATALYST
                if (TryGet(VoiceFilterProviderKind.NativeMac, out var mac) && mac.IsAvailable)
                    return mac;
#endif
#if IOS
                if (TryGet(VoiceFilterProviderKind.NativeIos, out var ios) && ios.IsAvailable)
                    return ios;
#endif
                if (TryGet(VoiceFilterProviderKind.SoftwareAlgo1, out var fallback))
                    return fallback;
            }

            if (TryGet(kind, out var explicitProvider) && explicitProvider.IsAvailable)
                return explicitProvider;

            if (TryGet(VoiceFilterProviderKind.SoftwareAlgo1, out var softwareFallback))
            {
                _log.LogWarning("Requested voice filter provider {Kind} unavailable. Falling back to {Fallback}.", kind, softwareFallback.Name);
                return softwareFallback;
            }

            throw new InvalidOperationException($"No voice filter provider available for {kind}.");
        }

        private bool TryGet(VoiceFilterProviderKind kind, out IVoiceFilterProvider provider)
            => _providers.TryGetValue(kind, out provider!);
    }
}