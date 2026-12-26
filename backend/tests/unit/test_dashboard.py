import pytest

from app.modules.moderation.domain import policy


@pytest.mark.parametrize(
    "resolved,total,expected", [(0, 0, 0.0), (1, 16, 6.3), (2, 3, 66.7)]
)
def test_rate(resolved, total, expected):
    assert policy.recovery_rate(resolved, total) == expected
