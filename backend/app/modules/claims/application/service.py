import logging
from contextlib import contextmanager
from datetime import UTC
from uuid import uuid4

from app.modules.auth.ports import IUserLookup
from app.modules.notifications.ports import INotificationService
from app.modules.platform.ports import (
    IClock,
    IFileStorage,
    IStorageCleanupQueue,
    IUnitOfWork,
    NotFoundError,
)
from app.modules.reports.ports import IReportReadPort, IReportStatusPort

from ..domain import policy


def instant(value):
    return value.astimezone(UTC).isoformat().replace("+00:00", "Z")


class Claims:
    def __init__(
        self,
        repo,
        work: IUnitOfWork,
        reports: IReportStatusPort,
        cards: IReportReadPort,
        users: IUserLookup,
        notifications: INotificationService,
        clock: IClock,
        storage: IFileStorage,
        queue: IStorageCleanupQueue,
        limits,
        encode,
        delete,
        cleanup_errors,
    ):
        self.repo, self.work, self.reports, self.cards = repo, work, reports, cards
        self.users, self.notifications, self.clock = users, notifications, clock
        self.storage, self.queue, self.limits = storage, queue, limits
        self.encode, self.delete, self.cleanup_errors = encode, delete, cleanup_errors

    @contextmanager
    def upload(self, actor, ident, files):
        self.limits.reserve(actor, self.clock.now_utc(), len(files))
        images, keys = [], []
        try:
            for stream in files:
                image = uuid4()
                key = f"claims/{ident}/{image}.webp"
                data = self.encode(stream)
                keys.append(key)
                self.storage.put_bytes(key, data, "image/webp")
                images.append((image, key, len(data)))
            yield images
        except Exception:
            if keys:
                self._cleanup(keys)
            raise

    def _cleanup(self, keys):
        try:
            self.delete(keys)
        except OSError:
            try:
                with self.work:
                    self.queue.enqueue(keys, "IMAGE_DELETED")
                    self.work.commit()
            except self.cleanup_errors:
                logging.getLogger(__name__).warning(
                    "Evidence cleanup could not be queued"
                )

    def _notify(self, found_id, finder, *, extra=False, reviewer=None):
        recipients = [reviewer] if reviewer else self.users.list_moderator_ids()
        for user in recipients:
            if user != finder:
                self.notifications.notify(
                    user,
                    "CLAIM_SUPPLEMENTED" if extra else "CLAIM_SUBMITTED",
                    "Đã bổ sung bằng chứng" if extra else "Có yêu cầu nhận đồ mới",
                    "Mở hồ sơ để đối chiếu bằng chứng.",
                    f"/moderation/reports/{found_id}",
                )

    def submit(self, actor, found_id, lost_id, proof, files):
        proof = policy.validate(proof, len(files))
        ident = uuid4()
        with self.upload(actor, ident, files) as images, self.work:
            ids = [found_id, lost_id] if lost_id else [found_id]
            rows = self.reports.lock_reports_for_update(ids)
            found = rows[found_id]
            policy.check_target(actor, found, rows.get(lost_id))
            now = self.clock.now_utc()
            policy.check_history(*self.repo.history(found_id, actor), now)
            self.repo.create(ident, actor, found_id, lost_id, proof, now)
            self.repo.add_images(ident, images, 0, now)
            if found.status == "OPEN":
                self.reports.mark_under_verification(found_id)
            self._notify(found_id, found.reporter_id)
            result = self.detail(actor, ident)
            self.work.commit()
        return result

    def _lock(self, actor, ident):
        # Discover the immutable parent without taking a claim lock first.
        found_id = self.repo.parent(ident)
        found = self.reports.lock_reports_for_update([found_id])[found_id]
        row = self.repo.get(ident, lock=True)
        policy.require_owner(row, actor)
        return row, found

    def supplement(self, actor, ident, proof, files):
        proof = policy.validate(proof, len(files), True)
        with self.upload(actor, ident, files) as images, self.work:
            row, found = self._lock(actor, ident)
            policy.check_state(row, supplement=True)
            count = len(self.repo.images(ident))
            policy.validate(proof, count + len(images), True)
            now = self.clock.now_utc()
            self.repo.supplement(
                ident, policy.append_proof(row.proof_text, proof, now), now
            )
            self.repo.add_images(ident, images, count, now)
            self._notify(
                found.id, found.reporter_id, extra=True, reviewer=row.reviewed_by_id
            )
            result = self.detail(actor, ident)
            self.work.commit()
        return result

    def withdraw(self, actor, ident):
        with self.work:
            row, found = self._lock(actor, ident)
            policy.check_state(row, supplement=False)
            self.repo.withdraw(ident, self.clock.now_utc())
            if policy.reopen(found.status, self.repo.has_active(found.id)):
                self.reports.mark_open(found.id)
            result = self.detail(actor, ident)
            self.work.commit()
        return result

    def personal(self, actor, page, size):
        total, rows, images = self.repo.personal_page(actor.id, page, size)
        cards = self.cards.claim_cards(list({r.found_report_id for r in rows}))
        approved = [r for r in rows if self._can_show_slip(r, actor.role == "USER")]
        locations = self.cards.pickup_locations([r.found_report_id for r in approved])
        finders = self.users.get_by_ids(
            list(
                {
                    d.reporter_id
                    for d in locations.values()
                    if d.handover_mode == "HELD_BY_FINDER"
                }
            )
        )
        slips = {
            r.id: self._pickup_slip(r, locations[r.found_report_id], finders)
            for r in approved
        }
        return {
            "items": [
                self._present(
                    r, cards[r.found_report_id], images[r.id], slips.get(r.id)
                )
                for r in rows
            ],
            "meta": {
                "page": page,
                "pageSize": size,
                "totalItems": total,
                "totalPages": (total + size - 1) // size,
            },
        }

    @staticmethod
    def _can_show_slip(row, allowed):
        return (
            allowed
            and row.status == "APPROVED"
            and row.handover_code
            and row.handover_expires_at
        )

    def _pickup_slip(self, row, details, finders=None):
        # A list supplies the already loaded directory for this page.
        slip = {
            "handoverMode": details.handover_mode,
            "handoverCode": row.handover_code,
            "handoverExpiresAt": instant(row.handover_expires_at),
        }
        if details.handover_mode == "DROPPED_AT_DESK":
            slip["deskName"] = details.desk_name
        else:
            finder = (
                self.users.get_by_id(details.reporter_id)
                if finders is None
                else finders[details.reporter_id]
            )
            slip.update(
                finderDisplayName=finder.full_name,
                finderContactInfo=details.finder_contact_info,
                preferredMeetupNote=details.preferred_meetup_note,
            )
        return slip

    def detail(self, actor, ident, *, include_slip=False):
        row = self.repo.get(ident)
        policy.require_owner(row, actor)
        slip = None
        if self._can_show_slip(row, include_slip):
            slip = self._pickup_slip(
                row, self.cards.pickup_details(row.found_report_id)
            )
        return self._present(
            row,
            self.cards.claim_card(row.found_report_id),
            self.repo.images(ident),
            slip,
        )

    @staticmethod
    def _present(row, card, images, slip):
        return {
            "id": row.id,
            "foundReport": card,
            "lostReportId": row.lost_report_id,
            "status": row.status,
            "proofText": row.proof_text,
            "moderatorNote": row.moderator_note,
            "evidencePhotos": [{"id": i.id, "sortOrder": i.sort_order} for i in images],
            "handoverAttempts": row.handover_attempts,
            "isHandoverLocked": row.handover_attempts >= 5,
            "pickupSlip": slip,
            "createdAt": instant(row.created_at),
            "updatedAt": instant(row.updated_at),
        }

    def evidence(self, actor, ident, image_id):
        row = self.repo.get(ident)
        if actor.role == "MODERATOR" and actor.id != row.claimant_id:
            policy.independent(
                self.cards.reporter_id(row.found_report_id),
                actor.id,
                self.repo.has_claim(row.found_report_id, actor.id),
            )
        else:
            policy.require_owner(row, actor.id)
        image = next((i for i in self.repo.images(ident) if i.id == image_id), None)
        if image is None:
            raise NotFoundError("Không tìm thấy ảnh.", code="IMAGE_NOT_FOUND")
        return {
            "url": self.storage.presign_get(image.r2_key, 300, "private, no-store"),
            "expiresInSeconds": 300,
        }
