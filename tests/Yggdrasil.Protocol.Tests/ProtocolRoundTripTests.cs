#nullable enable
using System.Text.Json;
using Xunit;
using Yggdrasil.Protocol;

namespace Yggdrasil.Protocol.Tests
{
    public class ProtocolRoundTripTests
    {
        [Fact]
        public void PlayCommandRoundTrips()
        {
            const string json = "{\"v\":1,\"kind\":\"command\",\"type\":\"match.play\",\"id\":\"8f1c\",\"payload\":{\"cardId\":\"RM01\",\"lane\":\"offense\",\"index\":0}}";
            Envelope? envelope = Protocol.Deserialize(json);
            Assert.NotNull(envelope);
            Assert.Equal(1, envelope!.V);
            Assert.Equal(Kind.Command, envelope.Kind);
            Assert.Equal(Msg.MatchPlay, envelope.Type);
            Assert.Equal("8f1c", envelope.Id);
            Assert.Null(envelope.Seq);
            PlayPayload? play = envelope.ReadPayload<PlayPayload>();
            Assert.NotNull(play);
            Assert.Equal("RM01", play!.CardId);
            Assert.Equal(Lane.Offense, play.Lane);
            Assert.Equal(0, play.Index);
            AssertSameShape(envelope, json);
        }

        [Fact]
        public void AcceptedResultRoundTrips()
        {
            const string json = "{\"v\":1,\"kind\":\"result\",\"type\":\"match.play\",\"id\":\"8f1c\",\"matchId\":\"ab12\",\"payload\":{\"accepted\":true}}";
            Envelope envelope = Required(json);
            Assert.Equal(Kind.Result, envelope.Kind);
            Assert.Equal("ab12", envelope.MatchId);
            AcceptedPayload? body = envelope.ReadPayload<AcceptedPayload>();
            Assert.NotNull(body);
            Assert.True(body!.Accepted);
            AssertSameShape(envelope, json);
        }

        [Fact]
        public void CardPlayedEventOmitsId()
        {
            const string json = "{\"v\":1,\"kind\":\"event\",\"type\":\"match.card_played\",\"seq\":11,\"matchId\":\"ab12\",\"payload\":{\"seat\":\"a\",\"cardId\":\"RM01\"}}";
            Envelope envelope = Required(json);
            Assert.Equal(Kind.Event, envelope.Kind);
            Assert.Null(envelope.Id);
            Assert.Equal(11, envelope.Seq);
            CardPlayedPayload? played = envelope.ReadPayload<CardPlayedPayload>();
            Assert.NotNull(played);
            Assert.Equal("a", played!.Seat);
            Assert.Equal("RM01", played.CardId);
            Assert.Null(played.Name);
            string again = Protocol.Serialize(envelope);
            Assert.DoesNotContain("\"id\"", again);
            AssertSameShape(envelope, json);
        }

        [Fact]
        public void ErrorPayloadRoundTrips()
        {
            const string json = "{\"v\":1,\"kind\":\"error\",\"type\":\"error\",\"id\":\"8f1c\",\"payload\":{\"code\":\"NOT_YOUR_TURN\",\"message\":\"It is not your turn.\"}}";
            Envelope envelope = Required(json);
            ErrorPayload? error = envelope.ReadPayload<ErrorPayload>();
            Assert.NotNull(error);
            Assert.Equal(Err.NotYourTurn, error!.Code);
            Assert.Equal("It is not your turn.", error.Message);
            AssertSameShape(envelope, json);
        }

        [Fact]
        public void WelcomeOmitsNullSessionFields()
        {
            var welcome = new WelcomePayload
            {
                PlayerId = "p1",
                DisplayName = "Aria",
                Rating = 1000,
                Protocol = 1,
                HeartbeatSeconds = 10
            };
            Envelope envelope = Envelope.Event(Msg.SessionWelcome, welcome);
            string json = Protocol.Serialize(envelope);
            Assert.DoesNotContain("matchId", json);
            Assert.DoesNotContain("roomCode", json);
            Assert.DoesNotContain("queued", json);
            Assert.Contains("\"displayName\":\"Aria\"", json);
            WelcomePayload? read = Required(json).ReadPayload<WelcomePayload>();
            Assert.NotNull(read);
            Assert.Equal(1000, read!.Rating);
            Assert.Null(read.MatchId);
        }

        [Fact]
        public void MulliganKeepsAnEmptyList()
        {
            Envelope envelope = Envelope.Command(Msg.MatchMulligan, new MulliganPayload { CardIds = new string[0] }, "m1");
            string json = Protocol.Serialize(envelope);
            Assert.Contains("\"cardIds\":[]", json);
            MulliganPayload? body = Required(json).ReadPayload<MulliganPayload>();
            Assert.NotNull(body);
            Assert.NotNull(body!.CardIds);
            Assert.Empty(body.CardIds!);
        }

        [Fact]
        public void MatchStartedCarriesFactionsAndSeats()
        {
            const string json = "{\"v\":1,\"kind\":\"event\",\"type\":\"match.started\",\"seq\":1,\"matchId\":\"ab12\",\"payload\":{\"yourSeat\":\"a\",\"phase\":\"mulligan\",\"catalog\":\"battle-catalog\",\"yourFaction\":\"GREEK\",\"opponentFaction\":\"NORSE\",\"mode\":\"casual\",\"slotsPerLane\":4,\"lanes\":[{\"id\":\"defense\",\"engineLane\":0},{\"id\":\"offense\",\"engineLane\":1}],\"checkpoints\":[4],\"seats\":{\"a\":{\"playerId\":\"p1\",\"displayName\":\"Aria\"},\"b\":{\"playerId\":\"p2\",\"displayName\":\"Bryn\"}}}}";
            Envelope envelope = Required(json);
            MatchStartedPayload? started = envelope.ReadPayload<MatchStartedPayload>();
            Assert.NotNull(started);
            Assert.Equal("battle-catalog", started!.Catalog);
            Assert.Equal("GREEK", started.YourFaction);
            Assert.Equal("NORSE", started.OpponentFaction);
            Assert.Equal("a", started.YourSeat);
            Assert.NotNull(started.Lanes);
            Assert.Equal(2, started.Lanes!.Length);
            Assert.Equal(Lane.Defense, started.Lanes[0].Id);
            Assert.Equal(0, started.Lanes[0].EngineLane);
            Assert.NotNull(started.Checkpoints);
            Assert.Equal(new[] { 4 }, started.Checkpoints);
            Assert.NotNull(started.Seats);
            Assert.Equal("Aria", started.Seats!["a"].DisplayName);
            Assert.Equal("Bryn", started.Seats["b"].DisplayName);
            AssertSameShape(envelope, json);
        }

        [Fact]
        public void ResumeReplaysNestedEvents()
        {
            var resume = new ResumeResult
            {
                MatchId = "ab12",
                YourSeat = "a",
                CurrentSeq = 40,
                Snapshot = new MatchView { YourSeat = "a", Phase = "ready", AwaitingYou = true },
                Events = new[]
                {
                    Envelope.Event(Msg.CardPlayed, new CardPlayedPayload { Seat = "b", CardId = "GR01" }, 13, "ab12")
                }
            };
            Envelope envelope = Envelope.Result("r1", Msg.SessionResume, resume, "ab12");
            Envelope again = Required(Protocol.Serialize(envelope));
            ResumeResult? body = again.ReadPayload<ResumeResult>();
            Assert.NotNull(body);
            Assert.Equal(40, body!.CurrentSeq);
            Assert.NotNull(body.Snapshot);
            Assert.True(body.Snapshot!.AwaitingYou);
            Assert.NotNull(body.Events);
            Assert.Single(body.Events!);
            Assert.Equal(13, body.Events![0].Seq);
            CardPlayedPayload? played = body.Events[0].ReadPayload<CardPlayedPayload>();
            Assert.NotNull(played);
            Assert.Equal("GR01", played!.CardId);
        }

        [Fact]
        public void GuestAuthAndServiceInfoRoundTrip()
        {
            string request = JsonSerializer.Serialize(new GuestAuthRequest { DisplayName = "Aria" }, ProtocolJsonContext.Default.GuestAuthRequest);
            GuestAuthRequest? read = JsonSerializer.Deserialize(request, ProtocolJsonContext.Default.GuestAuthRequest);
            Assert.NotNull(read);
            Assert.Equal("Aria", read!.DisplayName);

            const string info = "{\"service\":\"godwoven\",\"protocol\":1,\"websocket\":\"/ws\"}";
            ServiceInfo? service = JsonSerializer.Deserialize(info, ProtocolJsonContext.Default.ServiceInfo);
            Assert.NotNull(service);
            Assert.Equal("godwoven", service!.Service);
            Assert.Equal(1, service.Protocol);
            Assert.Equal("/ws", service.Websocket);

            const string health = "{\"status\":\"ok\"}";
            HealthStatus? status = JsonSerializer.Deserialize(health, ProtocolJsonContext.Default.HealthStatus);
            Assert.NotNull(status);
            Assert.Equal("ok", status!.Status);
        }

        [Fact]
        public void PropertyNamesAreCaseInsensitive()
        {
            const string json = "{\"V\":1,\"Kind\":\"command\",\"Type\":\"match.pass\",\"Id\":\"p\",\"Payload\":{}}";
            Envelope envelope = Required(json);
            Assert.Equal(Msg.MatchPass, envelope.Type);
            Assert.Equal("p", envelope.Id);
            Assert.NotNull(envelope.ReadPayload<EmptyPayload>());
        }

        [Fact]
        public void RematchAndSeatNamesRoundTrip()
        {
            const string json = "{\"v\":1,\"kind\":\"event\",\"type\":\"match.rematch_requested\",\"matchId\":\"ab12\",\"payload\":{\"matchId\":\"ab12\",\"seat\":\"a\",\"playerId\":\"p1\",\"displayName\":\"Aria\",\"name\":\"Aria\",\"expiresAt\":\"2026-12-07T00:00:00.0000000Z\"}}";
            Envelope envelope = Required(json);
            Assert.Equal(Msg.RematchRequested, envelope.Type);
            RematchNotice? notice = envelope.ReadPayload<RematchNotice>();
            Assert.NotNull(notice);
            Assert.Equal("Aria", notice!.Name);
            Assert.Equal("a", notice.Seat);
            AssertSameShape(envelope, json);
            Assert.Equal("match.rematch", Msg.MatchRematch);
            Assert.Equal("match.leave", Msg.MatchLeave);
            Assert.Equal("match.concede", Msg.MatchConcede);
            Assert.Equal("match.rematch_declined", Msg.RematchDeclined);
            Assert.Equal("match.rematch_timeout", Msg.RematchTimeout);
            Assert.Equal("DISPLAY_NAME", Err.DisplayName);
        }

        [Fact]
        public void ErrorFactoryUsesTheDocumentedCodes()
        {
            Envelope envelope = Envelope.Error("8f1c", Err.NotYourTurn, "It is not your turn.");
            ErrorPayload? error = envelope.ReadPayload<ErrorPayload>();
            Assert.NotNull(error);
            Assert.Equal("NOT_YOUR_TURN", error!.Code);
            Assert.Equal(Err.Illegal, "ILLEGAL_ACTION");
            Assert.Equal(Err.Payload, "PAYLOAD_INVALID");
            Assert.Equal(Err.Draining, "DRAINING");
        }

        static Envelope Required(string json)
        {
            Envelope? envelope = Protocol.Deserialize(json);
            Assert.NotNull(envelope);
            return envelope!;
        }

        static void AssertSameShape(Envelope envelope, string original)
        {
            string serialized = Protocol.Serialize(envelope);
            using JsonDocument left = JsonDocument.Parse(original);
            using JsonDocument right = JsonDocument.Parse(serialized);
            Assert.Equal(left.RootElement.ToString(), right.RootElement.ToString());
        }
    }
}
