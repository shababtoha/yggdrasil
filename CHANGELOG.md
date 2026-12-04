# Changelog

## 0.1.0

First shared package.

- `Yggdrasil.Rules`, `Yggdrasil.Meta`, `Yggdrasil.Protocol`, and `Yggdrasil.Catalog` target `netstandard2.1`.
- Rules and meta tests moved here and run with `dotnet test`.
- Protocol JSON is source-generated System.Text.Json, with the generated C# committed for Unity IL2CPP.
- The battle catalog is the Unity YAML under `Content~`. Grain Farmer, King Agamemnon, Loki, and Legionary stay out of the dealt decks.

Create the git tag `v0.1.0` on the merge commit. This repository does not push that tag.
