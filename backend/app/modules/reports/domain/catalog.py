from collections import deque
from dataclasses import dataclass


@dataclass(frozen=True)
class Category:
    code: str
    name: str
    force_blur_found: bool
    sort_order: int


@dataclass(frozen=True)
class Zone:
    code: str
    name: str
    sort_order: int
    adjacent: tuple[str, ...]


def category_affinity(c1: str, c2: str) -> float:
    if c1 == c2:
        return 1.0
    if {c1, c2} == {"WALLET_MONEY", "DOCUMENTS_CARDS"}:
        return 0.5
    return 0.3 if "OTHER" in (c1, c2) else 0.0


class LocationGraph:
    def __init__(self, neighbors: dict[str, tuple[str, ...]]):
        self._hops: dict[tuple[str, str], int] = {}
        for start in neighbors:
            self._hops[start, start] = 0
            pending = deque([start])
            while pending:
                zone = pending.popleft()
                for target in neighbors[zone]:
                    if (start, target) not in self._hops:
                        self._hops[start, target] = self._hops[start, zone] + 1
                        pending.append(target)

    def distance(self, z1: str | None, z2: str | None) -> int | None:
        if z1 is None or z2 is None:
            return None
        return self._hops[z1, z2]
