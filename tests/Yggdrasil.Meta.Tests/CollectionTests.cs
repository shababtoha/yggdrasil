#nullable disable // Ported from the Unity client. Field layout matches the authored assets.
using System.Collections.Generic;
using Yggdrasil.Meta;
using Xunit;

namespace Yggdrasil.Meta.Tests
{
    public class CollectionTests
    {
        [Fact]
        public void New_player_owns_a_mixed_starter_collection()
        {
            MockMetaService service = MetaHarness.NewPlayer();
            IReadOnlyDictionary<string, int> owned = service.GetOwnedCards();
            Dictionary<string, int> starter = CollectionStarter.Create();

            Assert.Equal(starter.Count, owned.Count);
            foreach (KeyValuePair<string, int> pair in starter)
                Assert.Equal(pair.Value, owned[pair.Key]);

            Assert.True(CollectionLibrary.IsUnlocked(owned, "GR10"));
            Assert.True(CollectionLibrary.IsUnlocked(owned, "RO15"));
            Assert.Equal(2, CollectionLibrary.Copies(owned, "GR06"));
            Assert.Equal(2, CollectionLibrary.Copies(owned, "NO02"));
            Assert.False(CollectionLibrary.IsUnlocked(owned, "GR01"));
            Assert.False(CollectionLibrary.IsUnlocked(owned, "GR08"));
            Assert.False(CollectionLibrary.IsUnlocked(owned, "GR09"));
            Assert.False(CollectionLibrary.IsUnlocked(owned, "GR11"));
            Assert.False(CollectionLibrary.IsUnlocked(owned, "NO09"));
            Assert.False(CollectionLibrary.IsUnlocked(owned, "RO18"));
            Assert.True(CollectionStarter.IsFresh("GR14"));
            Assert.True(CollectionStarter.IsFresh("GR17"));
            Assert.False(CollectionStarter.IsFresh("GR10"));
        }

        [Fact]
        public void Owned_cards_are_a_snapshot()
        {
            MockMetaService service = MetaHarness.NewPlayer();
            Dictionary<string, int> first = (Dictionary<string, int>)service.GetOwnedCards();
            first["GR10"] = 99;
            first["GR01"] = 4;

            Assert.Equal(1, service.GetOwnedCards()["GR10"]);
            Assert.False(service.GetOwnedCards().ContainsKey("GR01"));
        }

        [Fact]
        public void Opening_a_chest_unlocks_a_card_the_starter_left_locked()
        {
            MockMetaService service = MetaHarness.New(options => options.FreeCharges = 1);
            Assert.Equal(0, CollectionLibrary.Copies(service.GetOwnedCards(), "GR01"));

            ChestOpenResult result;
            string error;
            Assert.True(service.TryOpenChest(ChestType.Bronze, out result, out error), error);
            Assert.False(result.Cards[0].IsDuplicate);
            Assert.Equal(3, CollectionLibrary.Copies(service.GetOwnedCards(), "GR01"));
            Assert.Equal(1, CollectionLibrary.Copies(service.GetOwnedCards(), "GR10"));
        }

        [Fact]
        public void Empty_saved_profile_receives_the_starter_collection()
        {
            var store = new MemoryMetaStateStore();
            var state = new MetaState
            {
                DisplayName = "Wanderer",
                AccountLevel = 1,
                AccountXp = 0,
                XpToNext = 100,
                RankTier = "Mortal III",
                RankStars = 0,
                TutorialCompleted = false,
                Gold = 500,
                Ichor = 100,
                Essence = 0,
                ChestsSinceEpic = 0,
                ChestsSinceLegendary = 0,
                RngState = 1,
                FreeCharges = 1,
                CreatedAtUtc = MetaHarness.Start,
            };
            store.Save(MetaStateJson.Write(state));

            var service = new MockMetaService(new MockMetaOptions
            {
                Store = store,
                Clock = () => MetaHarness.Start,
            });

            Assert.True(CollectionLibrary.IsUnlocked(service.GetOwnedCards(), "GR17"));
            Assert.False(CollectionLibrary.IsUnlocked(service.GetOwnedCards(), "GR01"));
        }

        [Fact]
        public void Locked_cards_stay_visible_until_a_filter_hides_them()
        {
            List<CollectionCard> cards = Sample();
            List<CollectionCard> all = CollectionLibrary.Select(cards, new CollectionQuery());
            Assert.Equal(4, all.Count);
            Assert.Contains(all, card => card.Id == "RO18" && !card.Unlocked);

            CollectionQuery owned = new CollectionQuery { Show = CollectionShow.Owned };
            List<CollectionCard> mine = CollectionLibrary.Select(cards, owned);
            Assert.Equal(new[] { "GR17", "GR10" }, Ids(mine));

            CollectionQuery missing = new CollectionQuery { Show = CollectionShow.Missing };
            Assert.Equal(new[] { "RO18", "GR01" }, Ids(CollectionLibrary.Select(cards, missing)));
        }

        [Fact]
        public void Craftable_filter_uses_essence_and_skips_owned_cards()
        {
            List<CollectionCard> cards = Sample();
            var poor = new CollectionQuery { Show = CollectionShow.Craftable, Essence = 39 };
            Assert.Empty(CollectionLibrary.Select(cards, poor));

            var some = new CollectionQuery { Show = CollectionShow.Craftable, Essence = 100 };
            Assert.Equal(new[] { "GR01" }, Ids(CollectionLibrary.Select(cards, some)));

            var rich = new CollectionQuery { Show = CollectionShow.Craftable, Essence = 1600 };
            Assert.Equal(new[] { "RO18", "GR01" }, Ids(CollectionLibrary.Select(cards, rich)));
        }

        [Fact]
        public void Rarity_cost_class_faction_and_search_narrow_the_grid()
        {
            List<CollectionCard> cards = Sample();

            var gods = new CollectionQuery { God = true };
            Assert.Equal(new[] { "GR17", "RO18" }, Ids(CollectionLibrary.Select(cards, gods)));

            var mortals = new CollectionQuery { Mortal = true };
            Assert.Equal(new[] { "GR01" }, Ids(CollectionLibrary.Select(cards, mortals)));

            var heroes = new CollectionQuery { Hero = true, Epic = true };
            Assert.Equal(new[] { "GR10" }, Ids(CollectionLibrary.Select(cards, heroes)));

            var cost = new CollectionQuery { Cost4 = true, Cost7Plus = true };
            Assert.Equal(new[] { "GR17", "RO18", "GR10" }, Ids(CollectionLibrary.Select(cards, cost)));

            var greek = new CollectionQuery { FactionId = "GREEK" };
            Assert.Equal(3, CollectionLibrary.Select(cards, greek).Count);

            var search = new CollectionQuery { Search = "min" };
            Assert.Equal(new[] { "RO18" }, Ids(CollectionLibrary.Select(cards, search)));

            Assert.Equal(4, CollectionLibrary.ActiveFilters(new CollectionQuery
            {
                Show = CollectionShow.Missing,
                Epic = true,
                Cost4 = true,
                Hero = true,
            }));
        }

        [Fact]
        public void Sort_orders_rarity_cost_power_name_and_newest()
        {
            List<CollectionCard> cards = Sample();
            Assert.Equal(new[] { "GR17", "RO18", "GR10", "GR01" }, Ids(CollectionLibrary.Select(cards, new CollectionQuery { Sort = CollectionSort.Rarity })));
            Assert.Equal(new[] { "GR01", "GR10", "RO18", "GR17" }, Ids(CollectionLibrary.Select(cards, new CollectionQuery { Sort = CollectionSort.Cost })));
            Assert.Equal(new[] { "GR17", "GR10", "RO18", "GR01" }, Ids(CollectionLibrary.Select(cards, new CollectionQuery { Sort = CollectionSort.Power })));
            Assert.Equal(new[] { "GR10", "GR17", "GR01", "RO18" }, Ids(CollectionLibrary.Select(cards, new CollectionQuery { Sort = CollectionSort.Name })));
            Assert.Equal(new[] { "GR17", "GR10", "GR01", "RO18" }, Ids(CollectionLibrary.Select(cards, new CollectionQuery { Sort = CollectionSort.Newest })));
        }

        [Fact]
        public void Reset_clears_filters_and_keeps_the_faction_tab()
        {
            var query = new CollectionQuery
            {
                FactionId = "NORSE",
                Search = "odin",
                Show = CollectionShow.Missing,
                Sort = CollectionSort.Name,
                Legendary = true,
                Cost7Plus = true,
                God = true,
                Essence = 240,
            };
            query.ResetFilters();
            Assert.Equal("NORSE", query.FactionId);
            Assert.Equal("odin", query.Search);
            Assert.Equal(240, query.Essence);
            Assert.Equal(CollectionShow.All, query.Show);
            Assert.Equal(CollectionSort.Rarity, query.Sort);
            Assert.Equal(0, CollectionLibrary.ActiveFilters(query));
        }

        [Fact]
        public void Detail_text_includes_passive_and_both_abilities_for_locked_cards()
        {
            CollectionCard locked = Sample()[1];
            Assert.False(locked.Unlocked);
            string text = CollectionLibrary.DetailText(locked);

            Assert.Contains("Minerva", text);
            Assert.Contains("LEGENDARY · GOD · Roman", text);
            Assert.Contains("Energy cost 4 · Power 3", text);
            Assert.Contains("PASSIVE", text);
            Assert.Contains("Sees the stratagem.", text);
            Assert.Contains("OFFENSE", text);
            Assert.Contains("Dismantle the Stratagem", text);
            Assert.Contains("Break a prepared plan.", text);
            Assert.Contains("DEFENSE", text);
            Assert.Contains("Disciplined Restoration", text);
            Assert.Contains("Restore a mortal.", text);
        }

        [Fact]
        public void Detail_text_fills_missing_ability_lines()
        {
            var card = new CollectionCard
            {
                Name = "  ",
                ClassTag = "Human",
                Rarity = Rarity.Common,
                FactionName = "Greek",
                Cost = -2,
                Power = 1,
            };
            string text = CollectionLibrary.DetailText(card);
            Assert.StartsWith("Card\nCOMMON · MORTAL · Greek\nEnergy cost 0 · Power 1", text);
            Assert.Contains("PASSIVE\nNone.", text);
            Assert.Contains("OFFENSE\nOffense\nNone.", text);
            Assert.Contains("DEFENSE\nDefense\nNone.", text);
            Assert.Equal("", CollectionLibrary.DetailText(null));
        }

        [Fact]
        public void Craft_costs_match_the_wireframe_placeholders()
        {
            Assert.Equal(40, CollectionLibrary.CraftCost(Rarity.Common));
            Assert.Equal(100, CollectionLibrary.CraftCost(Rarity.Rare));
            Assert.Equal(400, CollectionLibrary.CraftCost(Rarity.Epic));
            Assert.Equal(1600, CollectionLibrary.CraftCost(Rarity.Legendary));
            Assert.Equal(5, CollectionLibrary.DisenchantValue(Rarity.Common));
            Assert.Equal(400, CollectionLibrary.DisenchantValue(Rarity.Legendary));
            Assert.Equal("GOD", CollectionLibrary.ClassLabel("God"));
            Assert.Equal("HERO", CollectionLibrary.ClassLabel("Demigod"));
            Assert.Equal("MORTAL", CollectionLibrary.ClassLabel("Human"));
            Assert.Equal(Rarity.Legendary, CollectionLibrary.RarityFor("God", "RO15"));
            Assert.Equal(Rarity.Rare, CollectionLibrary.RarityFor("Human", "GR08"));
            Assert.Equal(Rarity.Common, CollectionLibrary.RarityFor("Human", "GR01"));
        }

        static List<CollectionCard> Sample()
        {
            return new List<CollectionCard>
            {
                Card("GR10", "Achilles", "GREEK", "Greek", "Hero", Rarity.Epic, 4, 4, 1, false),
                Card("RO18", "Minerva", "ROMAN", "Roman", "God", Rarity.Legendary, 4, 3, 0, false),
                Card("GR17", "Athena", "GREEK", "Greek", "God", Rarity.Legendary, 7, 5, 1, true),
                Card("GR01", "Hoplite", "GREEK", "Greek", "Human", Rarity.Common, 2, 2, 0, false),
            };
        }

        static CollectionCard Card(string id, string name, string factionId, string faction, string classTag, Rarity rarity, int cost, int power, int owned, bool fresh)
        {
            return new CollectionCard
            {
                Id = id,
                Name = name,
                FactionId = factionId,
                FactionName = faction,
                ClassTag = classTag,
                Rarity = rarity,
                Cost = cost,
                Power = power,
                Owned = owned,
                IsNew = fresh,
                Passive = id == "RO18" ? "Sees the stratagem." : "None.",
                OffenseName = id == "RO18" ? "Dismantle the Stratagem" : "Strike",
                OffenseText = id == "RO18" ? "Break a prepared plan." : "Deal damage.",
                DefenseName = id == "RO18" ? "Disciplined Restoration" : "Guard",
                DefenseText = id == "RO18" ? "Restore a mortal." : "Give Ward.",
            };
        }

        static string[] Ids(List<CollectionCard> cards)
        {
            var ids = new string[cards.Count];
            for (int i = 0; i < cards.Count; i++) ids[i] = cards[i].Id;
            return ids;
        }
    }
}
