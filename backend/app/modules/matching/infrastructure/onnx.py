"""Optional CPU feature extractor. Never import the runtime on the default path."""

from dataclasses import dataclass
from pathlib import Path

import numpy as np
from PIL import Image

from ..domain.images import histogram
from ..domain.scorer import image_score


@dataclass(frozen=True)
class Embedding:
    embedding: np.ndarray
    hsv: list[float]


def similarity(a: Embedding, b: Embedding) -> float:
    cosine = min(1.0, max(0.0, float(a.embedding @ b.embedding)))
    center = sum(map(min, a.hsv, b.hsv))
    return min(1.0, 0.70 * cosine + 0.30 * center)


class OnnxImageScorer:
    def __init__(self, session, input_name: str):
        self.session = session
        self.input_name = input_name

    @classmethod
    def load(cls, path: Path | None):
        try:
            if not path or not path.is_file():
                raise ValueError("Missing ONNX_MODEL_PATH file")
        except OSError:
            raise ValueError("Unreadable ONNX_MODEL_PATH file") from None
        try:
            import onnxruntime as ort
        except (ImportError, OSError):
            raise ValueError("Missing or unavailable onnxruntime") from None
        try:
            opts = ort.SessionOptions()
            opts.intra_op_num_threads = opts.inter_op_num_threads = 1
            session = ort.InferenceSession(
                str(path), sess_options=opts, providers=["CPUExecutionProvider"]
            )
            (source,) = session.get_inputs()
            (target,) = session.get_outputs()
            if (
                source.type != "tensor(float)"
                or source.shape[1:] != [3, 224, 224]
                or target.shape[1:] != [1024]
            ):
                raise ValueError
            return cls(session, source.name)
        except Exception as exc:
            if not isinstance(exc, (OSError, RuntimeError, ValueError)) and not type(
                exc
            ).__module__.startswith("onnxruntime."):
                raise
            # Native runtime exceptions can include local paths or model contents.
            raise ValueError("Invalid MobileNetV3-Small embedding model") from None

    def extract_features(self, image: Image.Image) -> Embedding:
        with image.convert("RGB") as rgb:
            with rgb.resize((100, 100), Image.Resampling.BILINEAR) as small:
                hsv = histogram(small)
            with rgb.resize((224, 224), Image.Resampling.BILINEAR) as scaled:
                x = np.asarray(scaled, dtype=np.float32) / 255
        x -= np.array([0.485, 0.456, 0.406], dtype=np.float32)
        x /= np.array([0.229, 0.224, 0.225], dtype=np.float32)
        tensor = np.ascontiguousarray(x.transpose(2, 0, 1)[None])
        (output,) = self.session.run(None, {self.input_name: tensor})
        vector = output[0].astype(np.float64)
        length = np.linalg.norm(vector)
        if not np.isfinite(length) or not length:
            raise ValueError("Invalid image embedding")
        return Embedding(vector / length, hsv)

    def score(self, left, right):
        return image_score(left, right, similarity)
