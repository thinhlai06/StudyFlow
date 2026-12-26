import re
import unicodedata


def normalize_vietnamese_ascii(text: str) -> str:
    lowered = unicodedata.normalize("NFC", text).lower().replace("đ", "d")
    return "".join(
        c
        for c in unicodedata.normalize("NFD", lowered)
        if unicodedata.category(c) != "Mn"
    )


def tokenize_vietnamese(text: str) -> list[str]:
    return re.findall(r"[^\W_]+", unicodedata.normalize("NFC", text).lower())
