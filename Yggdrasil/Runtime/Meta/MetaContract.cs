#nullable disable // Ported from the Unity client. Field layout matches the authored assets.
using System;
using System.Collections.Generic;

namespace Yggdrasil.Meta
{
    /// <summary>Wallet currencies. Gold is earned, Ichor is premium, Essence is crafting.</summary>
    public enum CurrencyType
    {
        /// <summary>Soft currency earned through play.</summary>
        Gold,

        /// <summary>Premium currency. Store prices that buy it are display strings only.</summary>
        Ichor,

        /// <summary>Crafting currency gained when a duplicate card is converted.</summary>
        Essence,
    }

    /// <summary>
    /// Collection rarity. Mortals are Common or Rare, heroes and demigods are Epic, gods are Legendary.
    /// The numeric order is the power order; comparisons use it.
    /// </summary>
    public enum Rarity
    {
        Common,
        Rare,
        Epic,
        Legendary,
    }

    /// <summary>Chest products offered on the home screen.</summary>
    public enum ChestType
    {
        Bronze,
        Silver,
        Gold,
        Olympian,
    }

    /// <summary>Playable and upcoming modes shown on the home screen.</summary>
    public enum GameModeId
    {
        Tutorial,
        PracticeAI,
        Skirmish,
        Ranked,
        FriendlyDuel,
        DailyPuzzle,
        Odyssey,
    }

    /// <summary>Snapshot of the local mock profile. Mutating it does not change the service.</summary>
    public sealed class PlayerProfile
    {
        public string DisplayName;
        public int AccountLevel;
        public int AccountXp;
        public int XpToNext;
        public string RankTier;
        public int RankStars;
        public Dictionary<CurrencyType, int> Wallet;
        public bool TutorialCompleted;
    }

    /// <summary>One mode tile. <see cref="LockReason"/> is empty when <see cref="Unlocked"/> is true.</summary>
    public sealed class GameModeInfo
    {
        public GameModeId Id;
        public string Title;
        public string Subtitle;
        public bool Unlocked;
        public string LockReason;
        public bool Recommended;
        public bool ComingSoon;
    }

    /// <summary>
    /// A chest the player can open. Bronze is free and refills on a timer;
    /// the other chests spend <see cref="PriceCurrency"/>.
    /// </summary>
    public sealed class ChestOffer
    {
        public ChestType Type;
        public string Title;
        public int CardCount;
        public CurrencyType? PriceCurrency;
        public int Price;
        public bool IsFree;
        public DateTime? NextFreeAtUtc;
        public int FreeCharges;
        public int MaxFreeCharges;
        public string OddsSummary;
    }

    /// <summary>Cards and currency produced by one successful chest open. Cards are in slot order.</summary>
    public sealed class ChestOpenResult
    {
        public List<CardReward> Cards;
        public Dictionary<CurrencyType, int> CurrencyGained;
    }

    /// <summary>
    /// One card from a chest. Duplicates are resolved left to right inside the chest.
    /// A duplicate is not a new collection entry; <see cref="EssenceGained"/> is the conversion.
    /// </summary>
    public sealed class CardReward
    {
        public string CardId;
        public Rarity Rarity;
        public bool IsDuplicate;
        public int EssenceGained;
    }

    /// <summary>A daily quest and its reward. Progress is mock data until matches report results.</summary>
    public sealed class DailyQuest
    {
        public string Id;
        public string Description;
        public int Progress;
        public int Target;
        public CurrencyType RewardCurrency;
        public int RewardAmount;
    }

    /// <summary>
    /// A store row. <see cref="PriceLabel"/> is a display string, not an IAP product.
    /// When an offer grants more than one thing, <see cref="GrantCurrency"/> is the primary
    /// currency and <see cref="Description"/> lists the rest.
    /// </summary>
    public sealed class StoreOffer
    {
        public string Id;
        public string Title;
        public string Description;
        public string PriceLabel;
        public CurrencyType? GrantCurrency;
        public int GrantAmount;
        public bool LimitedTime;
        public DateTime? EndsAtUtc;
    }

    /// <summary>The current season banner. The mock does not tick <see cref="DaysLeft"/>.</summary>
    public sealed class SeasonInfo
    {
        public string Name;
        public int DaysLeft;
        public int PassTier;
        public int PassMaxTier;
        public bool PremiumPass;
    }

    /// <summary>
    /// Read model for the home screen, plus opening a chest.
    /// Every getter returns a fresh snapshot. <see cref="ProfileChanged"/> fires after a chest
    /// open has updated the wallet and been saved.
    /// </summary>
    public interface IMetaService
    {
        PlayerProfile GetProfile();
        IReadOnlyList<GameModeInfo> GetModes();
        IReadOnlyList<ChestOffer> GetChestOffers();
        IReadOnlyList<DailyQuest> GetDailyQuests();
        IReadOnlyList<StoreOffer> GetStoreOffers();
        SeasonInfo GetSeason();

        /// <summary>
        /// Copies the player owns, keyed by catalogue card id. A missing id is locked.
        /// The dictionary is a snapshot; changing it does not change the profile.
        /// </summary>
        IReadOnlyDictionary<string, int> GetOwnedCards();

        /// <summary>
        /// Opens <paramref name="type"/> when the player can afford it or has a free charge.
        /// On success <paramref name="result"/> is set and <paramref name="error"/> is null.
        /// On failure <paramref name="result"/> is null, <paramref name="error"/> explains why,
        /// and the wallet is unchanged.
        /// </summary>
        bool TryOpenChest(ChestType type, out ChestOpenResult result, out string error);

        event Action ProfileChanged;
    }
}
