#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Yggdrasil.Rules.Mythic;

namespace Yggdrasil.Protocol
{
    /// <summary>
    /// Converts the v0.3 rules engine to wire DTOs for one seat, and wire commands back to engine inputs.
    /// Private events (the other seat's draws, a hand revealed to the other seat) are left out.
    /// </summary>
    public static class MythicProtocol
    {
        public static V3StateView State(MythicMatch match, int seat)
        {
            MythicSnapshot s = MythicSnapshot.For(match, seat);
            return new V3StateView
            {
                YourSeat = seat, Round = s.Round, Opener = s.Opener, ActiveSeat = s.ActiveSeat, SeatToAct = s.SeatToAct,
                Over = s.Over, Winner = s.Winner, RoundLeader = s.RoundLeader, LaneScores = s.LaneScores, EventCount = s.EventCount,
                Seats = s.Seats.Select(x => new V3SeatView
                {
                    Index = x.Index, Name = x.Name, Energy = x.Energy, SavableEnergy = x.SavableEnergy, PlaysThisRound = x.PlaysThisRound,
                    Passed = x.Passed, Done = x.Done, RoundWins = x.RoundWins, Rally = x.Rally, HandCount = x.HandCount, DeckCount = x.DeckCount,
                    Hand = x.Hand.Select(Card).ToArray(), Gods = x.Gods.Select(Card).ToArray(),
                    Fallen = x.Fallen.Select(f => new V3FallenView { UnitId = f.UnitId, CardId = f.CardId }).ToArray(),
                    Banished = x.Banished.Select(f => new V3FallenView { UnitId = f.UnitId, CardId = f.CardId }).ToArray(),
                }).ToArray(),
                Units = s.Units.Select(u => new V3UnitView
                {
                    UnitId = u.UnitId, CardId = u.CardId, Seat = u.Seat, Lane = u.Lane, Power = u.Power, PrintedPower = u.PrintedPower,
                    BasePower = u.BasePower, Boost = u.Boost, Damage = u.Damage, StrikeBonus = u.StrikeBonus, Stance = u.Stance?.ToString(),
                    Revived = u.Revived, IsToken = u.IsToken,
                    Statuses = u.Statuses.Select(t => new V3StatusView { Name = t.Name, Amount = t.Amount, ThroughRound = t.ThroughRound }).ToArray(),
                }).ToArray(),
                LaneEffects = s.LaneEffects.Select(e => new V3LaneEffectView { Kind = e.Kind.ToString(), Seat = e.Seat, Lane = e.Lane, OwnerSeat = e.OwnerSeat, SourceUnitId = e.SourceUnitId, RoundsLeft = e.RoundsLeft }).ToArray(),
                Rounds = s.Rounds.Select(r => new V3RoundView
                {
                    Round = r.Round, Winner = r.Winner, LaneWinners = r.LaneWinners, Reason = r.Reason, Totals = r.Totals,
                    Scores = new[] { r.Scores[0, 0], r.Scores[0, 1], r.Scores[1, 0], r.Scores[1, 1] },
                }).ToArray(),
                Choice = s.Pending == null ? null : new V3ChoiceView
                {
                    Seat = s.Pending.Seat, Kind = s.Pending.Kind.ToString(), Prompt = s.Pending.Prompt, Options = s.Pending.Options.ToArray(),
                    Min = s.Pending.Min, Max = s.Pending.Max, SourceUnitId = s.Pending.SourceUnitId, Ability = s.Pending.Ability,
                    Effect = s.Pending.Effect, ForcedBy = s.Pending.ForcedBy,
                },
                LegalPlays = s.LegalPlays.Select(p => new V3PlayOptionView { CardInstanceId = p.CardInstanceId, CardId = p.CardId, Lane = p.Lane, Stance = p.Stance.ToString() }).ToArray(),
            };
        }

        static V3CardView Card(MythicHandCard c) => new V3CardView { InstanceId = c.InstanceId, CardId = c.CardId };

        public static V3EventView[] Events(IEnumerable<MythicEvent> events, int seat) =>
            events.Where(e => e.IsVisibleTo(seat)).Select(Event).ToArray();

        public static V3EventView Event(MythicEvent e) => new V3EventView
        {
            Index = e.Index, ActionIndex = e.ActionIndex, Round = e.Round, Kind = e.Kind.ToString(), Seat = e.Seat,
            SourceUnitId = e.SourceUnitId, TargetUnitId = e.TargetUnitId, CardId = e.CardId, CardInstanceId = e.CardInstanceId,
            Lane = e.Lane, ToLane = e.ToLane, Amount = e.Amount, Incoming = e.Incoming, Before = e.Before, After = e.After,
            DamageKind = e.DamageKind?.ToString(), Stance = e.Stance?.ToString(), Status = e.Status, Ability = e.Ability,
            CardIds = e.CardIds?.ToArray(), CardInstanceIds = e.CardInstanceIds?.ToArray(), LaneScores = e.LaneScores, Winner = e.Winner, Text = e.Text,
        };

        /// <summary>The payload for match.v3.resolved: this input's visible events, then the seat's new state.</summary>
        public static V3ResolvedPayload Resolved(MythicMatch match, MythicResult result, int seat) => new V3ResolvedPayload
        {
            ActionIndex = match.Actions.Count - 1,
            Events = Events(result.Events, seat),
            State = State(match, seat),
        };

        /// <summary>Reads "Offense" or "Defense" (any case). Anything else, including a missing stance, is rejected.</summary>
        public static bool TryParseStance(string? value, out PlayStance stance)
        {
            stance = PlayStance.Offense;
            if (string.Equals(value, "Offense", StringComparison.OrdinalIgnoreCase)) return true;
            if (string.Equals(value, "Defense", StringComparison.OrdinalIgnoreCase)) { stance = PlayStance.Defense; return true; }
            return false;
        }

        /// <summary>Turns a play command into an engine action. Returns false with no action when the stance is not Offense or Defense.</summary>
        public static bool TryPlay(int seat, V3PlayPayload payload, out MythicAction? action)
        {
            action = null;
            if (payload == null || !TryParseStance(payload.Stance, out PlayStance stance)) return false;
            action = MythicAction.Play(seat, payload.CardInstanceId, payload.Lane, stance);
            return true;
        }

        /// <summary>Like TryPlay, but throws ArgumentException for an unknown stance.</summary>
        public static MythicAction Play(int seat, V3PlayPayload payload) =>
            TryPlay(seat, payload, out MythicAction? action) ? action! : throw new ArgumentException("Stance must be Offense or Defense, not '" + payload?.Stance + "'.", nameof(payload));

        public static MythicAction Choose(int seat, V3ChoosePayload payload) => MythicAction.Choose(seat, payload.Picks ?? new int[0]);

        public static MythicAction Pass(int seat) => MythicAction.Pass(seat);
    }
}
