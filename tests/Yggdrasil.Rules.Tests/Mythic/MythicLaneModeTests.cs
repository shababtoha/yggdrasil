#nullable disable
using System.Linq;
using NUnit.Framework;
using Yggdrasil.Rules.Mythic;

namespace Yggdrasil.Rules.Tests.Mythic
{
    public class MythicLaneModeTests
    {
        [Test]
        public void TheUpperLaneIsOffenseAndTheLowerLaneIsDefenseForBothSeats()
        {
            Assert.That(MythicMatch.LaneStance(0), Is.EqualTo(PlayStance.Offense));
            Assert.That(MythicMatch.LaneStance(1), Is.EqualTo(PlayStance.Defense));
            Assert.That(MythicMatch.LaneName(0), Is.EqualTo("Offense lane"));
            Assert.That(MythicMatch.LaneName(1), Is.EqualTo("Defense lane"));
            for (int first = 0; first < 2; first++)
            {
                var m = new MythicMatch(MythicDecks.Match(MythicCatalog.Greek, MythicCatalog.Roman, 11 + first, firstSeat: first));
                int seat = m.ActiveSeat;
                var plays = m.LegalPlays(seat);
                Assert.That(plays, Is.Not.Empty);
                Assert.That(plays.All(p => p.Stance == MythicMatch.LaneStance(p.Lane)), Is.True);
                Assert.That(plays.Any(p => p.Lane == 0) && plays.Any(p => p.Lane == 1), Is.True);
            }
        }

        [Test]
        public void PlayRejectsTheOtherLanesModeWithoutChangingTheMatch()
        {
            var m = new MythicMatch(MythicDecks.Match(MythicCatalog.Norse, MythicCatalog.Roman, 5, firstSeat: 0));
            PlayOption offense = m.LegalPlays(0).First(p => p.Lane == 0);
            int energy = m.Seats[0].Energy, actions = m.Actions.Count;
            MythicResult wrong = m.Play(0, offense.CardInstanceId, 0, PlayStance.Defense);
            Assert.That(wrong.Ok, Is.False);
            StringAssert.Contains("Offense lane", wrong.Error);
            Assert.That(m.Play(0, offense.CardInstanceId, 1, PlayStance.Offense).Ok, Is.False);
            Assert.That(m.Seats[0].Energy, Is.EqualTo(energy));
            Assert.That(m.Actions.Count, Is.EqualTo(actions));
            MythicResult right = m.Play(0, offense.CardInstanceId, 0, PlayStance.Offense);
            Assert.That(right.Ok, Is.True, right.Error);
            Assert.That(right.Events.First(e => e.Kind == MythicEventKind.CardPlayed).Text, Does.Contain("in the Offense lane"));
        }

        [Test]
        public void BothAIsOnlyPlayEachLanesOwnMode()
        {
            for (int seed = 0; seed < 6; seed++)
            {
                var m = new MythicMatch(MythicDecks.Match(MythicCatalog.Greek, MythicCatalog.Norse, seed, firstSeat: seed % 2));
                var random = new MythicRandomAI(seed);
                var greedy = new MythicGreedyAI(seed);
                int guard = 0;
                while (!m.Over && guard++ < 2000)
                {
                    int seat = m.SeatToAct;
                    MythicResult r = seat == 0 ? random.Act(m, seat) : greedy.Act(m, seat);
                    Assert.That(r != null && r.Ok, Is.True, r?.Error);
                }
                Assert.That(m.Over, Is.True);
                Assert.That(m.Actions.Where(a => a.Kind == MythicActionKind.Play).All(a => a.Stance == MythicMatch.LaneStance(a.Lane)), Is.True);
            }
        }
    }
}
