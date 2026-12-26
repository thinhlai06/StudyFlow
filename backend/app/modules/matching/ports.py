from dataclasses import dataclass
from typing import Protocol
from uuid import UUID

from .domain.images import LightweightImageFeatureAdapter
from .domain.scorer import context_score, image_score, total_score
from .domain.terms import TextFeatures, compare

__all__ = [
    "IMatchingService",
    "LightweightImageFeatureAdapter",
    "ModeratorMatchHint",
    "TextFeatures",
    "compare",
    "context_score",
    "image_score",
    "total_score",
]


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
