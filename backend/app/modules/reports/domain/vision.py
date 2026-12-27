"""Closed vocabulary for a single public object's visual attributes."""

from dataclasses import dataclass

PUBLIC_CATEGORIES = frozenset(
    {"KEYS", "BAGS_BACKPACKS", "BOOKS_STATIONERY", "CLOTHING_ACCESSORIES", "OTHER"}
)

VOCABULARY = {
    "kind": ["bag", "backpack", "book", "notebook", "pen", "pencil", "case", "keys", "keychain", "bottle", "cup", "bowl", "plate", "vase", "container", "box", "toy", "plush", "ball", "hat", "shoes", "shirt", "jacket", "glasses", "umbrella", "tool", "jewelry"],
    "color": ["black", "white", "grey", "brown", "beige", "red", "orange", "yellow", "green", "blue", "purple", "pink", "multicolor", "transparent"],
    "material": ["plastic", "metal", "glass", "rubber", "wood", "paper", "ceramic", "fabric", "leather", "plush"],
    "pattern": ["plain", "striped", "checked", "dotted", "floral", "printed", "textured"],
}


@dataclass(frozen=True)
class VisionAttributes:
    kind: str
    color: str
    material: str
    pattern: str

    def __post_init__(self):
        for field, allowed in VOCABULARY.items():
            value = getattr(self, field)
            if value != "unknown" and value not in allowed:
                raise ValueError("Unexpected visual attribute")
