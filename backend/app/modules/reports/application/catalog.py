from ..domain.catalog import Category, LocationGraph, Zone, category_affinity


class CampusCatalog:
    def __init__(self, categories: tuple[Category, ...], zones: tuple[Zone, ...]):
        self.categories = categories
        self.zones = zones
        self._categories = {item.code: item for item in categories}
        self._graph = LocationGraph({zone.code: zone.adjacent for zone in zones})

    def get_category(self, code: str) -> Category | None:
        return self._categories.get(code)

    def get_category_affinity(self, c1: str, c2: str) -> float:
        return category_affinity(c1, c2)

    def get_compatible_category_codes(self, code: str) -> list[str]:
        return [c for c in self._categories if category_affinity(code, c) > 0]

    def get_zone_distance(self, z1: str | None, z2: str | None) -> int | None:
        return self._graph.distance(z1, z2)
