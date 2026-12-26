from uuid import uuid4

import pytest
from sqlalchemy import text
from sqlalchemy.exc import DBAPIError, IntegrityError


def test_platform_migration(session):
    assert session.scalar(text("SELECT similarity('Đỏ', 'Đỏ')")) == 1
    assert session.scalar(text("SELECT to_regclass('audit_logs')")) == "audit_logs"
    assert (
        session.scalar(text("SELECT to_regclass('storage_cleanup_queue')"))
        == "storage_cleanup_queue"
    )


def test_audit_is_scoped_and_only_persists_on_explicit_commit(session):
    from app.modules.platform.infrastructure.database import (
        AuditRepo,
        SqlAlchemyUnitOfWork,
        SystemClock,
    )

    logs = AuditRepo(session, SystemClock())
    report_id = uuid4()
    actor = uuid4()
    session.execute(
        text("""
        INSERT INTO users (id, email, full_name, password_hash, role, created_at, updated_at)
        VALUES (:id, :email, 'Moderator', 'disabled', 'MODERATOR', now(), now())
    """),
        {"id": actor, "email": f"{actor}@audit.test"},
    )
    session.execute(
        text("""
        INSERT INTO reports(id,case_code,reporter_id,type,status,category_code,title,
            occurred_at,created_at,updated_at)
        VALUES (:id,:code,:user,'LOST','OPEN','KEYS','Chìa khóa',now(),now(),now())
        """),
        {"id": report_id, "code": f"LST-{report_id.hex[:12]}", "user": actor},
    )
    session.commit()
    args = (
        actor,
        "MODERATOR",
        "REJECT_CLAIM",
        "CLAIM",
        uuid4(),
        report_id,
        None,
        {"v": 1},
    )
    with SqlAlchemyUnitOfWork(session):
        logs.record(*args)
    assert logs.count_by_report(report_id) == 0
    with SqlAlchemyUnitOfWork(session) as work:
        logs.record(*args)
        work.flush()
        work.commit()
    assert logs.count_by_report(report_id) == 1
    assert logs.list_by_report(uuid4()) == []
    (entry,) = logs.list_by_report(report_id)
    assert (entry.action, entry.metadata, entry.report_id) == (
        "REJECT_CLAIM",
        {"v": 1},
        report_id,
    )
    assert entry.created_at.utcoffset().total_seconds() == 0
    for statement in (
        "UPDATE audit_logs SET reason='edited'",
        "DELETE FROM audit_logs",
        "TRUNCATE audit_logs",
    ):
        with pytest.raises(DBAPIError, match="append-only"), session.begin_nested():
            session.execute(text(statement))
    assert logs.count_by_report(report_id) == 1


@pytest.mark.parametrize(
    "role,action,entity",
    [
        ("USER", "REMOVE_REPORT", "REPORT"),
        ("SYSTEM", "INVALID", "CLAIM"),
        ("SYSTEM", "REMOVE_REPORT", "INVALID"),
        ("INVALID", "REMOVE_REPORT", "REPORT"),
    ],
)
def test_invalid_audit_entries_rejected(session, role, action, entity):
    from app.modules.platform.infrastructure.database import AuditRepo, SystemClock

    with pytest.raises(IntegrityError), session.begin_nested():
        AuditRepo(session, SystemClock()).record(
            None, role, action, entity, uuid4(), None, None, {}
        )
