#!/usr/bin/env bash
# Refresh Yggdrasil/Runtime/Protocol/Generated from the System.Text.Json source generator.
# The generator project lives outside the Unity package. Each committed file is wrapped in
# `#if !UNITY_5_3_OR_NEWER` so Unity skips it and uses the editor's own generator.
# dotnet does not define that symbol, so the server compiles this copy.
# Pass --check to fail when the committed copy has drifted.
set -euo pipefail

root="$(cd "$(dirname "$0")/.." && pwd)"
project="$root/scripts/protocol-generator/Yggdrasil.Protocol.Generator.csproj"
dest="$root/Yggdrasil/Runtime/Protocol/Generated"
out="$(mktemp -d)"
trap 'rm -rf "$out"' EXIT

dotnet build "$project" -t:Rebuild \
  -p:EmitCompilerGeneratedFiles=true \
  -p:CompilerGeneratedFilesOutputPath="$out" \
  --nologo -v q

src="$(find "$out" -type d -name 'System.Text.Json.SourceGeneration.JsonSourceGenerator' | head -n 1)"
if [[ -z "$src" ]]; then
  echo "The System.Text.Json source generator did not emit any files." >&2
  exit 1
fi

normalize() {
  # The generator writes a BOM and CRLF. The committed copy is UTF-8 LF and wrapped
  # so Unity's preprocessor drops it. Generator output and an already wrapped file
  # both come back in that committed shape.
  python3 - "$1" << 'PY'
import pathlib, sys
path = pathlib.Path(sys.argv[1])
text = path.read_bytes().decode("utf-8-sig").replace("\r\n", "\n").replace("\r", "\n")
start = "#if !UNITY_5_3_OR_NEWER\n"
end = "#endif\n"
if text.startswith(start) and text.endswith(end):
    text = text[len(start):-len(end)]
if not text.endswith("\n"):
    text += "\n"
sys.stdout.write(start + text + end)
PY
}

if [[ "${1:-}" == "--check" ]]; then
  status=0
  for file in "$src"/*.g.cs; do
    name="$(basename "$file")"
    if [[ ! -f "$dest/$name" ]]; then
      echo "drift: $name" >&2
      status=1
      continue
    fi
    first="$(head -n 1 "$dest/$name" | tr -d '\r')"
    if [[ "$first" != "#if !UNITY_5_3_OR_NEWER" ]]; then
      echo "missing Unity guard: $name" >&2
      status=1
    elif ! diff -q <(normalize "$file") <(normalize "$dest/$name") >/dev/null; then
      echo "drift: $name" >&2
      status=1
    fi
  done
  for file in "$dest"/*.g.cs; do
    name="$(basename "$file")"
    if [[ ! -f "$src/$name" ]]; then
      echo "extra: $name" >&2
      status=1
    fi
  done
  exit "$status"
fi

mkdir -p "$dest"
find "$dest" -maxdepth 1 -name '*.g.cs' -delete
for file in "$src"/*.g.cs; do
  normalize "$file" > "$dest/$(basename "$file")"
done
echo "Wrote $(find "$dest" -maxdepth 1 -name '*.g.cs' | wc -l) files to $dest"
