#nullable disable // Ported from the Unity client. Field layout matches the authored assets.
using System;
using System.IO;
using UnityEditor;
using Yggdrasil.Rules;

namespace Godwoven.Editor
{
    public static class HopliteRulesChecks
    {
        public static void Validate()
        {
            int count = 0;
            Action<bool, string> check = (value, label) => { if (!value) throw new Exception("Hoplite: " + label); count++; };
            CardDefinition card = AssetDatabase.LoadAssetAtPath<CardDefinition>("Assets/Godwoven/Cards/Hoplite.asset");
            check(card != null && card.artwork != null, "Authored card and portrait exist");
            CardRules rules = card.CreateRules();
            check(rules.Id == "GR01" && rules.Cost == 2 && rules.Power == 3 && rules.ClassTag == "Human" && rules.Armor == 1, "Exact stats and Armor 1");
            Func<BoardState> fresh = () => new BoardState(new[] { rules }, 2, 10, true);
            Action<BoardState, PlayMode, int> play = (b, mode, lane) =>
                check(b.SelectCard("GR01") && b.SelectMode(mode) && b.DeployInserted(lane, 0, out _), "Deploy in chosen lane/mode");

            foreach (int lane in new[] { 0, 1 })
            {
                BoardState b = fresh(); play(b, PlayMode.Offense, lane);
                check(b.Energy == 3 && b.Hand.Count == 0, "Pay once without practice refill");
                int enemy = lane == 0 ? 1 : 3;
                int other = lane == 0 ? 3 : 1;
                int oldPower = b.Units.Find(u => u.Id == other).Power;
                UnitState hopliteBody = b.Units.Find(u => u.CardId == "GR01");
                check(hopliteBody.Armor == 1, "Printed Armor 1");
                check(b.ResolveStrike(other, out int damage, out bool defeated) && damage == 1 && !defeated, "One Physical hit in either lane");
                check(b.Units.Find(u => u.Id == other).Power == oldPower - 1 && !b.ResolveStrike(enemy, out _, out _), "No repeat hit");
                b = fresh(); b.Units.RemoveAll(u => !u.IsPlayer); play(b, PlayMode.Offense, lane);
                check(b.Phase == BattlePhase.Complete && b.Energy == 3, "Empty enemy lane automatically completes optional attack");
                b = fresh(); play(b, PlayMode.Offense, lane);
                check(!b.AdvanceRound() && b.FinishAbility() && b.Energy == 3, "No mid-ability round advance; optional skip still pays");
            }

            var mandatoryChain = new BoardState();
            mandatoryChain.SelectZeus(); mandatoryChain.DeployInserted(0, 0, out _); mandatoryChain.ResolveStrike(1, out _, out _);
            check(mandatoryChain.Phase == BattlePhase.SecondaryTarget && !mandatoryChain.CanFinishAbility &&
                !mandatoryChain.FinishAbility(), "Optional skip cannot bypass a mandatory legacy chain");
            BoardState board = fresh(); play(board, PlayMode.Support, 0);
            UnitState hoplite = board.Units.Find(u => u.CardId == "GR01");
            UnitState guard = board.Units.Find(u => u.Id == 90);
            check(board.CanTarget(hoplite) && board.CanTarget(guard), "Self and other Human eligible");
            guard.Faction = "NORSE"; check(board.CanTarget(guard), "Allied Norse Human eligible");
            foreach (string tag in new[] { "Hero", "God", "Summon" })
            { guard.ClassTag = tag; check(!board.CanTarget(guard), "Reject class " + tag); }
            guard.ClassTag = "Human";
            check(!board.CanTarget(board.Units.Find(u => u.Id == 92)), "Defense local to source lane");
            check(board.ApplySupport(guard.Id) && guard.Protection.Armor == 1 && !guard.Anchor, "Armor 1 without Anchor");
            check(!board.ApplySupport(hoplite.Id) && board.FinishAbility(), "One target maximum");
            guard.Ward = true;
            check(guard.ApplyDamage(1, DamageType.Physical) == 0 && guard.Ward, "Zero after Armor preserves Ward");
            check(guard.ApplyDamage(2, DamageType.Physical) == 0 && !guard.Ward, "Positive damage consumes Ward");
            check(guard.ApplyDamage(1, DamageType.Arcane) == 1, "Armor does not stop Arcane");
            check(board.TryMoveUnit(guard.Id, 1, true) && guard.Lane == 1 && !guard.Anchor, "Enemy movement is allowed");
            check(board.TryMoveUnit(guard.Id, 0, false) && guard.Lane == 0, "Owner movement is allowed");
            check(board.ApplyDamage(hoplite.Id, 99, DamageType.Arcane, out _, out _) && guard.Protection.Armor == 1, "Grant survives source defeat");
            check(board.AdvanceRound() && board.Round == 2 && board.Energy == 7 && guard.Protection.Armor == 1, "Survives first cleanup");
            guard.Silence(3); check(guard.Armor == 0, "Silence suppresses timed grants");
            guard.Cleanse(); check(guard.Armor == 1, "Cleanse restores unexpired grants");
            guard.Silence(3); check(board.AdvanceRound() && board.Round == 3, "Second cleanup executes");
            guard.Cleanse(); check(guard.Armor == 0, "Expired effects do not return after Cleanse");

            guard.Protection.Add(1, true, 5); guard.Protection.Add(1, true, 6);
            guard.Protection.Add(2, false, 4);
            check(guard.Armor == 2, "Highest Armor, never additive");
            guard.EndRound(4); check(guard.Armor == 1 && guard.Anchor, "Weaker longer grant survives stronger expiry");
            guard.EndRound(5); check(guard.Anchor, "Identical grant extends expiry");
            guard.EndRound(6); check(!guard.Anchor && guard.Armor == 0, "Extended grant eventually expires");
            guard.PhysicalImmune = true; guard.Ward = true;
            check(guard.ApplyDamage(3, DamageType.Physical) == 0 && guard.Ward, "Physical immunity precedes Ward");
            guard.Silence(7); check(guard.ApplyDamage(1, DamageType.Physical) == 0 && !guard.Ward, "Silence suppresses immunity but not Ward");
            guard.Protection.Add(1, true, 8);
            new ResurrectionCardAbility("Fixture", 3).Resolve(board, guard, 0);
            check(!guard.IsSilenced && !guard.Anchor && guard.Armor == 0 && guard.HasBeenResurrected, "Revival clears grants and Silence");

            board = fresh(); board.Units.Clear();
            for (int i = 0; i < 9; i++) board.Units.Add(new UnitState { Id = i, IsPlayer = true, Lane = 0, Slot = i, Power = 1 });
            play(board, PlayMode.Support, 0); check(board.Units.Count == 10, "Tenth unit fits");
            check(board.FinishAbility(), "Zero defense targets allowed");
            board = fresh(); board.Units.Clear();
            for (int i = 0; i < 10; i++) board.Units.Add(new UnitState { Id = i, IsPlayer = true, Lane = 0, Slot = i, Power = 1 });
            board.SelectCard("GR01"); board.SelectMode(PlayMode.Offense);
            check(!board.DeployInserted(0, 0, out _) && board.Energy == 5 && board.Hand.Count == 1, "Full lane rejection is atomic");
            board = fresh(); play(board, PlayMode.Offense, 0); board.FinishAbility();
            while (board.Round < 10) check(board.AdvanceRound(), "Advance practice round");
            check(board.AdvanceRound() && board.PracticeEnded && board.Round == 10 && !board.AdvanceRound(), "Round ten resolves without round eleven");
            board.Reset(); check(board.Round == 1 && board.Energy == 5 && board.Hand.Count == 1, "Reset restores round and hand");
            Directory.CreateDirectory("QA");
            File.WriteAllText("QA/hoplite-rules.txt", "PASS: " + count + " Hoplite assertions; " + DateTime.UtcNow.ToString("O"));
        }
    }
}
