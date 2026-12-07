# Follow-up on myth and myth-server

Yggdrasil does not edit those repositories. After `v0.1.0` is tagged on https://github.com/shababtoha/yggdrasil, apply the lists below. The local Yggdrasil clone is `E:\Godwoven - Yggdrasil`. The old client sync path was `E:\Godwoven`.

## myth

Add this line to `Packages/manifest.json` dependencies:

```json
"com.godwoven.yggdrasil": "https://github.com/shababtoha/yggdrasil.git?path=/Yggdrasil#v0.1.0"
```

Reference `Yggdrasil.Rules`, `Yggdrasil.Meta`, and `Yggdrasil.Protocol` from the game asmdefs. Do not reference `Yggdrasil.Catalog`. Do not define `YGGDRASIL_CATALOG`.

Delete these headless rules files. They now live in `Yggdrasil.Rules`:

- `Assets/Godwoven/Runtime/ArtemisAbilities.cs`
- `Assets/Godwoven/Runtime/BattleLayout.cs`
- `Assets/Godwoven/Runtime/BattlePlayRouter.cs`
- `Assets/Godwoven/Runtime/BattleProjection.cs`
- `Assets/Godwoven/Runtime/BoardState.cs`
- `Assets/Godwoven/Runtime/BoardState.DeathChoices.cs`
- `Assets/Godwoven/Runtime/BoardState.Defeats.cs`
- `Assets/Godwoven/Runtime/BoardState.Flood.cs`
- `Assets/Godwoven/Runtime/BoardState.MatchFlow.cs`
- `Assets/Godwoven/Runtime/BoardState.MortalHand.cs`
- `Assets/Godwoven/Runtime/BoardState.NorseListeners.cs`
- `Assets/Godwoven/Runtime/BoardState.OpeningHands.cs`
- `Assets/Godwoven/Runtime/BoardState.Underworld.cs`
- `Assets/Godwoven/Runtime/CardCategory.cs`
- `Assets/Godwoven/Runtime/CardDefinition.cs`
- `Assets/Godwoven/Runtime/CardInspect.cs`
- `Assets/Godwoven/Runtime/CardRules.cs`
- `Assets/Godwoven/Runtime/ChallengeBoostAbility.cs`
- `Assets/Godwoven/Runtime/CleanseWardHeroAbility.cs`
- `Assets/Godwoven/Runtime/ClearFloodThenHealAbility.cs`
- `Assets/Godwoven/Runtime/DamageThenSelfMoveAbility.cs`
- `Assets/Godwoven/Runtime/DeckForecast.cs`
- `Assets/Godwoven/Runtime/FormationStrikeAbility.cs`
- `Assets/Godwoven/Runtime/GuidedMovementAbility.cs`
- `Assets/Godwoven/Runtime/HuntingAbilities.cs`
- `Assets/Godwoven/Runtime/LendArmorAbility.cs`
- `Assets/Godwoven/Runtime/LokiIllusions.cs`
- `Assets/Godwoven/Runtime/MatchFlow.cs`
- `Assets/Godwoven/Runtime/MortalSupportAbility.cs`
- `Assets/Godwoven/Runtime/MoveThenBoostAbility.cs`
- `Assets/Godwoven/Runtime/MoveThenWardAbility.cs`
- `Assets/Godwoven/Runtime/NorseAbilities.cs`
- `Assets/Godwoven/Runtime/NorseForecastAbilities.cs`
- `Assets/Godwoven/Runtime/NorseSequences.cs`
- `Assets/Godwoven/Runtime/PiercingAndFleetAbilities.cs`
- `Assets/Godwoven/Runtime/PrototypeRulesValidation.cs`
- `Assets/Godwoven/Runtime/RandomOpponentPolicy.cs`
- `Assets/Godwoven/Runtime/RecoveryArmorAbility.cs`
- `Assets/Godwoven/Runtime/RomanAbilities.cs`
- `Assets/Godwoven/Runtime/SacrificeBoostAbility.cs`
- `Assets/Godwoven/Runtime/SilenceDamageAbility.cs`
- `Assets/Godwoven/Runtime/SilenceMortalAbility.cs`
- `Assets/Godwoven/Runtime/StripWardDamageAbility.cs`
- `Assets/Godwoven/Runtime/SynergyStrikeAbility.cs`
- `Assets/Godwoven/Runtime/TacticalRedeploymentAbilities.cs`
- `Assets/Godwoven/Runtime/TimedProtection.cs`
- `Assets/Godwoven/Runtime/WaterProtectionAbility.cs`

`CardDefinition.cs` is on that list because the shared type is a plain class. Unity authoring still needs a ScriptableObject. Add a thin adapter that copies the authored asset into `Yggdrasil.Rules.CardDefinition` and calls `CreateRules()`. Existing `.asset` files point their `m_Script` guid at the client script, so they do not retarget themselves. `CardCategories.Metal` now returns `Yggdrasil.Rules.CardTint`, not `UnityEngine.Color`.

Delete the moved meta sources:

- `Assets/Godwoven/Scripts/Meta/CardCatalog.cs`
- `Assets/Godwoven/Scripts/Meta/ChestRoller.cs`
- `Assets/Godwoven/Scripts/Meta/CollectionLibrary.cs`
- `Assets/Godwoven/Scripts/Meta/MetaContent.cs`
- `Assets/Godwoven/Scripts/Meta/MetaContract.cs`
- `Assets/Godwoven/Scripts/Meta/MetaPersistence.cs`
- `Assets/Godwoven/Scripts/Meta/MockMetaService.cs`

Keep `Assets/Godwoven/Scripts/Meta/PlayerPrefsMetaStateStore.cs`. At startup set `Yggdrasil.Meta.MockMetaService.StoreFactory` to return it, or pass `MockMetaOptions.Store`. The shared library no longer constructs a PlayerPrefs store. Types that were `internal` in the meta assembly are `public` on `Yggdrasil.Meta`.

Delete the headless test projects. Their tests run in this repo:

- `tests/Godwoven.Rules.Tests/`
- `tests/Godwoven.Meta.Tests/`

The editor check scripts under `Assets/Godwoven/Editor/` (`*RulesChecks*`, `GreekSetChecks`, `GreekSetIntegrationChecks`, `MirroredPracticeChecks`, `NorsePracticeFlowChecks`, `ZeusVsNorseChecks`, `RomanSetChecks`, `RomanLegionaryChecks`, `RomanVelitesChecks`) were copied into `tests/Yggdrasil.Rules.Tests/Checks` and still use the `Godwoven.Editor` namespace there. They are not in the Unity package. Leave the client copies if an editor menu still calls them, and add `using Yggdrasil.Rules`. Delete those client copies only when nothing in the editor calls them.

Keep these. They use `UnityEngine` or draw the board, so they cannot live in an asmdef with `noEngineReferences`:

- `PlayerPrefsMetaStateStore.cs`
- The Unity `ScriptableObject` shells for `CardDefinition`, `CardBorderStyle`, `CardMotionProfile`, `CardPracticeSession`, and `Assets/Godwoven/Scripts/UI/Battle/BattleCardCatalog.cs` (`Resources.Load`). The shared twins are plain classes: `Yggdrasil.Rules.CardDefinition`, `CardBorderStyle`, `CardMotionProfile`, `CardPracticeSession`, and `BattleCardCatalog`.
- Presentation code the old rules test project already excluded: `BoardController*`, views, graphics, `*PresentationChecks*`, `BoardProfile`, `CardMotion`, `CardFaceView`.
- Authored `.asset` and `.png` files. This repo carries a headless YAML copy under `Content~` for the server and the tests. It does not replace the client's importable assets.

Namespaces:

| Was | Is |
| --- | --- |
| `Godwoven` rules types | `Yggdrasil.Rules` |
| `Godwoven.Meta` | `Yggdrasil.Meta` |
| `Godwoven.UI.Battle.BattleCardCatalog` data | `Yggdrasil.Rules.BattleCardCatalog` |
| Protocol DTOs, when the client speaks the socket | `Yggdrasil.Protocol` |

## myth-server

Delete the vendored copy and the projects that only existed to compile it:

- `vendor/godwoven/` (Runtime, Stubs, content, `BattleCardCatalog.cs`, `PIN`, `README.md`)
- `scripts/sync-rules.ps1`
- `scripts/sync-rules.sh`
- `src/Godwoven.Rules/` including `HeadlessResources.cs`
- `src/Godwoven.Protocol/`
- `src/Godwoven.Server/Rules/CardAssetLoader.cs`
- `src/Godwoven.Server/Rules/BattleLibrary.cs`

`StarterCatalog.cs` is already gone on `cursor/godwoven-game-server-479c`.

Add the submodule and the three ProjectReferences from the README. Pin the submodule to tag `v0.1.0` once that tag exists. Until that tag, myth-server pins the commit that adds the rematch, leave, concede, and seat-name fields on top of `3bbe32358ae4ad7be116d5d969429330ff725242`.

Namespaces and types:

| Was | Is |
| --- | --- |
| `Godwoven` rules types | `Yggdrasil.Rules` |
| `Godwoven.Protocol` | `Yggdrasil.Protocol` |
| `Godwoven.UI.Battle.BattleCardCatalog` | `Yggdrasil.Rules.BattleCardCatalog` |
| `Godwoven.Server.Rules.BattleLibrary` | `Yggdrasil.Catalog.BattleLibrary` |
| `Godwoven.Server.Rules.CardAssetLoader` | `Yggdrasil.Catalog.CardAssetLoader` |
| `JsonRead` and `JsonNode` payloads | `Envelope.ReadPayload<T>()` and the DTOs on `ProtocolJsonContext` |
| `Protocol.Json` serializer options | `ProtocolJsonContext` (camelCase, omit nulls, case-insensitive) |

`Msg` and `Err` keep the same constant names and the same wire strings. `Envelope.Command`, `Result`, `Event`, and `Error` take a typed payload instead of a `JsonNode`. The server csproj must not reference the Unity stubs anymore.

`BattleLibrary.Id` is `battle-catalog`. The dealt decks still omit `GR05`, `GR08`, `NO17`, and `RO01`.
