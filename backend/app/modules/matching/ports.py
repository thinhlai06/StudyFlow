from typing import Protocol
from uuid import UUID


class IMatchingService(Protocol):
    def compute_matches_for_report(self, report_id: UUID) -> None: ...
