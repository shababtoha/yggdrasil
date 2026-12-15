#nullable enable
using System.Text.Json.Serialization;

namespace Yggdrasil.Protocol
{
    [JsonSourceGenerationOptions(
        PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        GenerationMode = JsonSourceGenerationMode.Default)]
    [JsonSerializable(typeof(Envelope))]
    [JsonSerializable(typeof(EmptyPayload))]
    [JsonSerializable(typeof(ErrorPayload))]
    [JsonSerializable(typeof(HelloPayload))]
    [JsonSerializable(typeof(WelcomePayload))]
    [JsonSerializable(typeof(PingPayload))]
    [JsonSerializable(typeof(PongPayload))]
    [JsonSerializable(typeof(ByePayload))]
    [JsonSerializable(typeof(ResumeCommand))]
    [JsonSerializable(typeof(ResumeResult))]
    [JsonSerializable(typeof(QueueJoinPayload))]
    [JsonSerializable(typeof(QueueResult))]
    [JsonSerializable(typeof(QueueMatchedPayload))]
    [JsonSerializable(typeof(PlayerRef))]
    [JsonSerializable(typeof(LeaveResult))]
    [JsonSerializable(typeof(RoomJoinPayload))]
    [JsonSerializable(typeof(RoomState))]
    [JsonSerializable(typeof(RoomStartResult))]
    [JsonSerializable(typeof(MulliganPayload))]
    [JsonSerializable(typeof(PlayPayload))]
    [JsonSerializable(typeof(TargetPayload))]
    [JsonSerializable(typeof(MovePayload))]
    [JsonSerializable(typeof(ResurrectPayload))]
    [JsonSerializable(typeof(ForecastPayload))]
    [JsonSerializable(typeof(LanePayload))]
    [JsonSerializable(typeof(LaneEffectView))]
    [JsonSerializable(typeof(DiscardPayload))]
    [JsonSerializable(typeof(AcceptedPayload))]
    [JsonSerializable(typeof(RematchAcceptResult))]
    [JsonSerializable(typeof(RematchNotice))]
    [JsonSerializable(typeof(MatchView))]
    [JsonSerializable(typeof(HandCard))]
    [JsonSerializable(typeof(UnitView))]
    [JsonSerializable(typeof(MatchStartedPayload))]
    [JsonSerializable(typeof(LaneInfo))]
    [JsonSerializable(typeof(CardPlayedPayload))]
    [JsonSerializable(typeof(UnitMovedPayload))]
    [JsonSerializable(typeof(CombatResolvedPayload))]
    [JsonSerializable(typeof(AbilityTriggeredPayload))]
    [JsonSerializable(typeof(TurnPayload))]
    [JsonSerializable(typeof(RoundAdvancedPayload))]
    [JsonSerializable(typeof(GameOverPayload))]
    [JsonSerializable(typeof(MulliganResolvedPayload))]
    [JsonSerializable(typeof(OpponentDisconnectedPayload))]
    [JsonSerializable(typeof(OpponentReconnectedPayload))]
    [JsonSerializable(typeof(GuestAuthRequest))]
    [JsonSerializable(typeof(GuestAuthResponse))]
    [JsonSerializable(typeof(ServiceInfo))]
    [JsonSerializable(typeof(HealthStatus))]
    public partial class ProtocolJsonContext : JsonSerializerContext
    {
    }
}
