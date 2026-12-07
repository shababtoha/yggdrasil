#nullable disable // Ported from the Unity client. Field layout matches the authored assets.
using System;
using System.Collections.Generic;

namespace Yggdrasil.Meta
{
    /// <summary>
    /// Local stand-in for the future server profile. The parameterless constructor
    /// keeps the profile in memory unless StoreFactory or MockMetaOptions.Store is set. The Unity player assigns a PlayerPrefs store to StoreFactory.
    /// </summary>
    public sealed class MockMetaService : IMetaService
    {
        readonly IMetaStateStore store;
        readonly Func<DateTime> clock;
        readonly IRandomSource rng;
        readonly MetaState state;

        public event Action ProfileChanged;

        public MockMetaService() : this(new MockMetaOptions()) { }

        public MockMetaService(MockMetaOptions options)
        {
            if (options == null) options = new MockMetaOptions();
            store = options.Store ?? CreateDefaultStore();
            clock = options.Clock ?? (() => DateTime.UtcNow);
            string saved = store.Load();
            MetaState loaded = null;
            if (!string.IsNullOrWhiteSpace(saved))
            {
                try
                {
                    loaded = MetaStateJson.Read(saved);
                }
                catch (Exception ex) when (ex is InvalidOperationException || ex is FormatException || ex is OverflowException)
                {
                    loaded = null;
                }
            }

            if (loaded == null)
            {
                state = CreateNew(options, UtcNow());
                rng = options.Random ?? new SeededRng(options.Seed);
                state.RngState = rng.State;
                Save();
            }
            else
            {
                state = loaded;
                if (state.Owned == null || state.Owned.Count == 0)
                {
                    state.Owned = CollectionStarter.Create();
                    Save();
                }
                rng = options.Random ?? SeededRng.FromState(state.RngState);
            }
        }

        public PlayerProfile GetProfile()
        {
            return new PlayerProfile
            {
                DisplayName = state.DisplayName,
                AccountLevel = state.AccountLevel,
                AccountXp = state.AccountXp,
                XpToNext = state.XpToNext,
                RankTier = state.RankTier,
                RankStars = state.RankStars,
                TutorialCompleted = state.TutorialCompleted,
                Wallet = new Dictionary<CurrencyType, int>
                {
                    { CurrencyType.Gold, state.Gold },
                    { CurrencyType.Ichor, state.Ichor },
                    { CurrencyType.Essence, state.Essence },
                },
            };
        }

        public IReadOnlyList<GameModeInfo> GetModes()
        {
            return MetaContent.Modes();
        }

        public IReadOnlyList<ChestOffer> GetChestOffers()
        {
            if (RefreshFreeCharges(UtcNow())) Save();
            var offers = new List<ChestOffer>(ChestCatalog.All.Length);
            for (int i = 0; i < ChestCatalog.All.Length; i++)
                offers.Add(ToOffer(ChestCatalog.All[i]));
            return offers;
        }

        public IReadOnlyList<DailyQuest> GetDailyQuests()
        {
            return MetaContent.Quests();
        }

        public IReadOnlyList<StoreOffer> GetStoreOffers()
        {
            return MetaContent.Store(state.CreatedAtUtc);
        }

        public SeasonInfo GetSeason()
        {
            return MetaContent.Season();
        }

        public IReadOnlyDictionary<string, int> GetOwnedCards()
        {
            var copy = new Dictionary<string, int>(StringComparer.Ordinal);
            if (state.Owned == null) return copy;
            foreach (KeyValuePair<string, int> pair in state.Owned)
            {
                if (!string.IsNullOrEmpty(pair.Key) && pair.Value > 0)
                    copy[pair.Key] = pair.Value;
            }
            return copy;
        }

        public bool TryOpenChest(ChestType type, out ChestOpenResult result, out string error)
        {
            result = null;
            error = null;
            ChestDefinition definition;
            if (!ChestCatalog.TryGet(type, out definition))
            {
                error = "Unknown chest.";
                return false;
            }

            DateTime now = UtcNow();
            bool refreshed = RefreshFreeCharges(now);
            if (definition.IsFree)
            {
                if (state.FreeCharges <= 0)
                {
                    error = "Bronze chest is recharging.";
                    if (refreshed) Save();
                    return false;
                }
            }
            else
            {
                CurrencyType currency = definition.PriceCurrency.Value;
                if (state.GetCurrency(currency) < definition.Price)
                {
                    error = "Not enough " + currency + ".";
                    if (refreshed) Save();
                    return false;
                }
            }

            List<CardCatalogEntry> cards = ChestRoller.Roll(
                definition, state.ChestsSinceEpic, state.ChestsSinceLegendary, rng);
            if (definition.IsFree)
            {
                state.FreeCharges--;
                if (state.FreeCharges < MetaEconomy.BronzeMaxCharges && !state.NextFreeAtUtc.HasValue)
                    state.NextFreeAtUtc = now.AddHours(MetaEconomy.FreeChestHours);
            }
            else
            {
                CurrencyType currency = definition.PriceCurrency.Value;
                state.SetCurrency(currency, state.GetCurrency(currency) - definition.Price);
            }

            result = ApplyCards(cards);
            UpdatePity(result.Cards);
            state.RngState = rng.State;
            Save();
            Action changed = ProfileChanged;
            if (changed != null) changed();
            return true;
        }

        ChestOpenResult ApplyCards(List<CardCatalogEntry> cards)
        {
            var rewards = new List<CardReward>(cards.Count);
            int essence = 0;
            for (int i = 0; i < cards.Count; i++)
            {
                CardCatalogEntry card = cards[i];
                int count;
                state.Owned.TryGetValue(card.Id, out count);
                bool duplicate = count > 0;
                int gained = duplicate ? MetaEconomy.EssenceFor(card.Rarity) : 0;
                state.Owned[card.Id] = count + 1;
                essence += gained;
                rewards.Add(new CardReward
                {
                    CardId = card.Id,
                    Rarity = card.Rarity,
                    IsDuplicate = duplicate,
                    EssenceGained = gained,
                });
            }

            var gainedCurrency = new Dictionary<CurrencyType, int>();
            if (essence > 0)
            {
                state.Essence += essence;
                gainedCurrency[CurrencyType.Essence] = essence;
            }

            return new ChestOpenResult { Cards = rewards, CurrencyGained = gainedCurrency };
        }

        void UpdatePity(List<CardReward> rewards)
        {
            bool legendary = false;
            bool epic = false;
            for (int i = 0; i < rewards.Count; i++)
            {
                if (rewards[i].Rarity == Rarity.Legendary) legendary = true;
                if (rewards[i].Rarity >= Rarity.Epic) epic = true;
            }

            if (legendary)
            {
                state.ChestsSinceLegendary = 0;
                state.ChestsSinceEpic = 0;
            }
            else
            {
                state.ChestsSinceLegendary++;
                state.ChestsSinceEpic = epic ? 0 : state.ChestsSinceEpic + 1;
            }
        }

        bool RefreshFreeCharges(DateTime now)
        {
            int charges = state.FreeCharges;
            DateTime? next = state.NextFreeAtUtc;
            if (state.FreeCharges >= MetaEconomy.BronzeMaxCharges)
            {
                state.FreeCharges = MetaEconomy.BronzeMaxCharges;
                state.NextFreeAtUtc = null;
                return state.FreeCharges != charges || state.NextFreeAtUtc != next;
            }

            if (!state.NextFreeAtUtc.HasValue)
            {
                state.NextFreeAtUtc = now.AddHours(MetaEconomy.FreeChestHours);
                return true;
            }

            while (state.FreeCharges < MetaEconomy.BronzeMaxCharges && now >= state.NextFreeAtUtc.Value)
            {
                state.FreeCharges++;
                state.NextFreeAtUtc = state.NextFreeAtUtc.Value.AddHours(MetaEconomy.FreeChestHours);
            }

            if (state.FreeCharges >= MetaEconomy.BronzeMaxCharges)
                state.NextFreeAtUtc = null;
            return state.FreeCharges != charges || state.NextFreeAtUtc != next;
        }

        ChestOffer ToOffer(ChestDefinition definition)
        {
            bool free = definition.IsFree;
            return new ChestOffer
            {
                Type = definition.Type,
                Title = definition.Title,
                CardCount = definition.CardCount,
                PriceCurrency = definition.PriceCurrency,
                Price = definition.Price,
                IsFree = free,
                NextFreeAtUtc = free ? state.NextFreeAtUtc : null,
                FreeCharges = free ? state.FreeCharges : 0,
                MaxFreeCharges = free ? definition.MaxFreeCharges : 0,
                OddsSummary = definition.OddsSummary,
            };
        }

        void Save()
        {
            store.Save(MetaStateJson.Write(state));
        }

        DateTime UtcNow()
        {
            DateTime now = clock();
            if (now.Kind == DateTimeKind.Unspecified)
                return DateTime.SpecifyKind(now, DateTimeKind.Utc);
            return now.ToUniversalTime();
        }

        static MetaState CreateNew(MockMetaOptions options, DateTime now)
        {
            int charges = options.FreeCharges;
            if (charges < 0) charges = 0;
            if (charges > MetaEconomy.BronzeMaxCharges) charges = MetaEconomy.BronzeMaxCharges;

            DateTime? next;
            if (options.OverrideNextFreeAt) next = options.NextFreeAtUtc;
            else if (charges >= MetaEconomy.BronzeMaxCharges) next = null;
            else next = now.AddHours(MetaEconomy.FreeChestHours);

            return new MetaState
            {
                DisplayName = "Wanderer",
                AccountLevel = 1,
                AccountXp = 0,
                XpToNext = 100,
                RankTier = "Mortal III",
                RankStars = 0,
                TutorialCompleted = false,
                Gold = options.Gold,
                Ichor = options.Ichor,
                Essence = options.Essence,
                FreeCharges = charges,
                NextFreeAtUtc = next,
                CreatedAtUtc = now,
                Owned = CollectionStarter.Create(),
            };
        }

        /// <summary>
        /// The Unity player assigns a PlayerPrefs store here. This assembly does not reference UnityEngine, so the default keeps the profile in memory.
        /// </summary>
        public static Func<IMetaStateStore> StoreFactory;

        static IMetaStateStore CreateDefaultStore()
        {
            return StoreFactory != null ? StoreFactory() : new MemoryMetaStateStore();
        }
    }

    /// <summary>
    /// Overrides for tests and tools. A saved profile already in <see cref="Store"/> is loaded as-is;
    /// the wallet fields apply only when the store is empty.
    /// </summary>
    public sealed class MockMetaOptions
    {
        public int Seed = MetaEconomy.DefaultSeed;
        public IMetaStateStore Store = null;
        public Func<DateTime> Clock = null;
        public IRandomSource Random = null;
        public int Gold = 500;
        public int Ichor = 100;
        public int Essence = 0;
        public int FreeCharges = MetaEconomy.BronzeStartingCharges;
        public bool OverrideNextFreeAt = false;
        public DateTime? NextFreeAtUtc = null;
    }

    /// <summary>
    /// Process-wide access for the home UI. Defaults to <see cref="MockMetaService"/>.
    /// Assign another <see cref="IMetaService"/> when a server implementation exists.
    /// Assign null to drop the cached instance.
    /// </summary>
    public static class MetaServices
    {
        static IMetaService current;

        public static IMetaService Current
        {
            get
            {
                if (current == null) current = new MockMetaService();
                return current;
            }
            set { current = value; }
        }
    }
}
