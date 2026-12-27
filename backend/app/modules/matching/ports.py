from collections.abc import Sequence
from dataclasses import dataclass
from typing import Protocol, TypeVar
from uuid import UUID

from PIL import Image

from .domain.images import LightweightImageFeatureAdapter
from .domain.scorer import (
    IMatchScorer,
    LightweightImageScorer,
    MatchingScorerV10,
    MatchingScorerV11,
    MatchingScorerV12,
    VisionImageScorer,
    context_score,
    image_score,
    total_score,
    vision_similarity,
)
from .domain.terms import TextFeatures, compare
from .infrastructure.onnx import OnnxImageScorer
from .infrastructure.vision import MODEL as VISION_MODEL
from .infrastructure.vision import PROMPT as VISION_PROMPT
from .infrastructure.vision import vision_jpeg

__all__ = [
    "VISION_MODEL",
    "VISION_PROMPT",
    "IImageScorer",
    "IMatchScorer",
    "IMatchingService",
    "LightweightImageFeatureAdapter",
    "LightweightImageScorer",
    "MatchingScorerV10",
    "MatchingScorerV11",
    "MatchingScorerV12",
    "ModeratorMatchHint",
    "OnnxImageScorer",
    "TextFeatures",
    "VisionImageScorer",
    "compare",
    "context_score",
    "image_score",
    "total_score",
    "vision_jpeg",
    "vision_similarity",
]


Feature = TypeVar("Feature")


class IImageScorer(Protocol[Feature]):
    def extract_features(self, image: Image.Image) -> Feature: ...
    def score(
        self, left: Sequence[Feature], right: Sequence[Feature]
    ) -> float | None: ...


@dataclass(frozen=True)
class ModeratorMatchHint:
    lost_report_id: UUID
    text_score: float
    image_score: float | None
    context_score: float
    total_score: float
    used_image_weight: bool
    confidence_tier: str
    reporter_id: UUID
    status: str
    case_code: str


class IMatchingService(Protocol):
    def compute_matches_for_report(self, report_id: UUID) -> None: ...
    def get_top_matches_for_moderator(
        self, found_report_id: UUID
    ) -> list[ModeratorMatchHint]: ...
    def get_match_for_pair(
        self, lost_report_id: UUID, found_report_id: UUID
    ) -> ModeratorMatchHint | None: ...
