#nullable disable
using System.Collections.Generic;

namespace Yggdrasil.Rules.Mythic
{
    public enum MythicEventKind
    {
        MatchStarted,
        RoundStarted,
        EnergyGained,
        CardDrawn,
        TurnStarted,
        CardPlayed,
        AbilityUsed,
        NoTarget,
        Damaged,
        Blocked,
        Immune,
        CannotDealDamage,
        Destroyed,
        Defeated,
        Banished,
        Boosted,
        Healed,
        PowerPaid,
        PowerLost,
        Moved,
        MoveFailed,
        StatusGained,
        StatusRemoved,
        Cleansed,
        Summoned,
        Revived,
        HandRevealed,
        CardReturnedToDeck,
        DeckReordered,
        LaneEffectAdded,
        LaneEffectRemoved,
        LaneEffectTriggered,
        Rally,
        Passed,
        TimedOut,
        LaneLeadChanged,
        RoundEnded,
        MatchEnded,
        MythMoment,
        /// <summary>A God's passive fired: CardId is the God, Ability its passive, Status "Patron" or "Unit", Lane where it works.</summary>
        PatronPassive,
        /// <summary>A round loser took a God from its pantheon into hand. CardId and CardInstanceId are shown only to that seat; Amount is favours left.</summary>
        DivineFavour,
    }

    /// <summary>
    /// One rules event, in the order the engine resolved it. The match screen plays these as a
    /// cause-and-effect sequence. Ids are -1 and numbers 0 when they do not apply.
    /// <see cref="VisibleTo"/> is -1 for public events and a seat index for private ones
    /// (your own draws, a revealed hand); a server must not send private events to the other seat.
    /// </summary>
    public sealed class MythicEvent
    {
        public int Index;
        /// <summary>The action (play, choice, pass) that caused it; -1 for match setup.</summary>
        public int ActionIndex;
        public int Round;
        public MythicEventKind Kind;
        public int Seat = -1;
        public int SourceUnitId = -1;
        public int TargetUnitId = -1;
        public string CardId;
        public int CardInstanceId = -1;
        public int Lane = -1;
        public int ToLane = -1;
        public int Amount;
        /// <summary>Damaged: the hit after Armor, resistances and halving, before it is capped at the target's Power (and before Unbroken). Amount is the Power actually lost.</summary>
        public int Incoming;
        public int Before;
        public int After;
        public DamageKind? DamageKind;
        public PlayStance? Stance;
        public string Status;
        public string Ability;
        public List<string> CardIds;
        public List<int> CardInstanceIds;
        public int[] LaneScores; // RoundEnded: [seat * 2 + lane], same as snapshots. LaneLeadChanged: [seat 0, seat 1] for Lane.
        public int Winner = -1;
        public int VisibleTo = -1;
        /// <summary>A public event whose card is secret: only this seat may see CardId, CardInstanceId, CardIds and Text; others get PublicText.</summary>
        public int CardOwner = -1;
        public string PublicText;
        public string Text;

        public bool IsVisibleTo(int seat) => VisibleTo < 0 || VisibleTo == seat;
        public bool ShowsCardTo(int seat) => CardOwner < 0 || CardOwner == seat;
        public override string ToString() => "[" + Index + "] " + Kind + ": " + Text;
    }

    public enum ChoiceKind { Unit, FallenUnit, HandCard, DeckCard, YesNo }

    /// <summary>
    /// A decision the engine needs before it can continue resolving. Answer it with
    /// <see cref="MythicMatch.Choose"/> from <see cref="Seat"/>. Options are unit ids, fallen
    /// unit ids, card instance ids, or 0/1 for YesNo.
    /// </summary>
    public sealed class ChoiceRequest
    {
        public int Seat;
        public ChoiceKind Kind;
        public string Prompt;
        public List<int> Options = new List<int>();
        public int Min;
        public int Max;
        public int SourceUnitId = -1;
        public string Ability;
        /// <summary>The kind of effect the pick feeds (Damage, Destroy, Move, Ward...), for targeting visuals.</summary>
        public string Effect;
        /// <summary>When a Baldr or Horatius taunt narrowed the targets, the forced unit's id.</summary>
        public int ForcedBy = -1;
        public override string ToString() => Prompt + " [" + string.Join(",", Options) + "] " + Min + ".." + Max;
    }

    public enum MythicActionKind { Play, Choose, Pass, TimeOut }

    /// <summary>One player input. A match is fully determined by its setup, seed and action log.</summary>
    public sealed class MythicAction
    {
        public MythicActionKind Kind;
        public int Seat;
        public int CardInstanceId = -1;
        public int Lane = -1;
        public PlayStance Stance;
        public int[] Picks;

        public static MythicAction Play(int seat, int instanceId, int lane, PlayStance stance) =>
            new MythicAction { Kind = MythicActionKind.Play, Seat = seat, CardInstanceId = instanceId, Lane = lane, Stance = stance };
        public static MythicAction Choose(int seat, params int[] picks) =>
            new MythicAction { Kind = MythicActionKind.Choose, Seat = seat, Picks = picks ?? new int[0] };
        public static MythicAction Pass(int seat) => new MythicAction { Kind = MythicActionKind.Pass, Seat = seat };
        public static MythicAction TimeOut(int seat) => new MythicAction { Kind = MythicActionKind.TimeOut, Seat = seat };
    }

    /// <summary>A card that can legally be played now, in this lane and stance.</summary>
    public readonly struct PlayOption
    {
        public readonly int CardInstanceId;
        public readonly string CardId;
        public readonly int Lane;
        public readonly PlayStance Stance;
        public PlayOption(int instanceId, string cardId, int lane, PlayStance stance) { CardInstanceId = instanceId; CardId = cardId; Lane = lane; Stance = stance; }
        public override string ToString() => CardId + "#" + CardInstanceId + " L" + Lane + " " + Stance;
    }

    public sealed class MythicResult
    {
        public bool Ok;
        public string Error;
        /// <summary>Events this input produced, in order.</summary>
        public List<MythicEvent> Events = new List<MythicEvent>();
        public static MythicResult Fail(string error) => new MythicResult { Ok = false, Error = error };
        public override string ToString() => Ok ? "ok (" + Events.Count + " events)" : "error: " + Error;
    }
}
