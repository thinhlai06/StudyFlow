import pytest

from app.modules.claims.domain import policy as claims
from app.modules.moderation.domain import policy
from app.modules.platform.ports import ConflictError, DomainError


def test_revoke_only_current_approval():
    for report, claim in [
        ("OPEN", "APPROVED"),
        ("AWAITING_HANDOVER", "ON_HOLD"),
        ("RESOLVED", "HANDED_OVER"),
    ]:
        with pytest.raises(ConflictError):
            claims.require_approval(report, claim)


def test_removal_rejects_repeat_but_accepts_closed_reports():
    with pytest.raises(ConflictError):
        policy.require_removable("REMOVED")
    for state in (
        "CLOSED",
        "RESOLVED",
        "UNDER_VERIFICATION",
        "OPEN",
        "AWAITING_HANDOVER",
    ):
        policy.require_removable(state)


def test_moderation_reasons_are_bounded_after_trimming():
    for reason in (" 123456789  ", "x" * 1001, None, [], "x" * 15 + "\x00"):
        with pytest.raises(DomainError):
            policy.decision_reason(reason)
    for size in (10, 1000):
        assert policy.decision_reason(" " + "x" * size + " ") == "x" * size
