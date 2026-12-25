# v0.3 match engine (`Yggdrasil.Rules.Mythic`)

The v0.3 card set (60 cards plus Baldr) runs on a new engine beside the old `BoardState`. The old engine and its tests are unchanged, so the current client keeps working until it moves over.

## Using it

```csharp
var setup = MythicDecks.Match(MythicCatalog.Greek, MythicCatalog.Norse, seed: 42); // or your own MythicSetup
var match = new MythicMatch(setup);

match.LegalPlays(seat);                       // every affordable card × lane with room, in that lane's mode
MythicResult r = match.Play(seat, cardInstanceId, 0, PlayStance.Offense); // lane 0 is Offense, lane 1 Defense
// r.Events: ordered MythicEvent list for this input (Damaged, Blocked, Moved, Defeated, Summoned, RoundEnded ...)
if (match.Pending != null) r = match.Choose(match.Pending.Seat, picks); // targets, yes/no, cards
match.Pass(seat);  match.TimeOut(seat);
```

* A match is deterministic from its setup, seed and action log: `MythicMatch.Replay(setup, actions)` rebuilds it (reconnects, server authority) and `Fork()` gives a throwaway copy (previews).
* `MythicSnapshot.For(match, seat)` is the seat-filtered view. Events with `VisibleTo` set are private to that seat (draws, revealed hands).
* `MythicRandomAI` plays a uniformly random legal, affordable card and random legal picks. It never makes an illegal move.
* Protocol: `match.v3.play` / `match.v3.choose` / `match.v3.pass` commands, `match.v3.resolved` (events of the input in order, then the new state) and `match.v3.state`. `MythicProtocol` (assembly `Yggdrasil.Protocol.Mythic`) maps the engine to these DTOs per seat and rejects a stance other than Offense or Defense; the engine then rejects a stance that isn't the lane's own.
* Fixed lane modes: lane 0 is the Offense lane and lane 1 the Defense lane, for both seats. A card played in a lane uses that lane's ability (`MythicMatch.LaneStance(lane)`), so there is no mode choice. Units moved to the other lane keep the mode they were played in. Engine text calls the lanes the Offense lane and the Defense lane (`MythicMatch.LaneName`). Lane scores are always `[seat * 2 + lane]`.

## God system (patron Gods)

Design: the balance team's "GodWoven God system" doc. Not yet signed off by the owner, so this lives on a branch.

* **Patron picks.** Before the match each seat picks two Gods of its deck's faction (`Validate` refuses patrons of another faction): `MythicSeatSetup.Gods[0]` goes in the Offense lane and `[1]` in the Defense lane. Picks are blind: the server collects both seats' `match.v3.patrons` payloads (`V3PatronPicksPayload`, checked with `MythicProtocol.TryPatrons` / `MythicMatch.ValidatePatrons`) before it shows either seat the other's. Suggested starters (`MythicDecks.StarterPatrons`, Offense / Defense): Greek Athena / Zeus, Norse Hel / Baldr, Roman Jupiter / Neptune. These are also the lane Gods a seat gets when the pick timer runs out (`MythicDecks.DefaultGods`).
* **Patrons are not units.** No Power, no lane Power, can't be targeted, damaged, Silenced, moved or destroyed. Each patron's passive works in its own lane all match. Both seats' patrons are public (`SeatSnapshot.Patrons`, `V3SeatView.Patrons`).
* **Pantheon and Divine Favour.** There is no God reserve and no God is ever drawn. The pantheon, kept aside face down, is the other Gods in the player's deck (`MythicSeatSetup.DeckGods`); empty means no Favour. Gods never enter the draw pile (Hugin and Munin can only return a Human or Hero). The opponent's view shows `PantheonCount` and `FavoursLeft` as -1, since they would reveal part of the deck. At the start of a round, after the draw, a seat that lost the previous round (ties excluded) takes a random God from its pantheon into hand, at most `DivineFavourMax` (2) a match. The `DivineFavour` event is public, but only the owner sees which God (`MythicEvent.CardOwner`; `MythicProtocol.Events` hides the card and text from the other seat). A God played from hand is a normal unit with its card text, and its passive also works in the lane where it stands while it is on the board and not Silenced.
* **Offense reach.** A card's Offense ability that picks exactly one enemy may pick it in either lane (this includes the Offense Strikes, a Strike it makes another unit take, and each single pick of a multi-step ability such as Mjolnir). Reach belongs to the Offense ability, not to the lane the card stands in. It does not apply to picks of two or more enemies (Javelin Volley, Outmaneuver, Storm), to anything that moves an enemy (Trojan Horse, Outmaneuver), to Defense abilities, Last Deed, effects on every enemy here, or automatic "highest enemy" targeting. The card text and prompts of reaching abilities say "in either lane". Switch: `GodRules.OffenseReach`.
* **Moved units** keep the mode they were played in and nothing triggers again; they now count for, and are affected by, their new lane and its patron.
* **The 19 passives** are the `PatronName` / `PatronText` on each God card and live in `MythicPatrons.cs`. Every number is a field of `MythicGodRules` (carried in `MythicSetup.GodRules`, so replays use the same values). When a passive fires the engine emits a `PatronPassive` event: `CardId` the God, `Ability` the passive, `Status` "Patron" or "Unit", `Lane` where it works.
* Four printed God passives are replaced and gone from the cards: Hades's Lord of the Dead (now Realm of the Dead), Freyja's Folkvangr (Half the Slain), Mars's Father of Rome (Gradivus; the Strike bonus cap is 2 for everyone) and Janus's Two Faces (now Beginnings: at the start of rounds 3, 6 and 9, Boost the weakest non-God ally in his lane 1, once per ally).
* Passive rule calls: Hades banishes only enemies his side defeats in his lane. Athena's reduction is used up by the first hit that would deal damage; Tyr's applies to every hit but never takes a hit below 1 damage (`TyrFloor`), so he never cancels a hit; both come after resistances and Armor and before halving; Athena's reduction is not spent on a hit Ward will block. Janus's Beginnings skips Petrified and Unchanging allies. Artemis's and Mars's +1 come from the attacker's lane, need an attacking unit, and are not applied (no event) when the target is immune. Freyja, Hades, Neptune and Mars Ultor never Boost a God unit; Apollo heals any ally. Odin returns a defeated Hero to hand as a new card instance. Order: Odin's Valhalla resolves before Brynhildr's Chooser of the Slain, so a Hero Odin takes to hand is not also revived by Brynhildr, whose watch stays for the next Hero. Poseidon and Janus trigger at the start of rounds 3, 6 and 9, after Loki's Illusion. Round-end passives resolve before Bloodied and before scoring, seat 0 first, Offense lane first.

## Player-built decks

* A deck is `MythicDeckRules.DeckSize` (15) cards of the patrons' faction: Humans, Heroes and Gods other than the two patrons, who are picked apart from the deck. Copies: 2 of a Human, 1 of a Hero or God. Per-type limits: at least `MinGods` (0, undecided) and at most `MaxGods` (2) Gods, `MaxHeroes` (5) Heroes and `MaxHumans` (10) Humans; null turns a limit off. A deck needs at least `MinMortals` (5, and never fewer than the opening hand) Humans and Heroes. No tokens.
* `MythicDecks.CheckDeck(cards, patrons, rules)` returns null or one refusal a deck screen can show ("Too many Gods: at most 2 besides the patrons (this deck has 3).", "Too few Gods: ...", "Too many Heroes: ...", "Too many Mortals: ..." (players call Humans Mortals), "A deck has exactly 15 cards ...", copy, faction and patron errors). `CountDeck` gives the Gods / Heroes / Humans counters. Owning the cards is the server's check.
* `MythicDecks.FromDeck` makes the seat: Humans and Heroes are the draw pile, shuffled by the match seed, and the opening hand (`OpeningHand`, 5) is drawn from it at random, with the existing low-cost guarantee (`CheapCardsInOpening` cards of cost `CheapCardCost` or less, when the deck has them). The deck's Gods are only ever given by Divine Favour.
* All these numbers live in `MythicSetup.DeckRules`, so replays use the values the match started with. `MythicMatch.Validate` applies the same checks to every seat (draw pile plus `DeckGods`), so the engine refuses an illegal deck whoever built the setup. `MythicDeckRules.Unlimited` and `MythicDecks.FullDeck` are for tests and simulations that need every card.
* Starter deck (when a player sends no deck): `MythicDecks.StarterSeat(patrons)`, the balance team's fixed 15 (`MythicDecks.StarterList(faction)`, which the client can show): Greek GR01-GR12, GR14, Apollo, Artemis; Norse NO01-NO08, NO10-NO14, Odin, Thor; Roman RO01-RO08, RO10-RO14, Mars, Minerva. If a picked patron is one of the deck's Gods, it is swapped for the faction's next God in catalog order that is neither a patron nor in the deck. A God list from the client is never used outside a checked deck.

## Match rules

* Two lanes. Each round both players get 5 energy, can save up to 2, and the loser of the previous round (ties excluded) gets +1 catch-up energy (so up to 8), and alternate one card at a time, up to two plays each (Gods from hand count). No free moves, no mulligan.
* Opening hand 5, with at least two cards costing 3 or less. One card is drawn each round from round 2.
* Every round scores. The player who wins more lanes wins the round; a 1-1 split goes to the higher total power; a full tie scores no one. First to 5 round wins, at most 9 rounds; after round 9 the most wins takes it, otherwise a draw.
* The round winner opens the next round. After a full tie the opener alternates.
* Rally: a player who lost the previous round (ties do not count) gets the Rally bonus on Hoplite, Legionary and Jarl.
* Up to 10 units per side per lane.
* Turn timer is the server's job. A timeout passes the turn; two in a row pass the round; a timeout during a choice takes the first allowed options.

## Rule calls made where the spec was open

* Armor reduces physical damage only. It does not stack: the highest source applies, capped at 3. Ward blocks the next damage or Destroy. Gungnir ignores Ward and Armor.
* Silence turns off printed passives and Last Deed, but not granted Ward, Armor or Anchor. Cleanse removes Silence, Petrify, Bound, enemy Anchor and stripped armor.
* "Through next round" ends at the end of the following round.
* Baldr's Oath and Horatius's Bridge make aimed damage in that lane hit the taunter, and redirect "highest power" hits. Area damage and non-damage effects ignore them.
* Numa's Pax Numae: no damage can be dealt to or by units in that lane this round, including Ranged shots from the other lane. Destroy, Weaken and paying Power are not damage. Automatic targeting (Zeus, Theseus and the like) skips units under Pax; with no valid target there is no hit.
* Last Deed is armed only when played in the Offense lane, and fires only when an enemy causes the defeat.
* Revived units come back as fresh units with 2 power and no play triggers.
* Destroy hits mortals only. Loki's Mistletoe is the exception against Invulnerable and Unchanging.
* "Two targets" asks are mandatory up to the number available. "Up to" asks allow fewer (Neptune's Storm needs at least one).
* Artemis's Hunters and Loki's Illusions are tokens, not Humans or mortals.
* Neptune's Fair Winds and Janus's Gates Closed move two Romans when two can move.
* Halving (Heracles, Athena) rounds up, so 1 stays 1.
* Weaken N lowers current and max Power by N, never below 1. It is not damage, so it does not wound and Ward and Armor don't stop it. Aquilifer's Lost Eagle Weakens the other Romans in its lane by 1.
* Bloodied (Berserker): at the end of each round, before scoring, a wounded unit deals 1 to an enemy in its lane. It picks the target itself: a taunter if one applies, else the enemy with the least Power (lowest id on ties). It skips enemies that already took repeating damage this round, so two Bloodied units spread their hits, and it hits nothing in a Pax lane. A Last Deed it sets off resolves at the start of the next round.
* Repeating passive damage (Bloodied, Flood, Plague) hits a unit at most once a round. A repeating hit stopped by Ward, Armor or an immunity does not use up that unit's one hit.
* Ragnarok's +1 is used up only when the hit lands; a blocked hit keeps it.
* Starter decks: two of each Human and one of each Hero (22 cards). A deck needs 2 patron Gods of one faction, at least 5 mortals, at most 2 copies of a Human and 1 of a Hero.

## Balance runs

`MythicGreedyAI` tries every legal play and its own follow-up choices on a fork and keeps the best immediate lane swing (round wins, then lanes led, then power margin, capped at 8 a lane). It passes only when no play helps. `MythicGreedySimTests.GreedyBalanceReport` is an explicit test: set `GODWOVEN_SIMS` (matches per pair) and optionally `GODWOVEN_PAIR` (for example `GREEK-NORSE`), then run it with a filter. Seats and first player alternate across matches.
