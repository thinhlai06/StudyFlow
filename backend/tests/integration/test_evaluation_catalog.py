from sqlalchemy import text

from evaluation.validation import CATEGORIES, NEIGHBORS, ZONES


def test_offline_evaluation_snapshot_tracks_seed(session):
    assert set(session.scalars(text("SELECT code FROM item_categories"))) == set(
        CATEGORIES
    )
    assert (
        dict(session.execute(text("SELECT code,name FROM campus_zones")).all()) == ZONES
    )
    assert set(
        session.execute(
            text("SELECT from_zone_code,to_zone_code FROM zone_edges")
        ).tuples()
    ) == {
        (source, target)
        for source, neighbors in NEIGHBORS.items()
        for target in neighbors
    }
