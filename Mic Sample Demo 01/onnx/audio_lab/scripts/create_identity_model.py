import onnx
from onnx import helper, TensorProto

def main():
    sample_count = 160000  # 10 seconds @ 16kHz

    input_tensor = helper.make_tensor_value_info(
        "input",
        TensorProto.FLOAT,
        [1, 1, sample_count]
    )

    output_tensor = helper.make_tensor_value_info(
        "output",
        TensorProto.FLOAT,
        [1, 1, sample_count]
    )

    identity_node = helper.make_node(
        "Identity",
        inputs=["input"],
        outputs=["output"]
    )

    graph = helper.make_graph(
        nodes=[identity_node],
        name="IdentityAudioGraph",
        inputs=[input_tensor],
        outputs=[output_tensor]
    )

    model = helper.make_model(
        graph,
        producer_name="audio-lab"
    )

    # CRITICAL FIX: add opset (this fixes your error)
    model.opset_import[0].version = 17

    onnx.checker.check_model(model)

    output_path = "models/voice_filter.onnx"
    onnx.save(model, output_path)

    print(f"Model saved to: {output_path}")

if __name__ == "__main__":
    main()