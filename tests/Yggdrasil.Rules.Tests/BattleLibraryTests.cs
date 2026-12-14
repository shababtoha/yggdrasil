#nullable disable
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Yggdrasil.Catalog;

namespace Yggdrasil.Rules.Tests
{
    public class BattleLibraryTests
    {
        [Test]
        public void CatalogDealsThreeFactionsAndKeepsTheClientExclusionsOut()
        {
            BattleLibrary.Loaded loaded = BattleLibrary.Current;
            Assert.That(loaded.Factions, Has.Count.EqualTo(3));
            CollectionAssert.AreEquivalent(new[] { "greek", "norse", "roman" }, loaded.Factions.Select(faction => faction.Id.ToLowerInvariant()).ToArray());
            foreach (BattleLibrary.Faction faction in loaded.Factions)
            {
                Assert.That(faction.Deck.Count, Is.GreaterThan(10), faction.Id);
                Assert.That(faction.Deck.Select(card => card.Id), Is.Unique);
            }

            string[] dealt = loaded.Factions.SelectMany(faction => faction.Deck).Select(card => card.Id).ToArray();
            CollectionAssert.IsNotSubsetOf(BattleLibrary.KeptOutOfBattleDeck, dealt);
            foreach (string keptOut in BattleLibrary.KeptOutOfBattleDeck)
                Assert.That(loaded.Omitted.Select(item => item.CardId), Does.Contain(keptOut));
        }

        [Test]
        public void EveryCatalogCardHasAnAbilityAudit()
        {
            var audited = new HashSet<string>();
            foreach (TypeInfo type in typeof(CardAbilityAuditGreekTests).Assembly.DefinedTypes)
            {
                foreach (MethodInfo method in type.DeclaredMethods)
                {
                    if (method.GetCustomAttribute<TestAttribute>() == null) continue;
                    int split = method.Name.IndexOf('_');
                    if (split != 4) continue;
                    string id = method.Name.Substring(0, 4);
                    if (id.StartsWith("GR") || id.StartsWith("NO") || id.StartsWith("RO") || id.StartsWith("EG"))
                        audited.Add(id);
                }
            }

            BattleLibrary.Loaded loaded = BattleLibrary.Current;
            var required = new HashSet<string>(loaded.Factions.SelectMany(faction => faction.Deck).Select(card => card.Id));
            foreach (BattleLibrary.Omission omission in loaded.Omitted) required.Add(omission.CardId);
            Assert.That(required, Is.EquivalentTo(audited));
            Assert.That(loaded.Factions.Sum(faction => faction.Deck.Count), Is.EqualTo(56));
        }
    }
}
