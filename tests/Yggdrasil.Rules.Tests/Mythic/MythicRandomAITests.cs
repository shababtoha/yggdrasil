using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Yggdrasil.Rules.Mythic;

namespace Yggdrasil.Rules.Tests.Mythic
{
    [TestFixture]
    public class MythicRandomAITests
    {
        [Test]
        public void RandomMatchesFinishWithOnlyLegalAffordableInputs()
        {
            int matches = 0;
            var rng = new System.Random(4242);
            foreach (string a in MythicDecks.Factions)
                foreach (string b in MythicDecks.Factions)
                    for (int seed = 0; seed < 60; seed++)
                    {
                        var setup = new MythicSetup { Seats = new[] { MythicDecks.RandomGods(a, rng), MythicDecks.RandomGods(b, rng) }, Seed = seed };
                        var m = new MythicMatch(setup);
                        var ais = new[] { new MythicRandomAI(seed * 2 + 1), new MythicRandomAI(seed * 2 + 2) };
                        int guard = 0;
                        while (!m.Over)
                        {
                            Assert.That(++guard, Is.LessThan(3000), "match did not end");
                            int seat = m.SeatToAct;
                            MythicAction action = ais[seat].NextAction(m, seat);
                            Assert.That(action, Is.Not.Null);
                            if (action.Kind == MythicActionKind.Play)
                            {
                                MythicHandCard card = m.FindPlayable(seat, action.CardInstanceId);
                                Assert.That(card, Is.Not.Null);
                                Assert.That(card.Card.Cost, Is.LessThanOrEqualTo(m.Seats[seat].Energy), "AI played a card it can't afford.");
                                Assert.That(m.Seats[seat].PlaysThisRound, Is.LessThan(2));
                                Assert.That(m.LaneHasRoom(seat, action.Lane), Is.True);
                            }
                            if (action.Kind == MythicActionKind.Pass)
                                Assert.That(m.LegalPlays(seat), Is.Empty, "The random AI passes only with nothing playable.");
                            MythicResult result = m.Apply(action);
                            Assert.That(result.Ok, Is.True, result.Error);
                            CheckInvariants(m);
                        }
                        Assert.That(m.Round, Is.LessThanOrEqualTo(9));
                        Assert.That(m.Seats.Max(s => s.RoundWins) == 5 || m.Round == 9, Is.True);
                        // The log replays to the same end state.
                        MythicMatch replay = MythicMatch.Replay(setup, m.Actions);
                        Assert.That(replay.Events.Count, Is.EqualTo(m.Events.Count));
                        Assert.That(replay.Winner, Is.EqualTo(m.Winner));
                        matches++;
                    }
            Assert.That(matches, Is.EqualTo(540));
        }

        static void CheckInvariants(MythicMatch m)
        {
            for (int s = 0; s < 2; s++)
            {
                Assert.That(m.Seats[s].Energy, Is.InRange(0, MythicMatch.RoundEnergy + MythicMatch.MaxSavedEnergy + MythicMatch.CatchUpEnergy));
                Assert.That(m.Seats[s].PlaysThisRound, Is.InRange(0, 2));
                for (int lane = 0; lane < 2; lane++) Assert.That(m.UnitsIn(s, lane).Count, Is.LessThanOrEqualTo(10));
            }
            foreach (MythicUnit u in m.Units)
            {
                Assert.That(u.OnBoard, Is.True);
                Assert.That(u.Power, Is.GreaterThan(0), u + " is on the board at 0 Power.");
                Assert.That(u.Lane, Is.InRange(0, 1));
            }
            if (m.Pending != null)
            {
                Assert.That(m.Pending.Options, Is.Not.Empty);
                Assert.That(m.Pending.Min, Is.LessThanOrEqualTo(m.Pending.Max));
                Assert.That(m.Pending.Max, Is.LessThanOrEqualTo(m.Pending.Options.Count));
            }
        }

        [Test]
        public void EveryCardGetsPlayedInBothModesAcrossRandomMatches()
        {
            var seen = new HashSet<string>();
            var rng = new System.Random(7);
            for (int seed = 0; seed < 300; seed++)
            {
                string a = MythicDecks.Factions[seed % 3], b = MythicDecks.Factions[(seed / 3) % 3];
                var setup = new MythicSetup { Seats = new[] { MythicDecks.RandomGods(a, rng), MythicDecks.RandomGods(b, rng) }, Seed = seed, DeckRules = MythicDeckRules.Unlimited };
                foreach (MythicSeatSetup seat in setup.Seats)
                {
                    string faction = MythicCatalog.Get(seat.Gods[0]).Faction;
                    seat.Deck = MythicDecks.FullDeck(faction);
                    seat.DeckGods = MythicCatalog.Gods(faction).Select(g => g.Id).Where(id => !seat.Gods.Contains(id)).ToList();
                }
                MythicMatch m = MythicRandomAI.PlayOut(new MythicMatch(setup), new MythicRandomAI(seed), new MythicRandomAI(seed + 1000));
                foreach (MythicEvent e in m.Events.Where(e => e.Kind == MythicEventKind.CardPlayed)) seen.Add(e.CardId + ":" + e.Stance);
            }
            var missing = MythicCatalog.All.SelectMany(c => new[] { c.Id + ":Offense", c.Id + ":Defense" }).Where(k => !seen.Contains(k)).ToList();
            Assert.That(missing, Is.Empty);
        }

        [Test]
        public void AiReturnsNothingWhenItIsNotItsTurn()
        {
            var m = new MythicMatch(MythicDecks.Match(MythicCatalog.Greek, MythicCatalog.Norse, 1, 0));
            Assert.That(new MythicRandomAI(1).NextAction(m, 1), Is.Null);
            Assert.That(new MythicRandomAI(1).NextAction(m, 0), Is.Not.Null);
        }
    }
}
