import sys
import time
import numpy as np
import soundfile as sf
import scipy.signal
import onnxruntime as ort

TARGET_SR = 16000

def to_mono(x):
    if x.ndim == 1:
        return x
    return np.mean(x, axis=1)

def resample_audio(x, src_sr, dst_sr):
    if src_sr == dst_sr:
        return x
    new_len = int(round(len(x) * dst_sr / src_sr))
    return scipy.signal.resample(x, new_len)

def normalize_float32(x):
    x = x.astype(np.float32)
    peak = np.max(np.abs(x)) if len(x) else 0.0
    if peak > 1.0:
        x = x / peak
    return x

def main():
    if len(sys.argv) < 3:
        print("Usage: python scripts/test_model_wav.py models/voice_filter.onnx audio/input.wav")
        return

    model_path = sys.argv[1]
    wav_path = sys.argv[2]

    audio, sr = sf.read(wav_path)
    audio = to_mono(audio)
    audio = resample_audio(audio, sr, TARGET_SR)
    audio = normalize_float32(audio)

    sample_count = len(audio)
    x = audio.reshape(1, 1, sample_count).astype(np.float32)

    session = ort.InferenceSession(model_path, providers=["CPUExecutionProvider"])
    input_name = session.get_inputs()[0].name
    output_name = session.get_outputs()[0].name

    t0 = time.perf_counter()
    y = session.run([output_name], {input_name: x})[0]
    t1 = time.perf_counter()

    y = np.asarray(y).reshape(-1).astype(np.float32)

    out_path = "out/output.wav"
    sf.write(out_path, y, TARGET_SR)

    print(f"Loaded: {wav_path}")
    print(f"Original SR: {sr}")
    print(f"Processed SR: {TARGET_SR}")
    print(f"Input samples: {sample_count}")
    print(f"Output samples: {len(y)}")
    print(f"Inference time: {(t1 - t0) * 1000:.3f} ms")
    print(f"Saved output to: {out_path}")

if __name__ == "__main__":
    main()