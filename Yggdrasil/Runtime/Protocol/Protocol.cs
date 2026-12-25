#nullable enable
using System;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace Yggdrasil.Protocol
{
    /// <summary>
    /// Wire contract for the Unity client and the game server.
    /// Serialization is source-generated System.Text.Json: no reflection and no JsonNode,
    /// so the same assembly runs under Unity IL2CPP.
    /// </summary>
    public static class Protocol
    {
        /// <summary>Wire format version. 2: the God system (patron picks, seat patrons and pantheon, PatronPassive and DivineFavour events). 3: player-built 15-card decks, opponent pantheon hidden.</summary>
        public const int Version = 3;

        public static string Serialize(Envelope envelope)
        {
            if (envelope == null) throw new ArgumentNullException(nameof(envelope));
            return JsonSerializer.Serialize(envelope, ProtocolJsonContext.Default.Envelope);
        }

        public static Envelope? Deserialize(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            return JsonSerializer.Deserialize(json, ProtocolJsonContext.Default.Envelope);
        }
    }

    public static class Kind
    {
        public const string Command = "command";
        public const string Result = "result";
        public const string Event = "event";
        public const string Error = "error";
    }

    public static class Lane
    {
        public const string Offense = "offense";
        public const string Defense = "defense";
    }

    /// <summary>Message names. The strings match the server that this package replaces.</summary>
    public static class Msg
    {
        public const string SessionHello = "session.hello";
        public const string SessionWelcome = "session.welcome";
        public const string SessionPing = "session.ping";
        public const string SessionPong = "session.pong";
        public const string SessionResume = "session.resume";
        public const string SessionBye = "session.bye";

        public const string QueueJoin = "queue.join";
        public const string QueueLeave = "queue.leave";
        public const string QueueMatched = "queue.matched";

        public const string RoomCreate = "room.create";
        public const string RoomJoin = "room.join";
        public const string RoomLeave = "room.leave";
        public const string RoomStart = "room.start";
        public const string RoomUpdated = "room.updated";
        public const string RoomStarted = "room.started";

        public const string MatchStarted = "match.started";
        public const string MatchState = "match.state";
        public const string MatchPrompt = "match.prompt";
        public const string MatchMulligan = "match.mulligan";
        public const string MatchPlay = "match.play";
        public const string MatchTarget = "match.target";
        public const string MatchFinish = "match.finish";
        public const string MatchMove = "match.move";
        public const string MatchResurrect = "match.resurrect";
        public const string MatchForecast = "match.forecast";
        public const string MatchLane = "match.lane";
        public const string MatchDiscard = "match.discard";
        public const string MatchSkip = "match.skip";
        public const string MatchPass = "match.pass";
        public const string MatchForfeit = "match.forfeit";
        public const string MatchConcede = "match.concede";
        public const string MatchLeave = "match.leave";
        public const string MatchRematch = "match.rematch";

        public const string CardPlayed = "match.card_played";
        public const string UnitMoved = "match.unit_moved";
        public const string CombatResolved = "match.combat_resolved";
        public const string AbilityTriggered = "match.ability_triggered";
        public const string TurnStarted = "match.turn_started";
        public const string TurnEnded = "match.turn_ended";
        public const string RoundAdvanced = "match.round_advanced";
        public const string MulliganResolved = "match.mulligan_resolved";
        public const string GameOver = "match.game_over";
        public const string OpponentDisconnected = "match.opponent_disconnected";
        public const string OpponentReconnected = "match.opponent_reconnected";
        public const string RematchRequested = "match.rematch_requested";
        public const string RematchDeclined = "match.rematch_declined";
        public const string RematchTimeout = "match.rematch_timeout";

        // v0.3 match (see MythicPayloads.cs and Yggdrasil.Rules.Mythic).
        /// <summary>Client to server before a match: the seat's two patron Gods (V3PatronPicksPayload), picked blind.</summary>
        public const string V3Patrons = "match.v3.patrons";
        public const string V3Play = "match.v3.play";
        public const string V3Choose = "match.v3.choose";
        public const string V3Pass = "match.v3.pass";
        public const string V3State = "match.v3.state";
        public const string V3Resolved = "match.v3.resolved";
    }

    public static class Err
    {
        public const string BadMessage = "BAD_MESSAGE";
        public const string UnsupportedVersion = "UNSUPPORTED_VERSION";
        public const string Unauthorized = "UNAUTHORIZED";
        public const string RateLimited = "RATE_LIMITED";
        public const string Payload = "PAYLOAD_INVALID";
        public const string NotYourTurn = "NOT_YOUR_TURN";
        public const string Illegal = "ILLEGAL_ACTION";
        public const string Phase = "WRONG_PHASE";
        public const string NotInMatch = "NOT_IN_MATCH";
        public const string AlreadyQueued = "ALREADY_QUEUED";
        public const string AlreadyInMatch = "ALREADY_IN_MATCH";
        public const string AlreadyInRoom = "ALREADY_IN_ROOM";
        public const string RoomNotFound = "ROOM_NOT_FOUND";
        public const string RoomFull = "ROOM_FULL";
        public const string NotHost = "NOT_HOST";
        public const string UnknownType = "UNKNOWN_TYPE";
        public const string Draining = "DRAINING";
        public const string DisplayName = "DISPLAY_NAME";
    }

    public static class ProtocolJson
    {
        public static JsonElement Element<T>(T value)
        {
            JsonTypeInfo<T> info = Info<T>();
            return JsonSerializer.SerializeToElement(value, info);
        }

        public static T? Read<T>(JsonElement element) where T : class
        {
            if (element.ValueKind == JsonValueKind.Null || element.ValueKind == JsonValueKind.Undefined)
                return null;
            return JsonSerializer.Deserialize(element, Info<T>());
        }

        public static JsonTypeInfo<T> Info<T>()
        {
            JsonTypeInfo<T>? info = ProtocolJsonContext.Default.GetTypeInfo(typeof(T)) as JsonTypeInfo<T>;
            if (info == null)
                throw new InvalidOperationException(typeof(T).FullName + " is not registered on ProtocolJsonContext.");
            return info;
        }
    }

    public sealed class Envelope
    {
        public int V { get; set; } = Protocol.Version;
        public string Kind { get; set; } = "";
        public string Type { get; set; } = "";
        public string? Id { get; set; }
        public long? Seq { get; set; }
        public string? MatchId { get; set; }
        public JsonElement? Payload { get; set; }

        public static Envelope Command<T>(string type, T payload, string? id = null)
        {
            return new Envelope
            {
                Kind = Yggdrasil.Protocol.Kind.Command,
                Type = type,
                Id = id ?? Guid.NewGuid().ToString("N"),
                Payload = ProtocolJson.Element(payload)
            };
        }

        public static Envelope Result<T>(string id, string type, T payload, string? matchId = null)
        {
            return new Envelope
            {
                Kind = Yggdrasil.Protocol.Kind.Result,
                Type = type,
                Id = id,
                MatchId = matchId,
                Payload = ProtocolJson.Element(payload)
            };
        }

        public static Envelope Event<T>(string type, T payload, long? seq = null, string? matchId = null)
        {
            return new Envelope
            {
                Kind = Yggdrasil.Protocol.Kind.Event,
                Type = type,
                Seq = seq,
                MatchId = matchId,
                Payload = ProtocolJson.Element(payload)
            };
        }

        public static Envelope Error(string? id, string code, string message, string? matchId = null)
        {
            return new Envelope
            {
                Kind = Yggdrasil.Protocol.Kind.Error,
                Type = "error",
                Id = id,
                MatchId = matchId,
                Payload = ProtocolJson.Element(new ErrorPayload { Code = code, Message = message })
            };
        }

        public T? ReadPayload<T>() where T : class
        {
            if (Payload == null) return null;
            return ProtocolJson.Read<T>(Payload.Value);
        }
    }
}
