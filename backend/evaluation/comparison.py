"""Run each image strategy in a fresh process to isolate CPU and peak RSS."""

import json
import os
import platform
import subprocess
import sys
from hashlib import sha256
from pathlib import Path
from tempfile import NamedTemporaryFile
from time import perf_counter_ns

from . import validation

SECTION = "\n## US-20"
ORIGINAL = "b9cc6c29a592b927c16810a684941efb565b4fa9efb988bdccdf86db13650534"
DATA = "2831879e3047e693f1d1a7c8b76b6e3cdc720be3aacc214581afe9cce93f4b70"


def verify_archive(content: str):
    if sha256(content.encode()).hexdigest() != (
        "e3eafb359d74365e63c2c4397371acc6a19f94cac91ab97002a7e8640673cf93"
    ):
        raise ValueError("Benchmark archive changed")


def measure(strategy, dataset, corpus_path):
    import numpy
    import PIL
    from PIL import Image

    from app.modules.matching.ports import LightweightImageScorer, OnnxImageScorer

    from .benchmark import Engine, rank, ranking
    from .evaluate_matching import peak_bytes
    from .report import _explain

    pairs, corpus = validation.load_dataset(dataset, corpus_path)
    metadata = f"Python {platform.python_version()}, NumPy {numpy.__version__}, Pillow {PIL.__version__}"
    if strategy == "onnx_v10":
        path = Path(os.environ["ONNX_MODEL_PATH"])
        scorer = OnnxImageScorer.load(path)
        import onnxruntime

        metadata += f", ONNX Runtime {onnxruntime.__version__}, SHA-256 `{sha256(path.read_bytes()).hexdigest()}`"
    else:
        scorer = LightweightImageScorer()

    names = sorted((dataset.parent / "images").glob("*.webp"))
    elapsed = 0
    for index, name in enumerate(names):
        with Image.open(name) as raw, raw.convert("RGB") as rgb:
            if index == 0:
                scorer.extract_features(rgb)
            start = perf_counter_ns()
            scorer.extract_features(rgb)
            elapsed += perf_counter_ns() - start
    result = Engine(pairs, corpus, dataset.parent, scorer).evaluate()
    values = result.group(0.55)
    recall5, _ = ranking([rank(scores, key) for key, scores in result.scores.items()])
    errors = {}
    for row in result.rows:
        actual = bool(row.pair["label"])
        if (row.total is not None and row.total >= 0.55) != actual:
            errors[row.pair["pairId"]] = ["FN" if actual else "FP", _explain(row)]
    return {
        "name": strategy,
        "precision": values.precision,
        "recall": values.recall,
        "f1": values.f1,
        "recall5": recall5,
        "ms": elapsed / len(names) / 1e6,
        "rss": peak_bytes() / 2**20,
        "metadata": metadata,
        "errors": errors,
    }


def isolated(name, args):
    process = subprocess.run(
        [
            sys.executable,
            "-m",
            "evaluation.comparison",
            name,
            str(args.dataset),
            str(args.background_corpus),
        ],
        capture_output=True,
        check=False,
    )
    if process.returncode:
        raise ValueError("Could not measure requested image strategy")
    return json.loads(process.stdout)


def table(results):
    lines = [
        SECTION + " · Đối chứng ảnh trên 36 cặp",
        "",
        (
            "Cùng ngưỡng 0,55 và cùng kho nền. Recall@5 tính trước cắt ngưỡng. "
            "Mỗi tiến trình đo một luồng CPU, tách thời gian trích đặc trưng của 24 ảnh khỏi giải mã và nạp mô hình."
        ),
        "",
        "| Chiến lược | Precision | Recall | F1 | Recall@5 | ms/ảnh | RSS đỉnh (MiB) |",
        "|---|---:|---:|---:|---:|---:|---:|",
    ]
    for r in results:
        lines.append(
            "| {name} | {precision:.4f} | {recall:.4f} | {f1:.4f} | {recall5:.4f} | {ms:.3f} | {rss:.2f} |".format(
                **r
            )
        )
    lines.extend(
        [
            "",
            results[-1]["metadata"] + ".",
            "",
            "### Lỗi của MobileNetV3-Small",
            "",
            "| Cặp | Lỗi | Đặc điểm của cặp |",
            "|---|---|---|",
        ]
    )
    for key, (label, reason) in results[-1]["errors"].items():
        lines.append(f"| {key} | {label} | {reason} |")
    if len(results) == 2:
        left, right = results
        fixed = sorted(left["errors"].keys() - right["errors"].keys())
        added = sorted(right["errors"].keys() - left["errors"].keys())
        lines.extend(
            [
                "",
                "Số lỗi đã khắc phục là "
                + str(len(fixed))
                + (" (" + ", ".join(fixed) + ")" if fixed else "")
                + ".",
                "Số lỗi mới là "
                + str(len(added))
                + (" (" + ", ".join(added) + ")" if added else "")
                + ".",
                "Đối chứng chỉ dùng ngoại tuyến. Mẫu nhỏ và có ảnh lặp lại, chưa đủ để đổi chiến lược triển khai.",
            ]
        )
    return "\n".join(lines) + "\n"


def compare_images(args, digest, archive):
    if digest != DATA:
        raise ValueError("Expected frozen US-19 input")
    if not os.getenv("ONNX_MODEL_PATH"):
        print("Set ONNX_MODEL_PATH and install eval-onnx.", file=sys.stderr)
        raise ValueError("Missing model")
    source = archive.read_text("utf8")
    original = source.partition(SECTION)[0]
    if sha256(original.encode()).hexdigest() != ORIGINAL:
        raise ValueError("Baseline changed")
    canonical = args.output and args.output.resolve() == archive.resolve()
    if canonical and not args.compare_scorers:
        raise ValueError("A single strategy cannot replace the report")
    names = args.compare_scorers.split(",") if args.compare_scorers else [args.scorer]
    extra = table([isolated(name, args) for name in names])
    content = (original if args.compare_scorers else "") + extra
    if not args.output:
        sys.stdout.buffer.write(content.encode())
        return
    if canonical and SECTION in source:
        verify_archive(source)
        # Replays retain the archived machine measurements. Print the fresh comparison.
        sys.stdout.buffer.write(extra.encode())
        return
    with NamedTemporaryFile(dir=args.output.parent, delete=False) as fp:
        fp.write(content.encode())
    Path(fp.name).replace(args.output)


if __name__ == "__main__":
    print(json.dumps(measure(sys.argv[1], Path(sys.argv[2]), Path(sys.argv[3]))))
