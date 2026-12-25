#nullable enable

namespace Yggdrasil.Protocol
{
    // v0.3 match wire contract (two lanes, best of 9). Seats are 0 and 1. Lane 0 is the Offense lane and
    // lane 1 the Defense lane. Stances are "Offense" and "Defense"; a card always takes its lane's stance. The server sends match.v3.resolved after every input with
    // that input's events in resolution order, then the new state for the receiving seat.

    public sealed class V3PlayPayload
    {
        public int CardInstanceId { get; set; }
        public int Lane { get; set; }
        public string? Stance { get; set; }
    }

    /// <summary>A seat's two patron Gods, picked blind before the match: God card ids of one faction.</summary>
    public sealed class V3PatronPicksPayload
    {
        /// <summary>The God placed in the Offense lane.</summary>
        public string? Offense { get; set; }
        /// <summary>The God placed in the Defense lane.</summary>
        public string? Defense { get; set; }
        /// <summary>
        /// The other Gods in the player's deck, which Divine Favour may give. Patrons don't count. Empty: no Favour.
        /// Null (not sent): every other God of the faction. The server checks these against the player's collection.
        /// </summary>
        public string[]? DeckGods { get; set; }
        /// <summary>
        /// The player-built deck the player brings (card ids, 15 by default): mortals and any Gods other than the patrons.
        /// When sent, DeckGods is left out: the deck's Gods are the Divine Favour pantheon. Null: the faction's starter deck.
        /// </summary>
        public string[]? Deck { get; set; }
    }

    public sealed class V3ChoosePayload
    {
        public int[]? Picks { get; set; }
    }

    public sealed class V3EventView
    {
        public int Index { get; set; }
        public int ActionIndex { get; set; }
        public int Round { get; set; }
        public string? Kind { get; set; }
        public int Seat { get; set; } = -1;
        public int SourceUnitId { get; set; } = -1;
        public int TargetUnitId { get; set; } = -1;
        public string? CardId { get; set; }
        public int CardInstanceId { get; set; } = -1;
        public int Lane { get; set; } = -1;
        public int ToLane { get; set; } = -1;
        public int Amount { get; set; }
        /// <summary>Damaged: the hit before it is capped at the target's Power. Amount is the Power actually lost.</summary>
        public int Incoming { get; set; }
        public int Before { get; set; }
        public int After { get; set; }
        public string? DamageKind { get; set; }
        public string? Stance { get; set; }
        public string? Status { get; set; }
        public string? Ability { get; set; }
        public string[]? CardIds { get; set; }
        public int[]? CardInstanceIds { get; set; }
        public int[]? LaneScores { get; set; }
        public int Winner { get; set; } = -1;
        public string? Text { get; set; }
    }

    public sealed class V3ResolvedPayload
    {
        public int ActionIndex { get; set; }
        public V3EventView[]? Events { get; set; }
        public V3StateView? State { get; set; }
    }

    public sealed class V3StateView
    {
        public int YourSeat { get; set; }
        public int Round { get; set; }
        public int Opener { get; set; }
        public int ActiveSeat { get; set; }
        public int SeatToAct { get; set; }
        public bool Over { get; set; }
        public int Winner { get; set; } = -1;
        public int RoundLeader { get; set; } = -1;
        public V3SeatView[]? Seats { get; set; }
        public V3UnitView[]? Units { get; set; }
        public V3LaneEffectView[]? LaneEffects { get; set; }
        /// <summary>[seat * 2 + lane]</summary>
        public int[]? LaneScores { get; set; }
        public V3RoundView[]? Rounds { get; set; }
        public V3ChoiceView? Choice { get; set; }
        public V3PlayOptionView[]? LegalPlays { get; set; }
        public int EventCount { get; set; }
    }

    public sealed class V3SeatView
    {
        public int Index { get; set; }
        public string? Name { get; set; }
        public int Energy { get; set; }
        public int SavableEnergy { get; set; }
        public int PlaysThisRound { get; set; }
        public bool Passed { get; set; }
        public bool Done { get; set; }
        public int RoundWins { get; set; }
        public bool Rally { get; set; }
        public int HandCount { get; set; }
        public int DeckCount { get; set; }
        public V3CardView[]? Hand { get; set; }
        /// <summary>Patron God ids: [0] Offense lane, [1] Defense lane.</summary>
        public string[]? Patrons { get; set; }
        /// <summary>Gods still kept aside. Which one Divine Favour gives is hidden from the other seat.</summary>
        public int PantheonCount { get; set; }
        public int FavoursReceived { get; set; }
        /// <summary>Divine Favours this seat can still receive this match.</summary>
        public int FavoursLeft { get; set; }
        public V3FallenView[]? Fallen { get; set; }
        public V3FallenView[]? Banished { get; set; }
    }

    public sealed class V3CardView
    {
        public int InstanceId { get; set; }
        public string? CardId { get; set; }
    }

    public sealed class V3FallenView
    {
        public int UnitId { get; set; }
        public string? CardId { get; set; }
    }

    public sealed class V3UnitView
    {
        public int UnitId { get; set; }
        public string? CardId { get; set; }
        public int Seat { get; set; }
        public int Lane { get; set; }
        public int Power { get; set; }
        public int PrintedPower { get; set; }
        public int BasePower { get; set; }
        public int Boost { get; set; }
        public int Damage { get; set; }
        public int StrikeBonus { get; set; }
        public string? Stance { get; set; }
        public bool Revived { get; set; }
        public bool IsToken { get; set; }
        public V3StatusView[]? Statuses { get; set; }
    }

    public sealed class V3StatusView
    {
        public string? Name { get; set; }
        public int Amount { get; set; }
        public int ThroughRound { get; set; }
    }

    public sealed class V3LaneEffectView
    {
        public string? Kind { get; set; }
        public int Seat { get; set; }
        public int Lane { get; set; }
        public int OwnerSeat { get; set; }
        public int SourceUnitId { get; set; }
        public int RoundsLeft { get; set; }
    }

    public sealed class V3RoundView
    {
        public int Round { get; set; }
        public int Winner { get; set; } = -1;
        public int[]? LaneWinners { get; set; }
        /// <summary>[seat * 2 + lane]</summary>
        public int[]? Scores { get; set; }
        public int[]? Totals { get; set; }
        public string? Reason { get; set; }
    }

    public sealed class V3ChoiceView
    {
        public int Seat { get; set; }
        public string? Kind { get; set; }
        public string? Prompt { get; set; }
        public int[]? Options { get; set; }
        public int Min { get; set; }
        public int Max { get; set; }
        public int SourceUnitId { get; set; } = -1;
        public string? Ability { get; set; }
        public string? Effect { get; set; }
        public int ForcedBy { get; set; } = -1;
    }

    public sealed class V3PlayOptionView
    {
        public int CardInstanceId { get; set; }
        public string? CardId { get; set; }
        public int Lane { get; set; }
        public string? Stance { get; set; }
    }
}
