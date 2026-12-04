#nullable disable // Ported from the Unity client. Field layout matches the authored assets.
using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Yggdrasil.Rules;

namespace Yggdrasil.Rules.Tests
{
    [TestFixture]
    public class MatchFlowTests
    {
        [Test]
        public void CoinTossUsesOneUnbiasedDrawAndRepeatsForTheSameSeed()
        {
            var left = new Random(99);
            var right = new Random(99);
            bool toss = CoinToss.PlayerOpens(left);
            bool raw = right.Next(2) == 0;
            Assert.That(toss, Is.EqualTo(raw));
            Assert.That(left.Next(), Is.EqualTo(right.Next()), "The toss must consume exactly one draw.");

            var again = new Random(99);
            Assert.That(CoinToss.PlayerOpens(again), Is.EqualTo(toss));

            var mixed = new Random(1);
            bool first = CoinToss.PlayerOpens(mixed);
            bool differs = false;
            for (int i = 0; i < 40 && !differs; i++) differs = CoinToss.PlayerOpens(mixed) != first;
            Assert.That(differs, Is.True);
        }

        [Test]
        public void SeededCoinTossStaysNearOneHalf()
        {
            var random = new Random(20261129);
            const int samples = 20000;
            int player = 0;
            for (int i = 0; i < samples; i++)
                if (CoinToss.PlayerOpens(random)) player++;
            Assert.That(player, Is.InRange(9600, 10400));
            int opponent = samples - player;
            Assert.That(opponent, Is.InRange(9600, 10400));
        }

        [Test]
        public void TossWinnerOpensEveryRoundForEitherSeat()
        {
            var opponent = Match(false);
            Assert.That(opponent.AssignOpeningSeat(false), Is.True);
            Assert.That(opponent.ReleaseOpening(new Random(1)), Is.True);
            Assert.That(opponent.OpponentResponsePending, Is.True);
            Assert.That(opponent.SelectCard("A"), Is.False);
            Assert.That(opponent.BeginOpponentTurn(), Is.True);
            Assert.That(opponent.SelectCard("A") && opponent.SelectMode(PlayMode.Support), Is.True);
            Assert.That(opponent.DeployInserted(0, 0, out _), Is.True);
            Assert.That(opponent.ActingPlayer, Is.True);
            Assert.That(opponent.OpponentResponsePending, Is.False);
            Assert.That(BattlePlayRouter.TryPlay(opponent, "B", BattleRow.PlayerDefense, 0, out string error), Is.True, error);
            Assert.That(opponent.BothSidesHaveActed, Is.True);
            Assert.That(opponent.AdvanceRound(), Is.True);
            Assert.That(opponent.Round, Is.EqualTo(2));
            Assert.That(opponent.PlayerHasActedThisRound, Is.False);
            Assert.That(opponent.OpponentResponsePending, Is.True);

            var player = Match(true);
            Assert.That(player.AssignOpeningSeat(true), Is.True);
            Assert.That(player.ReleaseOpening(new Random(1)), Is.True);
            Assert.That(player.OpponentResponsePending, Is.False);
            Assert.That(player.ActingPlayer, Is.True);
            Assert.That(BattlePlayRouter.TryPlay(player, "A", BattleRow.PlayerDefense, 0, out error), Is.True, error);
            Assert.That(player.OpponentResponsePending, Is.True);
            Assert.That(player.Round, Is.EqualTo(1));
        }

        [Test]
        public void MulliganSwapsAtMostFourAndReturnsThemToTheDeck()
        {
            BoardState state = Dealt(20);
            Assert.That(state.Hand.Count, Is.EqualTo(10));
            Assert.That(state.PlayerDeck.Count, Is.EqualTo(10));
            Assert.That(state.OpponentDeck.Count, Is.EqualTo(10));
            var handBefore = state.Hand.Select(card => card.CardId).ToList();
            var deckBefore = state.PlayerDeck.Select(card => card.Id).ToList();
            Assert.That(state.BeginOpening(), Is.True);
            var five = handBefore.Take(5).ToList();
            Assert.That(state.Mulligan(true, five, new Random(3)), Is.False);
            CollectionAssert.AreEqual(handBefore, state.Hand.Select(card => card.CardId).ToList());
            CollectionAssert.AreEqual(deckBefore, state.PlayerDeck.Select(card => card.Id).ToList());

            Assert.That(state.Mulligan(true, new[] { "missing" }, new Random(3)), Is.False);
            Assert.That(state.Mulligan(true, new[] { handBefore[0], handBefore[0] }, new Random(3)), Is.False);

            var swapped = handBefore.Take(4).ToList();
            var random = new Random(11);
            Assert.That(state.Mulligan(true, swapped, random), Is.True);
            Assert.That(state.Mulligan(true, Array.Empty<string>(), random), Is.False);
            Assert.That(state.Hand.Count, Is.EqualTo(10));
            Assert.That(state.PlayerDeck.Count, Is.EqualTo(10));
            foreach (string id in swapped)
            {
                Assert.That(state.Hand.Exists(card => card.CardId == id), Is.False, id);
                Assert.That(state.PlayerDeck.Exists(card => card.Id == id), Is.True, id);
            }
            foreach (string id in deckBefore)
                Assert.That(state.Hand.Exists(card => card.CardId == id) || state.PlayerDeck.Exists(card => card.Id == id), Is.True);
            int replacements = state.Hand.Count(card => deckBefore.Contains(card.CardId));
            Assert.That(replacements, Is.EqualTo(4));
            Assert.That(state.OpponentHand.Count, Is.EqualTo(10));
        }

        [Test]
        public void SwappedCardIsNotItsOwnReplacement()
        {
            BoardState state = Dealt(12);
            Assert.That(state.BeginOpening(), Is.True);
            var deckBefore = state.PlayerDeck.Select(card => card.Id).ToList();
            var swapped = state.Hand.Select(card => card.CardId).Take(deckBefore.Count).ToList();
            Assert.That(state.Mulligan(true, swapped, new Random(5)), Is.True);
            CollectionAssert.AreEquivalent(deckBefore, state.Hand.Select(card => card.CardId).Where(deckBefore.Contains).ToList());
            foreach (string id in swapped)
                Assert.That(state.PlayerDeck.Exists(card => card.Id == id), Is.True);
        }

        [Test]
        public void OpponentMulliganReplacesUnaffordableCards()
        {
            var hand = new List<CardInHandState>();
            BoardState probe = Dealt(12);
            foreach (CardInHandState card in probe.OpponentHand) hand.Add(card);
            var chosen = OpeningMulligan.Choose(hand, 2);
            Assert.That(chosen.Count, Is.EqualTo(2));
            Assert.That(chosen.All(id => hand.Find(card => card.CardId == id).Cost > OpeningMulligan.OpeningEnergy), Is.True);

            var cheap = new List<CardInHandState> { Card("C1", 1), Card("C2", 5) };
            Assert.That(OpeningMulligan.Choose(cheap, 4), Is.Empty);
            Assert.That(OpeningMulligan.Choose(hand, 0), Is.Empty);

            Assert.That(probe.BeginOpening(), Is.True);
            Assert.That(probe.Mulligan(true, Array.Empty<string>(), new Random(2)), Is.True);
            var expected = OpeningMulligan.Choose(probe.OpponentHand, probe.OpponentDeck.Count);
            Assert.That(expected.Count, Is.GreaterThan(0));
            Assert.That(probe.ReleaseOpening(new Random(8)), Is.True);
            Assert.That(probe.OpeningResolved, Is.True);
            Assert.That(probe.OpponentHand.Count, Is.EqualTo(10));
            foreach (string id in expected)
            {
                Assert.That(probe.OpponentHand.Exists(card => card.CardId == id), Is.False);
                Assert.That(probe.OpponentDeck.Exists(card => card.Id == id), Is.True);
            }
        }

        [Test]
        public void GraveyardTracksEachSidesDestroyedCards()
        {
            var state = new BoardState(new[] { Ready("A", 1) }, 2, 4, true, true);
            var enemy = Unit(50, false, "EN", "RAIDER", 2);
            var ally = Unit(51, true, "ALLY", "ALLY", 1);
            ally.ClassTag = "Summon";
            state.Units.Add(enemy);
            state.Units.Add(ally);
            Assert.That(state.ApplyDamage(50, 2, DamageType.Physical, out _, out bool enemyDown), Is.True);
            Assert.That(enemyDown, Is.True);
            Assert.That(state.ApplyDamage(51, 1, DamageType.Physical, out _, out bool allyDown), Is.True);
            Assert.That(allyDown, Is.True);
            Assert.That(state.OpponentGraveyard.ConvertAll(unit => unit.CardId), Is.EqualTo(new List<string> { "EN" }));
            Assert.That(state.PlayerGraveyard.ConvertAll(unit => unit.CardId), Is.EqualTo(new List<string> { "ALLY" }));
            Assert.That(state.Fallen.Contains(ally), Is.False);
            Assert.That(state.Fallen.Contains(enemy), Is.True);

            var snap = BattleProjection.From(state, new CheckpointGlory(), new BattleLog(), "Wanderer", "Ingrid", null, null);
            Assert.That(snap.OpponentGraveyard.ConvertAll(card => card.CardId), Is.EqualTo(new List<string> { "EN" }));
            Assert.That(snap.PlayerGraveyard[0].Name, Is.EqualTo("ALLY"));
            Assert.That(CardInspect.CanInspect(false, false, true), Is.True);
            Assert.That(CardInspect.CanInspect(false, false), Is.False);

            state.Reset();
            Assert.That(state.PlayerGraveyard, Is.Empty);
            Assert.That(state.OpponentGraveyard, Is.Empty);
        }

        [Test]
        public void ResurrectionLeavesTheGraveyard()
        {
            var revive = new CardRules("REV", "REVIVE", "GREEK", "Hero", 1, 3,
                new ResurrectionCardAbility("Return", 2, false),
                new ProtectionCardAbility("Guard", CardTargetScope.SourceLaneAllies, true, 0));
            var state = new BoardState(new[] { revive }, 2, 4, true, true);
            var ally = Unit(70, true, "ALLY", "HOPLITE", 1);
            ally.PrintedPower = 4;
            ally.MaximumPower = 4;
            state.Units.Add(ally);
            Assert.That(state.ApplyDamage(70, 5, DamageType.Physical, out _, out bool dead), Is.True);
            Assert.That(dead, Is.True);
            Assert.That(state.PlayerGraveyard.Contains(ally), Is.True);
            Assert.That(state.SelectCard("REV") && state.SelectMode(PlayMode.Offense), Is.True);
            Assert.That(state.DeployInserted(1, 0, out _), Is.True);
            Assert.That(state.Phase, Is.EqualTo(BattlePhase.ResurrectionTarget));
            Assert.That(state.Resurrect(70, 0, 0), Is.True);
            Assert.That(state.PlayerGraveyard.Contains(ally), Is.False);
            Assert.That(state.Units.Contains(ally), Is.True);
        }

        [Test]
        public void MatchResultNamesTheGloryLeaderOrADraw()
        {
            BoardState player = Finished(true);
            Assert.That(player.PracticeEnded, Is.True);
            Assert.That(player.PlayerGlory, Is.EqualTo(2));
            Assert.That(player.OpponentGlory, Is.EqualTo(0));
            Assert.That(player.Outcome, Is.EqualTo(MatchOutcome.Player));
            Assert.That(MatchResult.Headline(player.Outcome, "Ingrid"), Is.EqualTo("You win"));
            var snap = BattleProjection.From(player, new CheckpointGlory(), new BattleLog(), "Wanderer", "Ingrid", null, null);
            Assert.That(snap.MatchEnded, Is.True);
            Assert.That(snap.ResultHeadline, Is.EqualTo("You win"));
            Assert.That(snap.PlayerGlory, Is.EqualTo(2));

            BoardState opponent = Finished(false);
            Assert.That(opponent.Outcome, Is.EqualTo(MatchOutcome.Opponent));
            Assert.That(MatchResult.Headline(opponent.Outcome, "Ingrid"), Is.EqualTo("Ingrid wins"));
            Assert.That(opponent.OpponentGlory, Is.EqualTo(2));

            BoardState draw = Finished(null);
            Assert.That(draw.PlayerGlory, Is.EqualTo(0));
            Assert.That(draw.OpponentGlory, Is.EqualTo(0));
            Assert.That(draw.Outcome, Is.EqualTo(MatchOutcome.Draw));
            Assert.That(MatchResult.Headline(draw.Outcome, "Ingrid"), Is.EqualTo("Draw"));

            BoardState early = Match(true);
            early.PracticeRoundLimit = 3;
            early.Units.Add(Unit(1, true, "LEAD", "LEAD", 4));
            for (int round = 0; round < 3; round++) CloseRound(early);
            Assert.That(early.PracticeEnded, Is.True);
            Assert.That(early.PlayerGlory, Is.EqualTo(0));
            Assert.That(early.Outcome, Is.EqualTo(MatchOutcome.Draw));
        }

        static BoardState Match(bool assign)
        {
            var state = new BoardState(new[] { Ready("A", 1), Ready("B", 1) }, 2, 4, true, true);
            if (!assign) return state;
            return state;
        }

        static BoardState Dealt(int count)
        {
            var pool = new List<CardRules>();
            for (int i = 0; i < count; i++)
                pool.Add(Ready("C" + i.ToString("00"), i < 4 ? 9 : 1));
            return new BoardState(pool, 2, 4, true, true, null, 10, 7);
        }

        static BoardState Finished(bool? playerLeads)
        {
            var state = new BoardState(new[] { Ready("A", 1) }, 2, 4, true, true);
            state.PracticeRoundLimit = 4;
            if (playerLeads == true)
            {
                state.Units.Add(Unit(1, true, "P0", "P0", 4));
                state.Units.Add(Unit(2, true, "P1", "P1", 4));
                state.Units[1].Lane = 1;
            }
            else if (playerLeads == false)
            {
                state.Units.Add(Unit(1, false, "O0", "O0", 4));
                state.Units.Add(Unit(2, false, "O1", "O1", 4));
                state.Units[1].Lane = 1;
            }
            for (int round = 0; round < 4; round++) CloseRound(state);
            return state;
        }

        static void CloseRound(BoardState state)
        {
            Assert.That(state.PassAction(), Is.True);
            Assert.That(state.BeginOpponentTurn(), Is.True);
            Assert.That(state.PassOpponentTurn(), Is.True);
            Assert.That(state.AdvanceRound(), Is.True);
        }

        static CardInHandState Card(string id, int cost)
        {
            return new BoardState(new[] { Ready(id, cost) }, 2, 4, true, true).Hand[0];
        }

        static UnitState Unit(int id, bool player, string cardId, string name, int power)
        {
            return new UnitState
            {
                Id = id,
                IsPlayer = player,
                Lane = 0,
                Slot = 0,
                Power = power,
                MaximumPower = power,
                PrintedPower = power,
                CardId = cardId,
                Name = name,
                ClassTag = "Human",
                Faction = "GREEK"
            };
        }

        static CardRules Ready(string id, int cost)
        {
            return new CardRules(id, id, "GREEK", "Human", cost, 2,
                new DamageCardAbility("Strike", CardTargetScope.SourceLaneEnemies, DamageType.Physical, 1, 0, 1, false, 0, 0, 0),
                new ProtectionCardAbility("Guard", CardTargetScope.SourceLaneAllies, true, 0));
        }
    }
}
