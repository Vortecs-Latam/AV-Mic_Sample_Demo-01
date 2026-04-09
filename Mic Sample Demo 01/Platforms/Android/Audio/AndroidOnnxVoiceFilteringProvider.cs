#if ANDROID
using System.Diagnostics;
using System.Numerics;
using Mic_Sample_Demo_01.Core.Audio;
using Mic_Sample_Demo_01.Core.Audio.Pipeline;
using Microsoft.Extensions.Logging;
using Microsoft.Maui.Storage;
using Microsoft.ML.OnnxRuntime;

namespace Mic_Sample_Demo_01.Android.Audio
{
    public sealed class AndroidOnnxVoiceFilterProvider : IVoiceFilterProvider, IDisposable
    {
        private const string ModelAssetName1 = "dtln_model_1.onnx";
        private const string ModelAssetName2 = "dtln_model_2.onnx";

        private const int RequiredSampleRate = 16000;
        private const int RequiredChannelCount = 1;
        private const int BlockLen = 512;
        private const int BlockShift = 128;
        private const int FftBins = (BlockLen / 2) + 1;

        private readonly ILogger<AndroidOnnxVoiceFilterProvider> _log;
        private readonly SemaphoreSlim _sessionGate = new(1, 1);

        private InferenceSession? _session1;
        private InferenceSession? _session2;
        private ModelBinding? _model1;
        private ModelBinding? _model2;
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

            await EnsureSessionsAsync(ct);

            if (_session1 is null || _session2 is null || _model1 is null || _model2 is null)
                throw new InvalidOperationException("DTLN ONNX sessions are not ready.");

            float[] inputWaveform = AudioMath.CopyArray(request.Mono16KhzWaveform);

            var sw = Stopwatch.StartNew();
            int blockCount = GetBlockCount(inputWaveform.Length);

            float[] filtered = ProcessWaveform(
                inputWaveform,
                _session1,
                _model1,
                _session2,
                _model2,
                ct);

            sw.Stop();

            if (filtered.Length != inputWaveform.Length)
            {
                throw new InvalidOperationException(
                    $"DTLN output length mismatch. Input={inputWaveform.Length}, Output={filtered.Length}.");
            }

            _log.LogInformation(
                "Android DTLN voice filter applied. Provider={Provider}, Model1={Model1}, Model2={Model2}, InputSamples={InputSamples}, OutputSamples={OutputSamples}, Blocks={Blocks}, ProcessingMs={ProcessingMs}",
                Name,
                ModelAssetName1,
                ModelAssetName2,
                inputWaveform.Length,
                filtered.Length,
                blockCount,
                sw.Elapsed.TotalMilliseconds);

            return new VoiceFilterResult(
                MaskedWaveform: filtered,
                ProcessingMode: "onnx_waveform_filter_android",
                FilterProvider: Name,
                SpeechFrames: 0,
                TotalFrames: blockCount);
        }

        private async Task EnsureSessionsAsync(CancellationToken ct)
        {
            if (_session1 is not null && _session2 is not null && _model1 is not null && _model2 is not null)
                return;

            await _sessionGate.WaitAsync(ct);
            try
            {
                if (_session1 is not null && _session2 is not null && _model1 is not null && _model2 is not null)
                    return;

                string modelPath1 = await EnsureModelFileAsync(ModelAssetName1, ct);
                string modelPath2 = await EnsureModelFileAsync(ModelAssetName2, ct);

                _session1 = CreateSession(modelPath1);
                _session2 = CreateSession(modelPath2);

                _model1 = BuildModelBinding(_session1, FftBins);
                _model2 = BuildModelBinding(_session2, BlockLen);

                _log.LogInformation(
                    "Android DTLN sessions initialized. Model1={Model1}, Model2={Model2}, Model1SignalInput={Model1SignalInput}, Model1StateInput={Model1StateInput}, Model1SignalOutput={Model1SignalOutput}, Model1StateOutput={Model1StateOutput}, Model2SignalInput={Model2SignalInput}, Model2StateInput={Model2StateInput}, Model2SignalOutput={Model2SignalOutput}, Model2StateOutput={Model2StateOutput}",
                    ModelAssetName1,
                    ModelAssetName2,
                    _model1.SignalInputName,
                    _model1.StateInputName,
                    _model1.SignalOutputName,
                    _model1.StateOutputName,
                    _model2.SignalInputName,
                    _model2.StateInputName,
                    _model2.SignalOutputName,
                    _model2.StateOutputName);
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
            var sessionOptions = new SessionOptions
            {
                GraphOptimizationLevel = GraphOptimizationLevel.ORT_ENABLE_ALL
            };

            return new InferenceSession(modelPath, sessionOptions);
        }

        private static ModelBinding BuildModelBinding(InferenceSession session, int expectedSignalLength)
        {
            if (session.InputNames.Count < 2)
                throw new InvalidOperationException("DTLN model must expose at least two inputs (signal + state).");

            if (session.OutputNames.Count < 2)
                throw new InvalidOperationException("DTLN model must expose at least two outputs (signal + state).");

            string signalInputName = ResolveSignalName(session.InputNames, session.InputMetadata, expectedSignalLength);
            string stateInputName = session.InputNames.First(x => !string.Equals(x, signalInputName, StringComparison.Ordinal));

            string signalOutputName = ResolveSignalName(session.OutputNames, session.OutputMetadata, expectedSignalLength);
            string stateOutputName = session.OutputNames.First(x => !string.Equals(x, signalOutputName, StringComparison.Ordinal));

            long[] signalInputShape = ToConcreteShape(session.InputMetadata[signalInputName].Dimensions);
            long[] stateInputShape = ToConcreteShape(session.InputMetadata[stateInputName].Dimensions);
            long[] signalOutputShape = ToConcreteShape(session.OutputMetadata[signalOutputName].Dimensions);
            long[] stateOutputShape = ToConcreteShape(session.OutputMetadata[stateOutputName].Dimensions);

            return new ModelBinding(
                signalInputName,
                stateInputName,
                signalOutputName,
                stateOutputName,
                signalInputShape,
                stateInputShape,
                signalOutputShape,
                stateOutputShape);
        }

        private static string ResolveSignalName(
            IReadOnlyCollection<string> names,
            IReadOnlyDictionary<string, NodeMetadata> metadata,
            int expectedSignalLength)
        {
            foreach (string name in names)
            {
                if (!metadata.TryGetValue(name, out var nodeMetadata))
                    continue;

                long[] dims = ToConcreteShape(nodeMetadata.Dimensions);
                if (dims.Contains(expectedSignalLength))
                    return name;
            }

            return names.First();
        }

        private static long[] ToConcreteShape(IReadOnlyList<int> dimensions)
        {
            if (dimensions.Count == 0)
                return [1];

            long[] result = new long[dimensions.Count];
            for (int i = 0; i < dimensions.Count; i++)
            {
                int dim = dimensions[i];
                result[i] = dim > 0 ? dim : 1;
            }

            return result;
        }

        private static float[] CreateZeroStateFromInput(ModelBinding model)
        {
            int elementCount = GetElementCount(model.StateInputShape);
            return new float[elementCount];
        }

        private static int GetElementCount(IReadOnlyList<long> shape)
        {
            long count = 1;
            for (int i = 0; i < shape.Count; i++)
                count *= shape[i];

            if (count <= 0 || count > int.MaxValue)
                throw new InvalidOperationException($"Invalid tensor shape element count: {count}.");

            return (int)count;
        }

        private static int GetBlockCount(int sampleCount)
        {
            if (sampleCount <= 0)
                return 0;

            return (sampleCount + BlockShift - 1) / BlockShift;
        }

        private static float[] ProcessWaveform(
            float[] input,
            InferenceSession session1,
            ModelBinding model1,
            InferenceSession session2,
            ModelBinding model2,
            CancellationToken ct)
        {
            int blockCount = GetBlockCount(input.Length);
            if (blockCount == 0)
                return Array.Empty<float>();

            float[] finalOutput = new float[blockCount * BlockShift];
            float[] inBuffer = new float[BlockLen];
            float[] olaBuffer = new float[BlockLen];

            float[] state1 = CreateZeroStateFromInput(model1);
            float[] state2 = CreateZeroStateFromInput(model2);

            float[] magnitude = new float[FftBins];
            float[] phase = new float[FftBins];
            Complex[] halfSpectrum = new Complex[FftBins];

            for (int blockIndex = 0; blockIndex < blockCount; blockIndex++)
            {
                ct.ThrowIfCancellationRequested();

                int sourceOffset = blockIndex * BlockShift;
                int copyCount = Math.Min(BlockShift, Math.Max(0, input.Length - sourceOffset));

                ShiftLeft(inBuffer, BlockShift);

                if (copyCount > 0)
                    Array.Copy(input, sourceOffset, inBuffer, BlockLen - BlockShift, copyCount);

                if (copyCount < BlockShift)
                    Array.Clear(inBuffer, BlockLen - BlockShift + copyCount, BlockShift - copyCount);

                ForwardRealFft(inBuffer, magnitude, phase, halfSpectrum);

                float[] spectralMask = RunModel(
                    session1,
                    model1,
                    magnitude,
                    state1,
                    out float[] nextState1);

                state1 = nextState1;

                if (spectralMask.Length != FftBins)
                    throw new InvalidOperationException($"DTLN model 1 output length mismatch. Expected {FftBins}, got {spectralMask.Length}.");

                for (int k = 0; k < FftBins; k++)
                {
                    double maskedMagnitude = magnitude[k] * spectralMask[k];
                    halfSpectrum[k] = Complex.FromPolarCoordinates(maskedMagnitude, phase[k]);
                }

                float[] estimatedBlock = InverseRealFft(halfSpectrum);

                float[] decodedBlock = RunModel(
                    session2,
                    model2,
                    estimatedBlock,
                    state2,
                    out float[] nextState2);

                state2 = nextState2;

                if (decodedBlock.Length != BlockLen)
                    throw new InvalidOperationException($"DTLN model 2 output length mismatch. Expected {BlockLen}, got {decodedBlock.Length}.");

                for (int i = 0; i < BlockLen; i++)
                    olaBuffer[i] += decodedBlock[i];

                Array.Copy(olaBuffer, 0, finalOutput, blockIndex * BlockShift, BlockShift);

                ShiftLeft(olaBuffer, BlockShift);
                Array.Clear(olaBuffer, BlockLen - BlockShift, BlockShift);
            }

            if (finalOutput.Length == input.Length)
                return finalOutput;

            float[] trimmed = new float[input.Length];
            Array.Copy(finalOutput, trimmed, input.Length);
            return trimmed;
        }

        private static float[] RunModel(
            InferenceSession session,
            ModelBinding model,
            float[] signal,
            float[] state,
            out float[] nextState)
        {
            using var signalValue = OrtValue.CreateTensorValueFromMemory(signal, model.SignalInputShape);
            using var stateValue = OrtValue.CreateTensorValueFromMemory(state, model.StateInputShape);

            var inputs = new Dictionary<string, OrtValue>(2)
            {
                [model.SignalInputName] = signalValue,
                [model.StateInputName] = stateValue
            };

            using var runOptions = new RunOptions();
            using IDisposableReadOnlyCollection<OrtValue> outputs = session.Run(
                runOptions,
                inputs,
                [model.SignalOutputName, model.StateOutputName]);

            if (outputs.Count < 2)
                throw new InvalidOperationException("DTLN ONNX runtime returned insufficient outputs.");

            float[] signalOutput = ReadOutputTensor(outputs[0]);
            float[] stateOutput = ReadOutputTensor(outputs[1]);

            nextState = stateOutput;
            return signalOutput;
        }

        private static float[] ReadOutputTensor(OrtValue value)
        {
            var span = value.GetTensorDataAsSpan<float>();
            return span.ToArray();
        }

        private static void ShiftLeft(float[] buffer, int amount)
        {
            if (amount <= 0)
                return;

            if (amount >= buffer.Length)
            {
                Array.Clear(buffer, 0, buffer.Length);
                return;
            }

            Array.Copy(buffer, amount, buffer, 0, buffer.Length - amount);
        }

        private static void ForwardRealFft(
            float[] timeDomain,
            float[] magnitude,
            float[] phase,
            Complex[] halfSpectrum)
        {
            Complex[] fullSpectrum = new Complex[BlockLen];

            for (int i = 0; i < BlockLen; i++)
                fullSpectrum[i] = new Complex(timeDomain[i], 0.0);

            FftInPlace(fullSpectrum, inverse: false);

            for (int k = 0; k < FftBins; k++)
            {
                Complex value = fullSpectrum[k];
                halfSpectrum[k] = value;
                magnitude[k] = (float)value.Magnitude;
                phase[k] = (float)Math.Atan2(value.Imaginary, value.Real);
            }
        }

        private static float[] InverseRealFft(Complex[] halfSpectrum)
        {
            Complex[] fullSpectrum = new Complex[BlockLen];

            for (int k = 0; k < FftBins; k++)
                fullSpectrum[k] = halfSpectrum[k];

            for (int k = 1; k < BlockLen / 2; k++)
                fullSpectrum[BlockLen - k] = Complex.Conjugate(fullSpectrum[k]);

            FftInPlace(fullSpectrum, inverse: true);

            float[] result = new float[BlockLen];
            for (int i = 0; i < BlockLen; i++)
                result[i] = (float)fullSpectrum[i].Real;

            return result;
        }

        private static void FftInPlace(Complex[] buffer, bool inverse)
        {
            int n = buffer.Length;

            int j = 0;
            for (int i = 1; i < n; i++)
            {
                int bit = n >> 1;
                while ((j & bit) != 0)
                {
                    j &= ~bit;
                    bit >>= 1;
                }

                j |= bit;

                if (i < j)
                    (buffer[i], buffer[j]) = (buffer[j], buffer[i]);
            }

            for (int len = 2; len <= n; len <<= 1)
            {
                double angle = 2.0 * Math.PI / len * (inverse ? 1.0 : -1.0);
                Complex wLen = new(Math.Cos(angle), Math.Sin(angle));

                for (int i = 0; i < n; i += len)
                {
                    Complex w = Complex.One;
                    int half = len >> 1;

                    for (int k = 0; k < half; k++)
                    {
                        Complex u = buffer[i + k];
                        Complex v = buffer[i + k + half] * w;

                        buffer[i + k] = u + v;
                        buffer[i + k + half] = u - v;
                        w *= wLen;
                    }
                }
            }

            if (!inverse)
                return;

            double scale = 1.0 / n;
            for (int i = 0; i < n; i++)
                buffer[i] *= scale;
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            _session1?.Dispose();
            _session2?.Dispose();
            _sessionGate.Dispose();
            _disposed = true;
        }

        private sealed record ModelBinding(
            string SignalInputName,
            string StateInputName,
            string SignalOutputName,
            string StateOutputName,
            long[] SignalInputShape,
            long[] StateInputShape,
            long[] SignalOutputShape,
            long[] StateOutputShape);
    }
}
#endif