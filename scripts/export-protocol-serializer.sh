#!/usr/bin/env bash
# Refresh Yggdrasil/Runtime/Protocol/Generated from the System.Text.Json source generator.
# The generator project lives outside the Unity package. Unity compiles the committed
# copy and must not load System.Text.Json.SourceGeneration.dll.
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
  # The generator writes a BOM and CRLF. The committed copy is UTF-8 LF.
  python3 - "$1" << 'PY'
import pathlib, sys
path = pathlib.Path(sys.argv[1])
text = path.read_bytes().decode("utf-8-sig").replace("\r\n", "\n").replace("\r", "\n")
if not text.endswith("\n"):
    text += "\n"
sys.stdout.write(text)
PY
}

if [[ "${1:-}" == "--check" ]]; then
  status=0
  for file in "$src"/*.g.cs; do
    name="$(basename "$file")"
    if [[ ! -f "$dest/$name" ]] || ! diff -q <(normalize "$file") <(normalize "$dest/$name") >/dev/null; then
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
