from datetime import UTC, datetime, timedelta
from io import BytesIO

import pytest
from PIL import Image

from app.modules.platform.ports import DomainError


def test_exact_time_window():
    from app.modules.reports.domain.lost import validate_time

    now = datetime(2026, 5, 1, tzinfo=UTC)
    first = now - timedelta(days=365)
    last = now + timedelta(minutes=15)
    for value in first, last:
        validate_time(value, now)
    for value in (
        first - timedelta(microseconds=1),
        last + timedelta(microseconds=1),
        now.replace(tzinfo=None),
    ):
        with pytest.raises(DomainError) as exc:
            validate_time(value, now)
        assert exc.value.status == 422


def test_image_limits_and_metadata():
    from app.modules.reports.infrastructure.images import webp

    data = BytesIO()
    metadata = Image.Exif()
    metadata[270] = "remove this"
    metadata[274] = 6
    Image.new("RGB", (1920, 960), "red").save(data, "JPEG", exif=metadata)
    data.seek(0)
    with Image.open(BytesIO(webp(data))) as result:
        assert result.format == "WEBP" and not result.getexif()
        assert result.size == (640, 1280)
    for invalid in [b"text", b"RIFF1234WEBP", b"x" * 5242882]:
        stream = BytesIO(invalid)
        with pytest.raises(DomainError) as exc:
            webp(stream)
        assert exc.value.status == 400
        assert stream.tell() <= 5242881


def test_only_public_text_is_indexed():
    from app.modules.reports.domain.lost import PublicText

    counts = PublicText().extract_term_counts("Đồ đỏ", "bút", None, "Thư viện")
    assert counts["đồ đỏ"] == 1
    assert counts["viện"] == 1
    assert counts["thư"] >= 1
