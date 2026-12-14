# Card ability audit

Each authored card has a board test in `tests/Yggdrasil.Rules.Tests/CardAbilityAudit*Tests.cs`. The test plays the card, triggers the ability, and checks power, energy, lane, targets, triggers, and duration against the mode rules.

A later pass changed two rules so they follow the printed text. A silenced ally still counts for "is here" and "if the target is" unless that sentence says unsilenced. Brynhildr may skip the Ward after Cleanse.

Rules code was otherwise left as the mode text already described. Two card-data fixes were:

- Fourteen Norse assets had inherited Zeus's default Lightning Immunity. Their printed passives do not grant it. The flag is now off, so lightning hits them. Norse Thor's printed Lightning Resistance 1 now reduces lightning instead of being skipped by immunity.
- Aegean Sailor and those same Norse cards (except where noted) carried another card's ability summary. The summary now quotes the mode rules the engine already resolved. Mode behavior was left as written.

Ambiguous summaries were left in place and flagged. No abilities were invented.

Because those assets change combat (lightning against the fourteen Norse cards) and the text clients display, myth and myth-server need to bump their Yggdrasil pin after this merges. That bump is not part of this change.

| Id | Name | Ability text | Result | Fixed or flagged |
| --- | --- | --- | --- | --- |
| EG17 | ISIS | Choose one mode on play. Reweave the Living: Deal 3 Arcane damage to one enemy in the opposing lane paired with Isis's friendly lane. Protective Magic: Resurrect one allied Human or Hero from its owner's fallen pile into an empty space in either friendly lane at 3 current Power, then give it Ward. Cap revived Power at printed Power, clear temporary statuses, and do not trigger On Play. Each physical copy can be resurrected once per match. | Pass | Authored Egyptian card. Not in the three-faction battle catalog. Matches its text. |
| GR01 | HOPLITE | A measured spear thrust or a steadfast shield. Choose one mode on deployment. | Pass | Modes match the written rules. |
| GR02 | PELTAST | Split your javelins between enemies or cover another Human's retreat. | Pass | Modes match the written rules. |
| GR03 | GREEK ARCHER | Choose a stronger shot or a covered retreat. The shot resolves before movement. | Pass | Modes match the written rules. |
| GR04 | FIELD HEALER | Strengthen another mortal, or remove Silence and restore wounds. | Pass | Modes match the written rules. |
| GR05 | GRAIN FARMER | Supply another Human or restore a wounded Human. | Pass | Excluded from the battle deck. Builds and matches its text. |
| GR06 | TEMPLE PRIEST | Suppress an enemy mortal for this round, or shelter an allied mortal. | Pass | Modes match the written rules. |
| GR07 | AEGEAN SAILOR | Flanking Voyage: Move up to one other allied mortal from this lane to your other lane. If it moved, Boost it by 1. Read the Currents: Give Water Resistance 1 to up to two different allies in this lane through the end of next round. Water Resistance uses the highest value, never adds. | Pass | Fixed summary: it copied Field Healer. Modes were already correct. |
| GR08 | KING AGAMEMNON | Rally Greek Humans, or protect a companion holding the standard. | Pass | Excluded from the battle deck. Builds and matches its text. |
| GR09 | HERACLES | Strike with heroic strength, or cleanse, heal and protect an ally. | Pass | Modes match the written rules. |
| GR10 | ACHILLES | Charge beside Greek Humans, or lend your protection to a mortal. | Pass | Modes match the written rules. |
| GR11 | PERSEUS | Suppress a dangerous enemy, or rescue and shield a mortal. | Pass | Modes match the written rules. |
| GR12 | THESEUS | Reinforce a lane with a Human, or guide a wounded mortal to safety. | Pass | Modes match the written rules. |
| GR13 | ODYSSEUS | Choose a tactical arrival. | Pass | Flagged: ability summary is only "Choose a tactical arrival." Mode rules are specific and match the code. |
| GR14 | ATALANTA | Choose a tactical arrival. | Pass | Flagged: ability summary is only "Choose a tactical arrival." Mode rules are specific and match the code. |
| GR15 | ZEUS | Choose split Lightning removal or protect two companions. | Pass | Modes match the written rules. |
| GR16 | POSEIDON | Choose a tactical arrival. | Pass | Flagged: ability summary is only "Choose a tactical arrival." Mode rules are specific and match the code. |
| GR17 | ATHENA | Choose a tactical arrival. | Pass | Flagged: ability summary is only "Choose a tactical arrival." Mode rules are specific and match the code. |
| GR18 | HADES | Choose a tactical arrival. | Pass | Flagged: ability summary is only "Choose a tactical arrival." Mode rules are specific and match the code. |
| GR19 | APOLLO | Choose a tactical arrival. | Pass | Flagged: ability summary is only "Choose a tactical arrival." Mode rules are specific and match the code. |
| GR20 | ARTEMIS | Choose a tactical arrival. | Pass | Flagged: ability summary is only "Choose a tactical arrival." Mode rules are specific and match the code. |
| NO01 | RAIDER | Sacrifice a prepared Human for pressure, or rescue a wounded mortal. | Pass | Modes match the written rules. |
| NO02 | SHIELDBEARER | Stand against a Hero or God, or protect another mortal attacker. | Pass | Modes match the written rules. |
| NO03 | HUNTER | Finish a wounded enemy, or shoot and independently recover a Human. | Pass | Modes match the written rules. |
| NO04 | SKALD | Support a Hero attack and leave a final deed when prepared to fall. | Pass | Modes match the written rules. |
| NO05 | LONGSHIP SAILOR | Concentrate a mortal attacker, or clear dangerous weather and recover an ally. | Pass | Modes match the written rules. |
| NO06 | RUNE CARVER | Unravel a protected target or inscribe protection on a mortal ally. | Pass | Modes match the written rules. |
| NO07 | BERSERKER | Battle Frenzy: Pay 1 Power, then deal 3 Physical damage to up to one enemy in this lane. Hold Through the Pain: Pay 1 Power, Boost up to one other allied mortal in this lane by 1, then give this Berserker Ward. | Pass | Fixed summary (Zeus thunderbolt default). Cleared leaked Lightning Immunity. |
| NO08 | JARL | Call the Warband: Boost each of up to two different other allied Norse Humans in this lane by 1. Shelter the Warband: Heal each of up to two different other allied Norse Humans in this lane for 2. | Pass | Fixed summary (Zeus thunderbolt default). Cleared leaked Lightning Immunity. |
| NO09 | SIGURD | Fafnir's Bane: Deal 2 Physical damage to up to one enemy in this lane. If it has at least 6 current Power immediately before the hit, instead deal 4 Physical damage ignoring Armor. Counsel of the Birds: Give Sigurd Ward, and give Ward to up to one other allied Hero in this lane. | Pass | Fixed summary (Zeus thunderbolt default). Cleared leaked Lightning Immunity. |
| NO10 | SIGMUND | Sword of the Volsungs: Deal 2 Physical damage to up to one enemy in this lane. A Father's Legacy: Boost up to one other allied Hero in this lane by 1 and give that same Hero Armor 1 through the end of next round. | Pass | Fixed summary (Zeus thunderbolt default). Cleared leaked Lightning Immunity. |
| NO11 | BRYNHILDR | Teach the Victory Runes: Deal 2 Physical damage to up to one enemy in this lane, then Boost up to one other allied Hero in this lane by 1. These clauses are independent. Break the Enchanted Sleep: Cleanse up to two different allies in this lane, then give Ward to up to one of those selected allies. | Pass | Fixed summary (Zeus thunderbolt default). Cleared leaked Lightning Immunity. |
| NO12 | HERVOR | Tyrfing's Price: Pay 2 Power, then deal 4 Physical damage to up to one enemy in this lane, ignoring Armor. Draw the Cursed Blade: Pay 1 Power, give Hervor Ward, then deal 1 Physical damage to up to one enemy in this lane. | Pass | Fixed summary (Zeus thunderbolt default). Cleared leaked Lightning Immunity. |
| NO13 | EGIL SKALLAGRIMSSON | Turn the Runes: Silence up to one enemy mortal in this lane through the end of next round, then deal 1 Arcane damage to that same target. Correct the Runes: Cleanse up to one ally in this lane and heal that same ally for 2, then Forecast 1 independently. | Pass | Fixed summary (Zeus thunderbolt default). Cleared leaked Lightning Immunity. |
| NO14 | VOLUND | Masterwork Weapon: Boost up to one other ally in this lane by 2. Masterwork Armor: Heal up to one allied mortal in this lane for 2, then give that same mortal Armor 1 through the end of next round. | Pass | Fixed summary (Zeus thunderbolt default). Cleared leaked Lightning Immunity. |
| NO15 | ODIN | Gungnir and Foresight: Pay 2 Power, deal 3 Physical damage to up to one enemy in this lane ignoring Armor, then Forecast 2. Wisdom at a Price: Pay 2 Power. Draw two mortals, resolving the hand limit after each draw, then put one mortal from your hand on the bottom of your deck if any is present; this return is mandatory. Boost up to one other allied Hero in this lane by 1 independently. | Pass | Fixed summary (Zeus thunderbolt default). Cleared leaked Lightning Immunity. |
| NO16 | THOR | Mjolnir's Strike: Deal 3 Lightning damage to up to one enemy in this lane; deal 5 instead if it has at least 6 current Power immediately before the hit. Defender of the Hall: Give Armor 1 through the end of next round to up to two different other allies in this lane. Give Thor Ward independently. | Pass | Fixed summary (it described the 4-then-2 thunderbolt). Cleared leaked Lightning Immunity so printed Resistance 1 applies. This is the catalog Thor. |
| NO16 | THOR | Choose one mode on play. Mjolnir's Strike: Deal 4 Lightning damage to one enemy in the opposing lane paired with Thor's friendly lane. If that enemy had at least 8 current Power immediately before this hit, deal 2 additional Lightning damage to it as part of the same hit. Stand with the Shield-Bearers: Give Armor 1 to up to two other allies in Thor's friendly lane until the end of the next round. | Pass | Flagged duplicate NO16. Prototype, not in the battle catalog: cost 9, power 9, Lightning Resistance 2, bonus at 8 Power. Catalog Thor is Norse/Thor.asset. |
| NO17 | LOKI | False Advance: Move up to one Illusion created by this deployment to your other lane. If it moved, Boost it by 1. Concealed Approach: Give Ward to up to one ally in Loki's lane, including Loki or an Illusion. | Pass | Fixed summary (Zeus thunderbolt default). Cleared leaked Lightning Immunity. Excluded from the battle deck; tested. |
| NO18 | FREYJA | Lend the Falcon Cloak: Move up to one allied Hero from your other lane into this lane. If it moved, Boost it by 1. Return from Folkvangr: Revive up to one eligible friendly fallen Norse Hero at 2 Power into an empty space in Freyja's lane. | Pass | Fixed summary (Zeus thunderbolt default). Cleared leaked Lightning Immunity. |
| NO19 | TYR | The Price of Binding: Pay 2 Power. Remove Ward from up to one enemy in this lane, then deal 2 Physical damage to that same target ignoring Armor. Keep the Oath: Pay 2 Power. Boost each of up to two different other allies in this lane by 1, give each Ward, and give each Anchor through the end of next round. Each Ward lasts until consumed or the target leaves play. | Pass | Fixed summary (Zeus thunderbolt default). Cleared leaked Lightning Immunity. |
| NO20 | HEL | Close the Hall: Banish up to two different enemy mortals from the enemy fallen pile, then deal 1 Arcane damage to up to one enemy in this lane. These clauses are independent. Hall of the Departed: Revive up to two different eligible friendly fallen Humans at 2 Power each into empty friendly spaces in either lane, one at a time. | Pass | Fixed summary (Zeus thunderbolt default). Cleared leaked Lightning Immunity. |
| RO01 | LEGIONARY | Form beside a Hoplite or Standard Bearer to turn Boost into a stronger strike. | Pass | Excluded from the battle deck. Builds and matches its text. |
| RO02 | VELITES | Skirmish alongside a Legionary, or reinforce one for a later strike. | Pass | Modes match the written rules. |
| RO03 | SCORPIO CREW | Formation artillery with a two-part setup and fortified Defense. | Pass | Modes match the written rules. |
| RO04 | FIELD MEDIC | Wounded fighter orders and conditional recovery. | Pass | Modes match the written rules. |
| RO05 | STANDARD BEARER | Order an existing Roman mortal to strike or protect a formation member. | Pass | Modes match the written rules. |
| RO06 | AUGUR | Fragile Arcane skirmisher with private Forecast and partner protection. | Pass | Modes match the written rules. |
| RO07 | VESTAL ATTENDANT | Order a hearth partner to strike or recover a silenced Roman. | Pass | Modes match the written rules. |
| RO08 | KING NUMA POMPILIUS | Mid-cost formation stabilizer with reach into Heroes. | Pass | Modes match the written rules. |
| RO09 | AENEAS | Move a founder or protect one or two Humans. | Pass | Modes match the written rules. |
| RO10 | ROMULUS | Twin or Mars supported strike and shared growth. | Pass | Modes match the written rules. |
| RO11 | REMUS | Twin follow-up strike or formation reinforcement. | Pass | Modes match the written rules. |
| RO12 | HORATIUS COCLES | Fortified bridge holder with a Mucius bond. | Pass | Modes match the written rules. |
| RO13 | GAIUS MUCIUS SCAEVOLA | Pay a survivable wound for a precise hit or protect an ally. | Pass | Modes match the written rules. |
| RO14 | CAMILLA | Mortal-focused precision strike and mobile rescue. | Pass | Modes match the written rules. |
| RO15 | JUPITER | Choose one mode on play. Skybolt: Deal 3 Lightning damage to one enemy in the opposing lane paired with Jupiter's friendly lane. Oath of the Sky: Give Ward to up to two other allies in Jupiter's friendly lane. | Pass | Flagged duplicate RO15. Prototype, not in the battle catalog: cost 9, power 9, Lightning Resistance 2, Skybolt. Catalog Jupiter is Roman/Jupiter.asset. |
| RO15 | JUPITER | Lightning and cross-faction father–son synergy. | Pass | Catalog Jupiter. Same id RO15 as the root prototype, different text and numbers. |
| RO16 | NEPTUNE | Bounded two-target removal or weather evacuation. | Pass | Modes match the written rules. |
| RO17 | MARS | Founder-supported strike or reinforcement for one twin. | Pass | Modes match the written rules. |
| RO18 | MINERVA | Mortal passive suppression or precise repair of a key investment. | Pass | Modes match the written rules. |
| RO19 | JANUS | Lane transition and Aeneas strike enabler. | Pass | Modes match the written rules. |
| RO20 | VESTA | Hearth partner orders and recovery for wounded Romans. | Pass | Modes match the written rules. |

63 authored assets. All passed.
