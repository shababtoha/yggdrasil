#nullable disable // Ported from the Unity client. Field layout matches the authored assets.
using System;
using System.Collections.Generic;

namespace Yggdrasil.Meta
{
    public sealed class CardCatalogEntry
    {
        public readonly string Id;
        public readonly string Name;
        public readonly string Faction;
        public readonly string Category;
        public readonly Rarity Rarity;

        public CardCatalogEntry(string id, string name, string faction, string category)
        {
            Id = id;
            Name = name;
            Faction = faction;
            Category = category;
            Rarity = CardRarity.FromCatalogue(category, id);
        }
    }

    /// <summary>
    /// Maps the design catalogue onto collection rarity.
    /// Gods are Legendary, heroes and demigods are Epic, and mortals are Common
    /// except the faction leaders listed in <see cref="MortalRarity"/>.
    /// </summary>
    public static class CardRarity
    {
        public static Rarity FromCatalogue(string category, string cardId)
        {
            if (string.Equals(category, "God", StringComparison.OrdinalIgnoreCase)) return Rarity.Legendary;
            if (string.Equals(category, "Hero", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(category, "Demigod", StringComparison.OrdinalIgnoreCase)) return Rarity.Epic;
            if (MortalRarity.IsRareMortal(cardId)) return Rarity.Rare;
            return Rarity.Common;
        }
    }

    /// <summary>
    /// The design catalogue marks every Human Common. These ids are the Rare mortals:
    /// the named leader that closes each faction's mortal block (GR08, RO08, NO08, EG08).
    /// </summary>
    public static class MortalRarity
    {
        static readonly HashSet<string> RareIds = new HashSet<string>(StringComparer.Ordinal)
        {
            "GR08",
            "RO08",
            "NO08",
            "EG08",
        };

        public static bool IsRareMortal(string cardId)
        {
            return cardId != null && RareIds.Contains(cardId);
        }
    }

    /// <summary>
    /// The 80 cards in Docs/Design/mythic-card-core-set-v0.1.json, including Egyptian.
    /// Identities are copied from that catalogue; rarity is derived, not copied.
    /// </summary>
    public static class CardCatalog
    {
        public static IReadOnlyList<CardCatalogEntry> All { get { return Entries; } }

        static readonly Dictionary<Rarity, CardCatalogEntry[]> ByRarity;

        static CardCatalog()
        {
            var groups = new Dictionary<Rarity, List<CardCatalogEntry>>();
            foreach (Rarity rarity in Enum.GetValues(typeof(Rarity)))
                groups[rarity] = new List<CardCatalogEntry>();
            for (int i = 0; i < Entries.Length; i++)
                groups[Entries[i].Rarity].Add(Entries[i]);

            ByRarity = new Dictionary<Rarity, CardCatalogEntry[]>();
            foreach (var pair in groups)
            {
                if (pair.Value.Count == 0)
                    throw new InvalidOperationException("Card pool has no " + pair.Key + " cards.");
                ByRarity[pair.Key] = pair.Value.ToArray();
            }
        }

        public static CardCatalogEntry Pick(Rarity rarity, IRandomSource rng)
        {
            CardCatalogEntry[] pool = ByRarity[rarity];
            return pool[rng.NextInt(pool.Length)];
        }

        static readonly CardCatalogEntry[] Entries = new CardCatalogEntry[]
        {
            new CardCatalogEntry("GR01", "Hoplite", "Greek", "Human"),
            new CardCatalogEntry("GR02", "Peltast", "Greek", "Human"),
            new CardCatalogEntry("GR03", "Greek Archer", "Greek", "Human"),
            new CardCatalogEntry("GR04", "Field Healer", "Greek", "Human"),
            new CardCatalogEntry("GR05", "Grain Farmer", "Greek", "Human"),
            new CardCatalogEntry("GR06", "Temple Priest", "Greek", "Human"),
            new CardCatalogEntry("GR07", "Aegean Sailor", "Greek", "Human"),
            new CardCatalogEntry("GR08", "King Agamemnon", "Greek", "Human"),
            new CardCatalogEntry("GR09", "Heracles", "Greek", "Hero"),
            new CardCatalogEntry("GR10", "Achilles", "Greek", "Hero"),
            new CardCatalogEntry("GR11", "Perseus", "Greek", "Hero"),
            new CardCatalogEntry("GR12", "Theseus", "Greek", "Hero"),
            new CardCatalogEntry("GR13", "Odysseus", "Greek", "Hero"),
            new CardCatalogEntry("GR14", "Atalanta", "Greek", "Hero"),
            new CardCatalogEntry("GR15", "Zeus", "Greek", "God"),
            new CardCatalogEntry("GR16", "Poseidon", "Greek", "God"),
            new CardCatalogEntry("GR17", "Athena", "Greek", "God"),
            new CardCatalogEntry("GR18", "Hades", "Greek", "God"),
            new CardCatalogEntry("GR19", "Apollo", "Greek", "God"),
            new CardCatalogEntry("GR20", "Artemis", "Greek", "God"),
            new CardCatalogEntry("RO01", "Legionary", "Roman", "Human"),
            new CardCatalogEntry("RO02", "Velites", "Roman", "Human"),
            new CardCatalogEntry("RO03", "Scorpio Crew", "Roman", "Human"),
            new CardCatalogEntry("RO04", "Field Medic", "Roman", "Human"),
            new CardCatalogEntry("RO05", "Standard Bearer", "Roman", "Human"),
            new CardCatalogEntry("RO06", "Augur", "Roman", "Human"),
            new CardCatalogEntry("RO07", "Vestal Attendant", "Roman", "Human"),
            new CardCatalogEntry("RO08", "King Numa Pompilius", "Roman", "Human"),
            new CardCatalogEntry("RO09", "Aeneas", "Roman", "Hero"),
            new CardCatalogEntry("RO10", "Romulus", "Roman", "Hero"),
            new CardCatalogEntry("RO11", "Remus", "Roman", "Hero"),
            new CardCatalogEntry("RO12", "Horatius Cocles", "Roman", "Hero"),
            new CardCatalogEntry("RO13", "Gaius Mucius Scaevola", "Roman", "Hero"),
            new CardCatalogEntry("RO14", "Camilla", "Roman", "Hero"),
            new CardCatalogEntry("RO15", "Jupiter", "Roman", "God"),
            new CardCatalogEntry("RO16", "Neptune", "Roman", "God"),
            new CardCatalogEntry("RO17", "Mars", "Roman", "God"),
            new CardCatalogEntry("RO18", "Minerva", "Roman", "God"),
            new CardCatalogEntry("RO19", "Janus", "Roman", "God"),
            new CardCatalogEntry("RO20", "Vesta", "Roman", "God"),
            new CardCatalogEntry("NO01", "Raider", "Norse", "Human"),
            new CardCatalogEntry("NO02", "Shieldbearer", "Norse", "Human"),
            new CardCatalogEntry("NO03", "Hunter", "Norse", "Human"),
            new CardCatalogEntry("NO04", "Skald", "Norse", "Human"),
            new CardCatalogEntry("NO05", "Longship Sailor", "Norse", "Human"),
            new CardCatalogEntry("NO06", "Rune Carver", "Norse", "Human"),
            new CardCatalogEntry("NO07", "Berserker", "Norse", "Human"),
            new CardCatalogEntry("NO08", "Jarl", "Norse", "Human"),
            new CardCatalogEntry("NO09", "Sigurd", "Norse", "Hero"),
            new CardCatalogEntry("NO10", "Sigmund", "Norse", "Hero"),
            new CardCatalogEntry("NO11", "Brynhildr", "Norse", "Hero"),
            new CardCatalogEntry("NO12", "Hervor", "Norse", "Hero"),
            new CardCatalogEntry("NO13", "Egil Skallagrimsson", "Norse", "Hero"),
            new CardCatalogEntry("NO14", "Volund", "Norse", "Hero"),
            new CardCatalogEntry("NO15", "Odin", "Norse", "God"),
            new CardCatalogEntry("NO16", "Thor", "Norse", "God"),
            new CardCatalogEntry("NO17", "Loki", "Norse", "God"),
            new CardCatalogEntry("NO18", "Freyja", "Norse", "God"),
            new CardCatalogEntry("NO19", "Tyr", "Norse", "God"),
            new CardCatalogEntry("NO20", "Hel", "Norse", "God"),
            new CardCatalogEntry("EG01", "Nile Spearman", "Egyptian", "Human"),
            new CardCatalogEntry("EG02", "Royal Charioteer", "Egyptian", "Human"),
            new CardCatalogEntry("EG03", "Nile Archer", "Egyptian", "Human"),
            new CardCatalogEntry("EG04", "Scribe", "Egyptian", "Human"),
            new CardCatalogEntry("EG05", "Embalmer", "Egyptian", "Human"),
            new CardCatalogEntry("EG06", "Tomb Keeper", "Egyptian", "Human"),
            new CardCatalogEntry("EG07", "Nile Boatman", "Egyptian", "Human"),
            new CardCatalogEntry("EG08", "Pharaoh Ramesses II", "Egyptian", "Human"),
            new CardCatalogEntry("EG09", "Sinuhe", "Egyptian", "Hero"),
            new CardCatalogEntry("EG10", "Dedi", "Egyptian", "Hero"),
            new CardCatalogEntry("EG11", "Djadjaemankh", "Egyptian", "Hero"),
            new CardCatalogEntry("EG12", "Webaoner", "Egyptian", "Hero"),
            new CardCatalogEntry("EG13", "Setne Khaemwaset", "Egyptian", "Hero"),
            new CardCatalogEntry("EG14", "Si-Osire", "Egyptian", "Hero"),
            new CardCatalogEntry("EG15", "Ra", "Egyptian", "God"),
            new CardCatalogEntry("EG16", "Osiris", "Egyptian", "God"),
            new CardCatalogEntry("EG17", "Isis", "Egyptian", "God"),
            new CardCatalogEntry("EG18", "Anubis", "Egyptian", "God"),
            new CardCatalogEntry("EG19", "Thoth", "Egyptian", "God"),
            new CardCatalogEntry("EG20", "Set", "Egyptian", "God"),
        };
    }
}
