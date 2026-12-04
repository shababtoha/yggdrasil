#nullable disable // Ported from the Unity client. Field layout matches the authored assets.
using System;
using System.IO;
using UnityEditor;
using Yggdrasil.Rules;

namespace Godwoven.Editor
{
    public static class GrainFarmerRulesChecks
    {
        public static void Validate()
        {
            int count = 0;
            Action<bool, string> check = (v, s) => { if (!v) throw new Exception("Farmer: " + s); count++; };
            var asset = AssetDatabase.LoadAssetAtPath<CardDefinition>("Assets/Godwoven/Cards/GrainFarmer.asset");
            check(asset != null && asset.artwork != null, "Asset and portrait"); var rules = asset.CreateRules();
            check(rules.Id == "GR05" && rules.Cost == 1 && rules.Power == 1, "Exact v0 stats");
            foreach (int lane in new[] { 0, 1 })
            foreach (PlayMode mode in new[] { PlayMode.Offense, PlayMode.Support })
            {
                var b = new BoardState(new[] { rules }, 2, 10, true);
                check(b.SelectCard("GR05") && b.SelectMode(mode) && b.DeployInserted(lane, 0, out _), "Deployment");
                var source = b.Units.Find(u => u.CardId == "GR05"); var target = b.Units.Find(u => u.Id == (lane == 0 ? 90 : 92));
                check(b.CanTarget(source) == (mode == PlayMode.Support), "Self-target policy");
                check(!b.CanTarget(b.Units.Find(u => u.Id == (lane == 0 ? 92 : 90))) && !b.CanTarget(b.Units.Find(u => u.Id == 1)), "Owner and lane restrictions");
                foreach (string tag in new[] { "Hero", "God", "Summon" }) { target.ClassTag = tag; check(!b.CanTarget(target), "Reject " + tag); }
                target.ClassTag = "Human"; target.Faction = "NORSE"; target.Power = 1; target.MaximumPower = 3;
                target.Silence(2); target.Ward = true; target.Protection.Add(1, true, 2);
                check(b.CanTarget(target) && b.ApplySupport(target.Id), "Mixed-faction Human eligible");
                check(mode == PlayMode.Offense ? target.Power == 2 && target.MaximumPower == 4 : target.Power == 3 && target.MaximumPower == 3, "Boost versus capped healing");
                check(target.IsSilenced && target.Ward && !target.Anchor, "Neither mode cleanses or consumes Ward");
                check(!b.ApplySupport(target.Id) && b.FinishAbility() && b.Energy == 4, "Single effect and exact cost");
            }
            var board = new BoardState(new[] { rules }, 2, 10, true);
            board.Units.Clear(); board.SelectCard("GR05"); board.SelectMode(PlayMode.Offense); board.DeployInserted(0, 0, out _);
            check(board.Phase == BattlePhase.Complete && board.Units[0].Power == 1, "Solo offense cannot Boost itself");
            foreach (int power in new[] { 1, 2, 3 })
            {
                board.Reset(); board.SelectCard("GR05"); board.SelectMode(PlayMode.Support); board.DeployInserted(0, 0, out _);
                var target = board.Units.Find(u => u.Id == 90); target.Power = power; target.MaximumPower = 3;
                board.ApplySupport(target.Id); check(target.Power == Math.Min(3, power + 2) && target.MaximumPower == 3, "Healing cap from " + power);
            }
            board.Reset(); board.Units.Clear(); board.SelectCard("GR05"); board.SelectMode(PlayMode.Support); board.DeployInserted(0, 0, out _);
            var farmer = board.Units.Find(u => u.CardId == "GR05");
            check(board.ApplySupport(farmer.Id) && farmer.Power == 1 && farmer.MaximumPower == 1, "Healthy self does not gain Power");
            board.FinishAbility(); check(board.ApplyDamage(farmer.Id, 1, DamageType.Arcane, out _, out bool defeated) && defeated, "One unprevented damage defeats Farmer");
            Directory.CreateDirectory("QA"); File.WriteAllText("QA/farmer-rules.txt", "PASS: " + count + " Grain Farmer assertions; " + DateTime.UtcNow.ToString("O"));
        }
    }
}
