from datetime import UTC, timedelta
from functools import lru_cache

from app.modules.notifications.ports import INotificationBatch
from app.modules.platform.ports import (
    ConflictError,
    ForbiddenError,
    IClock,
    IUnitOfWork,
    NotFoundError,
    normalize_vietnamese_ascii,
)
from app.modules.reports.ports import ICampusCatalogPort, IReportReadPort

from ..domain.scorer import (
    THRESHOLD,
    IMatchScorer,
    LightweightImageScorer,
    band,
    context_score,
    tier,
)
from ..domain.terms import TextFeatures, compare
from ..ports import ModeratorMatchHint


def active(report):
    if report.expired:
        return False
    return report.status == "OPEN" or (
        report.type == "FOUND" and report.status == "UNDER_VERIFICATION"
    )


def authorize(report, user):
    if report is None:
        raise NotFoundError("Không tìm thấy tin.", code="REPORT_NOT_FOUND")
    if user and user.id != report.reporter_id and user.role != "MODERATOR":
        raise ForbiddenError("Bạn không có quyền xem gợi ý này.", code="NOT_OWNER")


def project(row, card, moderator):
    return {
        "id": row.id,
        "candidateReport": card,
        "confidenceTier": row.confidence_tier,
        "publicReasons": row.public_reasons,
        "studentBreakdown": {
            "textBandPercent": band(row.text_score),
            "imageBandPercent": band(row.image_score),
            "contextBandPercent": band(row.context_score),
            "usedImageWeight": row.used_image_weight,
        },
        "moderatorBreakdown": {
            "textScore": row.text_score,
            "imageScore": row.image_score,
            "contextScore": row.context_score,
            "totalScore": row.total_score,
            "usedImageWeight": row.used_image_weight,
        }
        if moderator
        else None,
        "computedAt": row.computed_at.astimezone(UTC)
        .isoformat()
        .replace("+00:00", "Z"),
    }


class MatchingService:
    def __init__(
        self,
        reports: IReportReadPort,
        catalog: ICampusCatalogPort,
        model: TextFeatures,
        scorer: IMatchScorer,
        repo,
        notifications: INotificationBatch,
        clock: IClock,
        work: IUnitOfWork,
        image_scorer=None,
    ):
        self.scorer = scorer
        self.image_scorer = image_scorer or LightweightImageScorer()
        self.reports, self.catalog, self.model = reports, catalog, model
        self.repo, self.notifications, self.clock, self.work = (
            repo,
            notifications,
            clock,
            work,
        )

    def compute_matches_for_report(self, report_id):
        self._calculate(report_id, None)

    def get_top_matches_for_moderator(self, found_report_id):
        return [
            ModeratorMatchHint(*row)
            for row in self.repo.moderator_pairs(found_report_id, self.clock.now_utc())
        ]

    def get_match_for_pair(self, lost_report_id, found_report_id):
        rows = self.repo.moderator_pairs(
            found_report_id, self.clock.now_utc(), lost_report_id
        )
        return ModeratorMatchHint(*rows[0]) if rows else None

    def recompute(self, report_id, user):
        return self._calculate(report_id, user)

    def list_matches(self, report_id, user):
        with self.work:
            source = self.reports.get_report_summary(report_id)
            authorize(source, user)
            return self._response(source, user)

    def _response(self, source, user):
        items = []
        if active(source):
            # A closed candidate must not consume one of the ten places.
            for batch in self.repo.ranked(source.id, source.type == "LOST"):
                cards = self.reports.public_cards([r.other_id for r in batch])
                items.extend(
                    project(r, cards[r.other_id], user.role == "MODERATOR")
                    for r in batch
                    if r.other_id in cards
                )
                if len(items) >= 10:
                    break
        return {
            "reportId": source.id,
            "scorerVersion": self.scorer.version,
            "threshold": THRESHOLD,
            "items": items[:10],
        }

    def dismiss(self, match_id, user):
        with self.work:
            lost_id = self.repo.lost_id(match_id)
            if lost_id is None:
                raise NotFoundError("Không tìm thấy gợi ý.", code="MATCH_NOT_FOUND")
            lost = self.reports.get_report_summary(lost_id)
            if not lost or lost.reporter_id != user.id:
                raise ForbiddenError("Chỉ chủ tin mất được ẩn gợi ý.", code="NOT_OWNER")
            self.repo.dismiss(match_id)
            self.work.commit()

    def _calculate(self, report_id, user):
        with self.work:
            source = self.reports.get_report_summary(report_id)
            authorize(source, user)
            if not active(source):
                raise ConflictError("Tin đã ngừng nhận gợi ý.", code="INACTIVE_REPORT")
            lost_side = source.type == "LOST"
            candidates = self.reports.list_matching_candidates(
                "FOUND" if lost_side else "LOST",
                self.catalog.get_compatible_category_codes(source.category_code),
                source.occurred_at - timedelta(days=14 if lost_side else 60),
                source.occurred_at + timedelta(days=60 if lost_side else 14),
                source.reporter_id,
                source=source,
            )
            # Scope the cache to this batch, never retain user text across requests.
            fold = lru_cache(maxsize=4096)(normalize_vietnamese_ascii)
            base = self.model.vector(source.text_term_counts, fold)
            hits = []
            owners = {}
            for other in candidates:
                lost, found = (source, other) if lost_side else (other, source)
                text = compare(base, self.model.vector(other.text_term_counts, fold))
                hit = self.score(lost, found, text)
                if hit:
                    hits.append(hit)
                    owners[lost.id] = lost.reporter_id
            fresh = self.repo.replace(report_id, hits, self.clock.now_utc())
            if fresh:
                self.notifications.notify_many(
                    [(owners[key], f"/matches?reportId={key}") for key in fresh],
                    "MATCH_FOUND",
                    "Có gợi ý mới cho tin báo mất",
                    "Một tin nhặt được có đặc điểm tương đồng. Hãy đối chiếu trước khi gửi xác minh.",
                )
            result = self._response(source, user) if user else None
            self.work.commit()
            return result

    def score(self, lost, found, text):
        affinity = self.catalog.get_category_affinity(
            lost.category_code, found.category_code
        )
        hops = self.catalog.get_zone_distance(lost.zone_code, found.zone_code)
        context = context_score(affinity, hops, lost.occurred_at, found.occurred_at)
        if context is None or not affinity:
            return None
        image = self.image_scorer.score(lost.images, found.images)
        total = self.scorer.score(
            text, image, context, lost.attribute_text, found.attribute_text
        )
        level = tier(total)
        if not level:
            return None
        reasons = ["Cùng loại đồ vật" if affinity == 1 else "Loại đồ vật có liên quan"]
        if hops == 0:
            reasons.append("Cùng khu vực")
        elif hops == 1:
            reasons.append("Hai khu vực liền kề")
        if text >= 0.4:
            reasons.append("Mô tả có nhiều điểm chung")
        if image is not None and image >= 0.6:
            reasons.append("Hình ảnh có nét tương đồng")
        if len(reasons) < 2:
            reasons.append("Thời gian nằm trong khoảng đối chiếu")
        return {
            "lost_report_id": str(lost.id),
            "found_report_id": str(found.id),
            "text_score": text,
            "image_score": image,
            "context_score": context,
            "total_score": total,
            "confidence_tier": level,
            "public_reasons": reasons,
        }
