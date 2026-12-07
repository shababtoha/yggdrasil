#!/usr/bin/env python3
"""Fail if the Unity package ships a Roslyn analyzer.

Unity compiles Yggdrasil/Runtime/Protocol/Generated itself. A second
System.Text.Json source generator (an analyzer DLL, or a plugin .meta
labelled RoslynAnalyzer) emits the same partials and the player fails
with CS0102, CS0111, and CS8646.
"""

from __future__ import annotations

import json
import struct
import sys
from pathlib import Path

ANALYZER_ASSEMBLIES = frozenset(
    {
        "Microsoft.CodeAnalysis",
        "Microsoft.CodeAnalysis.CSharp",
    }
)

SKIP_DIRS = frozenset({"bin", "obj"})


def _rva_to_offset(sections: list[tuple[int, int, int, int]], rva: int) -> int:
    for va, vsize, rawptr, rawsize in sections:
        span = max(vsize, rawsize)
        if va <= rva < va + span:
            return rawptr + (rva - va)
    raise ValueError(f"RVA {rva:#x} is not in a section")


def _coded_size(row_counts: list[int], tables: tuple[int, ...], tag_bits: int) -> int:
    largest = 0
    for table in tables:
        if table < len(row_counts) and row_counts[table] > largest:
            largest = row_counts[table]
    return 2 if largest < (1 << (16 - tag_bits)) else 4


def _index_size(row_counts: list[int], table: int) -> int:
    count = row_counts[table] if table < len(row_counts) else 0
    return 4 if count > 65535 else 2


def assembly_references(path: Path) -> list[str]:
    """Return AssemblyRef names from a managed DLL. Empty if the file is not managed."""
    data = path.read_bytes()
    if len(data) < 0x40 or data[:2] != b"MZ":
        raise ValueError("not a PE")
    e_lfanew = struct.unpack_from("<I", data, 0x3C)[0]
    if data[e_lfanew : e_lfanew + 4] != b"PE\0\0":
        raise ValueError("not a PE")
    coff = e_lfanew + 4
    _, nsections, _, _, _, optsize, _ = struct.unpack_from("<HHIIIHH", data, coff)
    opt = coff + 20
    magic = struct.unpack_from("<H", data, opt)[0]
    if magic == 0x10B:
        number_of_rva = struct.unpack_from("<I", data, opt + 92)[0]
        dd = opt + 96
    elif magic == 0x20B:
        number_of_rva = struct.unpack_from("<I", data, opt + 108)[0]
        dd = opt + 112
    else:
        raise ValueError(f"unknown optional header {magic:#x}")
    if number_of_rva <= 14:
        return []
    cli_rva, cli_size = struct.unpack_from("<II", data, dd + 14 * 8)
    if cli_rva == 0 or cli_size == 0:
        return []

    sections: list[tuple[int, int, int, int]] = []
    sec_off = opt + optsize
    for index in range(nsections):
        off = sec_off + index * 40
        _, vsize, va, rawsize, rawptr = struct.unpack_from("<8sIIII", data, off)
        sections.append((va, vsize, rawptr, rawsize))

    cli = _rva_to_offset(sections, cli_rva)
    meta_rva, _meta_size = struct.unpack_from("<II", data, cli + 8)
    meta = _rva_to_offset(sections, meta_rva)
    if data[meta : meta + 4] != b"BSJB":
        raise ValueError("CLI metadata is missing")
    ver_len = struct.unpack_from("<I", data, meta + 12)[0]
    stream_base = meta + 16 + ver_len
    stream_count = struct.unpack_from("<H", data, stream_base + 2)[0]
    pos = stream_base + 4
    streams: dict[str, int] = {}
    for _ in range(stream_count):
        s_off, _s_size = struct.unpack_from("<II", data, pos)
        pos += 8
        end = data.index(b"\0", pos)
        name = data[pos:end].decode("ascii")
        rel = (end + 1 - meta + 3) & ~3
        pos = meta + rel
        streams[name] = meta + s_off

    tilde = streams.get("#~", streams.get("#-"))
    strings = streams.get("#Strings")
    if tilde is None or strings is None:
        raise ValueError("metadata streams are missing")

    heap_sizes = data[tilde + 6]
    valid = struct.unpack_from("<Q", data, tilde + 8)[0]
    string_index = 4 if heap_sizes & 1 else 2
    guid_index = 4 if heap_sizes & 2 else 2
    blob_index = 4 if heap_sizes & 4 else 2
    table_count = valid.bit_count()
    row_counts_present = struct.unpack_from("<" + "I" * table_count, data, tilde + 24)
    row_counts = [0] * 64
    cursor = 0
    for table in range(64):
        if valid & (1 << table):
            row_counts[table] = row_counts_present[cursor]
            cursor += 1

    def str_size() -> int:
        return string_index

    def guid_size() -> int:
        return guid_index

    def blob_size() -> int:
        return blob_index

    def simple(table: int) -> int:
        return _index_size(row_counts, table)

    resolution_scope = (0x00, 0x1A, 0x23, 0x01)
    type_def_or_ref = (0x02, 0x01, 0x1B)
    has_constant = (0x04, 0x08, 0x17)
    has_custom_attribute = (
        0x06, 0x04, 0x01, 0x02, 0x08, 0x09, 0x0A, 0x00, 0x0E, 0x17, 0x14, 0x11,
        0x1A, 0x1B, 0x20, 0x23, 0x26, 0x27, 0x28, 0x2A, 0x2C, 0x2B,
    )
    has_field_marshall = (0x04, 0x08)
    has_decl_security = (0x02, 0x06, 0x20)
    member_ref_parent = (0x02, 0x01, 0x1A, 0x06, 0x1B)
    has_semantics = (0x14, 0x17)
    method_def_or_ref = (0x06, 0x0A)
    member_forwarded = (0x04, 0x06)
    custom_attribute_type = (0xFF, 0xFF, 0x06, 0x0A, 0xFF)

    row_size = {
        0x00: lambda: 2 + str_size() + guid_size() * 3,
        0x01: lambda: _coded_size(row_counts, resolution_scope, 2) + str_size() * 2,
        0x02: lambda: 4 + str_size() * 2 + _coded_size(row_counts, type_def_or_ref, 2) + simple(0x04) + simple(0x06),
        0x03: lambda: simple(0x04),
        0x04: lambda: 2 + str_size() + blob_size(),
        0x05: lambda: simple(0x06),
        0x06: lambda: 4 + 2 + 2 + str_size() + blob_size() + simple(0x08),
        0x07: lambda: simple(0x08),
        0x08: lambda: 2 + 2 + str_size(),
        0x09: lambda: simple(0x02) + _coded_size(row_counts, type_def_or_ref, 2),
        0x0A: lambda: _coded_size(row_counts, member_ref_parent, 3) + str_size() + blob_size(),
        0x0B: lambda: 2 + _coded_size(row_counts, has_constant, 2) + blob_size(),
        0x0C: lambda: _coded_size(row_counts, has_custom_attribute, 5) + _coded_size(row_counts, custom_attribute_type, 3) + blob_size(),
        0x0D: lambda: _coded_size(row_counts, has_field_marshall, 1) + blob_size(),
        0x0E: lambda: 2 + _coded_size(row_counts, has_decl_security, 2) + blob_size(),
        0x0F: lambda: 2 + 4 + simple(0x02),
        0x10: lambda: 4 + simple(0x04),
        0x11: lambda: blob_size(),
        0x12: lambda: simple(0x02) + simple(0x14),
        0x13: lambda: simple(0x14),
        0x14: lambda: 2 + str_size() + _coded_size(row_counts, type_def_or_ref, 2),
        0x15: lambda: simple(0x02) + simple(0x17),
        0x16: lambda: simple(0x17),
        0x17: lambda: 2 + str_size() + blob_size(),
        0x18: lambda: 2 + simple(0x06) + _coded_size(row_counts, has_semantics, 1),
        0x19: lambda: simple(0x02) + _coded_size(row_counts, method_def_or_ref, 1) * 2,
        0x1A: lambda: str_size(),
        0x1B: lambda: blob_size(),
        0x1C: lambda: 2 + _coded_size(row_counts, member_forwarded, 1) + str_size() + simple(0x1A),
        0x1D: lambda: 4 + simple(0x04),
        0x1E: lambda: 4 + 4,
        0x1F: lambda: 4,
        0x20: lambda: 4 + 2 * 4 + 4 + blob_size() + str_size() * 2,
        0x21: lambda: 4,
        0x22: lambda: 4 * 3,
        0x23: lambda: 2 * 4 + 4 + blob_size() + str_size() * 2 + blob_size(),
    }

    offset = tilde + 24 + 4 * table_count
    assembly_ref = 0x23
    for table in range(assembly_ref):
        if valid & (1 << table):
            if table not in row_size:
                raise ValueError(f"no row size for table {table:#x}")
            offset += row_counts[table] * row_size[table]()
    if not (valid & (1 << assembly_ref)):
        return []

    names: list[str] = []
    row = row_size[assembly_ref]()
    name_offset_in_row = 2 * 4 + 4 + blob_index
    for _ in range(row_counts[assembly_ref]):
        if string_index == 2:
            name_index = struct.unpack_from("<H", data, offset + name_offset_in_row)[0]
        else:
            name_index = struct.unpack_from("<I", data, offset + name_offset_in_row)[0]
        end = data.index(b"\0", strings + name_index)
        names.append(data[strings + name_index : end].decode("utf-8"))
        offset += row
    return names


def looks_like_analyzer_name(name: str) -> bool:
    lowered = name.replace("\\", "/").lower()
    file_name = lowered.rsplit("/", 1)[-1]
    if "/analyzers/" in f"/{lowered}/":
        return True
    if "sourcegeneration" in file_name:
        return True
    if file_name.endswith(".analyzer.dll") or ".analyzer." in file_name:
        return True
    return False


def is_analyzer_dll(path: Path) -> str | None:
    """Return a reason when path is a Roslyn analyzer, else None."""
    if looks_like_analyzer_name(path.name):
        return f"analyzer file name {path.name}"
    try:
        refs = assembly_references(path)
    except ValueError as exc:
        return f"could not read {path.name} ({exc})"
    found = sorted(ANALYZER_ASSEMBLIES.intersection(refs))
    if found:
        return "references " + ", ".join(found)
    return None


def _should_skip(path: Path, root: Path) -> bool:
    relative = path.relative_to(root)
    for part in relative.parts:
        if part in SKIP_DIRS or part.endswith("~"):
            return True
    return False


def scan(package: Path) -> list[str]:
    problems: list[str] = []
    for path in sorted(package.rglob("*")):
        if not path.is_file() or _should_skip(path, package):
            continue
        if path.suffix.lower() == ".dll":
            reason = is_analyzer_dll(path)
            if reason:
                problems.append(f"analyzer dll: {path.relative_to(package)} ({reason})")
        elif path.suffix.lower() == ".meta" and "RoslynAnalyzer" in path.read_text(encoding="utf-8", errors="replace"):
            problems.append(f"RoslynAnalyzer label: {path.relative_to(package)}")
        elif path.suffix.lower() == ".asmdef":
            try:
                data = json.loads(path.read_text(encoding="utf-8"))
            except json.JSONDecodeError as exc:
                problems.append(f"unreadable asmdef: {path.relative_to(package)} ({exc})")
                continue
            for reference in data.get("precompiledReferences") or []:
                if looks_like_analyzer_name(str(reference)):
                    problems.append(
                        f"asmdef references an analyzer: {path.relative_to(package)} -> {reference}"
                    )
    return problems


def main(argv: list[str]) -> int:
    root = Path(__file__).resolve().parents[1]
    package = root / "Yggdrasil"
    if argv and argv[0] == "--self-test":
        return self_test(root)
    if not package.is_dir():
        print(f"Unity package not found: {package}", file=sys.stderr)
        return 1
    problems = scan(package)
    if problems:
        print("Unity package must not load a Roslyn analyzer:", file=sys.stderr)
        for problem in problems:
            print(f"  {problem}", file=sys.stderr)
        return 1
    print(f"No analyzer dll or RoslynAnalyzer label under {package.name}/")
    return 0


def self_test(root: Path) -> int:
    runtime = Path.home() / ".nuget/packages/system.text.json/8.0.5/lib/netstandard2.0/System.Text.Json.dll"
    analyzer = Path.home() / ".nuget/packages/system.text.json/8.0.5/analyzers/dotnet/roslyn4.4/cs/System.Text.Json.SourceGeneration.dll"
    refs = assembly_references(runtime)
    if "Microsoft.CodeAnalysis" in refs or is_analyzer_dll(runtime):
        print(f"runtime dll was classified as an analyzer: {refs}", file=sys.stderr)
        return 1
    if not analyzer.is_file():
        print(f"self-test analyzer dll is missing: {analyzer}", file=sys.stderr)
        return 1
    if not is_analyzer_dll(analyzer):
        print(f"analyzer dll was not detected; refs={assembly_references(analyzer)}", file=sys.stderr)
        return 1
    problems = scan(root / "Yggdrasil")
    if problems:
        print("package scan failed self-test:", file=sys.stderr)
        for problem in problems:
            print(f"  {problem}", file=sys.stderr)
        return 1
    print("self-test ok")
    print("runtime refs:", ", ".join(refs))
    print("analyzer refs:", ", ".join(assembly_references(analyzer)))
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
