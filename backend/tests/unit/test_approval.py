from datetime import UTC, datetime, timedelta

import pytest

from app.modules.claims.domain import policy
from app.modules.platform.ports import ConflictError

NOW = datetime(2026, 12, 30, 15, 45, tzinfo=UTC)


@pytest.mark.parametrize("status", ["PENDING", "NEED_MORE_INFO"])
def test_approval_code_and_deadline(status):
    code, expires = policy.approval("UNDER_VERIFICATION", status, NOW)
    assert policy.ALPHABET == "ABCDEFGHJKMNPQRSTUVWXYZ23456789"
    assert len(set(policy.ALPHABET)) == 31
    assert len(code) == 6 and set(code) <= set(policy.ALPHABET)
    assert expires == NOW + timedelta(hours=72)


@pytest.mark.parametrize(
    "found,claim",
    [
        ("OPEN", "PENDING"),
        ("AWAITING_HANDOVER", "PENDING"),
        ("RESOLVED", "NEED_MORE_INFO"),
        ("UNDER_VERIFICATION", "APPROVED"),
        ("UNDER_VERIFICATION", "ON_HOLD"),
        ("UNDER_VERIFICATION", "WITHDRAWN"),
        ("UNDER_VERIFICATION", "REJECTED"),
    ],
)
def test_approval_rejects_inactive_cases(found, claim):
    with pytest.raises(ConflictError):
        policy.approval(found, claim, NOW)
