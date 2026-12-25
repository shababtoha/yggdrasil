# Changelog

## Unreleased

- Deck God balance pass (25 Dec 2026). Greek: Poseidon 6/4 and Tidal Wave also deals 1 Water to every enemy here now; Athena 4/5 and Outmaneuver deals 2; Hades 7/6 and Orpheus's Bargain revives at 4; Apollo 5/4 and his patron heal is 1. Norse: Odin's patron Hero Boost is 2; Loki 4/4 and Mistletoe deals 3; Freyja's Falcon Cloak deals 3 herself when no Hero can move, Half the Slain revives at 4; Tyr 4/5 and his patron reduction never takes a hit below 1; Baldr 5/5 and Light of Asgard heals 3 and Wards two other allies. Roman: Mars 5/5 with Gradivus on one Roman; Jupiter 6/4; Minerva 4/5, Owl of Minerva deals 3 Arcane, Craftwork also Boosts 1; Janus's Gates of War Open commands two other Romans and Gates Closed gives two Romans Ward and Boost 1; Vesta 5/4 and her patron heal is 1. Starters: Norse lane Gods Hel / Baldr; Roman deck Gods Mars and Minerva.
- Player-built decks: 15 cards of one faction with per-type limits (at most 2 Gods besides the patrons, a minimum of 0 for now, 5 Heroes, 10 Mortals), checked by `MythicDecks.CheckDeck` with a refusal reason per rule, and turned into a seat by `MythicDecks.FromDeck`. The opening hand is drawn at random from the deck's Humans and Heroes. Numbers live in `MythicDeckRules` (`MythicSetup.DeckRules`). Divine Favour gives only the other Gods in the player's deck (`DeckGods`), none if there are none, and Gods never enter the draw pile. The engine applies the deck rules to every seat; the starter deck is now a fixed legal 15 (placeholder). The opponent no longer sees `PantheonCount` or `FavoursLeft` (-1). Protocol: `V3PatronPicksPayload.Deck`, `MythicProtocol.TrySeat`. `Protocol.Version` is now 3.
- God system (patron Gods), pending owner sign-off. Each seat places two patron Gods of its faction, one per lane; their passives work in that lane all match. No God reserve and no Gods in decks: the round loser gets a random God from its pantheon into hand (Divine Favour, at most 2 a match). Offense abilities that pick a single enemy (not moves) reach both lanes, and their text says so. Patrons must match the deck's faction. The lane always decides the mode; Janus's patron passive is Beginnings. All 19 Gods have a myth-based patron passive; Lord of the Dead, Folkvangr, Father of Rome and the old Two Faces are gone. Switches and numbers in `MythicGodRules`. Protocol: `match.v3.patrons` / `V3PatronPicksPayload`, `V3SeatView.Patrons`, `PantheonCount`, `FavoursReceived`, `FavoursLeft` (the God reserve `Gods` is removed), `PatronPassive` and `DivineFavour` events, with the favoured God hidden from the other seat. `Protocol.Version` is now 2.
- Fixed lane modes: lane 0 is the Offense lane and lane 1 the Defense lane for both seats. `LegalPlays` offers only the lane's mode and `Play` rejects the other one, so both AIs and the server follow it. Engine text says Offense lane and Defense lane instead of Lane I and Lane II. Moved units keep their played mode.
- v0.3 balance pass 3: Aegean Sailor's Island Hop back to Boost 1, Apollo and Vesta cost 4, Thor's Mjolnir deals 4 + 2.
- v0.3 balance pass 2. Greek: Farmer's Harvest and the Aegean Sailor's Island Hop Boost 2, Temple Priest's Rite of Unbinding deals 1 after stripping, Odysseus's Trojan Horse deals 3, Athena's Outmaneuver deals 1 to each enemy moved, Agamemnon 4/4, Perseus 4/4, Apollo 5/5. Norse: Raider 2/2 dealing 1, Sigmund loses Bloodied, Thor 7/5, Tyr 4/4, Baldr 5/4. Roman: Jupiter 6/5, Mars 5/5, Minerva 4/4, Neptune 5/5, Vesta 5/5. Adds explicit card-stats and deck-ablation simulations.
- v0.3 balance pass: Berserker 3/3 with a flat Berserkergang 3, Sigmund's Gram 3, a new Bloodied passive on both, halving rounds up, Weaken (Lost Eagle), Jupiter boosts up to two, Mars calls two, Raider deals 2, Pax Numae blocks damage to and by units in its lane, Armor takes the highest source, +1 catch-up energy for the previous round's loser, and repeating passive damage at most once per unit per round.
- `MythicGreedyAI` and an explicit greedy balance simulation.
- New v0.3 engine in `Yggdrasil.Rules.Mythic`: all 60 v0.3 cards plus Baldr, two lanes, best-of-9 scoring where every round counts, round winner opens, Rally, ordered per-input event lists, deterministic replay, and a random AI that only plays legal, affordable cards. The old `BoardState` engine is unchanged. See `Docs/MYTHIC-V03.md`.
- Protocol adds `match.v3.play`, `match.v3.choose`, `match.v3.pass`, `match.v3.state` and `match.v3.resolved` with `V3*` DTOs. The `MythicProtocol` mapper lives in its own assembly, `Yggdrasil.Protocol.Mythic`, so `Yggdrasil.Protocol` still has no dependencies. `RoundEnded.LaneScores` uses the same `[seat * 2 + lane]` order as the state. Unknown stance values are rejected.
- Roman "is here" and "if the target is" checks count a silenced ally. Text that says "unsilenced" still rejects them. Janus boosts Aeneas only while he is unsilenced, then Aeneas still strikes.
- Brynhildr's Ward after Cleanse is optional, matching "up to one."
- The Unity package compiles as C# 12 on netstandard2.1. Each runtime asmdef has a `csc.rsp`, and each assembly carries internal `init` and `required` polyfills. Static abstract interface members and ref fields stay unsupported.
- `BoardState.ActiveStrikeSourceId`, `BoardState.ActiveStrikeDamageType`, and `CardInHandState(CardRules)` are public so the Unity client assembly can use them.
- Unity skips the committed `Generated/*.g.cs` serializer (`#if !UNITY_5_3_OR_NEWER`) and uses the System.Text.Json generator built into the editor. The vendored System.Text.Json, Encodings.Web, and AsyncInterfaces plugins are removed so the player uses the BCL copy. dotnet still compiles the committed sources against NuGet System.Text.Json 8.0.x.
- Norse cards no longer inherit Zeus's Lightning Immunity. Norse Thor's printed Lightning Resistance 1 now reduces lightning damage.
- Aegean Sailor and the Norse cards that still showed the Thunderbolt summary now quote their own mode rules.
- One board test per authored card checks the mode text against `Yggdrasil.Rules`. See `Docs/CARD-ABILITY-AUDIT.md`.

## 0.1.0

First shared package.

- `Yggdrasil.Rules`, `Yggdrasil.Meta`, `Yggdrasil.Protocol`, and `Yggdrasil.Catalog` target `netstandard2.1`.
- Rules and meta tests moved here and run with `dotnet test`.
- Protocol JSON is source-generated System.Text.Json, with the generated C# committed for Unity IL2CPP.
- The battle catalog is the Unity YAML under `Content~`. Grain Farmer, King Agamemnon, Loki, and Legionary stay out of the dealt decks.
- Protocol version stays 1. Additive wire fields cover rematch, leave, concede, seat names, and `DISPLAY_NAME`.

Tagged `v0.1.0` on the merge commit.
