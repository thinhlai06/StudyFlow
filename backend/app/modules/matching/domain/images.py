from io import BytesIO

import numpy as np
from PIL import Image

from app.modules.reports.ports import ImageFeatureVector

# Only the first eight rows of the 32-point DCT-II are needed.
_DCT = np.cos(np.pi / 32 * np.arange(8)[:, None] * (np.arange(32) + 0.5))


def phash(image: Image.Image) -> str:
    grey = image.convert("L").resize((32, 32), Image.Resampling.LANCZOS)
    block = _DCT @ np.asarray(grey) @ _DCT.T
    # Suppress cancellation noise at exact zeros, especially on flat images.
    block = np.round(block, decimals=8)
    return np.packbits(block > np.median(block), bitorder="big").tobytes().hex()


def histogram(image: Image.Image) -> list[float]:
    h, s, v = np.asarray(image.convert("HSV")).transpose(2, 0, 1)
    bins = (h // 32) * 16 + (s // 64) * 4 + v // 64

    def normalized(region):
        return np.bincount(region.ravel(), minlength=128) / region.size

    return (0.65 * normalized(bins[20:80, 20:80]) + 0.35 * normalized(bins)).tolist()


def edges(image: Image.Image) -> list[float]:
    a = np.pad(np.asarray(image.convert("L"), dtype=np.float32), 1, mode="edge")
    dx = a[:, 2:] - a[:, :-2]
    dy = a[2:] - a[:-2]
    x = dx[:-2] + 2 * dx[1:-1] + dx[2:]
    y = dy[:, :-2] + 2 * dy[:, 1:-1] + dy[:, 2:]
    direction = (np.arctan2(y, x) % np.pi * (8 / np.pi)).astype(int) % 8
    rows, cols = np.ogrid[:100, :100]
    bins = (rows // 50) * 16 + (cols // 50) * 8 + direction
    vector = np.bincount(bins.ravel(), weights=np.hypot(x, y).ravel(), minlength=32)
    return (vector / (np.linalg.norm(vector) or 1)).tolist()


class LightweightImageFeatureAdapter:
    def __init__(self, slots):
        self.slots = slots

    def extract_features(self, image_bytes: bytes) -> ImageFeatureVector:
        with self.slots, Image.open(BytesIO(image_bytes), formats=["WEBP"]) as image:
            sample = image.resize((100, 100), Image.Resampling.BILINEAR)
            return ImageFeatureVector(histogram(sample), edges(sample), phash(image))
