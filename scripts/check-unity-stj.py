#!/usr/bin/env python3
"""Fail if Unity would compile a second System.Text.Json serializer.

Unity 6000.6 ships System.Text.Json 8 and injects its source generator into
every assembly. The committed Generated/*.g.cs files stay in the package for
dotnet, wrapped so Unity skips them. The package must not also vendor a
System.Text.Json DLL, or that copy collides with the editor BCL.
"""

from __future__ import annotations

import sys
from pathlib import Path

GUARD_START = "#if !UNITY_5_3_OR_NEWER\n"
GUARD_END = "#endif\n"
STJ_DLLS = {
    "system.text.json.dll",
    "system.text.json.sourcegeneration.dll",
    "system.text.encodings.web.dll",
    "microsoft.bcl.asyncinterfaces.dll",
}
SKIP_DIRS = frozenset({"bin", "obj"})


def _skip(path: Path, root: Path) -> bool:
    for part in path.relative_to(root).parts:
        if part in SKIP_DIRS or part.endswith("~"):
            return True
    return False


def main() -> int:
    root = Path(__file__).resolve().parents[1]
    package = root / "Yggdrasil"
    generated = package / "Runtime/Protocol/Generated"
    problems: list[str] = []

    files = sorted(generated.glob("*.g.cs")) if generated.is_dir() else []
    if not files:
        problems.append(f"no generated serializer sources in {generated.relative_to(root)}")
    for path in files:
        text = path.read_bytes().decode("utf-8-sig").replace("\r\n", "\n").replace("\r", "\n")
        if not text.endswith("\n"):
            text += "\n"
        if not text.startswith(GUARD_START) or not text.endswith(GUARD_END):
            problems.append(f"missing Unity guard: {path.relative_to(root)}")

    if package.is_dir():
        for path in sorted(package.rglob("*.dll")):
            if not path.is_file() or _skip(path, package):
                continue
            if path.name.lower() in STJ_DLLS or "system.text.json" in path.name.lower():
                problems.append(f"vendored System.Text.Json dll: {path.relative_to(package)}")

    if problems:
        print("Unity System.Text.Json package check failed:", file=sys.stderr)
        for problem in problems:
            print(f"  {problem}", file=sys.stderr)
        return 1
    print(f"{len(files)} generated files are guarded, and {package.name}/ vendors no System.Text.Json dll.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
