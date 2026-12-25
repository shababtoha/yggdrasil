#nullable disable
using System.Collections.Generic;
using System.Linq;

namespace Yggdrasil.Rules.Mythic
{
    /// <summary>
    /// What one seat may see of a match right now: its own hand, both seats' patron Gods,
    /// the board, scores, the pending choice when it is this seat's, and its legal plays.
    /// The opponent's hand shows only as a count, plus any cards this seat has been shown.
    /// </summary>
    public sealed class MythicSnapshot
    {
        public int Viewer;
        public int Round;
        public int Opener;
        public int ActiveSeat;
        public int SeatToAct;
        public bool Over;
        public int Winner = -1;
        public int RoundLeader = -1;
        public SeatSnapshot[] Seats;
        public List<UnitSnapshot> Units = new List<UnitSnapshot>();
        public List<LaneEffectSnapshot> LaneEffects = new List<LaneEffectSnapshot>();
        /// <summary>[seat * 2 + lane]</summary>
        public int[] LaneScores = new int[4];
        public List<RoundRecord> Rounds = new List<RoundRecord>();
        public ChoiceRequest Pending;
        public List<PlayOption> LegalPlays = new List<PlayOption>();
        public int EventCount;

        public static MythicSnapshot For(MythicMatch match, int viewer)
        {
            var s = new MythicSnapshot
            {
                Viewer = viewer, Round = match.Round, Opener = match.Opener, ActiveSeat = match.ActiveSeat, SeatToAct = match.SeatToAct,
                Over = match.Over, Winner = match.Winner, RoundLeader = match.RoundLeader(), EventCount = match.Events.Count,
                Seats = new SeatSnapshot[2], Rounds = match.Rounds.ToList(),
            };
            for (int i = 0; i < 2; i++)
            {
                MythicSeat seat = match.Seats[i];
                bool own = i == viewer;
                MythicSeat other = match.Seats[1 - i];
                s.Seats[i] = new SeatSnapshot
                {
                    Index = i, Name = seat.Name, Energy = seat.Energy, SavableEnergy = seat.SavableEnergy, PlaysThisRound = seat.PlaysThisRound,
                    Passed = seat.Passed, Done = seat.Done, RoundWins = seat.RoundWins, Rally = seat.Rally,
                    HandCount = seat.Hand.Count, DeckCount = seat.Deck.Count,
                    Hand = own ? seat.Hand.ToList() : seat.Hand.Where(c => match.Seats[viewer].KnownOpponentCards.Contains(c.InstanceId)).ToList(),
                    Patrons = seat.Patrons.ToArray(), PantheonCount = own ? seat.PantheonCount : -1, FavoursReceived = seat.FavoursReceived,
                    FavoursLeft = own ? System.Math.Max(0, System.Math.Min(seat.PantheonCount, match.GodRules.DivineFavourMax - seat.FavoursReceived)) : -1,
                    Fallen = seat.Fallen.Select(u => new FallenSnapshot { UnitId = u.Id, CardId = u.CardId }).ToList(),
                    Banished = seat.Banished.Select(u => new FallenSnapshot { UnitId = u.Id, CardId = u.CardId }).ToList(),
                };
                for (int lane = 0; lane < MythicMatch.Lanes; lane++) s.LaneScores[i * 2 + lane] = match.LaneScore(i, lane);
            }
            foreach (MythicUnit u in match.Units)
                s.Units.Add(new UnitSnapshot
                {
                    UnitId = u.Id, CardId = u.CardId, Name = u.Name, Seat = u.Seat, Lane = u.Lane, Power = u.Power, PrintedPower = u.Card.Power,
                    BasePower = u.BasePower, Boost = u.Boost, Damage = u.Damage, Stance = u.Stance, Revived = u.Revived, IsToken = u.IsToken,
                    StrikeBonus = u.IsRoman ? match.StrikeBonus(u) : 0, Statuses = u.Statuses(),
                });
            foreach (LaneEffect e in match.LaneEffects.Where(match.Active))
                s.LaneEffects.Add(new LaneEffectSnapshot { Kind = e.Kind, Seat = e.Seat, Lane = e.Lane, OwnerSeat = e.OwnerSeat, SourceUnitId = e.SourceUnitId, RoundsLeft = e.RoundsLeft(match.Round) });
            if (match.Pending != null && match.Pending.Seat == viewer) s.Pending = match.Pending;
            s.LegalPlays = match.LegalPlays(viewer);
            return s;
        }
    }

    public sealed class SeatSnapshot
    {
        public int Index;
        public string Name;
        public int Energy;
        public int SavableEnergy;
        public int PlaysThisRound;
        public bool Passed;
        public bool Done;
        public int RoundWins;
        public bool Rally;
        public int HandCount;
        public int DeckCount;
        /// <summary>Your own hand, or the opponent cards you have been shown.</summary>
        public List<MythicHandCard> Hand;
        /// <summary>Patron God ids: [0] Offense lane, [1] Defense lane.</summary>
        public string[] Patrons;
        /// <summary>Gods from the deck still kept aside for Divine Favour. -1 for the opponent: it would reveal part of their deck.</summary>
        public int PantheonCount;
        public int FavoursReceived;
        /// <summary>Divine Favours this seat can still receive this match. -1 for the opponent.</summary>
        public int FavoursLeft;
        public List<FallenSnapshot> Fallen;
        public List<FallenSnapshot> Banished;
    }

    public sealed class FallenSnapshot
    {
        public int UnitId;
        public string CardId;
    }

    public sealed class UnitSnapshot
    {
        public int UnitId;
        public string CardId;
        public string Name;
        public int Seat;
        public int Lane;
        public int Power;
        public int PrintedPower;
        public int BasePower;
        public int Boost;
        public int Damage;
        public int StrikeBonus;
        public PlayStance? Stance;
        public bool Revived;
        public bool IsToken;
        public List<UnitStatus> Statuses;
    }

    public sealed class LaneEffectSnapshot
    {
        public LaneEffectKind Kind;
        public int Seat;
        public int Lane;
        public int OwnerSeat;
        public int SourceUnitId;
        public int RoundsLeft;
    }
}
