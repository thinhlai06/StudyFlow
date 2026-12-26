import logging
from uuid import uuid4

import pytest

from app.modules.platform.ports import ForbiddenError, NotFoundError


def test_sender_does_not_log_recipient_or_content(caplog):
    from app.modules.notifications.infrastructure.repository import LogEmailSender

    with caplog.at_level(logging.INFO):
        LogEmailSender().send("person@example.test", "private title", "private content")
    assert len(caplog.records) == 1
    assert "person" not in caplog.text and "private" not in caplog.text


def test_missing_and_foreign_notification_are_distinct():
    from app.modules.notifications.domain.policy import require_owner

    actor = uuid4()
    require_owner(actor, actor)
    with pytest.raises(NotFoundError):
        require_owner(None, actor)
    with pytest.raises(ForbiddenError):
        require_owner(uuid4(), actor)
