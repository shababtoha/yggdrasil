#nullable disable // Ported from the Unity client. Field layout matches the authored assets.
using System;
using System.IO;
using UnityEditor;
using Yggdrasil.Rules;

namespace Godwoven.Editor
{
    public static class FieldHealerRulesChecks
    {
        public static void Validate()
        {
            int count = 0;
            Action<bool, string> check = (v, s) => { if (!v) throw new Exception("Healer: " + s); count++; };
            var asset = AssetDatabase.LoadAssetAtPath<CardDefinition>("Assets/Godwoven/Cards/FieldHealer.asset");
            check(asset != null && asset.artwork != null, "Asset and portrait"); var rules = asset.CreateRules();
            check(rules.Id == "GR04" && rules.Power == 2 && rules.Cost == 2 && rules.ClassTag == "Human", "Exact v0 identity");
            foreach (int lane in new[] { 0, 1 })
            foreach (PlayMode mode in new[] { PlayMode.Offense, PlayMode.Support })
            {
                var b = new BoardState(new[] { rules }, 2, 10, true);
                check(b.SelectCard("GR04") && b.SelectMode(mode) && b.DeployInserted(lane, 0, out _), "Deploy either lane/mode");
                var source = b.Units.Find(u => u.CardId == "GR04");
                var target = b.Units.Find(u => u.Id == (lane == 0 ? 90 : 92));
                check(b.CanTarget(source) == (mode == PlayMode.Support), "Self excluded only from Offense");
                if (mode == PlayMode.Offense)
                    check(!b.CanTarget(b.Units.Find(u => u.Id == (lane == 0 ? 92 : 90))) && !b.CanTarget(b.Units.Find(u => u.Id == 1)), "Offense stays on local allies");
                else
                    check(b.CanTarget(b.Units.Find(u => u.Id == (lane == 0 ? 92 : 90))), "Defense can heal an ally in the other lane");
                target.Faction = "NORSE";
                if (mode == PlayMode.Offense)
                {
                    foreach (string tag in new[] { "God", "Summon" }) { target.ClassTag = tag; check(!b.CanTarget(target), "Offense rejects " + tag); }
                    foreach (string tag in new[] { "Human", "Hero" }) { target.ClassTag = tag; check(b.CanTarget(target), "Offense allows " + tag); }
                }
                else
                {
                    foreach (string tag in new[] { "Human", "Hero", "God" }) { target.ClassTag = tag; check(b.CanTarget(target), "Defense heals " + tag); }
                }
                target.ClassTag = "Human";
                target.MaximumPower = 4; target.Power = 2; target.Ward = true; target.Protection.Add(1, true, 2); target.Silence(2);
                check(b.ApplySupport(target.Id), "Resolve selected ally");
                if (mode == PlayMode.Offense)
                    check(target.Power == 3 && target.MaximumPower == 5 && target.IsSilenced, "Boost maintains wounds and Silence");
                else
                    check(target.Power == 4 && target.MaximumPower == 4 && target.IsSilenced && target.Protection.Armor == 1, "Full heal leaves Silence and grants in place");
                check(target.Ward && !b.ApplySupport(target.Id) && b.FinishAbility() && b.Energy == 3, "No repeat or Ward consumption, correct cost");
            }
            var board = new BoardState(new[] { rules }, 2, 10, true);
            board.Units.Clear(); board.SelectCard("GR04"); board.SelectMode(PlayMode.Offense); board.DeployInserted(0, 0, out _);
            check(board.Phase == BattlePhase.Complete && board.Energy == 3, "Solo Offense is body-only without lock");
            foreach (int power in new[] { 1, 3, 4 })
            {
                board.Reset(); board.SelectCard("GR04"); board.SelectMode(PlayMode.Support); board.DeployInserted(0, 0, out _);
                var target = board.Units.Find(u => u.Id == 90); target.MaximumPower = 4; target.Power = power;
                board.ApplySupport(target.Id);
                check(target.Power == 4 && target.MaximumPower == 4, "Full heal reaches maximum from " + power);
            }
            board.Reset(); board.SelectCard("GR04"); board.SelectMode(PlayMode.Support); board.DeployInserted(0, 0, out _);
            check(board.FinishAbility() && board.Energy == 3, "Zero defense targets legal");
            var dead = board.Fallen[0]; check(!board.CanTarget(dead), "No resurrection");
            var unit = board.Units.Find(u => u.Id == 90); unit.Protection.Add(1, true, 1); unit.Silence(3); unit.EndRound(1);
            new MortalSupportAbility("Care", 2, true, false).Resolve(board, unit, 0);
            check(!unit.Anchor && unit.Armor == 0 && !unit.IsSilenced, "Cleanse cannot restore expired grants");
            Directory.CreateDirectory("QA"); File.WriteAllText("QA/healer-rules.txt", "PASS: " + count + " Field Healer assertions; " + DateTime.UtcNow.ToString("O"));
        }
    }
}
