import base64
import binascii
import hmac
import json
import re
import secrets
from pathlib import Path
from tempfile import NamedTemporaryFile

from ..errors import ForbiddenError
from ..ports import IClock


def validate_key(key: str) -> None:
    if len(key) > 255 or not all(
        re.fullmatch(r"[A-Za-z0-9_-][A-Za-z0-9_.-]*", part) and not part.endswith(".")
        for part in key.split("/")
    ):
        raise ValueError("Invalid storage key")


class LocalDiskStorage:
    def __init__(self, root: Path, clock: IClock):
        self.root = root
        self.clock = clock
        self._signing_key = secrets.token_bytes(32)

    def check_ready(self) -> None:
        self.root.mkdir(parents=True, exist_ok=True)
        with NamedTemporaryFile(dir=self.root):
            pass

    def _path(self, key: str) -> Path:
        validate_key(key)
        path = (self.root / key).resolve()
        if not path.is_relative_to(self.root.resolve()):
            raise ValueError("Invalid storage path")
        return path

    def put_bytes(self, key: str, data: bytes, content_type: str) -> None:
        if content_type != "image/webp":
            raise ValueError("Expected a processed WebP image")
        path = self._path(key)
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_bytes(data)

    def delete_objects(self, keys: list[str]) -> None:
        for key in keys:
            self._path(key).unlink(missing_ok=True)

    def _signature(self, body: str) -> str:
        return hmac.digest(self._signing_key, body.encode("ascii"), "sha256").hex()

    def presign_get(self, key: str, expires_seconds: int, cache_control: str) -> str:
        self._path(key)
        exp = int(self.clock.now_utc().timestamp()) + expires_seconds
        data = json.dumps({"key": key, "exp": exp, "cache": cache_control}).encode()
        body = base64.urlsafe_b64encode(data).decode("ascii")
        return f"/api/v1/local-storage/{body}.{self._signature(body)}"

    def resolve_token(self, token: str) -> tuple[Path, str]:
        try:
            body, signature = token.split(".")
            if not signature.isascii() or not hmac.compare_digest(
                self._signature(body), signature
            ):
                raise ValueError
            payload = json.loads(base64.urlsafe_b64decode(body))
            if self.clock.now_utc().timestamp() >= payload["exp"]:
                raise ValueError
            return self._path(payload["key"]), payload["cache"]
        except (ValueError, binascii.Error) as error:
            raise ForbiddenError(
                "Liên kết ảnh không hợp lệ hoặc đã hết hạn.", code="IMAGE_LINK_INVALID"
            ) from error


class R2FileStorage:
    def __init__(self, client, bucket: str):
        self.client = client
        self.bucket = bucket

    def put_bytes(self, key: str, data: bytes, content_type: str) -> None:
        validate_key(key)
        self.client.put_object(
            Bucket=self.bucket, Key=key, Body=data, ContentType=content_type
        )

    def delete_objects(self, keys: list[str]) -> None:
        for key in keys:
            validate_key(key)
        for start in range(0, len(keys), 1000):
            batch = [{"Key": key} for key in keys[start : start + 1000]]
            result = self.client.delete_objects(
                Bucket=self.bucket, Delete={"Objects": batch}
            )
            if result.get("Errors"):
                raise OSError("Object deletion incomplete")

    def presign_get(self, key: str, expires_seconds: int, cache_control: str) -> str:
        validate_key(key)
        return self.client.generate_presigned_url(
            "get_object",
            Params={
                "Bucket": self.bucket,
                "Key": key,
                "ResponseCacheControl": cache_control,
            },
            ExpiresIn=expires_seconds,
        )
