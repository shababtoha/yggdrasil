#nullable disable // Ported from the Unity client. Field layout matches the authored assets.
using System.Collections.Generic;
using System.Linq;
using Yggdrasil.Meta;
using Xunit;

namespace Yggdrasil.Meta.Tests
{
    public class NewPlayerTests
    {
        [Fact]
        public void Profile_is_the_new_wanderer()
        {
            MockMetaService service = MetaHarness.NewPlayer();
            PlayerProfile profile = service.GetProfile();

            Assert.Equal("Wanderer", profile.DisplayName);
            Assert.Equal(1, profile.AccountLevel);
            Assert.Equal(0, profile.AccountXp);
            Assert.Equal(100, profile.XpToNext);
            Assert.Equal("Mortal III", profile.RankTier);
            Assert.Equal(0, profile.RankStars);
            Assert.False(profile.TutorialCompleted);
            Assert.Equal(500, profile.Wallet[CurrencyType.Gold]);
            Assert.Equal(100, profile.Wallet[CurrencyType.Ichor]);
            Assert.Equal(0, profile.Wallet[CurrencyType.Essence]);
            Assert.Equal(3, profile.Wallet.Count);
        }

        [Fact]
        public void Profile_wallet_is_a_snapshot()
        {
            MockMetaService service = MetaHarness.NewPlayer();
            PlayerProfile profile = service.GetProfile();
            profile.Wallet[CurrencyType.Gold] = 999999;
            profile.DisplayName = "Changed";

            PlayerProfile again = service.GetProfile();
            Assert.Equal(500, again.Wallet[CurrencyType.Gold]);
            Assert.Equal("Wanderer", again.DisplayName);
        }

        [Fact]
        public void Modes_match_the_new_player_locks()
        {
            MockMetaService service = MetaHarness.NewPlayer();
            IReadOnlyList<GameModeInfo> modes = service.GetModes();
            Assert.Equal<GameModeId>(new[]
            {
                GameModeId.Tutorial,
                GameModeId.PracticeAI,
                GameModeId.Skirmish,
                GameModeId.DailyPuzzle,
                GameModeId.Ranked,
                GameModeId.FriendlyDuel,
                GameModeId.Odyssey,
            }, modes.Select(mode => mode.Id));

            GameModeInfo tutorial = modes[0];
            Assert.Equal("Trial of Olympus", tutorial.Title);
            Assert.True(tutorial.Unlocked);
            Assert.True(tutorial.Recommended);
            Assert.False(tutorial.ComingSoon);
            Assert.Equal("", tutorial.LockReason);

            Assert.Equal("Practice vs AI", modes[1].Title);
            Assert.True(modes[1].Unlocked);
            Assert.False(modes[1].Recommended);
            Assert.Equal("Skirmish", modes[2].Title);
            Assert.Equal("A five-minute match.", modes[2].Subtitle);
            Assert.True(modes[2].Unlocked);
            Assert.Equal("Daily Puzzle", modes[3].Title);
            Assert.True(modes[3].Unlocked);

            Assert.Equal("Ranked", modes[4].Title);
            Assert.False(modes[4].Unlocked);
            Assert.Equal("Reach level 5", modes[4].LockReason);
            Assert.False(modes[4].ComingSoon);

            Assert.Equal("Friendly Duel", modes[5].Title);
            Assert.False(modes[5].Unlocked);
            Assert.Equal("Reach level 3", modes[5].LockReason);

            Assert.Equal("Odyssey", modes[6].Title);
            Assert.False(modes[6].Unlocked);
            Assert.True(modes[6].ComingSoon);
            Assert.Equal("Coming soon", modes[6].LockReason);
            Assert.False(modes[6].Recommended);

            modes[0].Unlocked = false;
            Assert.True(service.GetModes()[0].Unlocked);
        }

        [Fact]
        public void Quests_store_and_season_are_the_mock_rows()
        {
            MockMetaService service = MetaHarness.NewPlayer();
            IReadOnlyList<DailyQuest> quests = service.GetDailyQuests();
            Assert.Equal<string>(new[] { "win-matches", "play-norse", "deploy-god" }, quests.Select(quest => quest.Id));
            Assert.Equal("Win 2 matches", quests[0].Description);
            Assert.Equal(0, quests[0].Progress);
            Assert.Equal(2, quests[0].Target);
            Assert.Equal(CurrencyType.Gold, quests[0].RewardCurrency);
            Assert.Equal(40, quests[0].RewardAmount);
            Assert.Equal("Play 5 Norse cards", quests[1].Description);
            Assert.Equal(5, quests[1].Target);
            Assert.Equal(30, quests[1].RewardAmount);
            Assert.Equal("Deploy a God", quests[2].Description);
            Assert.Equal(1, quests[2].Target);
            Assert.Equal(50, quests[2].RewardAmount);

            IReadOnlyList<StoreOffer> offers = service.GetStoreOffers();
            Assert.Equal("starter-pack", offers[0].Id);
            Assert.Equal("Starter Pack", offers[0].Title);
            Assert.Equal("$1.99", offers[0].PriceLabel);
            Assert.Equal(CurrencyType.Ichor, offers[0].GrantCurrency);
            Assert.Equal(300, offers[0].GrantAmount);
            Assert.Contains("1,000 Gold", offers[0].Description);
            Assert.Contains("Gold chest", offers[0].Description);
            Assert.True(offers[0].LimitedTime);
            Assert.Equal(MetaHarness.Start.AddDays(14), offers[0].EndsAtUtc);

            Assert.Equal<string>(new[] { "$0.99", "$4.99", "$9.99", "$19.99" }, offers.Skip(1).Select(offer => offer.PriceLabel));
            Assert.Equal<int>(new[] { 80, 500, 1100, 2400 }, offers.Skip(1).Select(offer => offer.GrantAmount));
            Assert.All(offers.Skip(1), offer =>
            {
                Assert.False(offer.LimitedTime);
                Assert.Null(offer.EndsAtUtc);
                Assert.Equal(CurrencyType.Ichor, offer.GrantCurrency);
            });

            SeasonInfo season = service.GetSeason();
            Assert.Equal("Season 1: Wrath of Olympus", season.Name);
            Assert.Equal(28, season.DaysLeft);
            Assert.Equal(1, season.PassTier);
            Assert.Equal(50, season.PassMaxTier);
            Assert.False(season.PremiumPass);
        }

        [Fact]
        public void Starter_pack_end_stays_on_the_creation_time()
        {
            System.DateTime now = MetaHarness.Start;
            MockMetaService service = MetaHarness.New(options =>
            {
                options.Random = null;
                options.Clock = () => now;
            });

            now = MetaHarness.Start.AddDays(3);
            StoreOffer starter = service.GetStoreOffers()[0];
            Assert.Equal(MetaHarness.Start.AddDays(14), starter.EndsAtUtc);
            Assert.Equal(28, service.GetSeason().DaysLeft);
        }

        [Fact]
        public void Chest_offers_use_the_stated_prices_and_sizes()
        {
            IReadOnlyList<ChestOffer> offers = MetaHarness.NewPlayer().GetChestOffers();
            Assert.Equal(4, offers.Count);

            ChestOffer bronze = offers[0];
            Assert.Equal(ChestType.Bronze, bronze.Type);
            Assert.Equal(3, bronze.CardCount);
            Assert.True(bronze.IsFree);
            Assert.Null(bronze.PriceCurrency);
            Assert.Equal(0, bronze.Price);
            Assert.Equal(1, bronze.FreeCharges);
            Assert.Equal(2, bronze.MaxFreeCharges);
            Assert.Equal(MetaHarness.Start.AddHours(12), bronze.NextFreeAtUtc);

            ChestOffer silver = offers[1];
            Assert.Equal(ChestType.Silver, silver.Type);
            Assert.Equal(5, silver.CardCount);
            Assert.False(silver.IsFree);
            Assert.Equal(CurrencyType.Gold, silver.PriceCurrency);
            Assert.Equal(1000, silver.Price);
            Assert.Equal(0, silver.FreeCharges);
            Assert.Null(silver.NextFreeAtUtc);

            ChestOffer gold = offers[2];
            Assert.Equal(8, gold.CardCount);
            Assert.Equal(CurrencyType.Ichor, gold.PriceCurrency);
            Assert.Equal(300, gold.Price);
            Assert.Contains("At least one Rare or better.", gold.OddsSummary);

            ChestOffer olympian = offers[3];
            Assert.Equal(10, olympian.CardCount);
            Assert.Equal(900, olympian.Price);
            Assert.Contains("At least one Epic or better.", olympian.OddsSummary);

            Assert.All(offers, offer =>
            {
                Assert.Contains("75% Common", offer.OddsSummary);
                Assert.Contains("19% Rare", offer.OddsSummary);
                Assert.Contains("5% Epic", offer.OddsSummary);
                Assert.Contains("1% Legendary", offer.OddsSummary);
            });
        }

        [Fact]
        public void Current_defaults_to_the_mock_and_can_be_replaced()
        {
            IMetaService previous = MetaServices.Current;
            try
            {
                MetaServices.Current = null;
                IMetaService created = MetaServices.Current;
                Assert.IsType<MockMetaService>(created);
                Assert.Same(created, MetaServices.Current);

                var replacement = new MockMetaService();
                MetaServices.Current = replacement;
                Assert.Same(replacement, MetaServices.Current);
            }
            finally
            {
                MetaServices.Current = previous;
            }
        }
    }
}
