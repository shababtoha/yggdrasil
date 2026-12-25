using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Yggdrasil.Rules.Mythic;

namespace Yggdrasil.Rules.Tests.Mythic
{
    [TestFixture]
    public class MythicMatchFlowTests
    {
        static MythicMatch NewMatch(int seed = 3, int? first = 0) =>
            new MythicMatch(MythicDecks.Match(MythicCatalog.Greek, MythicCatalog.Roman, seed, first));

        [Test]
        public void SetupDealsFiveWithTwoCheapCardsAndFiveEnergy()
        {
            for (int seed = 0; seed < 200; seed++)
            {
                MythicMatch m = NewMatch(seed);
                for (int s = 0; s < 2; s++)
                {
                    Assert.That(m.Seats[s].Hand.Count, Is.EqualTo(5));
                    Assert.That(m.Seats[s].Hand.Count(c => c.Card.Cost <= 3), Is.GreaterThanOrEqualTo(2), "seed " + seed);
                    Assert.That(m.Seats[s].Energy, Is.EqualTo(5));
                    Assert.That(m.Seats[s].Patrons.All(p => p != null && MythicCatalog.Get(p).IsGod), Is.True);
                    Assert.That(m.Seats[s].PantheonCount, Is.EqualTo(2), "The starter deck holds two Gods besides the patrons.");
                    Assert.That(m.Seats[s].Hand.Concat(m.Seats[s].Deck).Count(), Is.EqualTo(13), "The starter draw pile: 10 Humans and 3 Heroes.");
                }
                Assert.That(m.Round, Is.EqualTo(1));
                Assert.That(m.ActiveSeat, Is.EqualTo(0));
            }
        }

        [Test]
        public void OpeningHandGuaranteeHoldsEvenForAnExpensiveDeck()
        {
            var setup = MythicDecks.Match(MythicCatalog.Greek, MythicCatalog.Norse, 5, 0);
            setup.DeckRules = MythicDeckRules.Unlimited;
            setup.Seats[0].Deck = new List<string> { "GR10", "GR09", "GR11", "GR12", "GR13", "GR08", "GR08", "GR01", "GR02" };
            for (int seed = 0; seed < 100; seed++)
            {
                setup.Seed = seed;
                var m = new MythicMatch(setup);
                Assert.That(m.Seats[0].Hand.Count(c => c.Card.Cost <= 3), Is.GreaterThanOrEqualTo(2));
            }
        }

        [Test]
        public void CoinTossIsSeededAndFair()
        {
            int zero = 0;
            for (int seed = 0; seed < 400; seed++)
            {
                MythicMatch a = NewMatch(seed, null), b = NewMatch(seed, null);
                Assert.That(a.Opener, Is.EqualTo(b.Opener));
                if (a.Opener == 0) zero++;
            }
            Assert.That(zero, Is.InRange(160, 240));
        }

        [Test]
        public void SetupValidationRejectsBadDecks()
        {
            var setup = MythicDecks.Match(MythicCatalog.Greek, MythicCatalog.Norse, 1);
            Assert.That(MythicMatch.Validate(setup), Is.Null);
            setup.Seats[0].Gods = new List<string> { "GR15", "GR15" };
            Assert.That(MythicMatch.Validate(setup), Is.Not.Null);
            setup.Seats[0].Gods = new List<string> { "GR15", "GR01" };
            Assert.That(MythicMatch.Validate(setup), Is.Not.Null);
            setup.Seats[0].Gods = new List<string> { "GR15", "GR17" };
            setup.Seats[0].Deck.Add("GR15");
            Assert.That(MythicMatch.Validate(setup), Is.Not.Null, "Gods can't be in the mortal deck.");
            setup.Seats[0].Deck = MythicDecks.StarterDeck(MythicCatalog.Greek);
            setup.Seats[0].Deck.Add("GR10");
            Assert.That(MythicMatch.Validate(setup), Is.Not.Null, "One copy of a Hero.");
            setup.Seats[0].Deck = new List<string> { "GR01", "GR02" };
            Assert.That(MythicMatch.Validate(setup), Is.Not.Null, "Deck too small.");
            Assert.Throws<ArgumentException>(() => new MythicMatch(setup));
        }

        [Test]
        public void PlayersAlternateOneCardAtATimeUpToTwoEach()
        {
            MythicMatch m = NewMatch();
            PlayCheapest(m, 0);
            Assert.That(m.ActiveSeat, Is.EqualTo(1));
            PlayCheapest(m, 1);
            Assert.That(m.ActiveSeat, Is.EqualTo(0));
            PlayCheapest(m, 0);
            Assert.That(m.ActiveSeat, Is.EqualTo(1));
            Assert.That(m.Seats[0].Done, Is.True);
            Assert.That(m.LegalPlays(0), Is.Empty);
            int round = m.Round;
            PlayCheapest(m, 1);
            Assert.That(m.Round, Is.EqualTo(round + 1), "Both seats played two cards, so the round ends.");
        }

        [Test]
        public void PassEndsYourRoundAndTheOtherSeatKeepsPlaying()
        {
            MythicMatch m = NewMatch();
            Assert.That(m.Pass(1).Ok, Is.False, "Not seat 1's turn.");
            Assert.That(m.Pass(0).Ok, Is.True);
            Assert.That(m.ActiveSeat, Is.EqualTo(1));
            Assert.That(m.Play(0, m.Seats[0].Hand[0].InstanceId, 0, PlayStance.Offense).Ok, Is.False);
            PlayCheapest(m, 1);
            Assert.That(m.ActiveSeat, Is.EqualTo(1), "Seat 0 passed, so seat 1 keeps the turn.");
            Assert.That(m.Round, Is.EqualTo(1));
            Assert.That(m.Pass(1).Ok, Is.True);
            Assert.That(m.Round, Is.EqualTo(2));
        }

        [Test]
        public void EnergyIsFivePerRoundAndSavesAtMostTwo()
        {
            MythicMatch m = NewMatch();
            m.Pass(0); m.Pass(1);
            Assert.That(m.Seats[0].Energy, Is.EqualTo(7), "5 unspent, 2 saved");
            m.Pass(m.ActiveSeat); m.Pass(m.ActiveSeat);
            Assert.That(m.Seats[0].Energy, Is.EqualTo(7));
            Assert.That(m.Seats[1].Energy, Is.EqualTo(7));
            var gained = m.Events.Where(e => e.Kind == MythicEventKind.EnergyGained && e.Seat == 0).Select(e => e.After).ToList();
            Assert.That(gained, Is.EqualTo(new[] { 5, 7, 7 }));
        }

        [Test]
        public void ExpensiveCardsNeedSavedEnergy()
        {
            var setup = MythicDecks.Match(MythicCatalog.Norse, MythicCatalog.Greek, 2, 0);
            var m = new MythicMatch(setup);
            MythicHandCard thor = m.GiveCardForTest(0, "NO16");
            Assert.That(m.CanPlay(0, thor.InstanceId, 0), Is.False);
            StringAssert.Contains("costs 7", m.WhyCannotPlay(0, thor.InstanceId, 0));
            m.Pass(0); m.Pass(1);
            Assert.That(m.Seats[0].Energy, Is.EqualTo(7));
            int seat0Turn = m.ActiveSeat == 0 ? 0 : 1;
            if (seat0Turn == 1) m.Pass(1);
            Assert.That(m.CanPlay(0, thor.InstanceId, 1), Is.True);
            Assert.That(m.Play(0, thor.InstanceId, 1, PlayStance.Defense).Ok, Is.True);
            Assert.That(m.Seats[0].Energy, Is.EqualTo(0));
            Assert.That(m.Seats[0].Hand.Any(g => g.CardId == "NO16"), Is.False);
        }

        [Test]
        public void DrawOnePerRoundFromRoundTwo()
        {
            MythicMatch m = NewMatch();
            Assert.That(m.Seats[0].Hand.Count, Is.EqualTo(5));
            m.Pass(0); m.Pass(1);
            Assert.That(m.Seats[0].Hand.Count, Is.EqualTo(6));
            Assert.That(m.Seats[1].Hand.Count, Is.EqualTo(6));
            Assert.That(m.Events.Count(e => e.Kind == MythicEventKind.CardDrawn && e.Round == 2), Is.EqualTo(2));
            Assert.That(m.Events.Where(e => e.Kind == MythicEventKind.CardDrawn).All(e => e.VisibleTo == e.Seat), Is.True, "Draws are private.");
        }

        [Test]
        public void MoreLanesWinsTheRound()
        {
            var a = new Arena();
            a.Ally("GR01", 0); a.Ally("GR01", 1);
            a.Enemy("NO02", 0); a.Enemy("NO16", 1); // 3+3 vs 2+5: lane0 3>2, lane1 3<5; Thor's Mjolnir passive then hits a Hoplite for 1
            a.NextRound();
            RoundRecord r = a.M.Rounds.Last();
            Assert.That(r.LaneWinners, Is.EqualTo(new[] { 0, 1 }));
            Assert.That(r.Winner, Is.EqualTo(1), "1-1 split goes to higher total Power: 7 > 5.");
            StringAssert.Contains("Power 7 to 5", r.Reason);

            var b = new Arena();
            b.Ally("GR01", 0); b.Ally("GR05", 1);
            b.Enemy("NO02", 0);
            b.NextRound();
            Assert.That(b.M.Rounds.Last().Winner, Is.EqualTo(0), "Both lanes.");
            StringAssert.Contains("both lanes", b.M.Rounds.Last().Reason);
            Assert.That(b.M.Seats[0].RoundWins, Is.EqualTo(1));
        }

        [Test]
        public void TiedLaneAndOneWonLaneTakesTheRound()
        {
            var a = new Arena();
            a.Ally("GR01", 0); a.Enemy("NO01", 0); // 3-3 tie
            a.Ally("GR02", 1);                     // 2-0
            a.NextRound();
            Assert.That(a.M.Rounds.Last().Winner, Is.EqualTo(0));
        }

        [Test]
        public void FullTieScoresForNobodyAndTheOtherSeatOpens()
        {
            var a = new Arena();
            a.NextRound();
            Assert.That(a.M.Rounds.Last().Winner, Is.EqualTo(-1));
            Assert.That(a.M.Seats[0].RoundWins + a.M.Seats[1].RoundWins, Is.EqualTo(0));
            Assert.That(a.M.Opener, Is.EqualTo(1), "Nobody won, so the opener alternates.");
            Assert.That(a.M.Seats[0].Rally || a.M.Seats[1].Rally, Is.False, "A tie loses nobody the round.");
        }

        [Test]
        public void RoundWinnerOpensNextRoundAndLoserGetsRally()
        {
            var a = new Arena();
            a.Enemy("NO01", 0);
            a.NextRound();
            Assert.That(a.M.Opener, Is.EqualTo(1));
            Assert.That(a.M.ActiveSeat, Is.EqualTo(1));
            Assert.That(a.M.Seats[0].Rally, Is.True);
            Assert.That(a.M.Seats[1].Rally, Is.False);
            Assert.That(a.All(MythicEventKind.Rally).Any(e => e.Seat == 0), Is.True);
            a.Ally("GR09", 0);
            a.NextRound();
            Assert.That(a.M.Opener, Is.EqualTo(0));
            Assert.That(a.M.Seats[0].Rally, Is.False);
            Assert.That(a.M.Seats[1].Rally, Is.True);
        }

        [Test]
        public void FirstToFiveWinsTheMatch()
        {
            var a = new Arena();
            a.Ally("GR01", 0);
            for (int i = 0; i < 4; i++) a.NextRound();
            Assert.That(a.M.Over, Is.False);
            a.NextRound();
            Assert.That(a.M.Over, Is.True);
            Assert.That(a.M.Winner, Is.EqualTo(0));
            Assert.That(a.M.Round, Is.EqualTo(5));
            Assert.That(a.M.Events.Last().Kind, Is.EqualTo(MythicEventKind.MatchEnded));
            Assert.That(a.M.LegalPlays(0), Is.Empty);
            Assert.That(a.M.Pass(a.M.ActiveSeat).Ok, Is.False);
        }

        [Test]
        public void AfterNineRoundsMostWinsTakesItOrItIsADraw()
        {
            var a = new Arena();
            for (int i = 0; i < 9; i++) a.NextRound(); // all ties
            Assert.That(a.M.Over, Is.True);
            Assert.That(a.M.Round, Is.EqualTo(9));
            Assert.That(a.M.Winner, Is.EqualTo(-1));

            var b = new Arena();
            for (int i = 0; i < 8; i++) b.NextRound();
            b.Enemy("NO01", 0);
            b.NextRound();
            Assert.That(b.M.Over, Is.True);
            Assert.That(b.M.Winner, Is.EqualTo(1), "1-0 after nine rounds");
        }

        [Test]
        public void RoundEndedEventCarriesLaneScoresAndScore()
        {
            var a = new Arena();
            a.Ally("GR01", 0); a.Enemy("NO02", 0);
            a.NextRound();
            MythicEvent e = a.All(MythicEventKind.RoundEnded).Last();
            // [seat * 2 + lane]: seat 0 has 3 in Lane I, seat 1 has 2 in Lane I.
            Assert.That(e.LaneScores, Is.EqualTo(new[] { 3, 0, 2, 0 }));
            Assert.That(e.Winner, Is.EqualTo(0));
            Assert.That(e.Before, Is.EqualTo(1));
            Assert.That(e.After, Is.EqualTo(0));
        }

        [Test]
        public void LaneCapacityIsTenPerSide()
        {
            var a = new Arena();
            for (int i = 0; i < 10; i++) a.Ally("GR05", 0);
            MythicHandCard card = a.M.GiveCardForTest(0, "GR01");
            a.M.PrepareTurnForTest(0);
            Assert.That(a.M.CanPlay(0, card.InstanceId, 0), Is.False);
            Assert.That(a.M.CanPlay(0, card.InstanceId, 1), Is.True);
            Assert.That(a.M.LegalPlays(0).Where(p => p.CardInstanceId == card.InstanceId).All(p => p.Lane == 1), Is.True);
        }

        [Test]
        public void ChoicesAreValidatedAndOnlyTheChooserMayAnswer()
        {
            var a = new Arena();
            MythicUnit e1 = a.Enemy("NO02"), e2 = a.Enemy("NO02", 1);
            a.O("GR01");
            Assert.That(a.M.Phase, Is.EqualTo(MythicPhase.Choosing));
            Assert.That(a.Offers(e1), Is.True);
            Assert.That(a.Offers(e2), Is.False, "Here means this lane.");
            Assert.That(a.M.Choose(1, new[] { e1.Id }).Ok, Is.False);
            Assert.That(a.M.Choose(0, new[] { e2.Id }).Ok, Is.False);
            Assert.That(a.M.Choose(0, new int[0]).Ok, Is.False, "Spear Thrust must take its target.");
            Assert.That(a.M.Pass(0).Ok, Is.False);
            Assert.That(a.M.Choose(0, new[] { e1.Id }).Ok, Is.True);
            Assert.That(e1.Power, Is.EqualTo(1));
        }

        [Test]
        public void ReplayRebuildsTheSameMatchAndForkIsIndependent()
        {
            MythicMatch m = new MythicMatch(MythicDecks.Match(MythicCatalog.Norse, MythicCatalog.Roman, 11, null));
            var ai0 = new MythicRandomAI(1); var ai1 = new MythicRandomAI(2);
            for (int i = 0; i < 25 && !m.Over; i++) (m.SeatToAct == 0 ? ai0 : ai1).Act(m, m.SeatToAct);
            MythicMatch copy = m.Fork();
            Assert.That(copy.Events.Select(e => e.Text), Is.EqualTo(m.Events.Select(e => e.Text)));
            Assert.That(copy.Units.Select(u => u.Id + ":" + u.Power), Is.EqualTo(m.Units.Select(u => u.Id + ":" + u.Power)));
            int events = m.Events.Count;
            if (!copy.Over) new MythicRandomAI(9).Act(copy, copy.SeatToAct);
            Assert.That(m.Events.Count, Is.EqualTo(events), "Acting on a fork leaves the original alone.");
            Assert.That(copy.Events.Count, Is.GreaterThan(events));
        }

        [Test]
        public void TimeOutHandsTheTurnOverAndTwoInARowPass()
        {
            MythicMatch m = NewMatch();
            Assert.That(m.TimeOut(0).Ok, Is.True);
            Assert.That(m.ActiveSeat, Is.EqualTo(1));
            Assert.That(m.Seats[0].Passed, Is.False);
            Assert.That(m.TimeOut(1).Ok, Is.True);
            Assert.That(m.TimeOut(0).Ok, Is.True);
            Assert.That(m.Seats[0].Passed, Is.True, "Second timeout in a row passes.");
        }

        [Test]
        public void TimeOutDuringAChoiceFinishesThePlayWithLegalPicks()
        {
            var a = new Arena();
            MythicUnit e = a.Enemy("NO02");
            a.O("GR01");
            Assert.That(a.M.Pending, Is.Not.Null);
            Assert.That(a.M.TimeOut(0).Ok, Is.True);
            Assert.That(a.M.Pending, Is.Null);
            Assert.That(e.Power, Is.EqualTo(1));
        }

        [Test]
        public void EveryEventIsOrderedAndActionsAreLogged()
        {
            MythicMatch m = NewMatch();
            PlayCheapest(m, 0);
            for (int i = 0; i < m.Events.Count; i++) Assert.That(m.Events[i].Index, Is.EqualTo(i));
            Assert.That(m.Actions.Count, Is.GreaterThanOrEqualTo(1));
            Assert.That(m.Events.Any(e => e.Kind == MythicEventKind.CardPlayed && e.Seat == 0), Is.True);
            Assert.That(m.Events.Any(e => e.Kind == MythicEventKind.LaneLeadChanged), Is.True);
        }

        static void PlayCheapest(MythicMatch m, int seat)
        {
            PlayOption play = m.LegalPlays(seat).OrderBy(p => MythicCatalog.Get(p.CardId).Cost).ThenBy(p => p.Stance == PlayStance.Defense ? 0 : 1).First();
            MythicResult r = m.Play(seat, play.CardInstanceId, play.Lane, play.Stance);
            Assert.That(r.Ok, Is.True, r.Error);
            var ai = new MythicRandomAI(5);
            while (m.Pending != null) Assert.That(ai.Act(m, m.SeatToAct).Ok, Is.True);
        }
    }
}
