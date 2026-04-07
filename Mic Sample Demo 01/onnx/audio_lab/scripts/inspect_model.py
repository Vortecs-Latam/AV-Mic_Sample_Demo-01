import sys
import onnx

def main():
    if len(sys.argv) < 2:
        print("Usage: python scripts/inspect_model.py models/voice_filter.onnx")
        return

    model_path = sys.argv[1]
    model = onnx.load(model_path)
    onnx.checker.check_model(model)

    print(f"Model OK: {model_path}")
    print()

    print("Opset imports:")
    for opset in model.opset_import:
        domain = opset.domain if opset.domain else "ai.onnx"
        print(f"  domain={domain}, version={opset.version}")

    print()
    print("Inputs:")
    for x in model.graph.input:
        dims = []
        tensor_type = x.type.tensor_type
        for d in tensor_type.shape.dim:
            if d.dim_param:
                dims.append(d.dim_param)
            elif d.dim_value:
                dims.append(d.dim_value)
            else:
                dims.append("?")
        print(f"  name={x.name}, shape={dims}")

    print()
    print("Outputs:")
    for x in model.graph.output:
        dims = []
        tensor_type = x.type.tensor_type
        for d in tensor_type.shape.dim:
            if d.dim_param:
                dims.append(d.dim_param)
            elif d.dim_value:
                dims.append(d.dim_value)
            else:
                dims.append("?")
        print(f"  name={x.name}, shape={dims}")

    print()
    print("Nodes:")
    for node in model.graph.node:
        print(f"  op_type={node.op_type}, name={node.name}, inputs={list(node.input)}, outputs={list(node.output)}")

if __name__ == "__main__":
    main()