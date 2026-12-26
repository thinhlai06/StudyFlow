from dataclasses import dataclass
from datetime import datetime
from typing import Protocol
from uuid import UUID

from PIL import Image

from .domain.catalog import Category, Zone


class ICampusCatalogPort(Protocol):
    categories: tuple[Category, ...]
    zones: tuple[Zone, ...]

    def get_category(self, code: str) -> Category | None: ...
    def get_category_affinity(self, c1: str, c2: str) -> float: ...
    def get_compatible_category_codes(self, code: str) -> list[str]: ...
    def get_zone_distance(self, z1: str | None, z2: str | None) -> int | None: ...


@dataclass(frozen=True)
class ImageFeatureVector:
    hsv_histogram: list[float]
    edge_orientation_32: list[float]
    phash_hex: str


class IImageFeaturePort(Protocol):
    def extract_features(self, image: Image.Image) -> ImageFeatureVector | None: ...


class ITextFeaturePort(Protocol):
    def extract_term_counts(
        self,
        title: str,
        public_description: str,
        masked_identifier: str | None,
        zone_name: str | None,
    ) -> dict[str, int]: ...


@dataclass(frozen=True)
class MatchingCandidateReport:
    id: UUID
    reporter_id: UUID
    type: str
    status: str
    category_code: str
    zone_code: str | None
    occurred_at: datetime
    updated_at: datetime
    text_term_counts: dict[str, int]
    images: tuple[ImageFeatureVector, ...]


class IReportReadPort(Protocol):
    def reporter_id(self, report_id: UUID) -> UUID: ...
    def claim_card(self, report_id: UUID) -> dict: ...
    def get_report_summary(self, report_id: UUID) -> MatchingCandidateReport | None: ...
    def get_report_summaries(self, report_ids: list[UUID]): ...
    def public_cards(self, report_ids: list[UUID]) -> dict[UUID, dict]: ...
    def list_matching_candidates(
        self,
        target_type,
        compatible_category_codes,
        min_occurred_at,
        max_occurred_at,
        exclude_reporter_id,
        limit=200,
        *,
        source: MatchingCandidateReport,
    ) -> list[MatchingCandidateReport]: ...
    def get_moderation_report_detail(self, report_id: UUID): ...
    def list_report_image_r2_keys(self, report_id: UUID) -> list[str]: ...
    def get_dashboard_report_stats(self): ...


class IReportStatusPort(Protocol):
    def lock_reports_for_update(self, report_ids: list[UUID]): ...
    def mark_under_verification(self, found_id: UUID) -> None: ...
    def mark_open(self, found_id: UUID) -> None: ...
    def mark_awaiting_handover(self, found_id: UUID) -> None: ...
    def mark_resolved(self, report_id: UUID, resolved_at: datetime) -> None: ...
    def mark_removed(self, report_id: UUID) -> None: ...
