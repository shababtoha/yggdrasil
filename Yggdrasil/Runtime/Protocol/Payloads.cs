#nullable enable
using System.Collections.Generic;

namespace Yggdrasil.Protocol
{
    public sealed class EmptyPayload
    {
    }

    public sealed class ErrorPayload
    {
        public string? Code { get; set; }
        public string? Message { get; set; }
    }

    public sealed class HelloPayload
    {
        public string? Token { get; set; }
    }

    public sealed class WelcomePayload
    {
        public string? PlayerId { get; set; }
        public string? DisplayName { get; set; }
        public int Rating { get; set; }
        public int Protocol { get; set; }
        public int HeartbeatSeconds { get; set; }
        public string? MatchId { get; set; }
        public string? RematchMatchId { get; set; }
        public string? RoomCode { get; set; }
        public string? Queued { get; set; }
    }

    public sealed class PingPayload
    {
        public string? Nonce { get; set; }
    }

    public sealed class PongPayload
    {
        public string? Nonce { get; set; }
        public bool? Ok { get; set; }
    }

    public sealed class ByePayload
    {
        public string? Reason { get; set; }
    }

    public sealed class ResumeCommand
    {
        public long AfterSeq { get; set; }
    }

    public sealed class ResumeResult
    {
        public string? MatchId { get; set; }
        public string? YourSeat { get; set; }
        public long CurrentSeq { get; set; }
        public MatchView? Snapshot { get; set; }
        public Envelope[]? Events { get; set; }
    }

    public sealed class QueueJoinPayload
    {
        public string? Mode { get; set; }
    }

    public sealed class QueueResult
    {
        public bool Queued { get; set; }
        public string? Mode { get; set; }
        public bool? Matched { get; set; }
        public string? MatchId { get; set; }
    }

    public sealed class QueueMatchedPayload
    {
        public string? MatchId { get; set; }
        public string? Mode { get; set; }
        public string? YourSeat { get; set; }
        public string? YourName { get; set; }
        public string? OpponentName { get; set; }
        public PlayerRef? You { get; set; }
        public PlayerRef? Opponent { get; set; }
        public bool? Rematch { get; set; }
        public string? PreviousMatchId { get; set; }
    }

    public sealed class PlayerRef
    {
        public string? PlayerId { get; set; }
        public string? DisplayName { get; set; }
        public string? Name { get; set; }
    }

    public sealed class LeaveResult
    {
        public bool Left { get; set; }
    }

    public sealed class RoomJoinPayload
    {
        public string? Code { get; set; }
    }

    public sealed class RoomState
    {
        public string? RoomId { get; set; }
        public string? Code { get; set; }
        public PlayerRef? Host { get; set; }
        public PlayerRef? Guest { get; set; }
        public bool? Closed { get; set; }
    }

    public sealed class RoomStartResult
    {
        public string? MatchId { get; set; }
        public string? Mode { get; set; }
    }

    public sealed class MulliganPayload
    {
        public string[]? CardIds { get; set; }
    }

    public sealed class PlayPayload
    {
        public string? CardId { get; set; }
        public string? Lane { get; set; }
        public int Index { get; set; }
    }

    public sealed class TargetPayload
    {
        public int UnitId { get; set; }
    }

    public sealed class MovePayload
    {
        public bool Retreat { get; set; }
    }

    public sealed class ResurrectPayload
    {
        public int UnitId { get; set; }
        public string? Lane { get; set; }
        public int Index { get; set; }
    }

    public sealed class ForecastPayload
    {
        public int Index { get; set; }
        public bool Bottom { get; set; }
    }

    public sealed class DiscardPayload
    {
        public int Index { get; set; }
    }

    public sealed class AcceptedPayload
    {
        public bool Accepted { get; set; }
        public bool? Rematch { get; set; }
    }

    public sealed class RematchAcceptResult
    {
        public bool Accepted { get; set; }
        public bool Waiting { get; set; }
        public bool? Matched { get; set; }
        public string? MatchId { get; set; }
        public string? PreviousMatchId { get; set; }
        public string? ExpiresAt { get; set; }
    }

    public sealed class RematchNotice
    {
        public string? MatchId { get; set; }
        public string? Reason { get; set; }
        public string? Seat { get; set; }
        public string? PlayerId { get; set; }
        public string? DisplayName { get; set; }
        public string? Name { get; set; }
        public string? ExpiresAt { get; set; }
    }

    public class MatchView
    {
        public string? YourSeat { get; set; }
        public string? Phase { get; set; }
        public bool AwaitingYou { get; set; }
        public string? PromptSeat { get; set; }
        public string? OpeningSeat { get; set; }
        public int Round { get; set; }
        public int RoundLimit { get; set; }
        public int YourEnergy { get; set; }
        public int OpponentEnergy { get; set; }
        public int YourGlory { get; set; }
        public int OpponentGlory { get; set; }
        public string? YourName { get; set; }
        public string? OpponentName { get; set; }
        public HandCard[]? YourHand { get; set; }
        public int OpponentHandCount { get; set; }
        public UnitView[]? Units { get; set; }
        public int[]? LegalTargets { get; set; }
        public bool CanPass { get; set; }
        public bool CanFinish { get; set; }
        public bool CanSkip { get; set; }
        public int ForecastChoices { get; set; }
        public LaneEffectView[]? LaneEffects { get; set; }
        public int[]? BanishedUnitIds { get; set; }
        public bool GameOver { get; set; }
        public string? Outcome { get; set; }
        public string? WinnerSeat { get; set; }
        public string? Reason { get; set; }
        public string? Message { get; set; }
    }

    public sealed class HandCard
    {
        public string? CardId { get; set; }
        public string? Name { get; set; }
        public string? Faction { get; set; }
        public string? ClassTag { get; set; }
        public string? Tier { get; set; }
        public int Energy { get; set; }
        public int Power { get; set; }
        public string? Offense { get; set; }
        public string? Defense { get; set; }
        public bool OffenseLegal { get; set; }
        public bool DefenseLegal { get; set; }
    }

    public sealed class UnitView
    {
        public int UnitId { get; set; }
        public string? CardId { get; set; }
        public string? Name { get; set; }
        public string? Owner { get; set; }
        public bool Yours { get; set; }
        public string? Lane { get; set; }
        public int Slot { get; set; }
        public int Order { get; set; }
        public int Power { get; set; }
        public int MaxPower { get; set; }
        public string? ClassTag { get; set; }
        public string? Tier { get; set; }
        public bool Ward { get; set; }
        public int Armor { get; set; }
        public bool Shield { get; set; }
        public bool FireImmune { get; set; }
        public bool HalvePhysical { get; set; }
        public bool HalveAllDamage { get; set; }
        public bool InterceptArmed { get; set; }
        public int? HunterMasterId { get; set; }
    }

    public sealed class LaneEffectView
    {
        public int EngineLane { get; set; }
        public string? Kind { get; set; }
        public int Remaining { get; set; }
        public int ExpiresAfterRound { get; set; }
    }

    public sealed class LanePayload
    {
        public int EngineLane { get; set; }
    }

    public sealed class MatchStartedPayload : MatchView
    {
        public string? Catalog { get; set; }
        public string? YourFaction { get; set; }
        public string? OpponentFaction { get; set; }
        public string? Mode { get; set; }
        public int SlotsPerLane { get; set; }
        public LaneInfo[]? Lanes { get; set; }
        public int[]? Checkpoints { get; set; }
        public Dictionary<string, PlayerRef>? Seats { get; set; }
    }

    public sealed class LaneInfo
    {
        public string? Id { get; set; }
        public int EngineLane { get; set; }
    }

    public sealed class CardPlayedPayload
    {
        public string? Seat { get; set; }
        public string? PlayerName { get; set; }
        public string? CardId { get; set; }
        public string? Name { get; set; }
        public string? Tier { get; set; }
        public string? Lane { get; set; }
        public int Slot { get; set; }
        public int UnitId { get; set; }
        public int Energy { get; set; }
        public int Power { get; set; }
        public string? Mode { get; set; }
    }

    public sealed class UnitMovedPayload
    {
        public int UnitId { get; set; }
        public string? CardId { get; set; }
        public string? FromLane { get; set; }
        public int FromSlot { get; set; }
        public string? ToLane { get; set; }
        public int ToSlot { get; set; }
    }

    public sealed class CombatResolvedPayload
    {
        public int UnitId { get; set; }
        public string? CardId { get; set; }
        public int Damage { get; set; }
        public bool Defeated { get; set; }
        public int RemainingPower { get; set; }
    }

    public sealed class AbilityTriggeredPayload
    {
        public string? Seat { get; set; }
        public string? Name { get; set; }
        public string? CardId { get; set; }
        public string? Ability { get; set; }
        public string? Detail { get; set; }
    }

    public sealed class TurnPayload
    {
        public string? Seat { get; set; }
        public string? Name { get; set; }
        public int Round { get; set; }
        public string? Reason { get; set; }
    }

    public sealed class RoundAdvancedPayload
    {
        public int FromRound { get; set; }
        public int ToRound { get; set; }
        public int GloryA { get; set; }
        public int GloryB { get; set; }
        public bool MatchEnded { get; set; }
    }

    public sealed class GameOverPayload
    {
        public string? Outcome { get; set; }
        public string? WinnerSeat { get; set; }
        public string? WinnerName { get; set; }
        public string? Reason { get; set; }
        public int GloryA { get; set; }
        public int GloryB { get; set; }
        public string? NameA { get; set; }
        public string? NameB { get; set; }
    }

    public sealed class MulliganResolvedPayload
    {
        public string? Seat { get; set; }
        public string? Name { get; set; }
        public int Swapped { get; set; }
    }

    public sealed class OpponentDisconnectedPayload
    {
        public string? Seat { get; set; }
        public string? Name { get; set; }
        public int GraceSeconds { get; set; }
    }

    public sealed class OpponentReconnectedPayload
    {
        public string? Seat { get; set; }
        public string? Name { get; set; }
    }

    public sealed class GuestAuthRequest
    {
        public string? DisplayName { get; set; }
    }

    public sealed class GuestAuthResponse
    {
        public string? AccessToken { get; set; }
        public string? PlayerId { get; set; }
        public string? DisplayName { get; set; }
        public string? ExpiresAt { get; set; }
    }

    public sealed class ServiceInfo
    {
        public string? Service { get; set; }
        public int Protocol { get; set; }
        public string? Websocket { get; set; }
        public string? PublicBaseUrl { get; set; }
        public string? WebsocketUrl { get; set; }
    }

    public sealed class HealthStatus
    {
        public string? Status { get; set; }
    }
}
