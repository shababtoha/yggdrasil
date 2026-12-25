#nullable enable
using System.Linq;
using Xunit;
using Yggdrasil.Protocol;
using Yggdrasil.Rules.Mythic;

namespace Yggdrasil.Protocol.Tests
{
    public class MythicProtocolTests
    {
        [Fact]
        public void PlayCommandRoundTripsToAnEngineAction()
        {
            Envelope sent = Envelope.Command(Msg.V3Play, new V3PlayPayload { CardInstanceId = 7, Lane = 1, Stance = "Defense" }, "a1");
            Envelope? back = Protocol.Deserialize(Protocol.Serialize(sent));
            V3PlayPayload? play = back!.ReadPayload<V3PlayPayload>();
            MythicAction action = MythicProtocol.Play(1, play!);
            Assert.Equal(MythicActionKind.Play, action.Kind);
            Assert.Equal(7, action.CardInstanceId);
            Assert.Equal(1, action.Lane);
            Assert.Equal(PlayStance.Defense, action.Stance);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("Attack")]
        [InlineData("defence")]
        public void UnknownStancesAreRejected(string? stance)
        {
            Assert.False(MythicProtocol.TryPlay(0, new V3PlayPayload { CardInstanceId = 1, Lane = 0, Stance = stance }, out MythicAction? action));
            Assert.Null(action);
            Assert.Throws<System.ArgumentException>(() => MythicProtocol.Play(0, new V3PlayPayload { Stance = stance }));
        }

        [Fact]
        public void StancesAreCaseInsensitive()
        {
            Assert.True(MythicProtocol.TryPlay(0, new V3PlayPayload { Stance = "offense" }, out MythicAction? a));
            Assert.Equal(PlayStance.Offense, a!.Stance);
            Assert.True(MythicProtocol.TryPlay(0, new V3PlayPayload { Stance = "DEFENSE" }, out MythicAction? d));
            Assert.Equal(PlayStance.Defense, d!.Stance);
        }

        [Fact]
        public void RoundEndedLaneScoresMatchTheStateOrder()
        {
            MythicMatch match = new MythicMatch(MythicDecks.Match(MythicCatalog.Greek, MythicCatalog.Roman, seed: 3, firstSeat: 0));
            var ai = new MythicRandomAI(9);
            while (!match.Over)
            {
                int[] before = MythicProtocol.State(match, 0).LaneScores!;
                MythicResult r = match.Apply(ai.NextAction(match, match.SeatToAct));
                V3EventView? end = MythicProtocol.Events(r.Events, 0).FirstOrDefault(e => e.Kind == "RoundEnded");
                if (end == null) continue;
                V3RoundView last = MythicProtocol.State(match, 0).Rounds!.Last();
                Assert.Equal(last.Scores, end.LaneScores);
            }
        }

        [Fact]
        public void EveryResolvedPlaySerializesWithOrderedEventsAndHidesTheOpponentsHand()
        {
            MythicMatch match = new MythicMatch(MythicDecks.Match(MythicCatalog.Greek, MythicCatalog.Norse, seed: 11, firstSeat: 0));
            var ai = new MythicRandomAI(5);
            for (int step = 0; step < 400 && !match.Over; step++)
            {
                MythicAction? next = ai.NextAction(match, match.Pending?.Seat ?? match.SeatToAct);
                Assert.NotNull(next);
                MythicResult result = match.Apply(next!);
                Assert.True(result.Ok, result.Error);
                for (int seat = 0; seat < 2; seat++)
                {
                    V3ResolvedPayload payload = MythicProtocol.Resolved(match, result, seat);
                    string json = Protocol.Serialize(Envelope.Event(Msg.V3Resolved, payload, step));
                    V3ResolvedPayload? read = Protocol.Deserialize(json)!.ReadPayload<V3ResolvedPayload>();
                    Assert.NotNull(read);
                    int[] order = read!.Events!.Select(e => e.Index).ToArray();
                    Assert.Equal(order.OrderBy(i => i).ToArray(), order);
                    V3SeatView them = read.State!.Seats![1 - seat];
                    Assert.True(them.Hand!.Length <= them.HandCount);
                    Assert.Equal(seat, read.State.YourSeat);
                    if (read.State.Choice != null) Assert.Equal(seat, read.State.Choice.Seat);
                    Assert.All(read.Events!.Where(e => e.Kind == "CardDrawn" && e.Seat != seat), e => Assert.Null(e.CardId));
                    Assert.All(read.Events!.Where(e => e.Kind == "Damaged"), e => Assert.True(e.Incoming >= e.Amount && e.Amount > 0));
                }
            }
            Assert.True(match.Over);
        }

        [Fact]
        public void PatronPicksRoundTripAndAreValidated()
        {
            Envelope sent = Envelope.Command(Msg.V3Patrons, new V3PatronPicksPayload { Offense = "NO18", Defense = "NO15" }, "p1");
            V3PatronPicksPayload? picks = Protocol.Deserialize(Protocol.Serialize(sent))!.ReadPayload<V3PatronPicksPayload>();
            Assert.True(MythicProtocol.TryPatrons(picks!, out var gods, out string? error), error);
            Assert.Equal(new[] { "NO18", "NO15" }, gods);
            Assert.False(MythicProtocol.TryPatrons(new V3PatronPicksPayload { Offense = "NO18", Defense = "RO15" }, out _, out error));
            Assert.Contains("one faction", error);
            Assert.False(MythicProtocol.TryPatrons(new V3PatronPicksPayload { Offense = "NO18" }, out _, out _));

            var withDeck = new V3PatronPicksPayload { Offense = "NO18", Defense = "NO15", DeckGods = new[] { "NO16", "NO20" } };
            V3PatronPicksPayload? back = Protocol.Deserialize(Protocol.Serialize(Envelope.Command(Msg.V3Patrons, withDeck, "p2")))!.ReadPayload<V3PatronPicksPayload>();
            Assert.True(MythicProtocol.TryPatrons(back!, out _, out var deckGods, out error), error);
            Assert.Equal(new[] { "NO16", "NO20" }, deckGods);
            Assert.True(MythicProtocol.TryPatrons(picks!, out _, out deckGods, out _));
            Assert.Null(deckGods);
            Assert.False(MythicProtocol.TryPatrons(new V3PatronPicksPayload { Offense = "NO18", Defense = "NO15", DeckGods = new[] { "NO18" } }, out _, out _, out error));
            Assert.Contains("patron", error);
            V3PatronPicksPayload starter = MythicProtocol.StarterPatrons(MythicCatalog.Greek);
            Assert.Equal("GR17", starter.Offense);
            Assert.Equal("GR15", starter.Defense);
        }

        [Fact]
        public void BothSeatsSeePatronsButOnlyTheOwnerSeesItsDivineFavour()
        {
            var match = new MythicMatch(MythicDecks.Match(MythicCatalog.Roman, MythicCatalog.Greek, 9, firstSeat: 0));
            bool played = false;
            for (int guard = 0; guard < 200 && match.Round == 1; guard++)
            {
                if (match.Pending != null) match.Choose(match.Pending.Seat, match.Pending.Options.Take(match.Pending.Min).ToArray());
                else if (match.ActiveSeat == 0) match.Pass(0);
                else if (!played) { PlayOption p = match.LegalPlays(1).First(); match.Play(1, p.CardInstanceId, p.Lane, p.Stance); played = true; }
                else match.Pass(1);
            }
            Assert.Equal(1, match.Rounds.Last().Winner);
            V3StateView forOpponent = MythicProtocol.State(match, 1);
            Assert.Equal(new[] { "RO15", "RO16" }, forOpponent.Seats![0].Patrons);
            Assert.Equal(new[] { "GR17", "GR15" }, forOpponent.Seats![1].Patrons);
            Assert.Equal(1, forOpponent.Seats![0].FavoursReceived);
            Assert.Equal(1, forOpponent.Seats![0].FavoursLeft);
            Assert.Equal(3, forOpponent.Seats![0].PantheonCount);

            MythicEvent favour = match.Events.Single(e => e.Kind == MythicEventKind.DivineFavour);
            V3EventView own = MythicProtocol.Events(match.Events, 0).Single(e => e.Kind == "DivineFavour");
            V3EventView other = MythicProtocol.Events(match.Events, 1).Single(e => e.Kind == "DivineFavour");
            Assert.Equal(favour.CardId, own.CardId);
            Assert.Null(other.CardId);
            Assert.Equal(-1, other.CardInstanceId);
            Assert.DoesNotContain(MythicCatalog.Get(favour.CardId).Name, other.Text);
            Assert.Contains(MythicProtocol.State(match, 0).Seats![0].Hand!, c => c.CardId == favour.CardId);
            Assert.DoesNotContain(forOpponent.Seats![0].Hand!, c => c.CardId == favour.CardId);
        }

        [Fact]
        public void APlayerBuiltDeckMakesTheSeat()
        {
            var norse = MythicCatalog.Mortals(MythicCatalog.Norse);
            var deck = norse.Where(c => c.Class == CardClass.Human).Take(5).SelectMany(c => new[] { c.Id, c.Id })
                .Concat(norse.Where(c => c.Class == CardClass.Hero).Take(4).Select(c => c.Id)).Append("NO16").ToArray();
            var payload = new V3PatronPicksPayload { Offense = "NO19", Defense = "NO17", Deck = deck };
            V3PatronPicksPayload? back = Protocol.Deserialize(Protocol.Serialize(Envelope.Command(Msg.V3Patrons, payload, "d1")))!.ReadPayload<V3PatronPicksPayload>();
            Assert.True(MythicProtocol.TrySeat(back!, "P1", null, out MythicSeatSetup? seat, out string? error), error);
            Assert.Equal(14, seat!.Deck.Count);
            Assert.Equal(new[] { "NO16" }, seat.DeckGods);
            Assert.Equal(new[] { "NO19", "NO17" }, seat.Gods);

            Assert.False(MythicProtocol.TrySeat(new V3PatronPicksPayload { Offense = "NO19", Defense = "NO17", Deck = deck.Take(10).ToArray() }, "P1", null, out _, out error));
            Assert.Contains("exactly 15", error);
            Assert.False(MythicProtocol.TrySeat(new V3PatronPicksPayload { Offense = "NO19", Defense = "NO17", Deck = deck, DeckGods = new[] { "NO16" } }, "P1", null, out _, out _));

            Assert.True(MythicProtocol.TrySeat(new V3PatronPicksPayload { Offense = "NO19", Defense = "NO17" }, "P1", null, out seat, out error), error);
            Assert.Null(seat!.DeckGods);
            Assert.Equal(MythicDecks.StarterDeck(MythicCatalog.Norse), seat.Deck);
        }
    }
}
