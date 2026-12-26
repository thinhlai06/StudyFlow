from io import BytesIO
from threading import BoundedSemaphore

from PIL import Image, ImageFilter, ImageOps

from app.modules.platform.ports import DomainError

from ..ports import IImageFeaturePort, ImageFeatureVector

Image.MAX_IMAGE_PIXELS = 25_000_000
_LIMIT = 5 * 1024 * 1024
_SLOTS = BoundedSemaphore(2)


class NoOpImageFeatureAdapter:
    def extract_features(self, image: Image.Image) -> None:
        return None


def webp(stream) -> bytes:
    return prepare_image(stream, NoOpImageFeatureAdapter(), False)[0]


def prepare_image(
    stream, features: IImageFeaturePort, found: bool
) -> tuple[bytes, bytes | None, ImageFeatureVector | None]:
    with _SLOTS:
        raw = stream.read(_LIMIT + 1)
        if len(raw) > _LIMIT:
            raise DomainError("Ảnh vượt quá 5 MB.", code="IMAGE_TOO_LARGE")
        try:
            with Image.open(BytesIO(raw), formats=["JPEG", "PNG", "WEBP"]) as image:
                if image.width * image.height > 25_000_000 or getattr(
                    image, "is_animated", False
                ):
                    raise ValueError
                image.thumbnail((1280, 1280), Image.Resampling.LANCZOS)
                ImageOps.exif_transpose(image, in_place=True)
                clean = image.convert("RGB")
        except (OSError, ValueError, SyntaxError, Image.DecompressionBombError):
            raise DomainError("Ảnh không hợp lệ.", code="INVALID_IMAGE") from None
        with clean:
            clean.info.clear()
            vector = features.extract_features(clean)
            original = _encode(clean)
            # Shrink in place only after features and the original have been produced.
            return original, _blur(clean) if found else None, vector


def _encode(image: Image.Image) -> bytes:
    out = BytesIO()
    image.save(out, format="WEBP", quality=85)
    return out.getvalue()


def _blur(image: Image.Image) -> bytes:
    image.thumbnail((400, 400), Image.Resampling.LANCZOS)
    with image.filter(ImageFilter.GaussianBlur(radius=28)) as preview:
        preview.info.clear()
        return _encode(preview)


def blurred(data: bytes) -> bytes:
    with _SLOTS, Image.open(BytesIO(data), formats=["WEBP"]) as image:
        return _blur(image)
