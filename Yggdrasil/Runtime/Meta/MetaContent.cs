#nullable disable // Ported from the Unity client. Field layout matches the authored assets.
using System;
using System.Collections.Generic;

namespace Yggdrasil.Meta
{
    /// <summary>Numbers shared by chest rolls, pity, and the free bronze timer.</summary>
    public static class MetaEconomy
    {
        public const int DefaultSeed = 1;
        public const int CommonWeight = 75;
        public const int RareWeight = 19;
        public const int EpicWeight = 5;
        public const int LegendaryWeight = 1;
        public const int WeightTotal = 100;
        public const int EpicPityChests = 10;
        public const int LegendaryPityChests = 40;
        public const int FreeChestHours = 12;
        public const int BronzeMaxCharges = 2;
        public const int BronzeStartingCharges = 1;
        public const int StarterPackDays = 14;

        public static int EssenceFor(Rarity rarity)
        {
            if (rarity == Rarity.Common) return 5;
            if (rarity == Rarity.Rare) return 20;
            if (rarity == Rarity.Epic) return 100;
            if (rarity == Rarity.Legendary) return 400;
            return 0;
        }

        public static string OddsSummary(Rarity? minimum)
        {
            string text = "75% Common, 19% Rare, 5% Epic, 1% Legendary. " +
                "Guaranteed Epic within 10 chests, Legendary within 40.";
            if (minimum == Rarity.Rare) text += " At least one Rare or better.";
            else if (minimum == Rarity.Epic) text += " At least one Epic or better.";
            return text;
        }
    }

    public sealed class ChestDefinition
    {
        public ChestType Type;
        public string Title;
        public int CardCount;
        public bool IsFree;
        public CurrencyType? PriceCurrency;
        public int Price;
        public int MaxFreeCharges;
        public Rarity? MinimumRarity;
        public string OddsSummary;
    }

    public static class ChestCatalog
    {
        public static readonly ChestDefinition[] All = new ChestDefinition[]
        {
            Define(ChestType.Bronze, "Bronze Chest", 3, true, null, 0, MetaEconomy.BronzeMaxCharges, null),
            Define(ChestType.Silver, "Silver Chest", 5, false, CurrencyType.Gold, 1000, 0, null),
            Define(ChestType.Gold, "Gold Chest", 8, false, CurrencyType.Ichor, 300, 0, Rarity.Rare),
            Define(ChestType.Olympian, "Olympian Chest", 10, false, CurrencyType.Ichor, 900, 0, Rarity.Epic),
        };

        public static bool TryGet(ChestType type, out ChestDefinition definition)
        {
            for (int i = 0; i < All.Length; i++)
            {
                if (All[i].Type == type)
                {
                    definition = All[i];
                    return true;
                }
            }

            definition = null;
            return false;
        }

        static ChestDefinition Define(ChestType type, string title, int cardCount, bool isFree,
            CurrencyType? priceCurrency, int price, int maxFreeCharges, Rarity? minimum)
        {
            return new ChestDefinition
            {
                Type = type,
                Title = title,
                CardCount = cardCount,
                IsFree = isFree,
                PriceCurrency = priceCurrency,
                Price = price,
                MaxFreeCharges = maxFreeCharges,
                MinimumRarity = minimum,
                OddsSummary = MetaEconomy.OddsSummary(minimum),
            };
        }
    }

    /// <summary>
    /// Display name for a catalogue card. The home UI uses this instead of a second name table.
    /// </summary>
    public static class MetaCards
    {
        public static bool TryGetDisplayName(string cardId, out string name)
        {
            if (cardId != null)
            {
                IReadOnlyList<CardCatalogEntry> all = CardCatalog.All;
                for (int i = 0; i < all.Count; i++)
                {
                    if (string.Equals(all[i].Id, cardId, StringComparison.Ordinal))
                    {
                        name = all[i].Name;
                        return true;
                    }
                }
            }

            name = null;
            return false;
        }
    }

    /// <summary>Home-screen copy and the new-player mock. Getters return new snapshots.</summary>
    public static class MetaContent
    {
        public static List<GameModeInfo> Modes()
        {
            return new List<GameModeInfo>
            {
                Mode(GameModeId.Tutorial, "Trial of Olympus", "A short match that teaches the board.", true, "", true, false),
                Mode(GameModeId.PracticeAI, "Practice vs AI", "Play a practice match against the machine.", true, "", false, false),
                Mode(GameModeId.Skirmish, "Skirmish", "A five-minute match.", true, "", false, false),
                Mode(GameModeId.DailyPuzzle, "Daily Puzzle", "One puzzle each day.", true, "", false, false),
                Mode(GameModeId.Ranked, "Ranked", "Climb the seasonal ladder.", false, "Reach level 5", false, false),
                Mode(GameModeId.FriendlyDuel, "Friendly Duel", "Challenge someone you know.", false, "Reach level 3", false, false),
                Mode(GameModeId.Odyssey, "Odyssey", "A campaign across the myths.", false, "Coming soon", false, true),
            };
        }

        public static List<DailyQuest> Quests()
        {
            return new List<DailyQuest>
            {
                Quest("win-matches", "Win 2 matches", 2, 40),
                Quest("play-norse", "Play 5 Norse cards", 5, 30),
                Quest("deploy-god", "Deploy a God", 1, 50),
            };
        }

        public static List<StoreOffer> Store(DateTime createdAtUtc)
        {
            return new List<StoreOffer>
            {
                new StoreOffer
                {
                    Id = "starter-pack",
                    Title = "Starter Pack",
                    Description = "300 Ichor, 1,000 Gold, and a Gold chest.",
                    PriceLabel = "$1.99",
                    GrantCurrency = CurrencyType.Ichor,
                    GrantAmount = 300,
                    LimitedTime = true,
                    EndsAtUtc = createdAtUtc.AddDays(MetaEconomy.StarterPackDays),
                },
                Pack("ichor-80", "80 Ichor", 80, "$0.99"),
                Pack("ichor-500", "500 Ichor", 500, "$4.99"),
                Pack("ichor-1100", "1,100 Ichor", 1100, "$9.99"),
                Pack("ichor-2400", "2,400 Ichor", 2400, "$19.99"),
            };
        }

        public static SeasonInfo Season()
        {
            return new SeasonInfo
            {
                Name = "Season 1: Wrath of Olympus",
                DaysLeft = 28,
                PassTier = 1,
                PassMaxTier = 50,
                PremiumPass = false,
            };
        }

        static GameModeInfo Mode(GameModeId id, string title, string subtitle, bool unlocked,
            string lockReason, bool recommended, bool comingSoon)
        {
            return new GameModeInfo
            {
                Id = id,
                Title = title,
                Subtitle = subtitle,
                Unlocked = unlocked,
                LockReason = lockReason,
                Recommended = recommended,
                ComingSoon = comingSoon,
            };
        }

        static DailyQuest Quest(string id, string description, int target, int reward)
        {
            return new DailyQuest
            {
                Id = id,
                Description = description,
                Progress = 0,
                Target = target,
                RewardCurrency = CurrencyType.Gold,
                RewardAmount = reward,
            };
        }

        static StoreOffer Pack(string id, string title, int amount, string price)
        {
            return new StoreOffer
            {
                Id = id,
                Title = title,
                Description = "Adds " + title + ".",
                PriceLabel = price,
                GrantCurrency = CurrencyType.Ichor,
                GrantAmount = amount,
                LimitedTime = false,
                EndsAtUtc = null,
            };
        }
    }
}
