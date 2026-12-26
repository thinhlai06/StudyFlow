from pathlib import Path
from runpy import run_path

from fastapi.testclient import TestClient
from sqlalchemy import text

from app.main import create_app

CATEGORIES = (
    ("ELECTRONICS", "Thiết bị điện tử"),
    ("WALLET_MONEY", "Ví & Tiền mặt"),
    ("DOCUMENTS_CARDS", "Giấy tờ & Thẻ sinh viên"),
    ("KEYS", "Chìa khóa & Thẻ từ"),
    ("BAGS_BACKPACKS", "Ba lô & Túi xách"),
    ("BOOKS_STATIONERY", "Sách vở & Dụng cụ học tập"),
    ("CLOTHING_ACCESSORIES", "Đồ cá nhân & Phụ kiện"),
    ("OTHER", "Đồ vật khác"),
)
ZONES = (
    ("LIBRARY", "Thư viện Trung tâm", [2, 3, 5]),
    ("HALL_A1", "Giảng đường A1", [1, 3, 4, 8]),
    ("HALL_B1", "Giảng đường B1", [1, 2, 4, 5]),
    ("LAB_C", "Khu Phòng Lab C", [2, 3, 7]),
    ("CANTEEN", "Căng tin Trung tâm", [1, 3, 6, 7]),
    ("DORM", "Ký túc xá", [5, 7, 8]),
    ("SPORTS", "Khu Thể thao & Sân tập", [4, 5, 6]),
    ("PARKING_GATE", "Nhà xe & Cổng trường", [2, 6]),
)


def test_eight_categories_three_sensitive(local_settings):
    with TestClient(create_app(local_settings)) as guest:
        response = guest.get("/api/v1/catalog/categories")
        assert response.status_code == 200
        assert response.json() == [
            {"code": code, "name": name, "sortOrder": i, "forceBlurFound": i <= 3}
            for i, (code, name) in enumerate(CATEGORIES, 1)
        ]


def test_zones_and_adjacency(local_settings):
    with TestClient(create_app(local_settings)) as guest:
        response = guest.get("/api/v1/catalog/zones")
        assert response.status_code == 200
        assert response.json() == [
            {
                "code": code,
                "name": name,
                "sortOrder": i,
                "adjacentZoneCodes": [ZONES[n - 1][0] for n in neighbors],
            }
            for i, (code, name, neighbors) in enumerate(ZONES, 1)
        ]


def test_seed_repeated_and_port_matches_database(session):
    migration = Path(__file__).parents[2] / "alembic/versions/0003_catalog.py"
    seed = run_path(str(migration))["seed"]
    seed(session.connection())
    seed(session.connection())
    assert session.scalar(text("SELECT count(*) FROM zone_edges")) == 26
    from app.modules.reports.infrastructure.catalog import load_catalog

    catalog = load_catalog(session)
    assert catalog.get_category("KEYS").force_blur_found is False
    assert catalog.get_category("MISSING") is None
    assert catalog.get_compatible_category_codes("DOCUMENTS_CARDS") == [
        "WALLET_MONEY",
        "DOCUMENTS_CARDS",
        "OTHER",
    ]
    assert catalog.get_compatible_category_codes("OTHER") == [c[0] for c in CATEGORIES]
    assert catalog.get_zone_distance("LIBRARY", "LIBRARY") == 0
    assert catalog.get_zone_distance("CANTEEN", "DORM") == 1
    assert catalog.get_zone_distance("DORM", "LIBRARY") == 2
    assert catalog.get_zone_distance(None, "DORM") is None
    assert catalog.get_category_affinity("KEYS", "OTHER") == 0.3
