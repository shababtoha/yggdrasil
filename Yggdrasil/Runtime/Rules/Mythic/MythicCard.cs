#nullable disable
using System;
using System.Collections.Generic;

namespace Yggdrasil.Rules.Mythic
{
    public enum CardClass { Human, Hero, God, Token }
    public enum DamageKind { Physical, Lightning, Water, Arcane }
    public enum PlayStance { Offense, Defense }

    /// <summary>Printed passives. Silence turns every one of them off.</summary>
    [Flags]
    public enum Passive
    {
        None = 0,
        /// <summary>Achilles: takes damage only from Ranged sources.</summary>
        InvulnerableExceptRanged = 1 << 0,
        /// <summary>Baldr: Power can't be damaged, Boosted, healed or reduced.</summary>
        Unchanging = 1 << 1,
        /// <summary>Heracles: Physical damage halved, rounded up.</summary>
        HalvePhysical = 1 << 2,
        /// <summary>Athena: all damage halved, rounded up.</summary>
        HalveAll = 1 << 3,
        /// <summary>Sigmund: once, lethal damage leaves him at 1.</summary>
        Unbroken = 1 << 4,
        /// <summary>Jarl: another allied Norse Human here defeated, Boost 1 (max 2).</summary>
        RememberTheFallen = 1 << 6,
        /// <summary>Aquilifer: when defeated, other allied Romans here are Weakened 1.</summary>
        LostEagle = 1 << 8,
        /// <summary>Agamemnon: round end with two other allied Greek Humans here, Boost 1 (max 2).</summary>
        MusteredHost = 1 << 9,
        /// <summary>Loki: arrives with two 1-Power Illusions that die with him.</summary>
        IllusionArrival = 1 << 12,
        /// <summary>Berserker: at the end of each round, if wounded, deal 1 to an enemy here.</summary>
        Bloodied = 1 << 13,
    }

    /// <summary>One printed v0.3 card. Immutable; the match never edits it.</summary>
    public sealed class MythicCard
    {
        public string Id { get; }
        public string Name { get; }
        public string Faction { get; }
        public CardClass Class { get; }
        public int Cost { get; }
        public int Power { get; }
        public bool Ranged { get; }
        public int Armor { get; internal set; }
        public bool LightningImmune { get; internal set; }
        public int LightningResistance { get; internal set; }
        public bool WaterImmune { get; internal set; }
        public int WaterResistance { get; internal set; }
        public int ArcaneResistance { get; internal set; }
        public Passive Passives { get; internal set; }
        /// <summary>Formation N; 0 when the card has none. <see cref="RallyFormation"/> replaces it after a lost round.</summary>
        public int Formation { get; internal set; }
        public int RallyFormation { get; internal set; }
        public string PassiveText { get; internal set; } = "";
        public string OffenseName { get; internal set; } = "";
        public string OffenseText { get; internal set; } = "";
        public string DefenseName { get; internal set; } = "";
        public string DefenseText { get; internal set; } = "";
        /// <summary>Gods only: the passive that works in the God's lane, as a patron or while the God stands there unsilenced.</summary>
        public string PatronName { get; internal set; } = "";
        public string PatronText { get; internal set; } = "";
        public string Myth { get; internal set; } = "";
        public string Counters { get; internal set; } = "";

        public bool IsGod => Class == CardClass.God;
        public bool IsMortal => Class == CardClass.Human || Class == CardClass.Hero;
        public bool IsToken => Class == CardClass.Token || Id.EndsWith("T", StringComparison.Ordinal);

        internal MythicCard(string id, string name, string faction, CardClass cls, int cost, int power, bool ranged = false)
        {
            Id = id; Name = name; Faction = faction; Class = cls; Cost = cost; Power = power; Ranged = ranged;
        }

        public bool Has(Passive passive) => (Passives & passive) == passive && passive != Passive.None;

        internal MythicCard O(string name, string text) { OffenseName = name; OffenseText = text; return this; }
        internal MythicCard D(string name, string text) { DefenseName = name; DefenseText = text; return this; }
        internal MythicCard P(string text, Passive passive = Passive.None) { PassiveText = text; Passives |= passive; return this; }
        internal MythicCard G(string name, string text) { PatronName = name; PatronText = text; return this; }
        internal MythicCard M(string myth, string counters) { Myth = myth; Counters = counters; return this; }

        public override string ToString() => Name + " (" + Id + ")";
    }

    /// <summary>
    /// The v0.3 card set: 20 Greek, 21 Norse (with Baldr), 20 Roman, and two summoned tokens.
    /// Card ids match the earlier sets so existing art keeps its mapping. Baldr is NO21.
    /// </summary>
    public static class MythicCatalog
    {
        public const string Greek = "GREEK";
        public const string Norse = "NORSE";
        public const string Roman = "ROMAN";
        public const string HunterTokenId = "GR20T";
        public const string IllusionTokenId = "NO17T";

        static readonly Dictionary<string, MythicCard> byId = new Dictionary<string, MythicCard>(StringComparer.Ordinal);
        static readonly List<MythicCard> playable = new List<MythicCard>();

        public static IReadOnlyList<MythicCard> All => playable;

        public static MythicCard Get(string id)
        {
            if (id == null || !byId.TryGetValue(id, out MythicCard card)) throw new KeyNotFoundException("Unknown v0.3 card: " + id);
            return card;
        }

        public static bool TryGet(string id, out MythicCard card)
        {
            card = null;
            return id != null && byId.TryGetValue(id, out card);
        }

        public static List<MythicCard> Faction(string faction) => playable.FindAll(c => c.Faction == faction);
        public static List<MythicCard> Gods(string faction) => playable.FindAll(c => c.Faction == faction && c.IsGod);
        public static List<MythicCard> Mortals(string faction) => playable.FindAll(c => c.Faction == faction && c.IsMortal);

        static MythicCard Add(MythicCard card, bool token = false)
        {
            byId.Add(card.Id, card);
            if (!token) playable.Add(card);
            return card;
        }

        static MythicCatalog()
        {
            // ---------------- Greek: balanced ----------------
            Add(new MythicCard("GR01", "Hoplite", Greek, CardClass.Human, 2, 3)).P("Armor 1.")
                .O("Spear Thrust", "Deal 1 to an enemy in either lane.")
                .D("Shield Wall", "An allied Human here gets Armor 1 through next round. Rally: Armor 2 instead.")
                .M("The bronze-shielded citizen soldier of the phalanx.", "Armor-ignoring damage, Rune Carver.").Armor = 1;
            Add(new MythicCard("GR02", "Peltast", Greek, CardClass.Human, 2, 2))
                .O("Javelin Volley", "Deal 1 to two different enemies here.")
                .D("Skirmish", "Move another allied Human here to your other lane and Boost it 1.")
                .M("Light Thracian javelin troops who struck and withdrew.", "Armor.");
            Add(new MythicCard("GR03", "Cretan Archer", Greek, CardClass.Human, 3, 3, ranged: true))
                .O("Aimed Shot", "Deal 2 to an enemy in either lane.")
                .D("Covering Volley", "Give an ally here Ward.")
                .M("Crete was famed for its hired archers.", "Ward, Armor.");
            Add(new MythicCard("GR04", "Asclepiad Healer", Greek, CardClass.Human, 2, 2))
                .O("Strengthen", "Boost another mortal here 1.")
                .D("Asclepius's Art", "Cleanse an ally here and heal it 3.")
                .M("Followers of Asclepius, god of medicine.", "Burst damage that kills outright.");
            Add(new MythicCard("GR05", "Demeter's Farmer", Greek, CardClass.Human, 1, 2))
                .O("Harvest", "Boost another Human here 2.")
                .D("Bread", "Heal a Human here 2.")
                .M("Demeter gave grain and farming to mortals.", "Anything; it is a cheap filler.");
            Add(new MythicCard("GR06", "Temple Priest", Greek, CardClass.Human, 2, 2))
                .O("Rite of Unbinding", "Remove Ward and Armor from an enemy mortal in either lane, then deal 1 to it.")
                .D("Purification", "Cleanse an ally here.")
                .M("Priests performed purification rites.", "Silence on the priest first.");
            Add(new MythicCard("GR07", "Aegean Sailor", Greek, CardClass.Human, 3, 3))
                .O("Island Hop", "Move another allied mortal here to your other lane and Boost it 1.")
                .D("Know the Sea", "Two allies here get Water Resistance 2 and heal 1.")
                .M("Greek sea traders and colonists.", "Damage on the unit it moved.");
            Add(new MythicCard("GR08", "King Agamemnon", Greek, CardClass.Human, 4, 4))
                .P("Mustered Host: at round end, with two other allied Greek Humans here, Boost self 1 (max 2).", Passive.MusteredHost)
                .O("Lead the Achaeans", "Boost two other Greek Humans here 1.")
                .D("High King's Guard", "Give a Human here Ward and Anchor.")
                .M("Commander of the Greek host at Troy.", "Spread damage, Destroy.");
            Add(new MythicCard("GR10", "Achilles", Greek, CardClass.Hero, 5, 4))
                .P("Invulnerable except to Ranged damage (his heel).", Passive.InvulnerableExceptRanged)
                .O("Wrath", "Deal 4 to an enemy in either lane.")
                .D("Patroclus in His Armor", "Give another Hero here Ward and Boost 1.")
                .M("Dipped in the Styx except at the heel.", "Ranged units, Loki's Mistletoe, Silence.");
            Add(new MythicCard("GR09", "Heracles", Greek, CardClass.Hero, 6, 6))
                .P("Nemean Lion Hide: Physical damage to him is halved, rounded up.", Passive.HalvePhysical)
                .O("Labour", "Deal 4 to an enemy in either lane; 6 instead to a God or a unit with 6+ Power.")
                .D("Hold Up the Sky", "Every ally here gets Armor 1 through next round.")
                .M("Strongest hero; held the sky for Atlas.", "Lightning and Arcane damage, Tyr's Binding, Hades.");
            Add(new MythicCard("GR11", "Perseus", Greek, CardClass.Hero, 4, 4))
                .O("Medusa's Head", "Petrify an enemy mortal in either lane (Silence it; it can't gain Power through next round), then deal 2 to it.")
                .D("Mirror Shield", "Give an ally here Ward.")
                .M("Beheaded Medusa using Athena's polished shield.", "Cleanse.");
            Add(new MythicCard("GR12", "Theseus", Greek, CardClass.Hero, 4, 4))
                .O("Slay the Minotaur", "Deal 3 to the highest-Power enemy here.")
                .D("Ariadne's Thread", "Move an ally from your other lane here and heal it 3.")
                .M("Killed the Minotaur, escaped the Labyrinth by a thread.", "Ward on the big unit, Anchor.");
            Add(new MythicCard("GR13", "Odysseus", Greek, CardClass.Hero, 4, 3))
                .O("Trojan Horse", "Move an enemy here to its other lane, then deal 3 to it.")
                .D("\"Nobody\"", "Swap two of your allies between lanes; Odysseus can't be targeted by enemies through next round.")
                .M("The trickster who won Troy and fooled the Cyclops.", "Anchor.");
            Add(new MythicCard("GR14", "Atalanta", Greek, CardClass.Hero, 3, 3, ranged: true))
                .O("First Blood", "Deal 2, ignoring Armor, to an enemy in either lane.")
                .D("Fleetest Runner", "Move herself to your other lane and gain Ward.")
                .M("Fastest runner; drew first blood on the Calydonian Boar.", "Ward.");
            Add(new MythicCard("GR15", "Zeus", Greek, CardClass.God, 6, 5)).P("Lightning Immunity.")
                .O("Thunderbolt", "Deal 5 Lightning to the highest-Power enemy in either lane.")
                .D("Oath-Keeper", "Give two other allies here Ward.")
                .G("Thunder of Olympus", "At round end, deal 1 Lightning to the highest-Power enemy here if it has 3 or more Power; 2 if it is Boosted, 3 if it is Boosted 2 or more.")
                .M("King of the gods; thunderbolt; guardian of oaths.", "Lightning Resistance, Ward, Baldr as a decoy.").LightningImmune = true;
            Add(new MythicCard("GR16", "Poseidon", Greek, CardClass.God, 6, 4)).P("Water Immunity.")
                .O("Tidal Wave", "Deal 1 Water to every enemy here now, then flood the enemy side of this lane: 1 Water damage to every enemy there at the start of the next 2 rounds.")
                .D("Calm Seas", "Move up to two allies here to your other lane; give each Ward.")
                .G("Earthshaker", "At the start of rounds 3, 6 and 9, deal 1 Water to every enemy here.")
                .M("God of the sea and storms.", "Water Resistance, playing narrow, moving out.").WaterImmune = true;
            Add(new MythicCard("GR18", "Hades", Greek, CardClass.God, 7, 6))
                .O("Claim the Soul", "Destroy an enemy mortal in either lane and Banish it.")
                .D("Orpheus's Bargain", "Revive an allied mortal here at 4 Power.")
                .G("Realm of the Dead", "Enemies defeated here are Banished. Once a round, when that happens, Boost your weakest ally here 1.")
                .M("Ruler of the underworld; the dead never leave his realm.", "Ward blocks the Destroy. Gods are immune.");
            Add(new MythicCard("GR17", "Athena", Greek, CardClass.God, 4, 5))
                .P("Aegis: damage to Athena is halved, rounded up.", Passive.HalveAll)
                .O("Outmaneuver", "Move up to two enemies here to their other lane; deal 2 to each one moved.")
                .D("Owl's Counsel", "Two allies here get Armor 1 and Anchor through next round.")
                .G("Aegis", "The first damage to an ally here each round is reduced by 1.")
                .M("Goddess of wisdom and strategic war; carries the Aegis.", "Anchor, Arcane damage.");
            Add(new MythicCard("GR19", "Apollo", Greek, CardClass.God, 5, 4, ranged: true))
                .O("Plague Arrows", "Deal 1 to every enemy here now and again at the start of next round.")
                .D("Paean", "Cleanse two allies and heal each 3.")
                .G("Healer", "At round end, Cleanse your most wounded ally here and heal it 1.")
                .M("Sent plague arrows on the Greeks at Troy; god of healing.", "Armor 1 cancels every hit; Ward.");
            Add(new MythicCard("GR20", "Artemis", Greek, CardClass.God, 5, 4, ranged: true))
                .O("Hunt the Wounded", "Deal 3 to an enemy in either lane; Destroy it instead if it is a wounded mortal.")
                .D("Sacred Hunt", "Summon two 2-Power Ranged Hunters beside her.")
                .G("Huntress", "Allies here deal 2 more damage to wounded enemies.")
                .M("Goddess of the hunt.", "Healing, Ward, spread damage vs Hunters.");

            // ---------------- Norse: damage ----------------
            Add(new MythicCard("NO01", "Raider", Norse, CardClass.Human, 2, 2))
                .O("Strike Fast", "Deal 1 to an enemy in either lane. Raid: Boost self 2.")
                .D("Carry Off the Plunder", "Move a wounded ally here to your other lane and heal it 2.")
                .M("Viking coastal raiders.", "Armor (blocks the 1 damage, so no Raid).");
            Add(new MythicCard("NO02", "Shieldbearer", Norse, CardClass.Human, 2, 2))
                .O("Stand Against the Mighty", "If an enemy Hero or God is opposite, Boost self 2.")
                .D("Shield Wall", "Give another ally here Ward and Anchor.")
                .M("The skjaldborg, the Viking shield wall.", "Spread damage.");
            Add(new MythicCard("NO03", "Hunter", Norse, CardClass.Human, 3, 3, ranged: true))
                .O("Finish the Quarry", "Deal 1 to an enemy in either lane; 3 instead if it is wounded.")
                .D("Snare", "Anchor an enemy here through next round and deal 1 to it.")
                .M("Hunters of the northern forests.", "Healing, Ward.");
            Add(new MythicCard("NO04", "Skald", Norse, CardClass.Human, 1, 1))
                .O("Saga of Deeds", "Boost a Hero here 2. Last Deed: Boost a Hero here 1.")
                .D("Kenning of Courage", "Cleanse a Hero here and give it Ward.")
                .M("Poets who kept heroes' fame alive in verse.", "Kill the Hero first.");
            Add(new MythicCard("NO05", "Longship Sailor", Norse, CardClass.Human, 3, 3)).P("Water Resistance 1.")
                .O("Come Ashore", "Move an ally from your other lane here; Boost it 1; it deals 1 to an enemy in either lane.")
                .D("Ride the Storm", "Remove Flood from your side of this lane; two allies here get Water Resistance 1.")
                .M("Longships let raiders strike anywhere.", "Damage before it lands.").WaterResistance = 1;
            Add(new MythicCard("NO06", "Rune Carver", Norse, CardClass.Human, 2, 2))
                .O("Break the Rune", "Remove Ward and Armor from an enemy in either lane, then deal 1 Arcane to it.")
                .D("Ward Rune", "Give an allied mortal here Ward.")
                .M("Runes were carved for protection and curses.", "Silence.");
            Add(new MythicCard("NO07", "Berserker", Norse, CardClass.Human, 3, 3))
                .P("Bloodied: at the end of each round, if Berserker is wounded, he deals 1 to an enemy here.", Passive.Bloodied)
                .O("Berserkergang", "Pay 1 Power, deal 3 to an enemy in either lane. Last Deed: deal 1 to an enemy here.")
                .D("Bite the Shield", "Pay 1 Power, gain Ward, Boost another mortal here 1.")
                .M("Frenzied warriors who felt no pain.", "Silence, Ward, Armor.");
            Add(new MythicCard("NO08", "Jarl", Norse, CardClass.Human, 4, 3))
                .P("Remember the Fallen: when another allied Norse Human here is defeated, Boost self 1 (max 2).", Passive.RememberTheFallen)
                .O("Call the Warband", "Boost two other Norse Humans here 1; each deals 1 to an enemy in either lane. Rally: three instead.")
                .D("Hall Feast", "Heal two Norse Humans here 2.")
                .M("A chieftain who fed and led his warband.", "Spread damage, Hades's banish.");
            Add(new MythicCard("NO09", "Sigurd", Norse, CardClass.Hero, 5, 4))
                .O("Fafnir's Bane", "Deal 3, ignoring Armor, to an enemy in either lane; 5 instead to a unit with 6+ Power.")
                .D("Dragon's Blood", "Sigurd gains Ward and Armor 1 through next round, and you see two random cards in the opponent's hand.")
                .M("Slew the dragon Fafnir.", "Go wide, Ward.");
            Add(new MythicCard("NO10", "Sigmund", Norse, CardClass.Hero, 4, 4))
                .P("Unbroken: once, when damage would defeat him, he survives at 1.", Passive.Unbroken)
                .O("Gram", "Deal 3 to an enemy in either lane.")
                .D("Volsung Legacy", "Another Hero here gets Boost 1 and Armor 1 through next round.")
                .M("Pulled Gram from the tree Branstock.", "Destroy, Silence.");
            Add(new MythicCard("NO11", "Brynhildr", Norse, CardClass.Hero, 4, 4))
                .O("Valkyrie's Spear", "Deal 3 to an enemy in either lane, then Boost another Hero here 1.")
                .D("Chooser of the Slain", "The next allied Hero defeated here this round or next returns at 2 Power.")
                .M("A valkyrie and shieldmaiden.", "Hades's banish, Silence.");
            Add(new MythicCard("NO12", "Hervor", Norse, CardClass.Hero, 4, 5))
                .O("Tyrfing", "Pay 2 Power, deal 4 ignoring Armor to an enemy in either lane. Curse: if the target survives, Hervor takes 2.")
                .D("Waking of Angantyr", "Revive an allied Norse Hero here at 2 Power.")
                .M("Tyrfing was a cursed sword that had to kill each time it was drawn.", "Ward, Hades.");
            Add(new MythicCard("NO13", "Egil Skallagrimsson", Norse, CardClass.Hero, 3, 3))
                .O("Nithing Pole", "Silence an enemy mortal in either lane through next round, then deal 1 Arcane to it.")
                .D("Healing Runes", "Cleanse an ally here and heal it 3.")
                .M("Warrior-poet who raised a cursing pole and carved healing runes.", "Cleanse.");
            Add(new MythicCard("NO14", "Volund", Norse, CardClass.Hero, 4, 3))
                .O("Masterwork Blade", "Boost another ally here 2; it deals 1 to an enemy in either lane.")
                .D("Masterwork Mail", "An ally here gets Armor 2 through next round.")
                .M("The legendary master smith.", "Kill the boosted ally; Rune Carver.");
            Add(new MythicCard("NO15", "Odin", Norse, CardClass.God, 6, 5))
                .O("Gungnir", "Deal 4 to an enemy in either lane. Ward and Armor can't block it.")
                .D("Hugin and Munin", "Draw 2 cards, return a Human or Hero to the bottom of your deck, and see the opponent's hand.")
                .G("Valhalla", "Heroes played here get Boost 2. The first allied Hero defeated here each round returns to your hand.")
                .M("The Allfather; his spear never missed.", "Baldr, Invulnerable, Tyr's Binding.");
            Add(new MythicCard("NO16", "Thor", Norse, CardClass.God, 7, 5)).P("Lightning Resistance 1.")
                .O("Mjolnir", "Deal 4 Lightning to an enemy in either lane, then 2 Lightning to a different enemy in either lane.")
                .D("Defender of Midgard", "Thor gains Ward; two allies here get Armor 1 through next round.")
                .G("Mjolnir", "At round end, deal 1 Lightning to the highest-Power enemy here. If it falls, the hammer returns and strikes the next one (up to 3 hits).")
                .M("Strongest god; his hammer always returned.", "Lightning Immunity, Ward, Numa's Peace.").LightningResistance = 1;
            Add(new MythicCard("NO19", "Tyr", Norse, CardClass.God, 4, 5))
                .O("Binding of Fenrir", "Pay 2 Power. Silence and Anchor an enemy in either lane; it can't deal damage through next round.")
                .D("Oath of Tyr", "Two allies here get Ward and Anchor through next round.")
                .G("Oath of Tyr", "Allies here take 1 less damage from every hit, but never less than 1.")
                .M("God of law; gave his hand so Fenrir could be bound.", "Cleanse.");
            Add(new MythicCard("NO18", "Freyja", Norse, CardClass.God, 5, 4))
                .O("Falcon Cloak", "Move a Hero from your other lane here, Boost it 1; it deals 2 to an enemy in either lane. If no Hero can move, Freyja deals 3 to an enemy in either lane instead.")
                .D("Half the Slain", "Revive an allied Norse mortal here at 4 Power.")
                .G("Half the Slain", "When any mortal here is defeated, on either side, Boost your strongest ally here 2 (each ally at most twice).")
                .M("Takes half the battle-dead to her hall.", "Hades's banish, Silence.");
            Add(new MythicCard("NO20", "Hel", Norse, CardClass.God, 6, 5)).P("Arcane Resistance 1.")
                .O("Claim the Unworthy", "Destroy an enemy mortal with 3 or less Power in either lane and Banish it.")
                .D("Halls of Eljudnir", "Revive two allied Humans here at 2 Power.")
                .G("Hel's Grip", "At round end, deal 2 Arcane to every wounded enemy here.")
                .M("Ruler of the dead who did not die in battle.", "Ward, Boost above 3, Hades's banish.").ArcaneResistance = 1;
            Add(new MythicCard("NO17", "Loki", Norse, CardClass.God, 4, 4))
                .P("Arrival: summon two 1-Power Illusions here. They die with Loki.", Passive.IllusionArrival)
                .O("Mistletoe", "Destroy an enemy in either lane that can't be damaged (Invulnerable or Unchanging); otherwise deal 3 to it.")
                .D("Shapeshift", "Give an ally here Ward.")
                .G("Trickery", "At the start of each round, summon a 1-Power Illusion here (at most 3 of them).")
                .M("Trickster and shapeshifter; killed Baldr with mistletoe.", "Spread damage, Silence.");
            Add(new MythicCard("NO21", "Baldr", Norse, CardClass.God, 5, 5))
                .P("Unchanging: his Power can't be damaged, Boosted, healed or reduced.", Passive.Unchanging)
                .O("Oath of All Things", "This round, enemy damage aimed at allies here must target Baldr instead.")
                .D("Light of Asgard", "Heal every ally here 3 and give Ward to two other allies here.")
                .G("Beloved", "The first ally played here each round gains Ward.")
                .M("Every thing swore never to harm him, except mistletoe.", "Loki's Mistletoe, Silence.");

            // ---------------- Roman: morale ----------------
            Add(new MythicCard("RO01", "Legionary", Roman, CardClass.Human, 2, 2)).P("Formation 1 (Rally: Formation 2).")
                .O("Pilum", "Strike 1 at an enemy in either lane.")
                .D("Testudo", "A Roman here gets Armor 1 and Anchor through next round.")
                .M("Heavy infantry; the tortoise shield formation.", "Spread damage, Arcane damage.").Formation = 1;
            Get("RO01").RallyFormation = 2;
            Add(new MythicCard("RO02", "Velites", Roman, CardClass.Human, 1, 2))
                .O("Javelin and Fall Back", "Strike 1 at an enemy in either lane, then you may move it to your other lane.")
                .D("Screen", "Give a Roman Human here Ward.")
                .M("Young skirmishers who threw javelins and fell back.", "Anything; it is a cheap opener.");
            Add(new MythicCard("RO03", "Scorpio Crew", Roman, CardClass.Human, 3, 2, ranged: true)).P("Formation 2.")
                .O("Bolt", "Strike 2 at an enemy in either lane.")
                .D("Entrench", "A Roman here gets Armor 1 and Anchor through next round.")
                .M("Crew of the torsion bolt-thrower.", "Kill it before Formation stacks.").Formation = 2;
            Add(new MythicCard("RO04", "Capsarius", Roman, CardClass.Human, 2, 2))
                .O("Back to the Line", "A wounded Roman here makes its Strike 1 at an enemy in either lane.")
                .D("Dress Wounds", "Cleanse a Roman here and heal it 3.")
                .M("Legion medics who bandaged wounds in the field.", "Burst damage.");
            Add(new MythicCard("RO05", "Aquilifer", Roman, CardClass.Human, 2, 2))
                .P("Lost Eagle: if Aquilifer is defeated, other allied Romans here are Weakened 1.", Passive.LostEagle)
                .O("Command", "Another Roman here makes its Strike 1 at an enemy in either lane.")
                .D("Raise the Eagle", "Boost two other Romans here 1.")
                .M("Carried the legion's eagle; losing it was disgrace.", "Ranged damage, Destroy.");
            Add(new MythicCard("RO06", "Augur", Roman, CardClass.Human, 1, 1))
                .O("Favorable Omen", "Boost another Roman here 1.")
                .D("Read the Birds", "Look at the top 3 cards of your deck and reorder them.")
                .M("Read the will of the gods from birds.", "Anything.");
            Add(new MythicCard("RO07", "Vestal Attendant", Roman, CardClass.Human, 2, 2))
                .O("Command (Arcane)", "Another Roman here makes its Strike 1 at an enemy in either lane, dealing Arcane damage.")
                .D("Vestal's Pardon", "Cleanse a Roman mortal here and give it Ward.")
                .M("Vestals could pardon a condemned person they met.", "Silence.");
            Add(new MythicCard("RO08", "Numa Pompilius", Roman, CardClass.Human, 3, 3))
                .O("The Ancile", "Give a Roman here Ward and Boost 1.")
                .D("Pax Numae", "No damage can be dealt to or by units in this lane for the rest of this round, including Ranged shots from the other lane.")
                .M("Peaceful king; Janus's temple was closed through his reign.", "Silence, Destroy, movement.");
            Add(new MythicCard("RO09", "Aeneas", Roman, CardClass.Hero, 4, 4)).P("Formation 1.")
                .O("Carry Anchises", "Move a Roman from your other lane here and Boost it 1.")
                .D("Shield of Vulcan", "Aeneas gets Armor 2 through next round; another Roman here gets Ward.")
                .M("Carried his father out of Troy.", "Arcane damage.").Formation = 1;
            Add(new MythicCard("RO10", "Romulus", Roman, CardClass.Hero, 4, 4)).P("Formation 2.")
                .O("Found the City", "Strike 2 at an enemy in either lane.")
                .D("Walls of Rome", "Two Romans here get Armor 1 and Anchor through next round.")
                .M("Founder of Rome; built its walls.", "Go tall, Silence.").Formation = 2;
            Add(new MythicCard("RO11", "Remus", Roman, CardClass.Hero, 3, 3))
                .O("Leap the Wall", "Strike 2 at an enemy in either lane, then you may move Remus to your other lane.")
                .D("The Other Twin", "If Romulus is here, Boost both 1; otherwise Boost Remus 1.")
                .M("Mocked his brother's wall by jumping over it.", "Ward.");
            Add(new MythicCard("RO12", "Horatius Cocles", Roman, CardClass.Hero, 4, 4)).P("Armor 1.")
                .O("At the Bridge", "Strike 1 at an enemy in either lane; Horatius gets Anchor through next round.")
                .D("Hold the Bridge", "Through next round, enemy damage aimed at allies in this lane must target Horatius.")
                .M("Held the bridge alone against the Etruscan army.", "Armor-ignoring damage, Silence, Arcane damage.").Armor = 1;
            Add(new MythicCard("RO13", "Mucius Scaevola", Roman, CardClass.Hero, 3, 3))
                .O("The Burned Hand", "Pay 1 Power, Strike 2 Arcane at an enemy in either lane.")
                .D("Porsena's Dread", "Silence an enemy mortal here through next round.")
                .M("Burned his own right hand to show Roman resolve.", "Cleanse.");
            Add(new MythicCard("RO14", "Camilla", Roman, CardClass.Hero, 3, 3)).P("Formation 1.")
                .O("Volscian Spear", "Strike 1 ignoring Armor at an enemy in either lane, then you may move her to your other lane.")
                .D("Swift as the Wind", "Camilla gains Ward and you may move a Roman here to your other lane.")
                .M("Warrior maiden so fast she could run over grain.", "Ward, Anchor.").Formation = 1;
            Add(new MythicCard("RO15", "Jupiter", Roman, CardClass.God, 6, 4)).P("Lightning Resistance 1.")
                .O("Optimus Maximus", "Strike 3 Lightning at an enemy in either lane, then Boost up to two other Romans here 1.")
                .D("Jupiter's Eagle", "Give two Romans here Ward.")
                .G("Optimus Maximus", "The first Roman played here each round gets Boost 1.")
                .M("Best and greatest king of the gods.", "Lightning Immunity, Destroy.").LightningResistance = 1;
            Add(new MythicCard("RO17", "Mars", Roman, CardClass.God, 5, 5))
                .O("Call to War", "Boost two other Romans here 1.")
                .D("Gradivus", "A Roman here gets Armor 1 through next round and makes its Strike 1.")
                .G("Gradivus", "Romans here deal 1 more damage. Mars Ultor: when a Roman here falls, Boost your strongest Roman here 1.")
                .M("God of war, father of Romulus and Remus.", "Kill Mars, spread damage.");
            Add(new MythicCard("RO18", "Minerva", Roman, CardClass.God, 4, 5))
                .O("Owl of Minerva", "See the opponent's hand, then Silence an enemy in either lane through next round and deal 3 Arcane to it.")
                .D("Craftwork", "Cleanse two Romans here; each gets Armor 1 through next round and Boost 1.")
                .G("Owl of Minerva", "The first enemy card played into this lane each round is Silenced through next round and takes 1 Arcane.")
                .M("Roman goddess of wisdom, crafts and strategy.", "Cleanse.");
            Add(new MythicCard("RO16", "Neptune", Roman, CardClass.God, 5, 5)).P("Water Immunity.")
                .O("Storm", "Strike 1 Water at up to three different enemies here.")
                .D("Fair Winds", "Move two Romans here to your other lane; give one Ward.")
                .G("Fair Winds", "At round end, Boost your lowest-Power Roman here 1 (each Roman at most twice).")
                .M("Roman god of the sea.", "Water Resistance, Armor.").WaterImmune = true;
            Add(new MythicCard("RO19", "Janus", Roman, CardClass.God, 4, 4))
                .O("Gates of War Open", "Command twice: two different other Romans here each make their Strike 1 at an enemy in either lane.")
                .D("Gates Closed", "Two Romans here get Ward and Boost 1.")
                .G("Beginnings", "At the start of rounds 3, 6 and 9, Boost your weakest non-God ally here 1. Each ally can gain this only once.")
                .M("Two-faced god of gates and beginnings.", "Silence turns off Beginnings where he stands.");
            Add(new MythicCard("RO20", "Vesta", Roman, CardClass.God, 5, 4))
                .O("Eternal Flame", "Command twice: two different other Romans here each make their Strike 1 at an enemy in either lane.")
                .D("Keep the Hearth", "Heal three Romans here 2; give one Ward.")
                .G("Sacred Hearth", "At round end, heal every wounded ally here 1.")
                .M("Goddess of the hearth whose flame must never go out.", "Spread damage, Silence.");

            // ---------------- Tokens ----------------
            Add(new MythicCard(HunterTokenId, "Hunter of Artemis", Greek, CardClass.Token, 0, 2, ranged: true)
                .M("Summoned by Artemis's Sacred Hunt.", ""), token: true);
            Add(new MythicCard(IllusionTokenId, "Illusion", Norse, CardClass.Token, 0, 1)
                .M("One of Loki's shapes. It dies with him.", ""), token: true);
        }
    }
}
