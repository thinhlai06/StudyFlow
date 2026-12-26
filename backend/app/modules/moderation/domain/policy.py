import re
from datetime import UTC, datetime, timedelta, timezone
from decimal import ROUND_HALF_UP, Decimal

from app.modules.platform.ports import ConflictError, DomainError


def recovery_rate(resolved: int, total: int) -> float:
    if total == 0:
        return 0.0
    percent = Decimal(resolved * 100) / total
    return float(percent.quantize(Decimal("0.1"), rounding=ROUND_HALF_UP))


def decision_reason(value):
    reason = value.strip() if isinstance(value, str) else ""
    if not 10 <= len(reason) <= 1000 or "\x00" in reason:
        raise DomainError("Cần nhập lý do từ 10 đến 1000 ký tự.", code="INVALID_REASON")
    return reason


def require_removable(status):
    if status == "REMOVED":
        raise ConflictError("Tin đã được gỡ.", code="REPORT_REMOVED")


ICT = timezone(timedelta(hours=7))
STAMP = re.compile(r"\n\n--- Bổ sung \((\d{2}/\d{2}/\d{4} \d{2}:\d{2}) ICT\) ---\n")


def instant(value):
    return value.astimezone(UTC).isoformat().replace("+00:00", "Z") if value else None


def overdue(tab, waiting, expires, now):
    if tab == "AWAITING_HANDOVER":
        return expires is not None and now > expires
    if tab == "COMPLETED" or waiting is None:
        return False
    return now > waiting + timedelta(hours=24 if tab == "PENDING_REVIEW" else 48)


def entry(kind, content, at):
    return {
        "kind": kind,
        "actorRole": "MODERATOR" if kind == "QUESTION" else "USER",
        "content": content,
        "createdAt": instant(at),
    }


def history(row, logs):
    # Only trust boundaries recorded when the question was asked. Free text may contain a stamp.
    questions = [
        e
        for e in reversed(logs)
        if e.action == "REQUEST_MORE_INFO" and e.entity_id == row.id
    ]
    proof = row.proof_text
    offsets = [e.metadata.get("proofLength", len(proof)) for e in questions] + [
        len(proof)
    ]
    items = [entry("INITIAL_PROOF", proof[: offsets[0]], row.created_at)]
    for i, question in enumerate(questions):
        items.append(entry("QUESTION", question.reason, question.created_at))
        segment = proof[offsets[i] : offsets[i + 1]]
        match = STAMP.match(segment)
        if match:
            stamp = datetime.strptime(match[1], "%d/%m/%Y %H:%M").replace(tzinfo=ICT)
            items.append(entry("SUPPLEMENT", segment[match.end() :], stamp))
    return items


def alert_for(claimant, matches):
    for pair in matches:
        if (
            pair.confidence_tier == "HIGH"
            and pair.reporter_id != claimant
            and pair.status == "OPEN"
        ):
            return {
                "message": "Một người khác đã báo mất đồ rất giống. Hãy đối chiếu kỹ bằng chứng riêng.",
                "conflictingLostReportId": pair.lost_report_id,
                "conflictingLostCaseCode": pair.case_code,
                "matchScore": pair.total_score,
            }
    return None
