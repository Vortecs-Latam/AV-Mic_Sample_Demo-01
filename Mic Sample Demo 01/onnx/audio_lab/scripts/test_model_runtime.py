import sys
import time
import numpy as np
import onnxruntime as ort

def main():
    if len(sys.argv) < 2:
        print("Usage: python scripts/test_model_runtime.py models/voice_filter.onnx")
        return

    model_path = sys.argv[1]

    session = ort.InferenceSession(model_path, providers=["CPUExecutionProvider"])

    print("Session created.")
    print()

    inputs = session.get_inputs()
    outputs = session.get_outputs()

    print("Inputs:")
    for x in inputs:
        print(f"  name={x.name}, shape={x.shape}, type={x.type}")

    print()
    print("Outputs:")
    for x in outputs:
        print(f"  name={x.name}, shape={x.shape}, type={x.type}")

    if not inputs:
        raise RuntimeError("Model has no inputs.")
    if not outputs:
        raise RuntimeError("Model has no outputs.")

    input_name = inputs[0].name
    output_name = outputs[0].name

    sample_count = 160000
    waveform = np.zeros((1, 1, sample_count), dtype=np.float32)

    t0 = time.perf_counter()
    result = session.run([output_name], {input_name: waveform})
    t1 = time.perf_counter()

    y = result[0]

    print()
    print(f"Output shape: {y.shape}")
    print(f"Output dtype: {y.dtype}")
    print(f"Inference time: {(t1 - t0) * 1000:.3f} ms")

if __name__ == "__main__":
    main()