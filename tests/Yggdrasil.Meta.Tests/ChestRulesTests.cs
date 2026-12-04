#nullable disable // Ported from the Unity client. Field layout matches the authored assets.
using System;
using System.Collections.Generic;
using System.Linq;
using Yggdrasil.Meta;
using Xunit;

namespace Yggdrasil.Meta.Tests
{
    public class ChestOddsTests
    {
        [Theory]
        [InlineData(0, Rarity.Common)]
        [InlineData(74, Rarity.Common)]
        [InlineData(75, Rarity.Rare)]
        [InlineData(93, Rarity.Rare)]
        [InlineData(94, Rarity.Epic)]
        [InlineData(98, Rarity.Epic)]
        [InlineData(99, Rarity.Legendary)]
        public void Slot_buckets_are_75_19_5_1(int roll, Rarity rarity)
        {
            Assert.Equal(rarity, ChestRoller.RollSlotRarity(new FixedRng(roll)));
        }

        [Fact]
        public void Seeded_rolls_repeat_and_match_the_weights()
        {
            Assert.Equal<Rarity>(Sequence(1, 1000), Sequence(1, 1000));
            Assert.NotEqual<Rarity>(Sequence(1, 32), Sequence(2, 32));

            foreach (int seed in new[] { 1, 20261119 })
                AssertDistribution(seed, 200000);
        }

        static List<Rarity> Sequence(int seed, int count)
        {
            var rng = new SeededRng(seed);
            var rolls = new List<Rarity>(count);
            for (int i = 0; i < count; i++) rolls.Add(ChestRoller.RollSlotRarity(rng));
            return rolls;
        }

        static void AssertDistribution(int seed, int count)
        {
            var rng = new SeededRng(seed);
            var totals = new int[4];
            for (int i = 0; i < count; i++) totals[(int)ChestRoller.RollSlotRarity(rng)]++;

            AssertPercent(totals[(int)Rarity.Common], count, 0.75, 0.005, seed);
            AssertPercent(totals[(int)Rarity.Rare], count, 0.19, 0.005, seed);
            AssertPercent(totals[(int)Rarity.Epic], count, 0.05, 0.005, seed);
            AssertPercent(totals[(int)Rarity.Legendary], count, 0.01, 0.002, seed);
        }

        static void AssertPercent(int hits, int count, double expected, double tolerance, int seed)
        {
            double actual = (double)hits / count;
            Assert.True(Math.Abs(actual - expected) <= tolerance,
                "seed " + seed + " expected " + expected.ToString("P1") + " ± " + tolerance.ToString("P1") +
                " but was " + actual.ToString("P2") + " (" + hits + "/" + count + ")");
        }
    }

    public class ChestRulesTests
    {
        [Fact]
        public void Pity_forces_an_epic_on_chest_10_and_a_legendary_on_chest_40()
        {
            MockMetaService service = MetaHarness.New(options => options.Gold = 41000);
            for (int chest = 1; chest <= 41; chest++)
            {
                ChestOpenResult result = Open(service, ChestType.Silver);
                bool epic = result.Cards.Any(card => card.Rarity >= Rarity.Epic);
                bool legendary = result.Cards.Any(card => card.Rarity == Rarity.Legendary);
                if (chest == 40)
                {
                    Assert.True(legendary);
                    Assert.Equal(Rarity.Legendary, result.Cards[0].Rarity);
                    Assert.Equal("GR15", result.Cards[0].CardId);
                }
                else if (chest % 10 == 0)
                {
                    Assert.True(epic);
                    Assert.False(legendary);
                    Assert.Equal(Rarity.Epic, result.Cards[0].Rarity);
                    Assert.Equal("GR09", result.Cards[0].CardId);
                }
                else
                {
                    Assert.False(epic);
                }
            }

            Assert.Equal(0, service.GetProfile().Wallet[CurrencyType.Gold]);
        }

        [Fact]
        public void Natural_legendary_resets_both_pity_counters()
        {
            MockMetaService service = MetaHarness.New(options =>
            {
                options.Gold = 11000;
                options.Random = new QueueRng(99);
            });

            ChestOpenResult first = Open(service, ChestType.Silver);
            Assert.Equal(Rarity.Legendary, first.Cards[0].Rarity);
            Assert.Equal("GR15", first.Cards[0].CardId);

            for (int chest = 2; chest <= 10; chest++)
                Assert.DoesNotContain(Open(service, ChestType.Silver).Cards, card => card.Rarity >= Rarity.Epic);

            ChestOpenResult eleventh = Open(service, ChestType.Silver);
            Assert.Equal(Rarity.Epic, eleventh.Cards[0].Rarity);
            Assert.DoesNotContain(eleventh.Cards, card => card.Rarity == Rarity.Legendary);
        }

        [Fact]
        public void Pity_counter_survives_a_reload()
        {
            var store = new MemoryMetaStateStore();
            var first = new MockMetaService(new MockMetaOptions
            {
                Store = store,
                Clock = () => MetaHarness.Start,
                Random = new ZeroRng(),
                Gold = 10000,
            });
            for (int i = 0; i < 9; i++)
                Assert.DoesNotContain(Open(first, ChestType.Silver).Cards, card => card.Rarity >= Rarity.Epic);

            var second = new MockMetaService(new MockMetaOptions
            {
                Store = store,
                Clock = () => MetaHarness.Start,
                Random = new ZeroRng(),
            });
            ChestOpenResult tenth = Open(second, ChestType.Silver);
            Assert.Equal(Rarity.Epic, tenth.Cards[0].Rarity);
            Assert.Equal(0, second.GetProfile().Wallet[CurrencyType.Gold]);
        }

        [Fact]
        public void Rng_state_continues_after_reload()
        {
            var store = new MemoryMetaStateStore();
            var first = new MockMetaService(new MockMetaOptions
            {
                Store = store,
                Seed = 7,
                Clock = () => MetaHarness.Start,
                Gold = 5000,
            });
            ChestOpenResult opened = Open(first, ChestType.Silver);

            var resumed = new MockMetaService(new MockMetaOptions
            {
                Store = store,
                Clock = () => MetaHarness.Start,
            });
            ChestOpenResult continued = Open(resumed, ChestType.Silver);

            var solo = new MockMetaService(new MockMetaOptions
            {
                Seed = 7,
                Clock = () => MetaHarness.Start,
                Gold = 5000,
            });
            ChestOpenResult soloFirst = Open(solo, ChestType.Silver);
            ChestOpenResult soloSecond = Open(solo, ChestType.Silver);

            Assert.Equal<string>(Ids(soloFirst), Ids(opened));
            Assert.Equal<string>(Ids(soloSecond), Ids(continued));
            Assert.Equal(solo.GetProfile().Wallet[CurrencyType.Gold], resumed.GetProfile().Wallet[CurrencyType.Gold]);
            Assert.Equal(solo.GetProfile().Wallet[CurrencyType.Essence], resumed.GetProfile().Wallet[CurrencyType.Essence]);
        }

        [Fact]
        public void Duplicates_convert_to_essence_inside_and_across_chests()
        {
            MockMetaService service = MetaHarness.New(options =>
            {
                options.Essence = 7;
                options.FreeCharges = 2;
            });

            ChestOpenResult first = Open(service, ChestType.Bronze);
            Assert.Equal(3, first.Cards.Count);
            Assert.Equal("GR01", first.Cards[0].CardId);
            Assert.False(first.Cards[0].IsDuplicate);
            Assert.Equal(0, first.Cards[0].EssenceGained);
            Assert.True(first.Cards[1].IsDuplicate);
            Assert.Equal(5, first.Cards[1].EssenceGained);
            Assert.True(first.Cards[2].IsDuplicate);
            Assert.Equal(5, first.Cards[2].EssenceGained);
            Assert.Equal(10, first.CurrencyGained[CurrencyType.Essence]);
            Assert.Equal(17, service.GetProfile().Wallet[CurrencyType.Essence]);

            ChestOpenResult second = Open(service, ChestType.Bronze);
            Assert.All(second.Cards, card =>
            {
                Assert.True(card.IsDuplicate);
                Assert.Equal(5, card.EssenceGained);
            });
            Assert.Equal(15, second.CurrencyGained[CurrencyType.Essence]);
            Assert.Equal(32, service.GetProfile().Wallet[CurrencyType.Essence]);
            Assert.Equal(500, service.GetProfile().Wallet[CurrencyType.Gold]);
        }

        [Fact]
        public void Paid_chests_spend_currency_and_reject_short_wallets()
        {
            var store = new MemoryMetaStateStore();
            MockMetaService poor = MetaHarness.New(options => options.Store = store);
            int changes = 0;
            poor.ProfileChanged += () => changes++;
            string before = store.Load();

            ChestOpenResult result;
            string error;
            Assert.False(poor.TryOpenChest(ChestType.Silver, out result, out error));
            Assert.Null(result);
            Assert.Equal("Not enough Gold.", error);
            Assert.Equal(500, poor.GetProfile().Wallet[CurrencyType.Gold]);

            Assert.False(poor.TryOpenChest(ChestType.Gold, out result, out error));
            Assert.Equal("Not enough Ichor.", error);
            Assert.Equal(100, poor.GetProfile().Wallet[CurrencyType.Ichor]);
            Assert.False(poor.TryOpenChest((ChestType)99, out result, out error));
            Assert.Equal("Unknown chest.", error);
            Assert.Equal(before, store.Load());
            Assert.Equal(0, changes);

            MockMetaService rich = MetaHarness.New(options => options.Gold = 1000);
            int opened = 0;
            rich.ProfileChanged += () => opened++;
            Assert.True(rich.TryOpenChest(ChestType.Silver, out result, out error));
            Assert.Null(error);
            Assert.Equal(5, result.Cards.Count);
            Assert.Equal(0, rich.GetProfile().Wallet[CurrencyType.Gold]);
            Assert.Equal(1, opened);
            Assert.False(rich.TryOpenChest(ChestType.Silver, out result, out error));
            Assert.Equal("Not enough Gold.", error);
            Assert.Equal(0, rich.GetProfile().Wallet[CurrencyType.Gold]);
            Assert.Equal(1, opened);
        }

        [Fact]
        public void Failed_open_does_not_consume_the_rng_or_pity()
        {
            var store = new MemoryMetaStateStore();
            var failed = new MockMetaService(new MockMetaOptions
            {
                Store = store,
                Clock = () => MetaHarness.Start,
                Seed = 4,
                Gold = 1000,
                Ichor = 100,
            });
            string error;
            ChestOpenResult ignored;
            Assert.False(failed.TryOpenChest(ChestType.Gold, out ignored, out error));
            ChestOpenResult afterFailure = Open(failed, ChestType.Silver);

            var fresh = new MockMetaService(new MockMetaOptions
            {
                Clock = () => MetaHarness.Start,
                Seed = 4,
                Gold = 1000,
            });
            ChestOpenResult first = Open(fresh, ChestType.Silver);
            Assert.Equal(Ids(first), Ids(afterFailure));
        }

        [Fact]
        public void Gold_and_olympian_chests_honor_their_floors()
        {
            MockMetaService service = MetaHarness.New(options => options.Ichor = 1200);
            ChestOpenResult gold = Open(service, ChestType.Gold);
            Assert.Equal(8, gold.Cards.Count);
            Assert.Equal(Rarity.Rare, gold.Cards[0].Rarity);
            Assert.Equal("GR08", gold.Cards[0].CardId);
            Assert.False(gold.Cards[0].IsDuplicate);
            Assert.All(gold.Cards.Skip(1), card =>
            {
                Assert.Equal(Rarity.Common, card.Rarity);
                Assert.Equal("GR01", card.CardId);
            });
            Assert.Equal(30, gold.CurrencyGained[CurrencyType.Essence]);
            Assert.Equal(900, service.GetProfile().Wallet[CurrencyType.Ichor]);
            Assert.Equal(30, service.GetProfile().Wallet[CurrencyType.Essence]);

            ChestOpenResult olympian = Open(service, ChestType.Olympian);
            Assert.Equal(10, olympian.Cards.Count);
            Assert.Equal(Rarity.Epic, olympian.Cards[0].Rarity);
            Assert.Equal("GR09", olympian.Cards[0].CardId);
            Assert.False(olympian.Cards[0].IsDuplicate);
            Assert.All(olympian.Cards.Skip(1), card => Assert.Equal(Rarity.Common, card.Rarity));
            Assert.Equal(45, olympian.CurrencyGained[CurrencyType.Essence]);
            Assert.Equal(0, service.GetProfile().Wallet[CurrencyType.Ichor]);
            Assert.Equal(75, service.GetProfile().Wallet[CurrencyType.Essence]);
        }

        [Fact]
        public void Rare_floor_does_not_satisfy_epic_pity()
        {
            MockMetaService service = MetaHarness.New(options => options.Ichor = 3000);
            for (int chest = 1; chest <= 9; chest++)
            {
                ChestOpenResult result = Open(service, ChestType.Gold);
                Assert.Contains(result.Cards, card => card.Rarity >= Rarity.Rare);
                Assert.DoesNotContain(result.Cards, card => card.Rarity >= Rarity.Epic);
            }

            ChestOpenResult tenth = Open(service, ChestType.Gold);
            Assert.Contains(tenth.Cards, card => card.Rarity >= Rarity.Epic);
            Assert.Equal(0, service.GetProfile().Wallet[CurrencyType.Ichor]);
        }

        [Fact]
        public void Free_bronze_timer_banks_two_charges_and_does_not_reset_early()
        {
            DateTime now = MetaHarness.Start;
            MockMetaService service = MetaHarness.New(options => options.Clock = () => now);
            ChestOffer bronze = Bronze(service);
            Assert.Equal(1, bronze.FreeCharges);
            Assert.Equal(MetaHarness.Start.AddHours(12), bronze.NextFreeAtUtc);

            now = MetaHarness.Start.AddHours(1);
            Assert.True(service.TryOpenChest(ChestType.Bronze, out _, out _));
            bronze = Bronze(service);
            Assert.Equal(0, bronze.FreeCharges);
            Assert.Equal(MetaHarness.Start.AddHours(12), bronze.NextFreeAtUtc);

            string error;
            Assert.False(service.TryOpenChest(ChestType.Bronze, out _, out error));
            Assert.Equal("Bronze chest is recharging.", error);

            now = MetaHarness.Start.AddHours(12).AddSeconds(-1);
            Assert.Equal(0, Bronze(service).FreeCharges);
            now = MetaHarness.Start.AddHours(12);
            bronze = Bronze(service);
            Assert.Equal(1, bronze.FreeCharges);
            Assert.Equal(MetaHarness.Start.AddHours(24), bronze.NextFreeAtUtc);

            Assert.True(service.TryOpenChest(ChestType.Bronze, out _, out _));
            Assert.Equal(0, Bronze(service).FreeCharges);
            Assert.Equal(MetaHarness.Start.AddHours(24), Bronze(service).NextFreeAtUtc);

            now = MetaHarness.Start.AddHours(24);
            Assert.Equal(1, Bronze(service).FreeCharges);
            now = MetaHarness.Start.AddHours(36);
            bronze = Bronze(service);
            Assert.Equal(2, bronze.FreeCharges);
            Assert.Null(bronze.NextFreeAtUtc);

            now = MetaHarness.Start.AddHours(80);
            bronze = Bronze(service);
            Assert.Equal(2, bronze.FreeCharges);
            Assert.Null(bronze.NextFreeAtUtc);

            Assert.True(service.TryOpenChest(ChestType.Bronze, out _, out _));
            bronze = Bronze(service);
            Assert.Equal(1, bronze.FreeCharges);
            Assert.Equal(now.AddHours(12), bronze.NextFreeAtUtc);
        }

        [Fact]
        public void Offline_catchup_caps_at_two_charges()
        {
            MockMetaService service = MetaHarness.New(options =>
            {
                options.FreeCharges = 0;
                options.OverrideNextFreeAt = true;
                options.NextFreeAtUtc = MetaHarness.Start;
                options.Clock = () => MetaHarness.Start.AddHours(30);
            });

            ChestOffer bronze = Bronze(service);
            Assert.Equal(2, bronze.FreeCharges);
            Assert.Null(bronze.NextFreeAtUtc);

            service = MetaHarness.New(options =>
            {
                options.FreeCharges = 0;
                options.OverrideNextFreeAt = true;
                options.NextFreeAtUtc = MetaHarness.Start;
                options.Clock = () => MetaHarness.Start.AddHours(11);
            });
            bronze = Bronze(service);
            Assert.Equal(1, bronze.FreeCharges);
            Assert.Equal(MetaHarness.Start.AddHours(12), bronze.NextFreeAtUtc);
        }

        [Fact]
        public void Opening_a_free_chest_persists_the_wallet_and_charges()
        {
            var store = new MemoryMetaStateStore();
            var first = new MockMetaService(new MockMetaOptions
            {
                Store = store,
                Clock = () => MetaHarness.Start,
                Random = new ZeroRng(),
                Essence = 0,
            });
            Open(first, ChestType.Bronze);
            Assert.Equal(10, first.GetProfile().Wallet[CurrencyType.Essence]);

            var second = new MockMetaService(new MockMetaOptions
            {
                Store = store,
                Clock = () => MetaHarness.Start,
                Random = new ZeroRng(),
            });
            Assert.Equal(10, second.GetProfile().Wallet[CurrencyType.Essence]);
            Assert.Equal(0, Bronze(second).FreeCharges);
            ChestOpenResult blocked;
            string error;
            Assert.False(second.TryOpenChest(ChestType.Bronze, out blocked, out error));
            Assert.Equal("Bronze chest is recharging.", error);
            Assert.Equal(10, second.GetProfile().Wallet[CurrencyType.Essence]);
        }

        [Fact]
        public void State_json_roundtrips_owned_cards_and_large_rng_state()
        {
            var state = new MetaState
            {
                DisplayName = "A \"Wanderer\"\n",
                AccountLevel = 1,
                AccountXp = 0,
                XpToNext = 100,
                RankTier = "Mortal III",
                RankStars = 0,
                TutorialCompleted = false,
                Gold = 500,
                Ichor = 100,
                Essence = 15,
                ChestsSinceEpic = 9,
                ChestsSinceLegendary = 39,
                RngState = ulong.MaxValue,
                FreeCharges = 0,
                NextFreeAtUtc = null,
                CreatedAtUtc = MetaHarness.Start,
            };
            state.Owned["GR08"] = 2;
            state.Owned["GR01"] = 4;

            MetaState restored = MetaStateJson.Read(MetaStateJson.Write(state));
            Assert.Equal(state.DisplayName, restored.DisplayName);
            Assert.Equal(ulong.MaxValue, restored.RngState);
            Assert.Equal(9, restored.ChestsSinceEpic);
            Assert.Equal(39, restored.ChestsSinceLegendary);
            Assert.Null(restored.NextFreeAtUtc);
            Assert.Equal(MetaHarness.Start, restored.CreatedAtUtc);
            Assert.Equal(2, restored.Owned["GR08"]);
            Assert.Equal(4, restored.Owned["GR01"]);
            Assert.Equal(15, restored.Essence);

            state.NextFreeAtUtc = MetaHarness.Start.AddHours(12);
            restored = MetaStateJson.Read(MetaStateJson.Write(state));
            Assert.Equal(MetaHarness.Start.AddHours(12), restored.NextFreeAtUtc);
            Assert.Throws<InvalidOperationException>(() => MetaStateJson.Read("{"));
        }

        [Fact]
        public void Arming_a_missing_free_timer_is_saved()
        {
            DateTime now = MetaHarness.Start;
            var store = new MemoryMetaStateStore();
            MockMetaService first = MetaHarness.New(options =>
            {
                options.Store = store;
                options.FreeCharges = 1;
                options.OverrideNextFreeAt = true;
                options.NextFreeAtUtc = null;
                options.Clock = () => now;
            });

            ChestOffer bronze = Bronze(first);
            Assert.Equal(1, bronze.FreeCharges);
            Assert.Equal(MetaHarness.Start.AddHours(12), bronze.NextFreeAtUtc);

            now = MetaHarness.Start.AddHours(1);
            MockMetaService second = MetaHarness.New(options =>
            {
                options.Store = store;
                options.Clock = () => now;
            });
            bronze = Bronze(second);
            Assert.Equal(1, bronze.FreeCharges);
            Assert.Equal(MetaHarness.Start.AddHours(12), bronze.NextFreeAtUtc);
        }

        [Fact]
        public void Corrupt_save_resets_to_a_new_profile()
        {
            var store = new MemoryMetaStateStore();
            store.Save("{");
            var service = new MockMetaService(new MockMetaOptions
            {
                Store = store,
                Clock = () => MetaHarness.Start,
                Random = new ZeroRng(),
            });

            Assert.Equal("Wanderer", service.GetProfile().DisplayName);
            Assert.Equal(500, service.GetProfile().Wallet[CurrencyType.Gold]);
            Assert.Equal(1, Bronze(service).FreeCharges);
            MetaState restored = MetaStateJson.Read(store.Load());
            Assert.Equal("Wanderer", restored.DisplayName);

            string broken = store.Load().Replace(MetaStateJson.FormatTime(MetaHarness.Start), "not-a-date");
            store.Save(broken);
            var fromBadDate = new MockMetaService(new MockMetaOptions
            {
                Store = store,
                Clock = () => MetaHarness.Start,
                Gold = 50,
            });
            Assert.Equal(50, fromBadDate.GetProfile().Wallet[CurrencyType.Gold]);
            Assert.Equal("Wanderer", fromBadDate.GetProfile().DisplayName);
        }

        [Fact]
        public void Failed_open_saves_a_timer_it_just_armed()
        {
            DateTime now = MetaHarness.Start;
            var store = new MemoryMetaStateStore();
            var first = new MockMetaService(new MockMetaOptions
            {
                Store = store,
                Clock = () => now,
                FreeCharges = 0,
                OverrideNextFreeAt = true,
                NextFreeAtUtc = null,
                Gold = 0,
            });

            string error;
            Assert.False(first.TryOpenChest(ChestType.Bronze, out _, out error));
            Assert.Equal("Bronze chest is recharging.", error);
            Assert.False(first.TryOpenChest(ChestType.Silver, out _, out error));
            Assert.Equal("Not enough Gold.", error);

            now = MetaHarness.Start.AddHours(1);
            var reloaded = new MockMetaService(new MockMetaOptions
            {
                Store = store,
                Clock = () => now,
            });
            ChestOffer bronze = Bronze(reloaded);
            Assert.Equal(0, bronze.FreeCharges);
            Assert.Equal(MetaHarness.Start.AddHours(12), bronze.NextFreeAtUtc);
        }

        static ChestOpenResult Open(MockMetaService service, ChestType type)
        {
            ChestOpenResult result;
            string error;
            Assert.True(service.TryOpenChest(type, out result, out error), error);
            return result;
        }

        static ChestOffer Bronze(IMetaService service)
        {
            return service.GetChestOffers()[0];
        }

        static List<string> Ids(ChestOpenResult result)
        {
            return result.Cards.Select(card => card.CardId + ":" + card.Rarity).ToList();
        }
    }
}
