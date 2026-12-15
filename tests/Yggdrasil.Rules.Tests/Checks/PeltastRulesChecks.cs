#nullable disable // Ported from the Unity client. Field layout matches the authored assets.
using System;
using System.IO;
using UnityEditor;
using Yggdrasil.Rules;

namespace Godwoven.Editor
{
    public static class PeltastRulesChecks
    {
        public static void Validate()
        {
            int count = 0;
            Action<bool, string> check = (v, s) => { if (!v) throw new Exception("Peltast: " + s); count++; };
            var asset = AssetDatabase.LoadAssetAtPath<CardDefinition>("Assets/Godwoven/Cards/Peltast.asset");
            check(asset != null && asset.artwork != null, "Definition and portrait");
            CardRules rules = asset.CreateRules();
            check(rules.Cost == 2 && rules.Power == 2 && rules.Id == "GR02" && rules.Armor == 1, "Exact stats and Armor 1");
            Func<BoardState> fresh = () => new BoardState(new[] { rules }, 2, 10, true);
            Action<BoardState, PlayMode, int> play = (b, m, l) => check(b.SelectCard("GR02") && b.SelectMode(m) && b.DeployInserted(l, 0, out _), "Valid deployment");
            foreach (int lane in new[] { 0, 1 })
            {
                var b = fresh(); play(b, PlayMode.Offense, lane); int first = lane == 0 ? 1 : 3, second = first + 1;
                check(!b.ResolveStrike(lane == 0 ? 3 : 1, out _, out _), "Wrong lane rejected");
                check(b.ResolveStrike(first, out int damage, out _) && damage == 1, "First javelin");
                check(!b.ResolveStrike(first, out _, out _) && b.CanFinishAbility, "Distinct targets; second is optional");
                check(b.ResolveStrike(second, out damage, out _) && damage == 1 && !b.ResolveStrike(second, out _, out _), "Second hit once");
                check(b.Energy == 3 && b.Hand.Count == 0, "Cost paid once");
                b = fresh(); play(b, PlayMode.Offense, lane); check(b.FinishAbility(), "Zero hits legal");
                b = fresh(); play(b, PlayMode.Offense, lane); b.ResolveStrike(first, out _, out _); check(b.FinishAbility(), "One hit legal");
                b = fresh(); b.Units.RemoveAll(u => !u.IsPlayer); play(b, PlayMode.Offense, lane);
                check(b.Phase == BattlePhase.Complete, "Empty lane no soft lock");
                b = fresh(); play(b, PlayMode.Support, lane); UnitState target = b.Units.Find(u => u.Id == (lane == 0 ? 90 : 92));
                UnitState source = b.Units.Find(u => u.CardId == "GR02");
                check(!b.CanTarget(source), "Cannot move itself");
                foreach (string tag in new[] { "Hero", "God", "Summon" }) { target.ClassTag = tag; check(!b.CanTarget(target), "Reject " + tag); }
                target.ClassTag = "Human"; target.Faction = "NORSE"; target.Protection.Add(1, true, 2);
                int power = target.Power, maximum = target.MaximumPower;
                check(b.ApplySupport(target.Id) && target.Lane == 1 - lane && target.Power == power + 1 && target.MaximumPower == maximum + 1 && target.Anchor, "Friendly move through Anchor; Boost both values; retain protection");
                check(!b.ApplySupport(target.Id) && b.FinishAbility(), "Single movement resolution");
                b = fresh(); play(b, PlayMode.Support, lane); target = b.Units.Find(u => u.Id == (lane == 0 ? 90 : 92)); power = target.Power;
                for (int slot = 0; slot < 10; slot++) if (b.At(true, 1 - lane, slot) == null) b.Units.Add(new UnitState { Id = 500 + slot, IsPlayer = true, Lane = 1 - lane, Slot = slot, Power = 1 });
                check(b.ApplySupport(target.Id) && target.Lane == lane && target.Power == power && b.FinishAbility(), "Full destination skips move and Boost");
            }
            var board = fresh(); play(board, PlayMode.Offense, 0); var enemy = board.Units.Find(u => u.Id == 1); enemy.Armor = 1; enemy.Ward = true;
            check(board.ResolveStrike(1, out int blocked, out _) && blocked == 0 && enemy.Ward, "Armor preserves Ward");
            var other = board.Units.Find(u => u.Id == 2); other.Power = 1;
            check(board.ResolveStrike(2, out _, out bool defeated) && defeated && board.Fallen.Contains(other), "Second hit defeat bookkeeping");
            Directory.CreateDirectory("QA"); File.WriteAllText("QA/peltast-rules.txt", "PASS: " + count + " Peltast assertions; " + DateTime.UtcNow.ToString("O"));
        }
    }
}
