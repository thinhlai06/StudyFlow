from sqlalchemy.exc import SQLAlchemyError

from app.composition_root import seed_accounts
from app.config import Settings
from app.modules.platform.ports import DomainError


def seed(settings: Settings) -> None:
    seed_accounts(settings)


if __name__ == "__main__":
    try:
        seed(Settings())
    except (ValueError, SQLAlchemyError, DomainError):
        raise SystemExit(
            "Could not seed accounts. Check the local database and seed configuration."
        ) from None
