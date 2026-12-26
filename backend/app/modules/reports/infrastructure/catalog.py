from sqlalchemy import text
from sqlalchemy.orm import Session

from ..application.catalog import CampusCatalog
from ..domain.catalog import Category, Zone


def load_catalog(session: Session) -> CampusCatalog:
    categories = session.execute(
        text("""
        SELECT code, name, force_blur_found, sort_order
        FROM item_categories ORDER BY sort_order
    """)
    )
    zones = session.execute(
        text("""
        SELECT z.code, z.name, z.sort_order, ARRAY(
            SELECT neighbor.code FROM zone_edges edge
            JOIN campus_zones neighbor ON neighbor.code = edge.to_zone_code
            WHERE edge.from_zone_code = z.code AND edge.hop_distance = 1
            ORDER BY neighbor.sort_order
        )
        FROM campus_zones z ORDER BY z.sort_order
    """)
    )
    return CampusCatalog(
        tuple(Category(*row) for row in categories),
        tuple(Zone(code, name, rank, tuple(adj)) for code, name, rank, adj in zones),
    )
