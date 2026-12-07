#nullable disable // Ported from the Unity client. Field layout matches the authored assets.
using System;
using System.IO;
using UnityEditor;
using Yggdrasil.Rules;

namespace Godwoven.Editor
{
    public static class GreekArcherRulesChecks
    {
        public static void Validate()
        {
            int count = 0;
            Action<bool, string> check = (v, s) => { if (!v) throw new Exception("Archer: " + s); count++; };
            var asset = AssetDatabase.LoadAssetAtPath<CardDefinition>("Assets/Godwoven/Cards/GreekArcher.asset");
            check(asset != null && asset.artwork != null, "Asset and art"); CardRules rules = asset.CreateRules();
            check(rules.Id == "GR03" && rules.Cost == 3 && rules.Power == 3 && rules.ClassTag == "Human", "v0 stats");
            Func<BoardState> fresh = () => new BoardState(new[] { rules }, 2, 10, true);
            Action<BoardState, PlayMode, int> play = (b, m, lane) => check(b.SelectCard("GR03") && b.SelectMode(m) && b.DeployInserted(lane, 0, out _), "Deploy");
            foreach (int lane in new[] { 0, 1 })
            {
                var b = fresh(); play(b, PlayMode.Offense, lane); int id = lane == 0 ? 1 : 3;
                check(b.ResolveStrike(id, out int damage, out _) && damage == 2 && b.Energy == 2, "Aimed shot");
                check(!b.ChooseSelfMove(true, out _) && !b.ResolveStrike(id, out _, out _), "No Offense retreat or repeated hit");
                b = fresh(); play(b, PlayMode.Support, lane); var source = b.Units.Find(u => u.CardId == "GR03");
                check(!b.ChooseSelfMove(true, out _) && !b.AdvanceRound(), "Cannot retreat or advance before shot");
                check(!b.ResolveStrike(lane == 0 ? 3 : 1, out _, out _), "Only original lane target");
                check(b.ResolveStrike(id, out damage, out _) && damage == 1 && b.Phase == BattlePhase.SelfMoveChoice, "Shot then choice");
                check(!b.AdvanceRound() && !b.FinishAbility() && !b.ResolveStrike(id, out _, out _), "Choice blocks round advance and extra shots");
                source.Protection.Add(1, true, 2);
                check(b.ChooseSelfMove(true, out bool moved) && moved && source.Lane == 1 - lane && source.Power == 3 && source.Anchor, "Friendly Anchor allows retreat without Boost");
                check(!b.ChooseSelfMove(true, out _), "No repeated retreat");
                b = fresh(); play(b, PlayMode.Support, lane); source = b.Units.Find(u => u.CardId == "GR03");
                check(b.FinishAbility() && b.Phase == BattlePhase.SelfMoveChoice, "Skip shot retains choice");
                check(b.ChooseSelfMove(false, out moved) && !moved && source.Lane == lane && b.Energy == 2, "Explicit stay");
                b = fresh(); b.Units.RemoveAll(u => !u.IsPlayer); play(b, PlayMode.Support, lane);
                check(b.Phase == BattlePhase.SelfMoveChoice && b.ChooseSelfMove(true, out moved) && moved, "Empty enemy lane still retreats");
                b = fresh(); play(b, PlayMode.Support, lane); var target = b.Units.Find(u => u.Id == id); target.Armor = 1; target.Ward = true;
                check(b.ResolveStrike(id, out damage, out _) && damage == 0 && target.Ward && b.ChooseSelfMove(true, out moved) && moved, "Mitigation does not stop retreat");
                b = fresh(); play(b, PlayMode.Support, lane); source = b.Units.Find(u => u.CardId == "GR03"); b.FinishAbility();
                for (int slot = 0; slot < 10; slot++) if (b.At(true, 1 - lane, slot) == null) b.Units.Add(new UnitState { Id = 500 + slot, IsPlayer = true, Lane = 1 - lane, Slot = slot, Power = 1 });
                check(b.ChooseSelfMove(true, out moved) && !moved && source.Lane == lane && b.Energy == 2 && b.Phase != BattlePhase.SelfMoveChoice, "Full destination completes without refund");
            }
            var board = fresh(); play(board, PlayMode.Support, 0); board.FinishAbility(); board.Reset();
            check(board.Phase == BattlePhase.Ready && board.Energy == 5 && board.PendingSelfMoveUnit == null, "Reset clears pending choice");
            Directory.CreateDirectory("QA"); File.WriteAllText("QA/archer-rules.txt", "PASS: " + count + " Greek Archer assertions; " + DateTime.UtcNow.ToString("O"));
        }
    }
}
