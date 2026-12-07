#nullable disable // Ported from the Unity client. Field layout matches the authored assets.
using System;
using UnityEngine;
using Yggdrasil.Rules;

namespace Godwoven.Editor
{
    internal static class RomanVelitesChecks
    {
        internal static void Validate(CardDefinition velites)
        {
            CardRules rules = velites.CreateRules();
            foreach (int lane in new[] { 0, 1 })
            {
                BoardState board = Fresh(rules);
                AddUnit(board, "RO01", true, lane);
                UnitState enemy = AddUnit(board, "NO02", false, lane);
                Deploy(board, lane, PlayMode.Offense);
                UnitState striker = board.AbilitySource;
                Require(striker.Power == 3 && striker.MaximumPower == 3 && board.Energy == 3,
                    "Legionary grants one entry Boost after the two-Energy deployment");
                Require(board.ResolveStrike(enemy.Id, out int damage, out _) && damage == 2 &&
                    board.Phase == BattlePhase.SelfMoveChoice, "Boost scales the hit and actual damage offers retreat");
                Require(board.ChooseSelfMove(true, out bool moved) && moved && striker.Lane == 1 - lane &&
                    striker.Power == 3 && striker.MaximumPower == 3, "Retreat carries the Boost");

                board = Fresh(rules);
                UnitState legionary = AddUnit(board, "RO01", true, lane);
                legionary.Power = 2;
                UnitState hoplite = AddUnit(board, "GR01", true, lane, 1);
                UnitState distant = AddUnit(board, "RO01", true, 1 - lane);
                UnitState rival = AddUnit(board, "RO01", false, lane);
                UnitState silenced = AddUnit(board, "RO01", true, lane, 2);
                silenced.Silence(1);
                Deploy(board, lane, PlayMode.Support);
                Require(!board.CanTarget(hoplite) && !board.CanTarget(distant) && !board.CanTarget(rival) &&
                    !board.CanTarget(silenced), "Defense excludes the wrong card, lane, owner and silenced partners");
                Require(board.ApplySupport(legionary.Id) && legionary.Power == 3 && legionary.MaximumPower == 4,
                    "Defense boosts Legionary while preserving the wound");
                Require(board.AbilitySource.Power == 2, "Defense does not grant entry Boost");

                board = Fresh(rules);
                hoplite = AddUnit(board, "GR01", true, lane);
                distant = AddUnit(board, "RO01", true, 1 - lane);
                rival = AddUnit(board, "RO01", false, lane);
                silenced = AddUnit(board, "RO01", true, lane, 1);
                silenced.Silence(1);
                Deploy(board, lane, PlayMode.Support);
                Require(board.Phase == BattlePhase.Complete && hoplite.MaximumPower == 3 && distant.MaximumPower == 3 &&
                    rival.MaximumPower == 3 && silenced.MaximumPower == 3, "Ineligible allies leave Defense with no target");
            }

            BoardState blocked = Fresh(rules);
            AddUnit(blocked, "RO01", true, 0).Silence(1);
            UnitState warded = AddUnit(blocked, "NO02", false, 0);
            warded.Ward = true;
            Deploy(blocked, 0, PlayMode.Offense);
            Require(blocked.AbilitySource.Power == 2, "Silenced partner gives no entry Boost");
            Require(blocked.ResolveStrike(warded.Id, out int blockedDamage, out _) && blockedDamage == 0 &&
                !warded.Ward && blocked.Phase == BattlePhase.Complete, "Consuming Ward alone gives no retreat");

            BoardState skipped = Fresh(rules);
            AddUnit(skipped, "NO02", false, 0);
            Deploy(skipped, 0, PlayMode.Offense);
            Require(skipped.FinishAbility() && skipped.Phase == BattlePhase.Complete, "Skipping the strike gives no retreat");

            BoardState crowded = Fresh(rules);
            UnitState target = AddUnit(crowded, "NO02", false, 0);
            for (int slot = 0; slot < crowded.LaneCapacity; slot++) AddUnit(crowded, "GR01", true, 1, slot);
            Deploy(crowded, 0, PlayMode.Offense);
            Require(crowded.ResolveStrike(target.Id, out int solo, out _) && solo == 1 &&
                crowded.Phase == BattlePhase.Complete, "Solo hit deals one and a full lane offers no retreat");

            BoardState casualty = Fresh(rules);
            UnitState berserker = AddUnit(casualty, "NO01", false, 0);
            berserker.Power = 1;
            berserker.PassiveKind = CardPassiveKind.Berserker;
            Deploy(casualty, 0, PlayMode.Offense);
            UnitState doomed = casualty.AbilitySource;
            doomed.Power = 1;
            Require(casualty.ResolveStrike(berserker.Id, out _, out bool defeated) && defeated &&
                casualty.Phase == BattlePhase.DeathChoiceTargets, "Last Deed resolves before retreat is offered");
            Require(casualty.ChooseDeathTarget(doomed.Id) && casualty.Phase == BattlePhase.Complete &&
                !casualty.Units.Contains(doomed), "A fallen striker cannot retreat");

            Debug.Log("GODWOVEN: Roman Velites rules passed for both lanes, named Boost, blocked hits and conditional retreat.");
        }

        private static BoardState Fresh(CardRules rules)
        {
            var board = new BoardState(new[] { rules }, 2, 10, true);
            board.Units.Clear();
            return board;
        }

        private static UnitState AddUnit(BoardState board, string cardId, bool player, int lane, int slot = 0)
        {
            var unit = new UnitState
            {
                Id = 200 + board.Units.Count,
                CardId = cardId,
                Name = cardId,
                ClassTag = "Human",
                IsPlayer = player,
                Lane = lane,
                Slot = slot,
                Power = 3,
                MaximumPower = 3,
                PrintedPower = 3
            };
            board.Units.Add(unit);
            return unit;
        }

        private static void Deploy(BoardState board, int lane, PlayMode mode)
        {
            Require(board.SelectCard("RO02") && board.SelectMode(mode) && board.DeployInserted(lane, 0, out _),
                "Velites deploy through the normal rules path");
        }

        private static void Require(bool condition, string label)
        {
            if (!condition) throw new InvalidOperationException("Velites: " + label);
        }
    }
}
