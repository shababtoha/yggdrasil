#nullable disable // Ported from the Unity client. Field layout matches the authored assets.
using System;
using System.Collections.Generic;
using System.Text;

namespace Yggdrasil.Meta
{
    public enum CollectionSort
    {
        Rarity,
        Cost,
        Power,
        Name,
        Newest,
    }

    public enum CollectionShow
    {
        All,
        Owned,
        Missing,
        Craftable,
    }

    /// <summary>
    /// One catalogue card plus the player's copies. Presentation reads this;
    /// it does not hold artwork.
    /// </summary>
    public sealed class CollectionCard
    {
        public string Id;
        public string Name;
        public string Subtitle;
        public string FactionId;
        public string FactionName;
        public string ClassTag;
        public Rarity Rarity;
        public int Cost;
        public int Power;
        public string Passive;
        public string OffenseName;
        public string OffenseText;
        public string DefenseName;
        public string DefenseText;
        public int Owned;
        public bool IsNew;

        public bool Unlocked { get { return Owned > 0; } }
    }

    /// <summary>Faction tab, search, sort, and the filter-panel switches.</summary>
    public sealed class CollectionQuery
    {
        public string FactionId;
        public string Search;
        public CollectionSort Sort = CollectionSort.Rarity;
        public CollectionShow Show = CollectionShow.All;
        public bool Common;
        public bool Rare;
        public bool Epic;
        public bool Legendary;
        public bool Cost1;
        public bool Cost2;
        public bool Cost3;
        public bool Cost4;
        public bool Cost5;
        public bool Cost6;
        public bool Cost7Plus;
        public bool God;
        public bool Hero;
        public bool Mortal;
        public int Essence;

        public bool AnyRarity { get { return Common || Rare || Epic || Legendary; } }
        public bool AnyCost { get { return Cost1 || Cost2 || Cost3 || Cost4 || Cost5 || Cost6 || Cost7Plus; } }
        public bool AnyClass { get { return God || Hero || Mortal; } }

        public void ResetFilters()
        {
            Show = CollectionShow.All;
            Sort = CollectionSort.Rarity;
            Common = false;
            Rare = false;
            Epic = false;
            Legendary = false;
            Cost1 = false;
            Cost2 = false;
            Cost3 = false;
            Cost4 = false;
            Cost5 = false;
            Cost6 = false;
            Cost7Plus = false;
            God = false;
            Hero = false;
            Mortal = false;
        }
    }

    /// <summary>
    /// Which cards a collection screen shows, and the text for the detail panel.
    /// Locked cards stay in the list; they are not removed.
    /// </summary>
    public static class CollectionLibrary
    {
        public const int DeckCopyLimit = 2;

        public static int Copies(IReadOnlyDictionary<string, int> owned, string cardId)
        {
            int count;
            if (owned == null || string.IsNullOrEmpty(cardId) || !owned.TryGetValue(cardId, out count) || count < 0)
                return 0;
            return count;
        }

        public static bool IsUnlocked(IReadOnlyDictionary<string, int> owned, string cardId)
        {
            return Copies(owned, cardId) > 0;
        }

        /// <summary>Placeholder craft costs from the collection v2 wireframe: 40 / 100 / 400 / 1,600.</summary>
        public static int CraftCost(Rarity rarity)
        {
            if (rarity == Rarity.Rare) return 100;
            if (rarity == Rarity.Epic) return 400;
            if (rarity == Rarity.Legendary) return 1600;
            return 40;
        }

        public static int DisenchantValue(Rarity rarity)
        {
            return MetaEconomy.EssenceFor(rarity);
        }

        public static Rarity RarityFor(string classTag, string cardId)
        {
            return CardRarity.FromCatalogue(classTag, cardId);
        }

        public static string ClassLabel(string classTag)
        {
            if (string.Equals(classTag, "God", StringComparison.OrdinalIgnoreCase)) return "GOD";
            if (string.Equals(classTag, "Hero", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(classTag, "Demigod", StringComparison.OrdinalIgnoreCase)) return "HERO";
            return "MORTAL";
        }

        public static int ActiveFilters(CollectionQuery query)
        {
            if (query == null) return 0;
            int count = 0;
            if (query.Show != CollectionShow.All) count++;
            if (query.Common) count++;
            if (query.Rare) count++;
            if (query.Epic) count++;
            if (query.Legendary) count++;
            if (query.Cost1) count++;
            if (query.Cost2) count++;
            if (query.Cost3) count++;
            if (query.Cost4) count++;
            if (query.Cost5) count++;
            if (query.Cost6) count++;
            if (query.Cost7Plus) count++;
            if (query.God) count++;
            if (query.Hero) count++;
            if (query.Mortal) count++;
            return count;
        }

        public static List<CollectionCard> Select(IReadOnlyList<CollectionCard> cards, CollectionQuery query)
        {
            var result = new List<CollectionCard>();
            if (cards == null) return result;
            if (query == null) query = new CollectionQuery();
            for (int i = 0; i < cards.Count; i++)
            {
                CollectionCard card = cards[i];
                if (card == null || !Passes(card, query)) continue;
                result.Add(card);
            }
            CollectionSort sort = query.Sort;
            result.Sort(delegate (CollectionCard a, CollectionCard b) { return Compare(a, b, sort); });
            return result;
        }

        /// <summary>
        /// Detail copy for a selected card. Locked and unlocked cards use the same text:
        /// name, rarity, class, faction, cost, power, passive, offense, and defense.
        /// </summary>
        public static string DetailText(CollectionCard card)
        {
            if (card == null) return "";
            var text = new StringBuilder();
            string name = card.Name == null ? "" : card.Name.Trim();
            text.Append(name.Length == 0 ? "Card" : name);
            text.Append('\n');
            text.Append(RarityName(card.Rarity));
            text.Append(" · ");
            text.Append(ClassLabel(card.ClassTag));
            text.Append(" · ");
            string faction = string.IsNullOrEmpty(card.FactionName) ? card.FactionId : card.FactionName;
            text.Append(string.IsNullOrEmpty(faction) ? "Unknown" : faction.Trim());
            text.Append("\nEnergy cost ");
            text.Append(card.Cost < 0 ? 0 : card.Cost);
            text.Append(" · Power ");
            text.Append(card.Power < 0 ? 0 : card.Power);
            text.Append("\n\nPASSIVE\n");
            text.Append(Line(card.Passive));
            text.Append("\n\nOFFENSE\n");
            text.Append(string.IsNullOrEmpty(card.OffenseName) ? "Offense" : card.OffenseName.Trim());
            text.Append('\n');
            text.Append(Line(card.OffenseText));
            text.Append("\n\nDEFENSE\n");
            text.Append(string.IsNullOrEmpty(card.DefenseName) ? "Defense" : card.DefenseName.Trim());
            text.Append('\n');
            text.Append(Line(card.DefenseText));
            return text.ToString();
        }

        static bool Passes(CollectionCard card, CollectionQuery query)
        {
            if (!string.IsNullOrEmpty(query.FactionId) &&
                !string.Equals(query.FactionId, "ALL", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(card.FactionId, query.FactionId, StringComparison.OrdinalIgnoreCase))
                return false;

            if (!string.IsNullOrWhiteSpace(query.Search))
            {
                string needle = query.Search.Trim();
                bool name = card.Name != null && card.Name.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0;
                bool id = card.Id != null && card.Id.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0;
                if (!name && !id) return false;
            }

            if (query.Show == CollectionShow.Owned && !card.Unlocked) return false;
            if (query.Show == CollectionShow.Missing && card.Unlocked) return false;
            if (query.Show == CollectionShow.Craftable)
            {
                if (card.Unlocked) return false;
                if (CraftCost(card.Rarity) > query.Essence) return false;
            }

            if (!RarityOk(card.Rarity, query)) return false;
            if (!CostOk(card.Cost, query)) return false;
            if (!ClassOk(card, query)) return false;
            return true;
        }

        static bool RarityOk(Rarity rarity, CollectionQuery query)
        {
            if (!query.AnyRarity) return true;
            if (rarity == Rarity.Rare) return query.Rare;
            if (rarity == Rarity.Epic) return query.Epic;
            if (rarity == Rarity.Legendary) return query.Legendary;
            return query.Common;
        }

        static bool CostOk(int cost, CollectionQuery query)
        {
            if (!query.AnyCost) return true;
            if (cost <= 1) return query.Cost1;
            if (cost == 2) return query.Cost2;
            if (cost == 3) return query.Cost3;
            if (cost == 4) return query.Cost4;
            if (cost == 5) return query.Cost5;
            if (cost == 6) return query.Cost6;
            return query.Cost7Plus;
        }

        static bool ClassOk(CollectionCard card, CollectionQuery query)
        {
            if (!query.AnyClass) return true;
            string kind = ClassLabel(card.ClassTag);
            if (kind == "GOD") return query.God;
            if (kind == "HERO") return query.Hero;
            return query.Mortal;
        }

        static int Compare(CollectionCard a, CollectionCard b, CollectionSort sort)
        {
            int order = 0;
            if (sort == CollectionSort.Cost) order = a.Cost.CompareTo(b.Cost);
            else if (sort == CollectionSort.Power) order = b.Power.CompareTo(a.Power);
            else if (sort == CollectionSort.Newest) order = (b.IsNew ? 1 : 0).CompareTo(a.IsNew ? 1 : 0);
            else if (sort == CollectionSort.Name) order = 0;
            else order = Rank(a.Rarity).CompareTo(Rank(b.Rarity));
            if (order != 0) return order;
            order = string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
            if (order != 0) return order;
            return string.Compare(a.Id, b.Id, StringComparison.Ordinal);
        }

        static int Rank(Rarity rarity)
        {
            if (rarity == Rarity.Legendary) return 0;
            if (rarity == Rarity.Epic) return 1;
            if (rarity == Rarity.Rare) return 2;
            return 3;
        }

        static string RarityName(Rarity rarity)
        {
            if (rarity == Rarity.Rare) return "RARE";
            if (rarity == Rarity.Epic) return "EPIC";
            if (rarity == Rarity.Legendary) return "LEGENDARY";
            return "COMMON";
        }

        static string Line(string value)
        {
            return string.IsNullOrEmpty(value) ? "None." : value.Trim();
        }
    }

    /// <summary>
    /// Copies a new profile already holds, so the collection is not an empty grey grid.
    /// GR01, GR08, and GR09 stay locked: the chest tests treat the first copy of each as new.
    /// </summary>
    public static class CollectionStarter
    {
        public static Dictionary<string, int> Create()
        {
            var owned = new Dictionary<string, int>(StringComparer.Ordinal);
            Grant(owned, "GR02", 1);
            Grant(owned, "GR03", 1);
            Grant(owned, "GR04", 1);
            Grant(owned, "GR05", 1);
            Grant(owned, "GR06", 2);
            Grant(owned, "GR07", 1);
            Grant(owned, "GR10", 1);
            Grant(owned, "GR12", 1);
            Grant(owned, "GR13", 1);
            Grant(owned, "GR14", 1);
            Grant(owned, "GR15", 1);
            Grant(owned, "GR16", 1);
            Grant(owned, "GR17", 1);
            Grant(owned, "GR18", 1);
            Grant(owned, "GR19", 1);
            Grant(owned, "GR20", 1);
            Grant(owned, "NO02", 2);
            Grant(owned, "NO04", 1);
            Grant(owned, "NO11", 1);
            Grant(owned, "NO12", 1);
            Grant(owned, "RO06", 1);
            Grant(owned, "RO10", 1);
            Grant(owned, "RO15", 1);
            return owned;
        }

        public static bool IsFresh(string cardId)
        {
            return cardId == "GR14" || cardId == "GR17";
        }

        static void Grant(Dictionary<string, int> owned, string id, int count)
        {
            owned[id] = count;
        }
    }
}
