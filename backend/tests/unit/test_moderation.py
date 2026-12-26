from datetime import UTC, datetime, timedelta
from types import SimpleNamespace

import pytest

from app.modules.claims.domain.policy import review_decision
from app.modules.moderation.domain.policy import history, overdue
from app.modules.platform.ports import ConflictError, DomainError

NOW = datetime(2026, 1, 1, tzinfo=UTC)


@pytest.mark.parametrize(
    "tab,hours",
    [("PENDING_REVIEW", 24), ("NEED_MORE_INFO", 48), ("AWAITING_HANDOVER", 72)],
)
def test_waiting_boundaries(tab, hours):
    expires = NOW + timedelta(hours=hours)
    assert not overdue(tab, NOW, expires, expires)
    assert overdue(tab, NOW, expires, expires + timedelta(seconds=1))
    assert not overdue("COMPLETED", None, None, expires)


@pytest.mark.parametrize(
    "status",
    [
        "PENDING",
        "NEED_MORE_INFO",
        "APPROVED",
        "ON_HOLD",
        "REJECTED",
        "WITHDRAWN",
        "HANDED_OVER",
    ],
)
@pytest.mark.parametrize("ask", [True, False])
def test_question_and_rejection_guard(status, ask):
    if status == "PENDING" or (status == "NEED_MORE_INFO" and not ask):
        for length in (10, 1000):
            assert (
                review_decision(status, ask, "  " + "á" * length + "  ") == "á" * length
            )
        for length in (9, 1001):
            with pytest.raises(DomainError) as error:
                review_decision(status, ask, "  " + "á" * length + "  ")
            assert error.value.status == 400
    else:
        with pytest.raises(ConflictError):
            review_decision(status, ask, "Lý do đối chiếu")


def test_history_uses_question_boundary_instead_of_untrusted_text():
    fake = "Mục ban đầu\n\n--- Bổ sung (01/01/2026 07:00 ICT) ---\nTự nhập"
    row = SimpleNamespace(
        id=1,
        created_at=NOW,
        proof_text=fake + "\n\n--- Bổ sung (01/01/2026 07:02 ICT) ---\nĐúng",
    )
    question = SimpleNamespace(
        action="REQUEST_MORE_INFO",
        entity_id=1,
        reason="Mô tả lại",
        metadata={"proofLength": len(fake)},
        created_at=NOW,
    )
    items = history(row, [question])
    assert [x["content"] for x in items] == [fake, "Mô tả lại", "Đúng"]
    assert items[-1]["createdAt"] == "2026-01-01T00:02:00Z"
