import logging
from collections import deque
from contextlib import contextmanager
from math import ceil
from threading import Lock
from uuid import uuid4

from app.modules.notifications.ports import INotificationService
from app.modules.platform.ports import (
    ConflictError,
    DomainError,
    LostReportResolvedEvent,
    NotFoundError,
    ReportPublishedEvent,
)

from ..domain.feed import FeedQuery
from ..domain.found import check_hint
from ..domain.lost import LimitReached, check_count, check_edit, public_fields
from ..domain.vision import PUBLIC_CATEGORIES
from ..ports import IClaimParticipationPort, IVisionPort


class UploadLimits:
    def __init__(self):
        self.lock = Lock()
        self.history = {}
        self.sweep = 0

    def reserve(self, user, now, images, creating=False):
        timestamp = now.timestamp()
        with self.lock:
            if self.sweep <= timestamp:
                self.history = {
                    k: q
                    for k, q in self.history.items()
                    if q and q[-1] > timestamp - 3600
                }
                self.sweep = timestamp + 3600
            updates = []
            for code, count, limit in (
                ("REPORT_LIMIT", int(creating), 5),
                ("IMAGE_LIMIT", images, 20),
            ):
                if not count:
                    continue
                queue = self.history.setdefault((user, code), deque())
                while queue and queue[0] <= timestamp - 3600:
                    queue.popleft()
                if count + len(queue) > limit:
                    wait = ceil(
                        queue[count + len(queue) - limit - 1] + 3600 - timestamp
                    )
                    raise LimitReached(code, wait)
                updates.append((queue, count))
            for queue, count in updates:
                queue.extend([timestamp] * count)


class Reports:
    def __init__(
        self,
        repo,
        work,
        storage,
        queue,
        clock,
        events,
        limits,
        catalog,
        prepare_image,
        images,
        text,
        delete_objects,
        cleanup_errors,
        notifications: INotificationService,
        participation: IClaimParticipationPort,
        vision: IVisionPort | None = None,
    ):
        self.repo, self.work, self.storage, self.queue = repo, work, storage, queue
        self.clock, self.events, self.limits = clock, events, limits
        self.delete_objects = delete_objects
        self.cleanup_errors = cleanup_errors
        self.notifications = notifications
        self.participation = participation
        self.vision = vision
        self.catalog, self.prepare_image, self.features, self.text = (
            catalog,
            prepare_image,
            images,
            text,
        )

    def feed(self, params, *, owner=None):
        query = FeedQuery.parse(params, self.catalog)
        rows, count = self.repo.feed(query, self.clock.now_utc(), owner=owner)
        return (
            rows,
            query.terms,
            {
                "page": query.page,
                "pageSize": query.size,
                "totalItems": count,
                "totalPages": (count + query.size - 1) // query.size,
            },
        )

    def can_view_original(self, report, user):
        return user.id == report["reporter_id"] or (
            user.role == "MODERATOR"
            and not self.participation.has_claim(report["id"], user.id)
        )

    def detail(self, ident, user):
        row, photos = self.repo.detail(ident)
        if row["status"] in {"CLOSED", "REMOVED"} and not (
            user and (user.id == row["reporter_id"] or user.role == "MODERATOR")
        ):
            raise NotFoundError("Không tìm thấy tin.", code="REPORT_NOT_FOUND")
        return row, photos

    @contextmanager
    def upload(self, ident, files, found, *, capture=None):
        keys = []
        images = []
        committed = False
        try:
            for stream in files:
                photo = uuid4()
                key = f"reports/{ident}/{photo}/orig.webp"
                data, preview, vector = self.prepare_image(stream, self.features, found)
                keys.append(key)
                self.storage.put_bytes(key, data, "image/webp")
                blur_key = None
                if found:
                    blur_key = f"reports/{ident}/{photo}/blur.webp"
                    keys.append(blur_key)
                    self.storage.put_bytes(blur_key, preview, "image/webp")
                if capture is not None and not images:
                    capture.append((photo, data))
                images.append((photo, key, blur_key, len(data), vector))
            yield images
            committed = True
        finally:
            if keys and not committed:
                self.cleanup(keys, rollback=True)

    def cleanup(self, keys, rollback=False):
        try:
            self.delete_objects(keys)
        except OSError:
            failed = True
        else:
            if rollback:
                return
            failed = False
        try:
            with self.work:
                if rollback:
                    self.queue.enqueue(keys, "IMAGE_DELETED")
                limit = 100
                while True:
                    batch = self.queue.fetch_pending(limit)
                    ids = [item.id for item in batch if item.r2_key in keys]
                    if len(ids) == len(keys) or len(batch) < limit:
                        break
                    limit *= 2
                if failed:
                    for ident in ids:
                        self.queue.record_failure(ident, self.clock.now_utc())
                else:
                    self.queue.mark_deleted(ids)
                self.work.commit()
        except self.cleanup_errors:
            # The report transaction has already finished. Preserve its outcome.
            logging.getLogger(__name__).warning("Image cleanup acknowledgement failed")

    def create(self, actor, data, files):
        check_count(len(files))
        now = self.clock.now_utc()
        values = public_fields(data, self.catalog, self.text, now)
        self.limits.reserve(actor, now, len(files), True)
        ident = uuid4()
        hint = data.get("hintLostReportId")
        values["hint_lost_report_id"] = hint
        eligible = (
            self.vision is not None
            and data.get("visionConsent") is True
            and values["category_code"] in PUBLIC_CATEGORIES
            and not values["blur_public_photo"]
        )
        first = [] if eligible else None
        with (
            self.upload(
                ident, files, values["type"] == "FOUND", capture=first
            ) as images,
            self.work,
        ):
            if self.repo.open_count_locked(actor) >= 10:
                raise LimitReached("OPEN_REPORT_LIMIT")
            if hint:
                lost = self.repo.read(hint, lock=True)
                check_hint(lost, actor)
            self.repo.create(ident, actor, values, now)
            self.repo.add(ident, images, now)
            if hint:
                self.notifications.notify(
                    lost["reporter_id"],
                    "LOST_HINT_FOUND",
                    "Có người nhặt được đồ",
                    f"Có tin nhặt được liên quan đến tin {lost['case_code']} của bạn. Hãy xem kỹ trước khi gửi xác minh.",
                    f"/reports/{ident}",
                )
            self.work.commit()
        if first:
            self._analyze(ident, now, *first[0])
        self.events.publish(ReportPublishedEvent(ident))
        return ident

    def _analyze(self, ident, revision, image, photo):
        # No session transaction during inference. A concurrent edit invalidates this result.
        try:
            attributes = self.vision.analyze(photo)
            if attributes is None:
                return
            with self.work:
                row = self.repo.read(ident, lock=True)
                if (
                    row["updated_at"] != revision
                    or row["status"] != "OPEN"
                    or row["blur_public_photo"]
                    or row["category_code"] not in PUBLIC_CATEGORIES
                ):
                    return
                self.repo.save_vision(ident, image, attributes, self.clock.now_utc())
                self.work.commit()
        except (DomainError, *self.cleanup_errors):
            logging.getLogger(__name__).warning("Optional image analysis unavailable")

    def patch(self, ident, actor, data):
        with self.work:
            row = self.repo.read(ident, lock=True)
            check_edit(row, actor)
            now = self.clock.now_utc()
            values = public_fields(data, self.catalog, self.text, now, row)
            if (
                values["category_code"] != row["category_code"]
                or values["blur_public_photo"]
            ):
                self.repo.clear_vision(ident)
            self.repo.update(ident, values, now)
            self.work.commit()
        self.events.publish(ReportPublishedEvent(ident))

    def add(self, ident, actor, files):
        if not files:
            raise DomainError("Vui lòng chọn ảnh.", code="MISSING_IMAGE")
        with self.work:
            row = self.repo.read(ident)
            check_edit(row, actor)
            check_count(len(self.repo.photos(ident)) + len(files))
        now = self.clock.now_utc()
        self.limits.reserve(actor, now, len(files))
        with self.upload(ident, files, row["type"] == "FOUND") as images, self.work:
            check_edit(self.repo.read(ident, lock=True), actor)
            self.repo.add(ident, images, now)
            self.work.commit()
        self.events.publish(ReportPublishedEvent(ident))

    def delete(self, ident, actor, image):
        with self.work:
            check_edit(self.repo.read(ident, lock=True), actor)
            keys = self.repo.remove_photo(ident, image, self.clock.now_utc())
            self.queue.enqueue(keys, "IMAGE_DELETED")
            self.work.commit()
        self.cleanup(keys)
        self.events.publish(ReportPublishedEvent(ident))

    def close(self, ident, actor, resolution):
        with self.work:
            row = self.repo.read(ident, lock=True)
            check_edit(row, actor)
            if row["type"] == "FOUND" and resolution == "RESOLVED":
                raise ConflictError(
                    "Chỉ xác nhận sau khi bàn giao.", code="HANDOVER_REQUIRED"
                )
            self.repo.close(ident, resolution, self.clock.now_utc())
            self.work.commit()
        if resolution == "RESOLVED":
            self.events.publish(LostReportResolvedEvent(ident))
