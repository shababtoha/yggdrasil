#nullable disable // Ported from the Unity client. Field layout matches the authored assets.
using System;
using UnityEngine;
using Yggdrasil.Rules;

namespace Godwoven.Editor
{
    internal static class RomanLegionaryChecks
    {
        internal static void Validate(CardDefinition legionary)
        {
            Require(legionary.artwork != null, "Portrait is available");
            CardRules rules = legionary.CreateRules();
            foreach (int lane in new[] { 0, 1 })
            {
                foreach (string partner in new[] { "GR01", "RO05" })
                {
                    var board = Fresh(rules);
                    AddUnit(board, partner, lane, true);
                    AddUnit(board, partner, lane, true, 1);
                    UnitState target = AddUnit(board, "NO02", lane, false);
                    Deploy(board, lane, PlayMode.Offense);
                    UnitState striker = board.AbilitySource;
                    Require(striker.Power == 4 && striker.MaximumPower == 4, "Two matching partners grant one Boost");
                    Require(board.ResolveStrike(target.Id, out int damage, out _) && damage == 2, "Named partner increases damage");
                    Require(board.Energy == 3 && board.Hand.Count == 0, "Deployment consumes one card and two Energy");
                }

                var guarded = Fresh(rules);
                UnitState hoplite = AddUnit(guarded, "GR01", lane, true);
                Deploy(guarded, lane, PlayMode.Support);
                UnitState defender = guarded.AbilitySource;
                Require(!guarded.CanTarget(hoplite), "Testudo is Roman only");
                Require(defender.Power == 3 && guarded.ApplySupport(defender.Id) && defender.Armor == 1 && defender.Anchor,
                    "Defense grants the existing protection without Offense's Boost");
            }

            var disrupted = Fresh(rules);
            AddUnit(disrupted, "GR01", 1, true);
            AddUnit(disrupted, "GR01", 0, false);
            AddUnit(disrupted, "GR01", 0, true).Silence(1);
            AddUnit(disrupted, "RO05", 0, true, 1).ClassTag = "Summon";
            UnitState enemy = AddUnit(disrupted, "NO02", 0, false, 1);
            Deploy(disrupted, 0, PlayMode.Offense);
            Require(disrupted.AbilitySource.Power == 3, "Wrong lane, enemy, Summon and silenced partners grant no Boost");
            Require(disrupted.ResolveStrike(enemy.Id, out int baseline, out _) && baseline == 1, "Solo damage is one");

            var boosted = Fresh(rules);
            UnitState dummy = AddUnit(boosted, "NO02", 0, false);
            Deploy(boosted, 0, PlayMode.Offense);
            boosted.AbilitySource.MaximumPower += 4;
            boosted.AbilitySource.Power = 1;
            dummy.Armor = 1;
            Require(boosted.ResolveStrike(dummy.Id, out int capped, out _) && capped == 2,
                "Existing Boost survives wounds, caps bonus at two and respects Armor");

            var empty = Fresh(rules);
            AddUnit(empty, "GR01", 0, true);
            Deploy(empty, 0, PlayMode.Offense);
            Require(empty.Phase == BattlePhase.Complete && empty.Units.Exists(unit => unit.CardId == "RO01" && unit.Power == 4),
                "Empty opposing lane still allows the entry Boost");

            Debug.Log("GODWOVEN: Roman Legionary rules passed, including both lanes, both modes, partner exclusions and damage cap.");
        }

        private static BoardState Fresh(CardRules rules)
        {
            var board = new BoardState(new[] { rules }, 2, 10, true);
            board.Units.Clear();
            return board;
        }

        private static UnitState AddUnit(BoardState board, string cardId, int lane, bool player, int slot = 0)
        {
            var unit = new UnitState
            {
                Id = 200 + board.Units.Count, CardId = cardId, Name = cardId, ClassTag = "Human",
                Faction = cardId.StartsWith("RO") ? "ROMAN" : cardId.StartsWith("GR") ? "GREEK" : "NORSE",
                Lane = lane, Slot = slot, IsPlayer = player, Power = 6, MaximumPower = 6, PrintedPower = 6
            };
            board.Units.Add(unit);
            return unit;
        }

        private static void Deploy(BoardState board, int lane, PlayMode mode)
        {
            Require(board.SelectCard("RO01") && board.SelectMode(mode) && board.DeployInserted(lane, 0, out _),
                "Legionary deploys through the normal rules path");
        }

        private static void Require(bool condition, string label)
        {
            if (!condition) throw new InvalidOperationException("Legionary: " + label);
        }
    }
}
