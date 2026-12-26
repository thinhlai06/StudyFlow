from sqlalchemy import create_engine
from sqlalchemy.pool import NullPool

from alembic import context
from app.config import Settings


def run_migrations() -> None:
    url = Settings().migration_url()
    if context.is_offline_mode():
        context.configure(url=url, literal_binds=True)
        with context.begin_transaction():
            context.run_migrations()
        return

    engine = create_engine(
        url, poolclass=NullPool, connect_args={"prepare_threshold": None}
    )
    with engine.connect() as connection:
        context.configure(connection=connection)
        with context.begin_transaction():
            context.run_migrations()


run_migrations()
