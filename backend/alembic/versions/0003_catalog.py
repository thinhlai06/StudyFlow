"""Install the campus catalog and its bidirectional walking graph."""

from sqlalchemy import text

from alembic import op

revision = "0003_catalog"
down_revision = "0002_auth"


def seed(connection):
    connection.execute(
        text("""
        INSERT INTO item_categories (code, name, force_blur_found, sort_order) VALUES
          ('ELECTRONICS', 'Thiết bị điện tử', true, 1),
          ('WALLET_MONEY', 'Ví & Tiền mặt', true, 2),
          ('DOCUMENTS_CARDS', 'Giấy tờ & Thẻ sinh viên', true, 3),
          ('KEYS', 'Chìa khóa & Thẻ từ', false, 4),
          ('BAGS_BACKPACKS', 'Ba lô & Túi xách', false, 5),
          ('BOOKS_STATIONERY', 'Sách vở & Dụng cụ học tập', false, 6),
          ('CLOTHING_ACCESSORIES', 'Đồ cá nhân & Phụ kiện', false, 7),
          ('OTHER', 'Đồ vật khác', false, 8)
        ON CONFLICT DO NOTHING
    """)
    )
    connection.execute(
        text("""
        INSERT INTO campus_zones (code, name, sort_order) VALUES
          ('LIBRARY', 'Thư viện Trung tâm', 1),
          ('HALL_A1', 'Giảng đường A1', 2),
          ('HALL_B1', 'Giảng đường B1', 3),
          ('LAB_C', 'Khu Phòng Lab C', 4),
          ('CANTEEN', 'Căng tin Trung tâm', 5),
          ('DORM', 'Ký túc xá', 6),
          ('SPORTS', 'Khu Thể thao & Sân tập', 7),
          ('PARKING_GATE', 'Nhà xe & Cổng trường', 8)
        ON CONFLICT DO NOTHING
    """)
    )
    connection.execute(
        text("""
        WITH links (a,b) AS (VALUES
          ('LIBRARY','HALL_A1'), ('LIBRARY','HALL_B1'), ('LIBRARY','CANTEEN'),
          ('HALL_A1','HALL_B1'), ('HALL_A1','LAB_C'), ('HALL_A1','PARKING_GATE'),
          ('HALL_B1','LAB_C'), ('HALL_B1','CANTEEN'), ('LAB_C','SPORTS'),
          ('CANTEEN','DORM'), ('CANTEEN','SPORTS'), ('DORM','SPORTS'),
          ('DORM','PARKING_GATE')
        )
        INSERT INTO zone_edges (from_zone_code, to_zone_code, hop_distance)
        SELECT a,b,1 FROM links UNION ALL SELECT b,a,1 FROM links
        ON CONFLICT DO NOTHING
    """)
    )


def upgrade():
    op.execute("""
        CREATE TABLE item_categories (
            code VARCHAR(40) PRIMARY KEY,
            name VARCHAR(100) NOT NULL,
            force_blur_found BOOLEAN NOT NULL,
            sort_order INT NOT NULL
        )
    """)
    op.execute("""
        CREATE TABLE campus_zones (
            code VARCHAR(40) PRIMARY KEY,
            name VARCHAR(120) NOT NULL,
            sort_order INT NOT NULL
        )
    """)
    op.execute("""
        CREATE TABLE zone_edges (
            from_zone_code VARCHAR(40) REFERENCES campus_zones(code) ON DELETE CASCADE,
            to_zone_code VARCHAR(40) REFERENCES campus_zones(code) ON DELETE CASCADE,
            hop_distance INT NOT NULL CHECK (hop_distance >= 1),
            PRIMARY KEY (from_zone_code, to_zone_code),
            CHECK (from_zone_code <> to_zone_code)
        )
    """)
    seed(op.get_bind())


def downgrade():
    op.drop_table("zone_edges")
    op.drop_table("campus_zones")
    op.drop_table("item_categories")
