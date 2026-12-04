#nullable disable // Ported from the Unity client. Field layout matches the authored assets.
using System;
using System.IO;
using UnityEditor;
using Yggdrasil.Rules;
namespace Godwoven.Editor
{
    public static class AgamemnonRulesChecks
    {
        public static void Validate()
        {
            int count = 0; Action<bool, string> check = (v, s) => { if (!v) throw new Exception("Agamemnon: " + s); count++; };
            var card = AssetDatabase.LoadAssetAtPath<CardDefinition>("Assets/Godwoven/Cards/KingAgamemnon.asset");
            check(card != null && card.artwork != null, "Asset and art"); var rules = card.CreateRules();
            check(rules.Cost == 4 && rules.Power == 3 && rules.ClassTag == "Human" && rules.PassiveKind == CardPassiveKind.MusteredHost, "Stats and classification");
            foreach (int lane in new[] { 0, 1 })
            {
                var b = new BoardState(new[] { rules }, 2, 10, true); b.Units.Clear();
                var a = new UnitState { Id = 90, IsPlayer = true, Lane = lane, Slot = 0, ClassTag = "Human", Faction = "GREEK", Power = 3, MaximumPower = 3 };
                var c = new UnitState { Id = 91, IsPlayer = true, Lane = lane, Slot = 1, ClassTag = "Human", Faction = "GREEK", Power = 2, MaximumPower = 2 };
                b.Units.Add(a); b.Units.Add(c); b.SelectCard(rules.Id); b.SelectMode(PlayMode.Offense); b.DeployInserted(lane, 0, out _);
                var king = b.Units.Find(u => u.CardId == rules.Id);
                check(!b.CanTarget(king), "Rally excludes self"); c.Faction = "NORSE"; check(!b.CanTarget(c), "Rally requires Greek"); c.Faction = "greek";
                check(b.ApplySupport(a.Id) && !b.ApplySupport(a.Id) && b.ApplySupport(c.Id) && b.FinishAbility() && a.Power == 4 && c.Power == 3, "Two distinct Greek Humans");
                king.Silence(1); check(b.AdvanceRound() && king.Power == 3 && !king.IsSilenced, "Silence applies before end-round cleanup");
                check(b.AdvanceRound() && king.Power == 4 && king.MusteredPowerGained == 1, "Formation growth");
                a.ClassTag = "Hero"; check(b.AdvanceRound() && king.Power == 4, "Heroes do not satisfy Human formation"); a.ClassTag = "Human";
                check(b.AdvanceRound() && king.Power == 5 && king.MusteredPowerGained == 2, "Second growth");
                check(b.AdvanceRound() && king.Power == 5, "Lifetime cap");
                new ResurrectionCardAbility("Fixture", 3).Resolve(b, king, 0);
                check(b.AdvanceRound() && king.Power == 3 && king.MusteredPowerGained == 2, "Revival does not refresh lifetime cap");
                b.Reset(); b.SelectCard(rules.Id); b.SelectMode(PlayMode.Support); b.DeployInserted(lane, 0, out _);
                king = b.Units.Find(u => u.CardId == rules.Id); a = b.Units.Find(u => u.Id == (lane == 0 ? 90 : 92)); a.Faction = "NORSE";
                check(!b.CanTarget(king) && b.ApplySupport(a.Id) && a.Ward && a.Anchor && b.FinishAbility(), "Guard any allied Human except self");
                check(b.AdvanceRound() && a.Anchor && a.Ward && b.AdvanceRound() && !a.Anchor && a.Ward, "Anchor expires independently of Ward");
            }
            Directory.CreateDirectory("QA"); File.WriteAllText("QA/agamemnon-rules.txt", "PASS: " + count + " Agamemnon assertions; " + DateTime.UtcNow.ToString("O"));
        }
    }
}
