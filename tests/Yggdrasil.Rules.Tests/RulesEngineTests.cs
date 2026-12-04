#nullable disable // Ported from the Unity client. Field layout matches the authored assets.
using System.IO;
using Godwoven.Editor;
using NUnit.Framework;
using UnityEditor;
using Yggdrasil.Rules;

namespace Yggdrasil.Rules.Tests
{
    [TestFixture]
    [NonParallelizable]
    public class RulesEngineTests
    {
        [Test]
        public void PrototypeRulesMatchTheSavedSuite()
        {
            int count = 0;
            PrototypeRulesValidation.Run((ok, message) =>
            {
                if (!ok) Assert.Fail(message);
                count++;
            });
            Assert.That(count, Is.GreaterThan(50));
        }

        [Test]
        public void PracticeDefinitionsMatchTheirRules()
        {
            foreach (string name in new[] { "Zeus", "Jupiter", "Thor", "Isis" })
            {
                CardDefinition card = AssetDatabase.LoadAssetAtPath<CardDefinition>("Assets/Godwoven/Cards/" + name + ".asset");
                Assert.That(card, Is.Not.Null, name);
                CardRules rules = card.CreateRules();
                Assert.That(rules.Id, Is.EqualTo(card.cardId), name);
                Assert.That(rules.Cost, Is.EqualTo(card.energyCost), name);
                Assert.That(rules.Power, Is.EqualTo(card.basePower), name);
                Assert.That(rules.Offense, Is.Not.Null, name);
                Assert.That(rules.Defense, Is.Not.Null, name);
            }
        }

        [Test]
        public void EveryAuthoredCardBuildsRules()
        {
            string root = Path.Combine(UnityYamlAssets.ProjectRoot, "Assets", "Godwoven", "Cards");
            int count = 0;
            foreach (string file in Directory.EnumerateFiles(root, "*.asset", SearchOption.AllDirectories))
            {
                string relative = file.Substring(UnityYamlAssets.ProjectRoot.Length + 1).Replace('\\', '/');
                CardDefinition card = AssetDatabase.LoadAssetAtPath<CardDefinition>(relative);
                Assert.That(card, Is.Not.Null, relative);
                Assert.That(card.CreateRules(), Is.Not.Null, relative + " " + card.cardId);
                count++;
            }
            Assert.That(count, Is.GreaterThan(40));
        }

        [Test]
        public void GreekRuleChecks()
        {
            HopliteRulesChecks.Validate();
            PeltastRulesChecks.Validate();
            GreekArcherRulesChecks.Validate();
            FieldHealerRulesChecks.Validate();
            GrainFarmerRulesChecks.Validate();
            TemplePriestRulesChecks.Validate();
            AegeanSailorRulesChecks.Validate();
            AgamemnonRulesChecks.Validate();
            HeraclesRulesChecks.Validate();
            AchillesRulesChecks.Validate();
            PerseusRulesChecks.Validate();
            TheseusRulesChecks.Validate();
            GreekSetChecks.Validate();
            GreekSetChecks.ValidateCompleteSet();
            MirroredPracticeChecks.Validate();
        }

        [Test]
        public void NorseRuleChecks()
        {
            NorseRulesChecks.Validate();
            NorsePracticeFlowChecks.Validate();
            ZeusVsNorseChecks.Validate();
        }

        [Test]
        public void RomanRuleChecks()
        {
            CardDefinition legionary = AssetDatabase.LoadAssetAtPath<CardDefinition>("Assets/Godwoven/Cards/Roman/Legionary.asset");
            CardDefinition velites = AssetDatabase.LoadAssetAtPath<CardDefinition>("Assets/Godwoven/Cards/Roman/Velites.asset");
            RomanLegionaryChecks.Validate(legionary);
            RomanVelitesChecks.Validate(velites);
            CardPracticeSession session = AssetDatabase.LoadAssetAtPath<CardPracticeSession>("Assets/Godwoven/Board/RomanPracticeSession.asset");
            RomanSetChecks.Validate(session.cards);
            RomanSetChecks.ValidatePractice(session);
        }
    }
}
