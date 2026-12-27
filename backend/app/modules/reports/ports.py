from dataclasses import dataclass
from datetime import datetime
from typing import Protocol
from uuid import UUID

from PIL import Image

from .domain.catalog import Category, LocationGraph, Zone, category_affinity
from .domain.vision import PUBLIC_CATEGORIES, VOCABULARY, VisionAttributes

__all__ = [
    "PUBLIC_CATEGORIES",
    "VOCABULARY",
    "Category",
    "DashboardReportStats",
    "ICampusCatalogPort",
    "IClaimParticipationPort",
    "IImageFeaturePort",
    "IReportExpiryPort",
    "IReportReadPort",
    "IReportStatusPort",
    "ITextFeaturePort",
    "IVisionPort",
    "ImageFeatureVector",
    "LinkedLost",
    "LocationGraph",
    "MatchingCandidateReport",
    "OriginalImage",
    "PickupDetails",
    "ReviewReport",
    "VisionAttributes",
    "Zone",
    "category_affinity",
]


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
    vision: VisionAttributes | None = None


class IVisionPort(Protocol):
    def analyze(self, photo: bytes) -> VisionAttributes | None: ...


class IClaimParticipationPort(Protocol):
    def has_claim(self, found_id: UUID, actor: UUID) -> bool: ...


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
    expired: bool = False
    attribute_text: str = ""


@dataclass(frozen=True)
class OriginalImage:
    image_id: UUID
    orig_r2_key: str
    sort_order: int


@dataclass(frozen=True)
class ReviewReport:
    id: UUID
    reporter_id: UUID
    type: str
    case_code: str
    status: str
    title: str
    category_code: str
    public_description: str
    masked_identifier: str | None
    occurred_at: datetime
    created_at: datetime
    handover_mode: str | None
    desk_name: str | None
    desk_locker_detail: str | None
    finder_contact_info: str | None
    preferred_meetup_note: str | None
    secret_verification_note: str | None


@dataclass(frozen=True)
class LinkedLost:
    id: UUID
    case_code: str
    title: str
    created_at: datetime
    private_proof_note: str | None
    reporter_id: UUID


@dataclass(frozen=True)
class PickupDetails:
    reporter_id: UUID
    handover_mode: str
    desk_name: str | None
    finder_contact_info: str | None
    preferred_meetup_note: str | None


@dataclass(frozen=True)
class DashboardReportStats:
    opened: int
    awaiting: int
    resolved: int
    total_found: int
    by_category: list[dict]
    by_zone: list[dict]


class IReportReadPort(Protocol):
    def pickup_details(self, report_id: UUID) -> PickupDetails: ...
    def claim_cards(self, report_ids: list[UUID]) -> dict[UUID, dict]: ...
    def pickup_locations(self, report_ids: list[UUID]) -> dict[UUID, PickupDetails]: ...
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
    def get_moderation_report_detail(
        self, report_id: UUID
    ) -> tuple[ReviewReport, list[OriginalImage], Category, str | None]: ...
    def linked_lost_reports(self, report_ids: list[UUID]) -> dict[UUID, LinkedLost]: ...
    def list_report_image_r2_keys(self, report_id: UUID) -> list[str]: ...
    def get_dashboard_report_stats(self) -> DashboardReportStats: ...


class IReportExpiryPort(Protocol):
    def lock_due(self, now: datetime, cutoff: datetime) -> list: ...
    def close(self, ident: UUID, status: str, now: datetime) -> None: ...
    def detach_media(self, ids: list[UUID], now: datetime) -> list[str]: ...


class IReportStatusPort(Protocol):
    def lock_reports_for_update(self, report_ids: list[UUID]): ...
    def mark_under_verification(self, found_id: UUID) -> None: ...
    def mark_open(self, found_id: UUID) -> None: ...
    def mark_awaiting_handover(self, found_id: UUID) -> None: ...
    def mark_resolved(self, report_id: UUID, resolved_at: datetime) -> None: ...
    def mark_removed(self, report_id: UUID) -> None: ...
