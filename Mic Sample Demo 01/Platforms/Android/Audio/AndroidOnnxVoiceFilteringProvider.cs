#if ANDROID
using Mic_Sample_Demo_01.Core.Audio;
using Mic_Sample_Demo_01.Core.Audio.Pipeline;
using Microsoft.Extensions.Logging;
using Microsoft.Maui.Storage;
using Microsoft.ML.OnnxRuntime;

namespace Mic_Sample_Demo_01.Android.Audio
{
    public sealed class AndroidOnnxVoiceFilterProvider : IVoiceFilterProvider, IDisposable
    {
        private const string ModelAssetName = "voice_filter.onnx";
        private static readonly long[] InputShape = [1, 1, -1];

        private readonly ILogger<AndroidOnnxVoiceFilterProvider> _log;
        private readonly SemaphoreSlim _sessionGate = new(1, 1);

        private InferenceSession? _session;
        private string? _inputName;
        private string? _outputName;
        private bool _disposed;

        public AndroidOnnxVoiceFilterProvider(
            ILogger<AndroidOnnxVoiceFilterProvider> log)
        {
            _log = log;
        }

        public VoiceFilterProviderKind Kind => VoiceFilterProviderKind.MLalgo1_ONNX;
        public string Name => "NativeAndroid.ONNX";
        public bool IsAvailable => true;

        public async Task<VoiceFilterResult> ApplyAsync(
            VoiceFilterRequest request,
            CancellationToken ct = default)
        {
            ct.ThrowIfCancellationRequested();

            if (request.Mono16KhzWaveform is null || request.Mono16KhzWaveform.Length == 0)
                throw new ArgumentException("Waveform is empty.", nameof(request));

            if (request.SampleRate != 16000)
                throw new InvalidOperationException($"Expected 16000 Hz input but got {request.SampleRate} Hz.");

            if (request.ChannelCount != 1)
                throw new InvalidOperationException($"Expected mono input but got {request.ChannelCount} channel(s).");

            await EnsureSessionAsync(ct);

            if (_session is null || string.IsNullOrWhiteSpace(_inputName) || string.IsNullOrWhiteSpace(_outputName))
                throw new InvalidOperationException("ONNX session is not ready.");

            float[] inputWaveform = AudioMath.CopyArray(request.Mono16KhzWaveform);
            long[] inputShape = BuildInputShape(inputWaveform.Length);

            using var inputOrtValue = OrtValue.CreateTensorValueFromMemory(inputWaveform, inputShape);

            var inputs = new Dictionary<string, OrtValue>(1)
            {
                [_inputName] = inputOrtValue
            };

            using var runOptions = new RunOptions();
            using var outputs = _session.Run(runOptions, inputs, [_outputName]);

            if (outputs.Count == 0)
                throw new InvalidOperationException("ONNX runtime returned no outputs.");

            var outputSpan = outputs[0].GetTensorDataAsSpan<float>();
            if (outputSpan.Length == 0)
                throw new InvalidOperationException("ONNX runtime returned an empty output tensor.");

            float[] filtered = outputSpan.ToArray();

            if (filtered.Length != request.Mono16KhzWaveform.Length)
            {
                throw new InvalidOperationException(
                    $"ONNX output length mismatch. Input={request.Mono16KhzWaveform.Length}, Output={filtered.Length}. " +
                    "The current provider expects waveform-out behavior.");
            }

            int totalFrames = filtered.Length == 0
                ? 0
                : filtered.Length / (request.SampleRate * VoiceFilterMasking.DefaultFrameDurationMs / 1000);

            _log.LogInformation(
                "Android ONNX voice filter applied. InputSamples={InputSamples}, OutputSamples={OutputSamples}, Input={InputName}, Output={OutputName}",
                request.Mono16KhzWaveform.Length,
                filtered.Length,
                _inputName,
                _outputName);

            return new VoiceFilterResult(
                MaskedWaveform: filtered,
                ProcessingMode: "onnx_waveform_filter_android",
                FilterProvider: Name,
                SpeechFrames: 0,
                TotalFrames: totalFrames);
        }

        private async Task EnsureSessionAsync(CancellationToken ct)
        {
            if (_session is not null)
                return;

            await _sessionGate.WaitAsync(ct);
            try
            {
                if (_session is not null)
                    return;

                string modelPath = await EnsureModelFileAsync(ct);

                var sessionOptions = new SessionOptions();
                sessionOptions.GraphOptimizationLevel = GraphOptimizationLevel.ORT_ENABLE_ALL;

                _session = new InferenceSession(modelPath, sessionOptions);

                if (_session.InputNames.Count == 0)
                    throw new InvalidOperationException("ONNX model has no inputs.");

                if (_session.OutputNames.Count == 0)
                    throw new InvalidOperationException("ONNX model has no outputs.");

                _inputName = _session.InputNames[0];
                _outputName = _session.OutputNames[0];

                _log.LogInformation(
                    "Android ONNX session initialized. Model={ModelAssetName}, Input={InputName}, Output={OutputName}",
                    ModelAssetName,
                    _inputName,
                    _outputName);
            }
            finally
            {
                _sessionGate.Release();
            }
        }

        private static async Task<string> EnsureModelFileAsync(CancellationToken ct)
        {
            string destinationPath = Path.Combine(FileSystem.Current.CacheDirectory, ModelAssetName);

            if (File.Exists(destinationPath))
                return destinationPath;

            await using Stream source = await FileSystem.Current.OpenAppPackageFileAsync(ModelAssetName);
            await using FileStream destination = File.Create(destinationPath);
            await source.CopyToAsync(destination, ct);
            await destination.FlushAsync(ct);

            return destinationPath;
        }

        private static long[] BuildInputShape(int sampleCount)
        {
            long[] shape = (long[])InputShape.Clone();
            shape[^1] = sampleCount;
            return shape;
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            _session?.Dispose();
            _sessionGate.Dispose();
            _disposed = true;
        }
    }
}
#endif
