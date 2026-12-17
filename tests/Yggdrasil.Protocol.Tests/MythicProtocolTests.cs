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
                }
            }
            Assert.True(match.Over);
        }
    }
}
