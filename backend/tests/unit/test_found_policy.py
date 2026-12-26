from io import BytesIO

import pytest
from PIL import Image, ImageDraw

from app.modules.platform.ports import DomainError
from app.modules.reports.domain.catalog import Category


def test_found_mask_and_switch():
    from app.modules.reports.domain.found import found_fields

    item = Category("DOCUMENTS_CARDS", "Thẻ", True, 3)
    data = {
        "handoverMode": "DROPPED_AT_DESK",
        "deskName": "Quầy",
        "blurPublicPhoto": False,
    }
    for mask in ["**42", "***044", "****A2b8"]:
        values = found_fields(dict(data, maskedIdentifier=mask), {}, item)
        assert values["blur_public_photo"] and values["masked_identifier"] == mask
    for mask in [
        "***12345",
        "22520044",
        "***",
        "*ab",
        "****ab_",
        "****ÁB",
        "**AB\n",
        "****7",
        55,
    ]:
        with pytest.raises(DomainError) as err:
            found_fields(dict(data, maskedIdentifier=mask), {}, item)
        assert err.value.status == 422
    ordinary = Category("KEYS", "Chìa khóa", False, 4)
    assert found_fields({}, values, ordinary)["masked_identifier"] is None


def test_found_blur_spreads_edges_and_scrubs_metadata():
    from app.modules.reports.infrastructure.images import blurred, webp

    image = Image.new("RGB", (1600, 800), "black")
    ImageDraw.Draw(image).rectangle((800, 0, 1599, 799), fill="white")
    metadata = Image.Exif()
    metadata[270] = "remove"
    raw = BytesIO()
    image.save(raw, "JPEG", exif=metadata)
    raw.seek(0)
    original = webp(raw)
    with Image.open(BytesIO(blurred(original))) as result:
        assert (
            result.format == "WEBP"
            and result.size == (400, 200)
            and not result.getexif()
        )
        assert 28 < result.getpixel((172, 100))[0] < 56
        assert 195 < result.getpixel((228, 100))[0] < 230
