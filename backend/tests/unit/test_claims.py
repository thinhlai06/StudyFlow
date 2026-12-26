from datetime import UTC, datetime

import pytest

from app.modules.claims.domain import policy
from app.modules.platform.ports import DomainError


@pytest.mark.parametrize(
    "length,extra,valid",
    [
        (14, False, False),
        (15, False, True),
        (2000, False, True),
        (2001, False, False),
        (9, True, False),
        (10, True, True),
        (2001, True, False),
    ],
)
def test_proof_limits(length, extra, valid):
    proof = "đ" * length
    if valid:
        assert policy.validate(" " + proof + " ", 2, extra) == proof
    else:
        with pytest.raises(DomainError) as error:
            policy.validate(proof, 0, extra)
        assert error.value.status == 400


def test_accumulated_count_and_vietnam_date_rollover():
    with pytest.raises(DomainError):
        policy.validate("Thông tin thêm", 3, True)
    assert (
        policy.append_proof(
            "Cũ", "Ảnh lúc mua", datetime(2026, 4, 30, 17, 2, tzinfo=UTC)
        )
        == "Cũ\n\n--- Bổ sung (01/05/2026 00:02 ICT) ---\nẢnh lúc mua"
    )


@pytest.mark.parametrize(
    "kind,status,owner,code",
    [
        ("LOST", "OPEN", 2, 400),
        ("FOUND", "OPEN", 1, 403),
        ("FOUND", "REMOVED", 2, 404),
        ("FOUND", "CLOSED", 2, 404),
        ("FOUND", "RESOLVED", 2, 409),
        ("FOUND", "AWAITING_HANDOVER", 2, 409),
    ],
)
def test_invalid_target(kind, status, owner, code):
    with pytest.raises(DomainError) as error:
        policy.check_target(
            1, {"type": kind, "status": status, "reporter_id": owner}, None
        )
    assert error.value.status == code


def test_withdraw_only_reopens_last_under_review():
    assert policy.reopen("UNDER_VERIFICATION", False)
    assert not policy.reopen("UNDER_VERIFICATION", True)
    assert not policy.reopen("AWAITING_HANDOVER", False)
