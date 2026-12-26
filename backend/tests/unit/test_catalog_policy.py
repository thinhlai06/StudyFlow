from itertools import product


def test_all_campus_distances_and_unknown_zones():
    from app.modules.reports.domain.catalog import LocationGraph

    neighbors = ("124", "0237", "0134", "126", "0256", "467", "345", "15")
    graph = LocationGraph({str(i): tuple(row) for i, row in enumerate(neighbors)})
    expected = (
        "01121222",
        "10112221",
        "11011222",
        "21102212",
        "12120112",
        "22221011",
        "22211102",
        "21222120",
    )
    for a, b in product(range(8), repeat=2):
        assert graph.distance(str(a), str(b)) == int(expected[a][b])
    assert graph.distance(None, "0") is None
    assert graph.distance("1", None) is None
    assert graph.distance(None, None) is None


def test_shortest_three_step_path():
    from app.modules.reports.domain.catalog import LocationGraph

    graph = LocationGraph({"a": ("b",), "b": ("a", "c"), "c": ("b", "d"), "d": ("c",)})
    assert graph.distance("a", "d") == graph.distance("d", "a") == 3


def test_category_affinity_matrix():
    from app.modules.reports.domain.catalog import category_affinity

    codes = (
        "ELECTRONICS",
        "WALLET_MONEY",
        "DOCUMENTS_CARDS",
        "KEYS",
        "BAGS_BACKPACKS",
        "BOOKS_STATIONERY",
        "CLOTHING_ACCESSORIES",
        "OTHER",
    )
    tenths = (
        [10, 0, 0, 0, 0, 0, 0, 3],
        [0, 10, 5, 0, 0, 0, 0, 3],
        [0, 5, 10, 0, 0, 0, 0, 3],
        [0, 0, 0, 10, 0, 0, 0, 3],
        [0, 0, 0, 0, 10, 0, 0, 3],
        [0, 0, 0, 0, 0, 10, 0, 3],
        [0, 0, 0, 0, 0, 0, 10, 3],
        [3, 3, 3, 3, 3, 3, 3, 10],
    )
    for a, b in product(range(8), repeat=2):
        assert category_affinity(codes[a], codes[b]) == tenths[a][b] / 10
