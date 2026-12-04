#nullable disable // Ported from the Unity client. Field layout matches the authored assets.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Yggdrasil.Meta;
using Xunit;

namespace Yggdrasil.Meta.Tests
{
    public class CardCatalogTests
    {
        [Fact]
        public void Pool_matches_the_design_catalogue_and_derived_rarity()
        {
            string path = FindCatalogue();
            using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));
            JsonElement cards = document.RootElement.GetProperty("cards");
            var expected = new List<(string Id, string Name, string Faction, string Category)>();
            foreach (JsonElement card in cards.EnumerateArray())
            {
                expected.Add((
                    card.GetProperty("id").GetString(),
                    card.GetProperty("name").GetString(),
                    card.GetProperty("faction").GetString(),
                    card.GetProperty("category").GetString()));
            }

            Assert.Equal(80, expected.Count);
            Assert.Equal(expected.Count, CardCatalog.All.Count);

            int common = 0, rare = 0, epic = 0, legendary = 0;
            for (int i = 0; i < expected.Count; i++)
            {
                CardCatalogEntry entry = CardCatalog.All[i];
                Assert.Equal(expected[i].Id, entry.Id);
                Assert.Equal(expected[i].Name, entry.Name);
                Assert.Equal(expected[i].Faction, entry.Faction);
                Assert.Equal(expected[i].Category, entry.Category);
                Assert.Equal(ExpectedRarity(entry.Category, entry.Id), entry.Rarity);
                if (entry.Rarity == Rarity.Common) common++;
                else if (entry.Rarity == Rarity.Rare) rare++;
                else if (entry.Rarity == Rarity.Epic) epic++;
                else legendary++;
            }

            Assert.Equal(28, common);
            Assert.Equal(4, rare);
            Assert.Equal(24, epic);
            Assert.Equal(24, legendary);
            Assert.Equal(Rarity.Common, CardCatalog.All[0].Rarity);
            Assert.Equal("GR01", CardCatalog.All[0].Id);
            Assert.Equal(Rarity.Rare, Find("GR08").Rarity);
            Assert.Equal("King Agamemnon", Find("GR08").Name);
            Assert.Equal(Rarity.Epic, Find("GR09").Rarity);
            Assert.Equal(Rarity.Legendary, Find("GR15").Rarity);
            Assert.Equal(Rarity.Epic, CardRarity.FromCatalogue("Demigod", "XX00"));
        }

        [Fact]
        public void Display_names_come_from_the_catalogue()
        {
            string name;
            Assert.True(MetaCards.TryGetDisplayName("GR06", out name));
            Assert.Equal("Temple Priest", name);
            Assert.True(MetaCards.TryGetDisplayName("GR15", out name));
            Assert.Equal("Zeus", name);
            Assert.False(MetaCards.TryGetDisplayName("NOPE", out name));
            Assert.Null(name);
        }

        [Fact]
        public void Essence_values_follow_rarity()
        {
            Assert.Equal(5, MetaEconomy.EssenceFor(Rarity.Common));
            Assert.Equal(20, MetaEconomy.EssenceFor(Rarity.Rare));
            Assert.Equal(100, MetaEconomy.EssenceFor(Rarity.Epic));
            Assert.Equal(400, MetaEconomy.EssenceFor(Rarity.Legendary));
        }

        static CardCatalogEntry Find(string id)
        {
            for (int i = 0; i < CardCatalog.All.Count; i++)
            {
                if (CardCatalog.All[i].Id == id) return CardCatalog.All[i];
            }
            throw new InvalidOperationException(id);
        }

        static Rarity ExpectedRarity(string category, string id)
        {
            if (category == "God") return Rarity.Legendary;
            if (category == "Hero" || category == "Demigod") return Rarity.Epic;
            if (id == "GR08" || id == "RO08" || id == "NO08" || id == "EG08") return Rarity.Rare;
            return Rarity.Common;
        }

        static string FindCatalogue()
        {
            string dir = AppContext.BaseDirectory;
            while (!string.IsNullOrEmpty(dir))
            {
                string candidate = Path.Combine(dir, "Docs", "Design", "mythic-card-core-set-v0.1.json");
                if (File.Exists(candidate)) return candidate;
                DirectoryInfo parent = Directory.GetParent(dir);
                dir = parent == null ? null : parent.FullName;
            }
            throw new InvalidOperationException("Design catalogue was not found.");
        }
    }
}
