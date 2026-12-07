#nullable disable
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using Yggdrasil.Rules;

namespace Yggdrasil.Rules.Tests
{
    static class CardAudit
    {
        static int nextId = 800;

        public static CardDefinition Load(string relative)
        {
            CardDefinition card = AssetDatabase.LoadAssetAtPath<CardDefinition>("Assets/Godwoven/Cards/" + relative);
            Assert.That(card, Is.Not.Null, relative);
            return card;
        }

        public static BoardState Open(bool rounds, params string[] paths)
        {
            nextId = 800;
            var rules = new List<CardRules>();
            foreach (string path in paths) rules.Add(Load(path).CreateRules());
            var board = new BoardState(rules, 2, 8, rounds);
            board.Units.Clear();
            board.Fallen.Clear();
            return board;
        }

        public static void Deck(BoardState board, params string[] paths)
        {
            foreach (string path in paths) board.PlayerDeck.Add(Load(path).CreateRules());
        }

        public static UnitState Unit(BoardState board, string cardId, bool player, int lane, int power,
            string classTag = "Human", string faction = "GREEK", int maximum = -1, int printed = -1, int slot = 0)
        {
            int max = maximum < 0 ? power : maximum;
            int print = printed < 0 ? max : printed;
            var unit = new UnitState
            {
                Id = nextId++, CardId = cardId, Name = cardId, IsPlayer = player, Lane = lane, Slot = slot,
                ClassTag = classTag, Faction = faction, Power = power, MaximumPower = max, PrintedPower = print
            };
            board.Units.Add(unit);
            return unit;
        }

        public static UnitState Grave(BoardState board, string cardId, bool player, string classTag, string faction, int printed)
        {
            var unit = new UnitState
            {
                Id = nextId++, CardId = cardId, Name = cardId, IsPlayer = player,
                ClassTag = classTag, Faction = faction, Power = 0, MaximumPower = printed, PrintedPower = printed
            };
            board.Fallen.Add(unit);
            return unit;
        }

        public static UnitState Play(BoardState board, string cardId, PlayMode mode, int lane)
        {
            CardInHandState hand = board.Hand.Find(card => card.CardId == cardId);
            Assert.That(hand, Is.Not.Null, cardId);
            int energy = board.Energy;
            Assert.That(board.SelectCard(cardId), Is.True, board.Message);
            Assert.That(board.SelectMode(mode), Is.True, board.Message);
            Assert.That(board.DeployInserted(lane, 0, out _), Is.True, board.Message);
            UnitState unit = board.AbilitySource;
            if (unit == null || unit.CardId != cardId)
                unit = board.Units.Find(candidate => candidate.CardId == cardId && candidate.IsPlayer && candidate.ClassTag != "Summon");
            Assert.That(unit, Is.Not.Null);
            Assert.That(unit.CardId, Is.EqualTo(cardId));
            Assert.That(unit.Lane, Is.EqualTo(lane));
            Assert.That(board.LastPlayedCost, Is.EqualTo(hand.Cost), cardId + " cost");
            bool resolved = board.Phase == BattlePhase.Ready || board.Phase == BattlePhase.Complete;
            int expected = resolved && !board.UsesRoundEnergy ? 10 : energy - hand.Cost;
            Assert.That(board.Energy, Is.EqualTo(expected), cardId + " energy");
            return unit;
        }

        public static void Hit(BoardState board, UnitState target, int damage)
        {
            Assert.That(board.ResolveStrike(target.Id, out int dealt, out _), Is.True, board.Phase + " " + board.Message);
            Assert.That(dealt, Is.EqualTo(damage));
        }

        public static void Aim(BoardState board, UnitState target)
        {
            Assert.That(board.ApplySupport(target.Id), Is.True, board.Phase + " " + board.Message);
        }

        public static void Finish(BoardState board)
        {
            Assert.That(board.FinishAbility(), Is.True, board.Phase + " " + board.Message);
        }

        public static void NextRound(BoardState board)
        {
            Assert.That(board.AdvanceRound(), Is.True, board.Phase + " " + board.Message);
        }

        public static void Retreat(BoardState board, UnitState unit, int fromLane)
        {
            Assert.That(board.Phase, Is.EqualTo(BattlePhase.SelfMoveChoice), board.Message);
            Assert.That(board.ChooseSelfMove(true, out bool moved), Is.True, board.Message);
            Assert.That(moved, Is.True);
            Assert.That(unit.Lane, Is.EqualTo(1 - fromLane));
        }

        public static int Gap(BoardState board, bool player, int lane)
        {
            for (int slot = 0; slot < board.LaneCapacity; slot++)
                if (board.At(player, lane, slot) == null) return slot;
            Assert.Fail("no empty space");
            return -1;
        }

        public static void Revive(BoardState board, UnitState fallen, int lane, int power, bool ward)
        {
            Assert.That(board.Resurrect(fallen.Id, lane, Gap(board, true, lane)), Is.True, board.Message);
            Assert.That(fallen.Power, Is.EqualTo(power));
            Assert.That(fallen.Ward, Is.EqualTo(ward));
            Assert.That(fallen.Lane, Is.EqualTo(lane));
            Assert.That(fallen.HasBeenResurrected, Is.True);
            Assert.That(board.Units.Contains(fallen), Is.True);
        }
    }
}
