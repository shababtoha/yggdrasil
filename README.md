# Yggdrasil

Shared Godwoven code for the Unity client and the ASP.NET Core server. One source for the rules, the meta profile, the battle-card catalog, and the protocol. No paid registry and no paid host.

Repository: https://github.com/shababtoha/yggdrasil

The owner's local clone is `E:\Godwoven - Yggdrasil`.

## Assemblies

| Assembly | What it is | Unity | Server |
| --- | --- | --- | --- |
| `Yggdrasil.Rules` | Match rules, card categories, and headless card data. `netstandard2.1`. No `UnityEngine`. | Yes | ProjectReference |
| `Yggdrasil.Meta` | Collection, chests, and the mock profile. The default store is memory. | Yes | Only if the server grows a profile |
| `Yggdrasil.Protocol` | Envelope, message names, error codes, and the JSON DTOs. | Yes | ProjectReference |
| `Yggdrasil.Catalog` | Reads the Unity YAML under `Content~` and builds the battle decks. Uses YamlDotNet. | No. The asmdef is gated by `YGGDRASIL_CATALOG`, which Unity does not define. | ProjectReference |

Card YAML lives in `Yggdrasil/Content~/Assets/Godwoven`. The `~` keeps Unity from importing those files as broken ScriptableObjects. The `.meta` guids inside `Content~` are the headless reference index.

## Language

The package is C# 12 on netstandard2.1. Unity 6000.6 reads the `csc.rsp` beside each runtime asmdef (`-langversion:12`) and compiles against .NET Standard 2.1, with no CoreCLR profile. Static abstract interface members and ref fields are not supported. CI builds the package projects with that same target and language version, so those features, `ModuleInitializer`, and `SkipLocalsInit` fail here the way they fail in Unity. Records, `init`, and `required` compile through internal polyfills in each assembly.

## Serializer

`Yggdrasil.Protocol` uses source-generated System.Text.Json 8.0: camelCase, case-insensitive, nulls omitted. Call `Protocol.Serialize`, `Protocol.Deserialize`, and `Envelope.ReadPayload<T>()`. Every call passes a `JsonTypeInfo` from `ProtocolJsonContext`, so neither side uses the reflection overloads. Reflection is off for the dotnet host (`JsonSerializerIsReflectionEnabledByDefault=false`).

Newtonsoft is the JSON library Unity ships, and it binds fields by reflection. IL2CPP strips that reflection unless every DTO is preserved by hand. `JsonNode` is the same class of problem. The source generator writes the read and write methods for a closed set of DTOs, which is what IL2CPP can keep.

Unity 6000.6 already ships System.Text.Json 8 in its netstandard2.1 targeting pack and injects that package's source generator into every assembly. The package does not vendor `System.Text.Json`, `System.Text.Encodings.Web`, or `Microsoft.Bcl.AsyncInterfaces`. `Yggdrasil.Protocol.asmdef` does not list them, so the player binds the editor BCL copy. A second copy of those assemblies collides by identity.

`ProtocolJsonContext` stays in the Unity compile. Its `[JsonSerializable]` and `[JsonSourceGenerationOptions]` attributes are what the editor generator reads. The committed files under `Yggdrasil/Runtime/Protocol/Generated` are wrapped in `#if !UNITY_5_3_OR_NEWER`, so Unity skips them and does not compile a second context. `dotnet build` does not define that symbol, compiles those files, and references NuGet System.Text.Json 8.0.x with the NuGet generator turned off. After a DTO change, refresh the committed folder from `scripts/protocol-generator`, which sits outside the Unity package:

```bash
bash scripts/export-protocol-serializer.sh
```

On Windows, from `E:\Godwoven - Yggdrasil`:

```powershell
./scripts/export-protocol-serializer.ps1
```

`link.xml` preserves the protocol assembly and `System.Text.Json` so IL2CPP does not strip the generated calls. CI checks that every file under `Generated/` has the Unity guard and that the package contains no System.Text.Json DLL.

## Unity install

After the `v0.1.0` tag exists on `main`, add this to `Packages/manifest.json`:

```json
"com.godwoven.yggdrasil": "https://github.com/shababtoha/yggdrasil.git?path=/Yggdrasil#v0.1.0"
```

The package name is `com.godwoven.yggdrasil` and the display name is Yggdrasil. Reference `Yggdrasil.Rules`, `Yggdrasil.Meta`, and `Yggdrasil.Protocol` from the game asmdefs. Do not reference `Yggdrasil.Catalog`, and do not define `YGGDRASIL_CATALOG` in the Unity player.

This pull request does not push the tag. Create `v0.1.0` on the merge commit, then use the URL above. Until that tag exists, a trial install can pin the merge commit SHA in place of `v0.1.0`. The release pin is the tag.

At startup, point the profile at PlayerPrefs. This package cannot construct that store:

```csharp
Yggdrasil.Meta.MockMetaService.StoreFactory = () => new PlayerPrefsMetaStateStore();
```

## Server install

From the myth-server repo:

```bash
git submodule add https://github.com/shababtoha/yggdrasil.git external/yggdrasil
git -C external/yggdrasil checkout v0.1.0
```

`v0.1.0` is the tag to create after this branch merges. Until then, check out the merge commit.

Project references:

```xml
<ProjectReference Include="external/yggdrasil/Yggdrasil/Runtime/Rules/Yggdrasil.Rules.csproj" />
<ProjectReference Include="external/yggdrasil/Yggdrasil/Runtime/Protocol/Yggdrasil.Protocol.csproj" />
<ProjectReference Include="external/yggdrasil/Yggdrasil/Runtime/Catalog/Yggdrasil.Catalog.csproj" />
```

Add `Yggdrasil.Meta` only when the server takes over collection or chests. The catalog loader finds `external/yggdrasil/Yggdrasil/Content~` by walking up from the process directory.

`dotnet pack` on the four library projects produces NuGet packages. Nothing publishes them. The git submodule is the supported server install.

## Tests

```bash
dotnet test Yggdrasil.sln
```

That runs the ported rules suite (NUnit), the ported meta suite (xUnit), the battle-catalog check, and the protocol round trips. GitHub Actions runs the same command on every pull request.

## Versioning

Versions are semver. The three places that must move together are `Yggdrasil/package.json`, `Directory.Build.props` (`Version`), and `CHANGELOG.md`.

To publish a version:

1. Merge the change to `main`.
2. Tag that commit `vX.Y.Z` and push the tag. Annotated or lightweight both work. Unity pins the tag in the manifest URL.
3. On the Unity client, set the manifest dependency to `https://github.com/shababtoha/yggdrasil.git?path=/Yggdrasil#vX.Y.Z`.
4. On the server, `git -C external/yggdrasil fetch --tags && git -C external/yggdrasil checkout vX.Y.Z`, then commit the new submodule pointer.

The first tag, created after this branch merges, is `v0.1.0`.

Wire shapes are documented in [Docs/PROTOCOL.md](Docs/PROTOCOL.md). What each existing repo has to delete or retarget is in [MIGRATION.md](MIGRATION.md).
