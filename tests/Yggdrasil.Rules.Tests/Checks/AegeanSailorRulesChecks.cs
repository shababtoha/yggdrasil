#nullable disable // Ported from the Unity client. Field layout matches the authored assets.
using System;
using System.IO;
using UnityEditor;
using Yggdrasil.Rules;
namespace Godwoven.Editor
{
    public static class AegeanSailorRulesChecks
    {
        public static void Validate()
        {
            int count = 0; Action<bool, string> check = (v, s) => { if (!v) throw new Exception("Sailor: " + s); count++; };
            var card = AssetDatabase.LoadAssetAtPath<CardDefinition>("Assets/Godwoven/Cards/AegeanSailor.asset");
            check(card != null && card.artwork != null, "Asset and art"); var rules = card.CreateRules();
            check(rules.Id == "GR07" && rules.Cost == 3 && rules.Power == 3 && rules.WaterResistance == 1, "Stats and passive");
            foreach (int lane in new[] { 0, 1 })
            {
                var b = new BoardState(new[] { rules }, 2, 10, true); b.SelectCard(rules.Id); b.SelectMode(PlayMode.Offense); b.DeployInserted(lane, 0, out _);
                var source = b.Units.Find(u => u.CardId == rules.Id); var target = b.Units.Find(u => u.Id == (lane == 0 ? 90 : 92));
                target.ClassTag = "Hero"; target.Protection.Add(1, true, 2); int power = target.Power;
                check(!b.CanTarget(source) && b.ApplySupport(target.Id) && target.Lane == 1 - lane && target.Power == power + 1 && target.Anchor, "Mortal transport preserves friendly Anchor and Boosts"); b.FinishAbility();
                check(source.ApplyDamage(1, DamageType.Water) == 0 && source.Power == 3, "Printed resistance");
                source.Silence(2); check(source.ApplyDamage(1, DamageType.Water) == 1, "Silence suppresses passive"); source.Cleanse();
                b.Reset(); b.SelectCard(rules.Id); b.SelectMode(PlayMode.Support); b.DeployInserted(lane, 0, out _);
                source = b.Units.Find(u => u.CardId == rules.Id); target = b.Units.Find(u => u.Id == (lane == 0 ? 90 : 92)); target.ClassTag = "God";
                var otherLane = b.Units.Find(u => u.IsPlayer && u.Lane != lane && u.Id != source.Id);
                check(otherLane != null && b.CanTarget(otherLane), "Water resistance reaches an ally in the other lane");
                check(b.ApplySupport(source.Id) && !b.ApplySupport(source.Id) && b.ApplySupport(target.Id), "Distinct targets including self and God");
                check(!b.ApplySupport(target.Id) && b.FinishAbility(), "Two targets maximum");
                target.Ward = true; check(target.ApplyDamage(1, DamageType.Water) == 0 && target.Ward, "Mitigation before Ward");
                check(target.ApplyDamage(2, DamageType.Water) == 0 && !target.Ward, "Positive Water consumes Ward");
                check(source.EffectiveWaterResistance == 1, "Printed and granted use highest");
                target.Protection.AddWaterResistance(2, 1); check(target.EffectiveWaterResistance == 2, "Highest grant");
                check(b.AdvanceRound() && target.EffectiveWaterResistance == 1, "Weaker later grant survives stronger expiry");
                target.Silence(3); check(target.EffectiveWaterResistance == 0, "Silence suppresses grant"); target.Cleanse(); check(target.EffectiveWaterResistance == 1, "Cleanse restores unexpired grant");
                check(b.AdvanceRound() && target.EffectiveWaterResistance == 0 && source.EffectiveWaterResistance == 1, "Timed expiry preserves printed passive");
            }
            Directory.CreateDirectory("QA"); File.WriteAllText("QA/sailor-rules.txt", "PASS: " + count + " Aegean Sailor assertions; " + DateTime.UtcNow.ToString("O"));
        }
    }
}
