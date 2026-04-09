#if ANDROID
using System.Diagnostics;
using Mic_Sample_Demo_01.Core.Audio;
using Mic_Sample_Demo_01.Core.Audio.Pipeline;
using Microsoft.Extensions.Logging;
using Microsoft.Maui.Storage;
using Microsoft.ML.OnnxRuntime;

namespace Mic_Sample_Demo_01.Android.Audio
{
    public sealed class AndroidOnnxVoiceFilterProvider : IVoiceFilterProvider, IDisposable
    {
        private const string ModelAssetName = "silero_vad.onnx";

        private const int RequiredSampleRate = 16000;
        private const int RequiredChannelCount = 1;

        // Silero VAD v5+ streaming behavior:
        // 16 kHz => fixed 512-sample frame
        // plus 64-sample context carried between calls.
        private const int WindowSize = 512;
        private const int ContextSize = 64;
        private const int ModelInputSize = WindowSize + ContextSize;

        // Practical privacy-first defaults.
        // Tune later on real samples if needed.
        private const float SpeechOpenThreshold = 0.60f;
        private const float SpeechCloseThreshold = 0.35f;
        private const float SpeechSuppressedGain = 0.05f; // about -26 dB
        private const int HangoverFrames = 2;

        private readonly ILogger<AndroidOnnxVoiceFilterProvider> _log;
        private readonly SemaphoreSlim _sessionGate = new(1, 1);

        private InferenceSession? _session;
        private ModelBinding? _binding;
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

            if (request.SampleRate != RequiredSampleRate)
                throw new InvalidOperationException($"Expected {RequiredSampleRate} Hz input but got {request.SampleRate} Hz.");

            if (request.ChannelCount != RequiredChannelCount)
                throw new InvalidOperationException($"Expected mono input but got {request.ChannelCount} channel(s).");

            await EnsureSessionAsync(ct);

            if (_session is null || _binding is null)
                throw new InvalidOperationException("Silero VAD ONNX session is not ready.");

            float[] inputWaveform = AudioMath.CopyArray(request.Mono16KhzWaveform);

            double inputRms = ComputeRms(inputWaveform);

            var sw = Stopwatch.StartNew();

            float[] filtered = ProcessWaveform(
                inputWaveform,
                _session,
                _binding,
                out int speechFrames,
                out int totalFrames,
                out double averageSpeechProbability,
                ct);

            sw.Stop();

            if (filtered.Length != inputWaveform.Length)
            {
                throw new InvalidOperationException(
                    $"Silero output length mismatch. Input={inputWaveform.Length}, Output={filtered.Length}.");
            }

            double outputRms = ComputeRms(filtered);
            double diffRms = ComputeDifferenceRms(inputWaveform, filtered);

            _log.LogInformation(
                "Android Silero VAD speech suppression applied. Provider={Provider}, Model={Model}, InputSamples={InputSamples}, OutputSamples={OutputSamples}, Frames={Frames}, SpeechFrames={SpeechFrames}, AvgSpeechProb={AvgSpeechProb:F4}, InputRms={InputRms:F6}, OutputRms={OutputRms:F6}, DiffRms={DiffRms:F6}, ProcessingMs={ProcessingMs:F3}",
                Name,
                ModelAssetName,
                inputWaveform.Length,
                filtered.Length,
                totalFrames,
                speechFrames,
                averageSpeechProbability,
                inputRms,
                outputRms,
                diffRms,
                sw.Elapsed.TotalMilliseconds);

            return new VoiceFilterResult(
                MaskedWaveform: filtered,
                ProcessingMode: "onnx_silero_vad_speech_suppression_android",
                FilterProvider: Name,
                SpeechFrames: speechFrames,
                TotalFrames: totalFrames);
        }

        private async Task EnsureSessionAsync(CancellationToken ct)
        {
            if (_session is not null && _binding is not null)
                return;

            await _sessionGate.WaitAsync(ct);
            try
            {
                if (_session is not null && _binding is not null)
                    return;

                string modelPath = await EnsureModelFileAsync(ModelAssetName, ct);

                _session = CreateSession(modelPath);
                _binding = BuildModelBinding(_session);

                _log.LogInformation(
                    "Android Silero VAD session initialized. Model={Model}, SignalInput={SignalInput}, SignalInputShape={SignalInputShape}, SrInput={SrInput}, SrInputShape={SrInputShape}, StateMode={StateMode}, ProbabilityOutput={ProbabilityOutput}, CombinedStateInput={CombinedStateInput}, CombinedStateOutput={CombinedStateOutput}, HInput={HInput}, CInput={CInput}, HOutput={HOutput}, COutput={COutput}",
                    ModelAssetName,
                    _binding.SignalInputName,
                    string.Join("x", _binding.SignalInputShape),
                    _binding.SrInputName ?? "(none)",
                    _binding.SrInputShape is null ? "(none)" : string.Join("x", _binding.SrInputShape),
                    _binding.StateMode,
                    _binding.ProbabilityOutputName,
                    _binding.StateInputName ?? "(none)",
                    _binding.StateOutputName ?? "(none)",
                    _binding.HInputName ?? "(none)",
                    _binding.CInputName ?? "(none)",
                    _binding.HOutputName ?? "(none)",
                    _binding.COutputName ?? "(none)");
            }
            finally
            {
                _sessionGate.Release();
            }
        }

        private static async Task<string> EnsureModelFileAsync(string modelAssetName, CancellationToken ct)
        {
            string destinationPath = Path.Combine(FileSystem.Current.CacheDirectory, modelAssetName);

            if (File.Exists(destinationPath))
                return destinationPath;

            await using Stream source = await FileSystem.Current.OpenAppPackageFileAsync(modelAssetName);
            await using FileStream destination = File.Create(destinationPath);
            await source.CopyToAsync(destination, ct);
            await destination.FlushAsync(ct);

            return destinationPath;
        }

        private static InferenceSession CreateSession(string modelPath)
        {
            var options = new SessionOptions
            {
                GraphOptimizationLevel = GraphOptimizationLevel.ORT_ENABLE_ALL,
                IntraOpNumThreads = 1,
                InterOpNumThreads = 1
            };

            return new InferenceSession(modelPath, options);
        }

        private static ModelBinding BuildModelBinding(InferenceSession session)
        {
            const string signalInputName = "input";
            const string stateInputName = "state";
            const string srInputName = "sr";
            const string probabilityOutputName = "output";
            const string stateOutputName = "stateN";

            if (!session.InputMetadata.ContainsKey(signalInputName))
                throw new InvalidOperationException($"Silero ONNX input '{signalInputName}' was not found.");

            if (!session.InputMetadata.ContainsKey(stateInputName))
                throw new InvalidOperationException($"Silero ONNX input '{stateInputName}' was not found.");

            if (!session.InputMetadata.ContainsKey(srInputName))
                throw new InvalidOperationException($"Silero ONNX input '{srInputName}' was not found.");

            if (!session.OutputMetadata.ContainsKey(probabilityOutputName))
                throw new InvalidOperationException($"Silero ONNX output '{probabilityOutputName}' was not found.");

            if (!session.OutputMetadata.ContainsKey(stateOutputName))
                throw new InvalidOperationException($"Silero ONNX output '{stateOutputName}' was not found.");

            long[] signalInputShape = NormalizeSileroShape(
                session.InputMetadata[signalInputName].Dimensions,
                expectedLastDim: ModelInputSize);

            long[] stateInputShape = NormalizeSileroShape(
                session.InputMetadata[stateInputName].Dimensions,
                expectedLastDim: 128,
                expectedFirstDim: 2);

            long[] srInputShape = NormalizeScalarOrSingleValueShape(
                session.InputMetadata[srInputName].Dimensions);

            long[] probabilityOutputShape = NormalizeSileroShape(
                session.OutputMetadata[probabilityOutputName].Dimensions,
                expectedLastDim: 1);

            long[] stateOutputShape = NormalizeSileroShape(
                session.OutputMetadata[stateOutputName].Dimensions,
                expectedLastDim: 128,
                expectedFirstDim: 2);

            return new ModelBinding(
                SignalInputName: signalInputName,
                SignalInputShape: signalInputShape,
                SrInputName: srInputName,
                SrInputShape: srInputShape,
                ProbabilityOutputName: probabilityOutputName,
                StateMode: StateMode.Combined,
                StateInputName: stateInputName,
                StateInputShape: stateInputShape,
                StateOutputName: stateOutputName,
                StateOutputShape: stateOutputShape,
                HInputName: null,
                HInputShape: null,
                CInputName: null,
                CInputShape: null,
                HOutputName: null,
                HOutputShape: null,
                COutputName: null,
                COutputShape: null,
                UsesExplicitContext: true);
        }

        private static string ResolveSignalInputName(InferenceSession session)
        {
            foreach (string name in session.InputNames)
            {
                string lower = name.ToLowerInvariant();

                if (lower.Contains("sr"))
                    continue;

                if (lower == "state" || lower.Contains("state"))
                    continue;

                if (lower == "h" || lower == "c")
                    continue;

                if (!session.InputMetadata.TryGetValue(name, out var md))
                    continue;

                long[] dims = ToConcreteShape(md.Dimensions);
                int last = (int)dims[^1];

                if (last == ModelInputSize || last == WindowSize)
                    return name;
            }

            throw new InvalidOperationException("Unable to resolve Silero signal input.");
        }

        private static string ResolveProbabilityOutputName(InferenceSession session)
        {
            foreach (string name in session.OutputNames)
            {
                string lower = name.ToLowerInvariant();

                if (lower == "state" || lower.Contains("state"))
                    continue;

                if (lower == "hn" || lower == "cn" || lower == "h" || lower == "c")
                    continue;

                if (!session.OutputMetadata.TryGetValue(name, out var md))
                    continue;

                long[] dims = ToConcreteShape(md.Dimensions);
                if (dims[^1] == 1)
                    return name;
            }

            return session.OutputNames.First();
        }

        private static string? ResolveOptionalStateInput(IReadOnlyCollection<string> names)
            => names.FirstOrDefault(x => x.Equals("state", StringComparison.OrdinalIgnoreCase) ||
                                         x.Contains("state", StringComparison.OrdinalIgnoreCase));

        private static string? ResolveOptionalStateOutput(IReadOnlyCollection<string> names)
            => names.FirstOrDefault(x => x.Equals("state", StringComparison.OrdinalIgnoreCase) ||
                                         x.Contains("state", StringComparison.OrdinalIgnoreCase));

        private static string? ResolveOptionalName(IReadOnlyCollection<string> names, string needle)
            => names.FirstOrDefault(x => x.Contains(needle, StringComparison.OrdinalIgnoreCase));

        private static string? ResolveOptionalExactName(IReadOnlyCollection<string> names, string exact)
            => names.FirstOrDefault(x => string.Equals(x, exact, StringComparison.OrdinalIgnoreCase));

        private static long[] ToConcreteShape(IReadOnlyList<int> dimensions)
        {
            if (dimensions.Count == 0)
                return Array.Empty<long>();

            long[] shape = new long[dimensions.Count];
            for (int i = 0; i < dimensions.Count; i++)
            {
                int dim = dimensions[i];
                shape[i] = dim > 0 ? dim : 1;
            }

            return shape;
        }

        private static float[] ProcessWaveform(
            float[] input,
            InferenceSession session,
            ModelBinding binding,
            out int speechFrames,
            out int totalFrames,
            out double averageSpeechProbability,
            CancellationToken ct)
        {
            if (input.Length == 0)
            {
                speechFrames = 0;
                totalFrames = 0;
                averageSpeechProbability = 0;
                return Array.Empty<float>();
            }

            totalFrames = (int)Math.Ceiling((double)input.Length / WindowSize);
            speechFrames = 0;

            float[] output = new float[input.Length];
            float[] frame = new float[WindowSize];
            float[] context = new float[ContextSize];

            float[]? combinedState = binding.StateMode == StateMode.Combined
                ? new float[GetElementCount(binding.StateInputShape!)]
                : null;

            float[]? hState = binding.StateMode == StateMode.SplitLstm
                ? new float[GetElementCount(binding.HInputShape!)]
                : null;

            float[]? cState = binding.StateMode == StateMode.SplitLstm
                ? new float[GetElementCount(binding.CInputShape!)]
                : null;

            float previousGain = 1.0f;
            bool gateOpen = false;
            int hangover = 0;
            double probabilitySum = 0.0;

            for (int frameIndex = 0; frameIndex < totalFrames; frameIndex++)
            {
                ct.ThrowIfCancellationRequested();

                int sourceOffset = frameIndex * WindowSize;
                int copyCount = Math.Min(WindowSize, input.Length - sourceOffset);

                Array.Clear(frame, 0, frame.Length);
                Array.Copy(input, sourceOffset, frame, 0, copyCount);

                float probability = RunSileroFrame(
                    session,
                    binding,
                    frame,
                    context,
                    ref combinedState,
                    ref hState,
                    ref cState);

                probabilitySum += probability;

                if (probability >= SpeechOpenThreshold)
                {
                    gateOpen = true;
                    hangover = HangoverFrames;
                }
                else if (probability <= SpeechCloseThreshold)
                {
                    if (hangover > 0)
                    {
                        hangover--;
                    }
                    else
                    {
                        gateOpen = false;
                    }
                }
                else if (gateOpen)
                {
                    hangover = HangoverFrames;
                }

                bool suppressThisFrame = gateOpen || hangover > 0;
                if (suppressThisFrame)
                    speechFrames++;

                float targetGain = suppressThisFrame
                    ? SpeechSuppressedGain
                    : 1.0f;

                ApplyGainRamp(
                    input,
                    output,
                    sourceOffset,
                    copyCount,
                    previousGain,
                    targetGain);

                previousGain = targetGain;

                // Mirror official streaming wrapper behavior:
                // next context = tail of the current chunk.
                Array.Copy(frame, WindowSize - ContextSize, context, 0, ContextSize);
            }

            averageSpeechProbability = totalFrames > 0
                ? probabilitySum / totalFrames
                : 0.0;

            return output;
        }

        private static float RunSileroFrame(
            InferenceSession session,
            ModelBinding binding,
            float[] frame,
            float[] context,
            ref float[]? combinedState,
            ref float[]? hState,
            ref float[]? cState)
        {
            float[] signalInput;
            if (binding.UsesExplicitContext)
            {
                signalInput = new float[ModelInputSize];
                Array.Copy(context, 0, signalInput, 0, ContextSize);
                Array.Copy(frame, 0, signalInput, ContextSize, WindowSize);
            }
            else
            {
                signalInput = frame;
            }

            using var signalValue = OrtValue.CreateTensorValueFromMemory(
                signalInput,
                binding.SignalInputShape);

            OrtValue? srValue = null;
            OrtValue? combinedStateValue = null;
            OrtValue? hValue = null;
            OrtValue? cValue = null;

            try
            {
                var inputs = new Dictionary<string, OrtValue>();

                inputs[binding.SignalInputName] = signalValue;

                if (!string.IsNullOrWhiteSpace(binding.SrInputName))
                {
                    srValue = CreateInt64TensorValue(
                        RequiredSampleRate,
                        binding.SrInputShape);

                    inputs[binding.SrInputName!] = srValue;
                }

                List<string> outputNames = new()
                {
                    binding.ProbabilityOutputName
                };

                if (binding.StateMode == StateMode.Combined)
                {
                    combinedState ??= new float[GetElementCount(binding.StateInputShape!)];
                    combinedStateValue = OrtValue.CreateTensorValueFromMemory(
                        combinedState,
                        binding.StateInputShape!);

                    inputs[binding.StateInputName!] = combinedStateValue;
                    outputNames.Add(binding.StateOutputName!);
                }
                else if (binding.StateMode == StateMode.SplitLstm)
                {
                    hState ??= new float[GetElementCount(binding.HInputShape!)];
                    cState ??= new float[GetElementCount(binding.CInputShape!)];

                    hValue = OrtValue.CreateTensorValueFromMemory(hState, binding.HInputShape!);
                    cValue = OrtValue.CreateTensorValueFromMemory(cState, binding.CInputShape!);

                    inputs[binding.HInputName!] = hValue;
                    inputs[binding.CInputName!] = cValue;

                    outputNames.Add(binding.HOutputName!);
                    outputNames.Add(binding.COutputName!);
                }

                using var runOptions = new RunOptions();
                using IDisposableReadOnlyCollection<OrtValue> outputs = session.Run(
                    runOptions,
                    inputs,
                    outputNames);

                if (outputs.Count == 0)
                    throw new InvalidOperationException("Silero ONNX runtime returned no outputs.");

                float probability = ReadFirstFloat(outputs[0]);

                if (binding.StateMode == StateMode.Combined)
                {
                    combinedState = ReadFloatTensor(outputs[1]);
                }
                else if (binding.StateMode == StateMode.SplitLstm)
                {
                    hState = ReadFloatTensor(outputs[1]);
                    cState = ReadFloatTensor(outputs[2]);
                }

                return Math.Clamp(probability, 0.0f, 1.0f);
            }
            finally
            {
                srValue?.Dispose();
                combinedStateValue?.Dispose();
                hValue?.Dispose();
                cValue?.Dispose();
            }
        }

        private static OrtValue CreateInt64TensorValue(long value, long[]? shape)
        {
            long[] data = new[] { value };
            long[] actualShape = shape is null ? new long[] { 1 } : shape;
            return OrtValue.CreateTensorValueFromMemory(data, actualShape);
        }

        private static float ReadFirstFloat(OrtValue value)
        {
            var span = value.GetTensorDataAsSpan<float>();
            if (span.Length == 0)
                throw new InvalidOperationException("Silero probability output is empty.");

            return span[0];
        }

        private static float[] ReadFloatTensor(OrtValue value)
        {
            return value.GetTensorDataAsSpan<float>().ToArray();
        }

        private static int GetElementCount(IReadOnlyList<long> shape)
        {
            if (shape.Count == 0)
                return 1;

            long count = 1;
            for (int i = 0; i < shape.Count; i++)
                count *= shape[i];

            if (count <= 0 || count > int.MaxValue)
                throw new InvalidOperationException($"Invalid tensor element count: {count}");

            return (int)count;
        }

        private static void ApplyGainRamp(
            float[] input,
            float[] output,
            int offset,
            int count,
            float fromGain,
            float toGain)
        {
            if (count <= 0)
                return;

            if (count == 1)
            {
                output[offset] = input[offset] * toGain;
                return;
            }

            float step = (toGain - fromGain) / (count - 1);
            float gain = fromGain;

            for (int i = 0; i < count; i++)
            {
                output[offset + i] = input[offset + i] * gain;
                gain += step;
            }
        }

        private static double ComputeRms(float[] data)
        {
            if (data.Length == 0)
                return 0.0;

            double sum = 0.0;
            for (int i = 0; i < data.Length; i++)
                sum += data[i] * data[i];

            return Math.Sqrt(sum / data.Length);
        }

        private static double ComputeDifferenceRms(float[] a, float[] b)
        {
            int count = Math.Min(a.Length, b.Length);
            if (count == 0)
                return 0.0;

            double sum = 0.0;
            for (int i = 0; i < count; i++)
            {
                double d = a[i] - b[i];
                sum += d * d;
            }

            return Math.Sqrt(sum / count);
        }

        private static long[] NormalizeSileroShape(
    IReadOnlyList<int> dimensions,
    int expectedLastDim,
    int? expectedFirstDim = null)
        {
            if (dimensions.Count == 0)
                throw new InvalidOperationException("Silero tensor shape is empty.");

            long[] shape = new long[dimensions.Count];

            for (int i = 0; i < dimensions.Count; i++)
            {
                int dim = dimensions[i];

                if (dim > 0)
                {
                    shape[i] = dim;
                }
                else
                {
                    shape[i] = 1;
                }
            }

            if (expectedFirstDim.HasValue)
                shape[0] = expectedFirstDim.Value;

            shape[^1] = expectedLastDim;

            return shape;
        }

        private static long[] NormalizeScalarOrSingleValueShape(IReadOnlyList<int> dimensions)
        {
            if (dimensions.Count == 0)
                return new long[] { 1 };

            long[] shape = new long[dimensions.Count];

            for (int i = 0; i < dimensions.Count; i++)
            {
                int dim = dimensions[i];
                shape[i] = dim > 0 ? dim : 1;
            }

            long count = 1;
            for (int i = 0; i < shape.Length; i++)
                count *= shape[i];

            if (count != 1)
                return new long[] { 1 };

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

        private enum StateMode
        {
            None = 0,
            Combined = 1,
            SplitLstm = 2
        }

        private sealed record ModelBinding(
            string SignalInputName,
            long[] SignalInputShape,
            string? SrInputName,
            long[]? SrInputShape,
            string ProbabilityOutputName,
            StateMode StateMode,
            string? StateInputName,
            long[]? StateInputShape,
            string? StateOutputName,
            long[]? StateOutputShape,
            string? HInputName,
            long[]? HInputShape,
            string? CInputName,
            long[]? CInputShape,
            string? HOutputName,
            long[]? HOutputShape,
            string? COutputName,
            long[]? COutputShape,
            bool UsesExplicitContext);
    }
}
#endif