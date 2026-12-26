"""Strict, offline validation of the fixed US-19 benchmark."""

import json
import re
from collections import Counter
from datetime import datetime
from hashlib import sha256
from pathlib import Path
from typing import Annotated, Literal

from PIL import Image
from pydantic import BaseModel, ConfigDict, Field, field_validator

DATASET = Path(__file__).parent / "dataset/pairs_v1.json"
CORPUS = DATASET.with_name("background_corpus.json")
CATEGORIES = {
    "ELECTRONICS",
    "WALLET_MONEY",
    "DOCUMENTS_CARDS",
    "KEYS",
    "BAGS_BACKPACKS",
    "BOOKS_STATIONERY",
    "CLOTHING_ACCESSORIES",
    "OTHER",
}
ZONES = {
    "LIBRARY": "Thư viện Trung tâm",
    "HALL_A1": "Giảng đường A1",
    "HALL_B1": "Giảng đường B1",
    "LAB_C": "Khu Phòng Lab C",
    "CANTEEN": "Căng tin Trung tâm",
    "DORM": "Ký túc xá",
    "SPORTS": "Khu Thể thao & Sân tập",
    "PARKING_GATE": "Nhà xe & Cổng trường",
}
NEIGHBORS = {
    "LIBRARY": ("HALL_A1", "HALL_B1", "CANTEEN"),
    "HALL_A1": ("LIBRARY", "HALL_B1", "LAB_C", "PARKING_GATE"),
    "HALL_B1": ("LIBRARY", "HALL_A1", "LAB_C", "CANTEEN"),
    "LAB_C": ("HALL_A1", "HALL_B1", "SPORTS"),
    "CANTEEN": ("LIBRARY", "HALL_B1", "DORM", "SPORTS"),
    "DORM": ("CANTEEN", "SPORTS", "PARKING_GATE"),
    "SPORTS": ("LAB_C", "CANTEEN", "DORM"),
    "PARKING_GATE": ("HALL_A1", "DORM"),
}


class Record(BaseModel):
    model_config = ConfigDict(strict=True, extra="forbid")

    @field_validator("*")
    @classmethod
    def public_only(cls, value):
        if isinstance(value, str) and (
            not value.strip() or re.search(r"\d{8,}", value)
        ):
            raise ValueError("Empty text or possible personal identifier")
        return value


class Description(Record):
    title: str
    publicDescription: str
    categoryCode: str
    zoneCode: str

    @field_validator("categoryCode", "zoneCode")
    @classmethod
    def in_catalog(cls, value, info):
        if value not in (ZONES if info.field_name == "zoneCode" else CATEGORIES):
            raise ValueError("Unknown catalog entry")
        return value


class Document(Description):
    docId: str = Field(pattern=r"^BG-\d{3}$")


class Report(Description):
    occurredAt: str
    imagePaths: list[Annotated[str, Field(pattern=r"^images/[a-z0-9_]+\.webp$")]]

    @field_validator("occurredAt")
    @classmethod
    def utc_time(cls, value):
        datetime.strptime(value, "%Y-%m-%dT%H:%M:%SZ")
        return value


class Pair(Record):
    pairId: str
    label: int
    difficulty: Literal["positive", "hard_negative", "easy_negative"]
    notes: str
    hasImagesBothSides: bool
    lost: Report
    found: Report


class Dataset(Record):
    datasetVersion: Literal["v1.0"]
    pairs: list[Pair] = Field(min_length=36, max_length=36)


class Corpus(Record):
    corpusVersion: Literal["v1.0"]
    documents: list[Document] = Field(min_length=80, max_length=100)


def validate_pairs(root):
    data = Dataset.model_validate(root)
    expected = {
        f"{prefix}-{n:02}": (difficulty, label)
        for prefix, count, difficulty, label in (
            ("P", 14, "positive", 1),
            ("HN", 12, "hard_negative", 0),
            ("EN", 10, "easy_negative", 0),
        )
        for n in range(1, count + 1)
    }
    if {p.pairId: (p.difficulty, p.label) for p in data.pairs} != expected:
        raise ValueError(
            "Expected P-01..14, HN-01..12 and EN-01..10 with consistent labels"
        )
    if len({p.found.title for p in data.pairs}) != 36:
        raise ValueError("Expected 36 distinct found reports")
    if sum(p.hasImagesBothSides for p in data.pairs) != 24:
        raise ValueError("Expected 24 multimodal pairs")
    for p in data.pairs:
        left, right = p.lost.imagePaths, p.found.imagePaths
        if bool(left and right) != p.hasImagesBothSides or set(left).intersection(
            right
        ):
            raise ValueError(f"Invalid image pairing in {p.pairId}")
        if (
            p.difficulty == "hard_negative"
            and p.lost.categoryCode != p.found.categoryCode
        ):
            raise ValueError(f"Unrelated categories in {p.pairId}")
    return root["pairs"]


def check_image(path: Path):
    if path.is_symlink() or path.stat().st_size > 100_000:
        raise ValueError("Expected a regular WebP file of at most 100 KB")
    with Image.open(path) as im:
        if im.format != "WEBP" or im.width * im.height > 25_000_000 or im.is_animated:
            raise ValueError("Expected a single WebP image")
        if "exif" in im.info or im.getexif() or "xmp" in im.info:
            raise ValueError("EXIF or XMP metadata is prohibited")
        im.load()


def fingerprint(dataset: Path, corpus: Path) -> str:
    """Hash JSON in LF form, followed by the sorted WebP payloads."""
    digest = sha256()
    for path in (dataset, corpus):
        digest.update(sha256(path.read_text("utf8").encode()).digest())
    for image in sorted((dataset.parent / "images").glob("*.webp")):
        digest.update(sha256(image.read_bytes()).digest())
    return digest.hexdigest()


def load_dataset(dataset: Path, corpus: Path):
    pairs = validate_pairs(json.loads(dataset.read_bytes()))
    documents = Corpus.model_validate_json(corpus.read_bytes()).documents
    cases = [p[side] for p in pairs for side in ("lost", "found")]
    texts = {(r["title"], r["publicDescription"]) for r in cases}
    if len({d.docId for d in documents}) != len(documents) or any(
        (d.title, d.publicDescription) in texts for d in documents
    ):
        raise ValueError("Duplicate corpus ID or benchmark leakage")
    for key, codes in (("categoryCode", CATEGORIES), ("zoneCode", ZONES)):
        counts = Counter(getattr(d, key) for d in documents)
        if (
            counts.keys() != set(codes)
            or max(counts.values()) - min(counts.values()) > 1
        ):
            raise ValueError("Unbalanced corpus")
    directory = dataset.parent / "images"
    images = {dataset.parent / name for r in cases for name in r["imagePaths"]}
    if (
        directory.is_symlink()
        or len(images) != 24
        or images != set(directory.iterdir())
    ):
        raise ValueError("Expected exactly 24 referenced images")
    for image in images:
        check_image(image)
    if sum(path.stat().st_size for path in images) >= 2_000_000:
        raise ValueError("Image budget exceeded")
    return pairs, [d.model_dump() for d in documents]
