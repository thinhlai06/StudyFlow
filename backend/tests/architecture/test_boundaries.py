import ast
from importlib.util import resolve_name
from pathlib import Path

import pytest

TIERS = {
    "platform": 0,
    "auth": 1,
    "notifications": 1,
    "reports": 2,
    "matching": 3,
    "claims": 3,
    "moderation": 4,
}
FRAMEWORKS = {
    "fastapi",
    "starlette",
    "sqlalchemy",
    "psycopg",
    "boto3",
    "botocore",
    "pydantic",
    "pydantic_settings",
    "alembic",
}


def imports(tree, package):
    for node in ast.walk(tree):
        # Dynamic module loading makes the dependency graph unverifiable.
        if isinstance(node, ast.Call):
            func = node.func
            if (
                isinstance(func, ast.Name)
                and func.id in {"__import__", "import_module"}
            ) or (
                isinstance(func, ast.Attribute)
                and func.attr in {"__import__", "import_module"}
            ):
                yield node.lineno, "importlib.import_module", None
        if isinstance(node, ast.Import):
            for name in node.names:
                yield node.lineno, name.name, None
        if isinstance(node, ast.ImportFrom):
            base = resolve_name("." * node.level + (node.module or ""), package)
            for name in node.names:
                yield node.lineno, base, name.name


def allowed(owner, layer, base, name):
    target = base + "." + name if name else base
    if target.split(".")[0] == "backend" or target in {
        "importlib.import_module",
        "builtins.__import__",
        "importlib.*",
    }:
        return False
    if layer in {"domain", "application"} and target.split(".")[0] in FRAMEWORKS:
        return False
    if not target.startswith("app."):
        return target != "app"
    if not target.startswith("app.modules."):
        return False
    module, _, subpath = target.removeprefix("app.modules.").partition(".")
    if module == owner:
        if layer in {"domain", "application"}:
            return subpath.split(".")[0] in {
                layer,
                "domain",
                "ports",
                "errors",
                "events",
            }
        return True
    if base != f"app.modules.{module}.ports" or name == "*":
        return False
    if (owner, module) == ("notifications", "auth"):
        return name == "IUserLookup"
    return module in TIERS and TIERS[module] < TIERS[owner]


def violations(path, source):
    if "/" not in path:
        return [path] if list(imports(ast.parse(source), "app.modules")) else []
    owner, layer, *_ = path.split("/")
    package = "app.modules." + path.rsplit("/", 1)[0].replace("/", ".")
    return [
        f"{path}:{line}: {base} {name or ''}"
        for line, base, name in imports(ast.parse(source), package)
        if not allowed(owner, layer, base, name)
    ]


@pytest.mark.parametrize(
    ("path", "statement"),
    [
        ("reports/domain/model.py", "import sqlalchemy.orm"),
        ("reports/domain/model.py", "from pydantic import BaseModel"),
        ("reports/ports.py", "from backend.app.modules.matching.ports import Scorer"),
        ("reports/ports.py", "from backend import app"),
        ("reports/ports.py", "import_module('app.modules.matching.ports')"),
        ("reports/ports.py", "import importlib as lib\nlib.import_module(module)"),
        (
            "reports/ports.py",
            "from importlib import import_module as load\nload(module)",
        ),
        ("reports/ports.py", "__import__('app.modules.claims')"),
        ("reports/domain/model.py", "from ..infrastructure import orm"),
        (
            "reports/application/create.py",
            "from app.modules.reports import infrastructure",
        ),
        (
            "reports/application/create.py",
            "from app.modules.matching.ports import Scorer",
        ),
        ("reports/application/create.py", "from ...platform.domain import text_norm"),
        ("notifications/application/send.py", "from ...auth import infrastructure"),
        ("notifications/application/send.py", "from ...auth.ports import ICurrentUser"),
        ("auth/ports.py", "import app.modules.notifications.ports"),
        ("claims/ports.py", "from app.modules import matching"),
        ("matching/ports.py", "from ..claims.ports import Claim"),
        ("platform/ports.py", "from ..auth import ports"),
        ("auth/ports.py", "from app.modules.moderation import ports"),
        ("auth/domain/user.py", "from app import composition_root"),
        ("auth/domain/user.py", "from app.modules.platform import domain"),
    ],
)
def test_rejected_imports(path, statement):
    assert violations(path, statement)


@pytest.mark.parametrize(
    ("path", "statement"),
    [
        ("notifications/application/send.py", "from ...auth.ports import IUserLookup"),
        (
            "matching/application/search.py",
            "from app.modules.auth.ports import IUserLookup",
        ),
        ("moderation/ports.py", "import app.modules.claims.ports as claims"),
        ("auth/domain/user.py", "from ..domain import user"),
        ("reports/domain/user.py", "from ...platform.ports import IClock"),
    ],
)
def test_allowed_imports(path, statement):
    assert not violations(path, statement)


def test_module_boundaries():
    root = Path(__file__).resolve().parents[2] / "app/modules"
    failures = [
        error
        for source in root.rglob("*.py")
        for error in violations(
            source.relative_to(root).as_posix(), source.read_text("utf8")
        )
    ]
    assert not failures, "\n".join(failures)
