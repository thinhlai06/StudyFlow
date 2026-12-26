import hmac
from datetime import UTC, datetime, timedelta
from types import SimpleNamespace
from unittest.mock import patch

import pytest

from app.modules.claims.domain.handover import check_confirmation, matches
from app.modules.platform.ports import DomainError

NOW = datetime(2026, 12, 20, 10, tzinfo=UTC)


def test_confirmation_uses_constant_time_comparison_after_normalization():
    with patch("hmac.compare_digest", wraps=hmac.compare_digest) as compare:
        assert matches("k7m - 49p", "K7M49P")
        compare.assert_called_once_with("K7M49P", "K7M49P")
    for value in ("", None, 234567, "ＡBCDEF", "ß2345", "ſ23456", []):
        assert not matches(value, "S23456")
    assert not matches("", None)


@pytest.mark.parametrize(
    "actor,role,status,attempts,late,card,error",
    [
        (1, "MODERATOR", "PENDING", 5, 1, True, 403),
        (2, "USER", "APPROVED", 0, 0, True, 403),
        (3, "MODERATOR", "HANDED_OVER", 5, 1, False, 409),
        (3, "MODERATOR", "APPROVED", 5, 1, False, 423),
        (3, "MODERATOR", "APPROVED", 4, 1, False, 409),
        (3, "MODERATOR", "APPROVED", 4, 0, "true", 400),
        (3, "MODERATOR", "APPROVED", 4, 0, 1, 400),
        (3, "MODERATOR", "APPROVED", 4, 0, True, None),
    ],
)
def test_confirmation_precedence_and_exact_deadline(
    actor, role, status, attempts, late, card, error
):
    claim = SimpleNamespace(
        claimant_id=1,
        status=status,
        handover_attempts=attempts,
        handover_expires_at=NOW,
    )
    found = SimpleNamespace(
        reporter_id=2, handover_mode="DROPPED_AT_DESK", status="AWAITING_HANDOVER"
    )
    args = (
        SimpleNamespace(id=actor, role=role),
        found,
        claim,
        NOW + timedelta(microseconds=late),
        card,
    )
    if error:
        with pytest.raises(DomainError) as exc:
            check_confirmation(*args)
        assert exc.value.status == error
    else:
        check_confirmation(*args)
