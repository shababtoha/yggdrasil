#nullable disable
using System;
using System.Collections.Generic;
using System.Linq;

namespace Yggdrasil.Rules.Mythic
{
    public sealed class MythicSeatSetup
    {
        public string Name = "";
        /// <summary>Mortal card ids (Humans and Heroes). At most 2 copies of a Human and 1 of a Hero.</summary>
        public List<string> Deck = new List<string>();
        /// <summary>The two patron Gods, of one faction: [0] is placed in the Offense lane, [1] in the Defense lane.
        /// The seat's pantheon for Divine Favour is <see cref="DeckGods"/>.</summary>
        public List<string> Gods = new List<string>();
        /// <summary>
        /// The Gods in the player's deck besides the patrons: Divine Favour gives only these, at random. They are never drawn.
        /// Empty or null: no Favour for this seat.
        /// </summary>
        public List<string> DeckGods = new List<string>();
    }

    public sealed class MythicSetup
    {
        public MythicSeatSetup[] Seats = { new MythicSeatSetup(), new MythicSeatSetup() };
        public int Seed;
        /// <summary>Seat that opens round 1. Null tosses a seeded coin.</summary>
        public int? FirstSeat;
        public bool ShuffleDecks = true;
        /// <summary>God system switches and passive numbers. Null uses the defaults.</summary>
        public MythicGodRules GodRules = new MythicGodRules();
        /// <summary>Deck building and opening hand numbers. Null uses the defaults.</summary>
        public MythicDeckRules DeckRules = new MythicDeckRules();
    }

    /// <summary>
    /// Deck building and opening hand numbers. Kept on the setup so a replay uses the values the match was played with.
    /// A player-built deck is <see cref="DeckSize"/> cards of one faction: mortals and any Gods other than the two patrons.
    /// Mortals form the draw pile; the Gods stay out of it and come only through Divine Favour.
    /// </summary>
    public sealed class MythicDeckRules
    {
        /// <summary>Exact deck size, draw pile and Gods together. Null: any size (test setups).</summary>
        public int? DeckSize = 15;
        public int HumanCopies = 2, HeroCopies = 1, GodCopies = 1;
        /// <summary>Most cards of each type a deck may hold. Gods count without the two patrons; heroes are the demigods. Null: no limit.</summary>
        public int? MaxGods = 2, MaxHeroes = 5, MaxHumans = 10;
        /// <summary>Fewest Gods a deck must hold besides the patrons. 0: no minimum.</summary>
        public int MinGods = 0;
        /// <summary>Fewest mortals a deck needs, so there is an opening hand to draw.</summary>
        public int MinMortals = 5;
        public int OpeningHand = 5;
        /// <summary>The opening deal swaps in cards costing CheapCardCost or less until the hand has this many, when the deck has them.</summary>
        public int CheapCardsInOpening = 2, CheapCardCost = 3;

        public static MythicDeckRules Default => new MythicDeckRules();

        /// <summary>No deck size or per-type limits; copy limits stay. For tests and simulations that use every card.</summary>
        public static MythicDeckRules Unlimited => new MythicDeckRules { DeckSize = null, MaxGods = null, MaxHeroes = null, MaxHumans = null };
    }

    public sealed class MythicSeat
    {
        public int Index { get; }
        public string Name { get; internal set; }
        public readonly List<MythicHandCard> Hand = new List<MythicHandCard>();
        public readonly List<MythicHandCard> Deck = new List<MythicHandCard>();
        /// <summary>Patron God ids: [0] Offense lane, [1] Defense lane. Public from the start of the match.</summary>
        public readonly string[] Patrons = new string[2];
        /// <summary>The faction's other Gods, kept aside face down. Divine Favour takes one at random.</summary>
        internal readonly List<MythicCard> Pantheon = new List<MythicCard>();
        public int PantheonCount => Pantheon.Count;
        /// <summary>Gods this seat has received through Divine Favour.</summary>
        public int FavoursReceived { get; internal set; }
        /// <summary>Defeated units that can be revived, oldest first.</summary>
        public readonly List<MythicUnit> Fallen = new List<MythicUnit>();
        public readonly List<MythicUnit> Banished = new List<MythicUnit>();
        /// <summary>Opponent hand cards this seat has seen (Odin, Sigurd, Minerva).</summary>
        public readonly HashSet<int> KnownOpponentCards = new HashSet<int>();
        public int Energy { get; internal set; }
        public int PlaysThisRound { get; internal set; }
        public bool Passed { get; internal set; }
        public int RoundWins { get; internal set; }
        /// <summary>Rally is on: this seat lost the previous round.</summary>
        public bool Rally { get; internal set; }
        public int ConsecutiveTimeouts { get; internal set; }
        public bool Done => Passed || PlaysThisRound >= MythicMatch.PlaysPerRound;
        /// <summary>Energy that would carry into the next round if the round ended now.</summary>
        public int SavableEnergy => Math.Min(MythicMatch.MaxSavedEnergy, Energy);
        internal MythicSeat(int index) { Index = index; }
    }

    public sealed class RoundRecord
    {
        public int Round;
        /// <summary>-1 when nobody won the round.</summary>
        public int Winner = -1;
        public int[] LaneWinners = new int[MythicMatch.Lanes];
        /// <summary>[seat, lane]</summary>
        public int[,] Scores = new int[2, MythicMatch.Lanes];
        public int[] Totals = new int[2];
        public string Reason;
    }

    public enum LaneEffectKind { Flood, Plague, Peace, Oath, Bridge, ChooserOfTheSlain }

    /// <summary>A lasting effect on one side of one lane.</summary>
    public sealed class LaneEffect
    {
        public LaneEffectKind Kind;
        /// <summary>The side it affects: the flooded side, the protected side, or the watched side. Peace covers both sides.</summary>
        public int Seat;
        public int Lane;
        public int OwnerSeat;
        public int SourceUnitId = -1;
        /// <summary>Flood and Plague: rounds whose start triggers it. Others: last round it lasts.</summary>
        public List<int> TriggerRounds = new List<int>();
        public int ThroughRound;
        public bool Used;
        public int RoundsLeft(int round) => Kind == LaneEffectKind.Flood || Kind == LaneEffectKind.Plague
            ? TriggerRounds.Count(r => r >= round) : Math.Max(0, ThroughRound - round + 1);
    }

    public enum MythicPhase { Playing, Choosing, Over }

    /// <summary>
    /// The v0.3 match: two seats, two lanes, best of 9 rounds (first to 5). Every round scores:
    /// more lanes won takes the round, a 1-1 split goes to higher total Power, a full tie scores
    /// for nobody. The round winner opens the next round. Each seat gets 5 Energy a round and
    /// saves up to 2, plays up to two cards a round (Gods included), alternating one card at a time.
    /// Deterministic: the same setup and action log always produce the same match.
    /// </summary>
    public sealed partial class MythicMatch
    {
        public const int Lanes = 2;
        public const int LaneCapacity = 10;
        public const int PlaysPerRound = 2;
        public const int RoundEnergy = 5;
        /// <summary>Catch-up: the loser of the previous round (ties excluded) gets this much extra Energy that round.</summary>
        public const int CatchUpEnergy = 1;
        public const int MaxSavedEnergy = 2;
        public const int RoundsToWin = 5;
        public const int MaxRounds = 9;
        /// <summary>Default opening hand; a match uses <see cref="MythicDeckRules.OpeningHand"/>.</summary>
        public const int OpeningHand = 5;
        public const int CheapCardCost = 3;
        public const int CheapCardsInOpening = 2;
        public MythicDeckRules DeckRules => Setup.DeckRules ?? MythicDeckRules.Default;
        public const int ArmorCap = 3;
        public const int StrikeBonusCap = 2;

        public MythicSetup Setup { get; }
        public readonly MythicSeat[] Seats = { new MythicSeat(0), new MythicSeat(1) };
        public readonly List<MythicUnit> Units = new List<MythicUnit>();
        public readonly List<LaneEffect> LaneEffects = new List<LaneEffect>();
        public readonly List<RoundRecord> Rounds = new List<RoundRecord>();
        public readonly List<MythicEvent> Events = new List<MythicEvent>();
        public readonly List<MythicAction> Actions = new List<MythicAction>();
        public int Round { get; private set; }
        public int Opener { get; private set; }
        public int ActiveSeat { get; private set; }
        /// <summary>Match winner, or -1 for a draw or while the match is on.</summary>
        public int Winner { get; private set; } = -1;
        public MythicPhase Phase => Over ? MythicPhase.Over : Pending != null ? MythicPhase.Choosing : MythicPhase.Playing;
        public bool Over { get; private set; }
        public ChoiceRequest Pending { get; private set; }
        /// <summary>The seat that must act next: the chooser while a choice is pending, else the active seat.</summary>
        public int SeatToAct => Pending != null ? Pending.Seat : ActiveSeat;

        readonly Random random;
        int nextId = 1;
        int actionIndex = -1;
        readonly int[] laneLeaders = { -1, -1 };

        public MythicMatch(MythicSetup setup)
        {
            Setup = setup ?? throw new ArgumentNullException(nameof(setup));
            string error = Validate(setup);
            if (error != null) throw new ArgumentException(error, nameof(setup));
            random = new Random(setup.Seed);
            for (int s = 0; s < 2; s++)
            {
                MythicSeat seat = Seats[s];
                seat.Name = string.IsNullOrEmpty(setup.Seats[s].Name) ? "Player " + (s + 1) : setup.Seats[s].Name;
                foreach (string id in setup.Seats[s].Deck) seat.Deck.Add(new MythicHandCard(nextId++, MythicCatalog.Get(id)));
                SetUpPatrons(seat, setup.Seats[s]);
                if (setup.ShuffleDecks) Shuffle(seat.Deck);
            }
            Emit(new MythicEvent { Kind = MythicEventKind.MatchStarted, Text = Seats[0].Name + " vs " + Seats[1].Name + "." });
            for (int s = 0; s < 2; s++) DealOpening(Seats[s]);
            Opener = setup.FirstSeat ?? (random.Next(2) == 0 ? 0 : 1);
            StartRound();
        }

        /// <summary>Returns an error for a setup the match can't start from, or null.</summary>
        public static string Validate(MythicSetup setup)
        {
            if (setup == null || setup.Seats == null || setup.Seats.Length != 2) return "A match needs two seats.";
            for (int s = 0; s < 2; s++)
            {
                MythicSeatSetup seat = setup.Seats[s];
                if (seat == null || seat.Deck == null || seat.Gods == null) return "Seat " + s + " is missing a deck or Gods.";
                string patronError = ValidatePatrons(seat.Gods);
                if (patronError != null) return "Seat " + s + ": " + patronError;
                foreach (string id in seat.Deck)
                    if (!MythicCatalog.TryGet(id, out MythicCard card) || !card.IsMortal)
                        return "Seat " + s + ": " + id + " can't be in the draw pile; only Mortals and Heroes are drawn.";
                if (seat.DeckGods != null)
                    foreach (string id in seat.DeckGods)
                        if (!MythicCatalog.TryGet(id, out MythicCard card) || !card.IsGod) return "Seat " + s + ": " + id + " is not a God.";
                // The whole deck (draw pile and Gods) follows the same rules as a player-built deck.
                string deckError = MythicDecks.CheckDeck(seat.Deck.Concat(seat.DeckGods ?? new List<string>()).ToList(), seat.Gods, setup.DeckRules);
                if (deckError != null) return "Seat " + s + ": " + deckError;
            }
            return null;
        }

        /// <summary>Rebuilds a match from its setup and action log. Use it for previews, reconnects and audits.</summary>
        public static MythicMatch Replay(MythicSetup setup, IEnumerable<MythicAction> actions)
        {
            var match = new MythicMatch(setup);
            foreach (MythicAction action in actions)
            {
                MythicResult result = match.Apply(action);
                if (!result.Ok) throw new InvalidOperationException("Replay failed at action " + match.Actions.Count + ": " + result.Error);
            }
            return match;
        }

        /// <summary>An independent copy at the same point, for previewing a play before committing it.</summary>
        public MythicMatch Fork() => Replay(Setup, Actions);

        public MythicResult Apply(MythicAction action)
        {
            if (action == null) return MythicResult.Fail("No action.");
            switch (action.Kind)
            {
                case MythicActionKind.Play: return Play(action.Seat, action.CardInstanceId, action.Lane, action.Stance);
                case MythicActionKind.Choose: return Choose(action.Seat, action.Picks);
                case MythicActionKind.Pass: return Pass(action.Seat);
                case MythicActionKind.TimeOut: return TimeOut(action.Seat);
                default: return MythicResult.Fail("Unknown action.");
            }
        }

        // ------------------------------------------------------------------ queries

        public MythicUnit Unit(int id) => Units.Find(u => u.Id == id);
        public MythicUnit FallenUnit(int id) => Seats[0].Fallen.Find(u => u.Id == id) ?? Seats[1].Fallen.Find(u => u.Id == id);
        public List<MythicUnit> UnitsIn(int seat, int lane) => Units.FindAll(u => u.Seat == seat && u.Lane == lane);
        public int LaneScore(int seat, int lane) => UnitsIn(seat, lane).Sum(u => u.Power);
        public int TotalPower(int seat) => Units.Where(u => u.Seat == seat).Sum(u => u.Power);
        public bool LaneHasRoom(int seat, int lane) => lane >= 0 && lane < Lanes && UnitsIn(seat, lane).Count < LaneCapacity;
        public int RoundLeader() => RoundWinnerFor(out _, out _);
        public LaneEffect Effect(LaneEffectKind kind, int seat, int lane) =>
            LaneEffects.Find(e => e.Kind == kind && e.Seat == seat && e.Lane == lane && Active(e));

        public MythicHandCard FindPlayable(int seat, int instanceId) =>
            Seats[seat].Hand.Find(c => c.InstanceId == instanceId);

        public string WhyCannotPlay(int seat, int instanceId, int lane)
        {
            if (Over) return "The match is over.";
            if (seat < 0 || seat > 1) return "No such seat.";
            if (Pending != null) return "Finish the current choice first.";
            if (seat != ActiveSeat) return "It is not your turn.";
            MythicSeat s = Seats[seat];
            if (s.Passed) return "You passed this round.";
            if (s.PlaysThisRound >= PlaysPerRound) return "You already played " + PlaysPerRound + " cards this round.";
            MythicHandCard card = FindPlayable(seat, instanceId);
            if (card == null) return "That card is not in your hand or God reserve.";
            if (card.Card.Cost > s.Energy) return card.Card.Name + " costs " + card.Card.Cost + " Energy; you have " + s.Energy + ".";
            if (lane < 0 || lane >= Lanes) return "No such lane.";
            if (!LaneHasRoom(seat, lane)) return "The " + LaneName(lane) + " is full.";
            return null;
        }

        public bool CanPlay(int seat, int instanceId, int lane) => WhyCannotPlay(seat, instanceId, lane) == null;

        /// <summary>Every legal play for this seat right now. Empty when it is not this seat's turn.</summary>
        public List<PlayOption> LegalPlays(int seat)
        {
            var list = new List<PlayOption>();
            if (Over || Pending != null || seat != ActiveSeat || Seats[seat].Done) return list;
            foreach (MythicHandCard card in Seats[seat].Hand)
                for (int lane = 0; lane < Lanes; lane++)
                    if (CanPlay(seat, card.InstanceId, lane))
                    {
                        list.Add(new PlayOption(card.InstanceId, card.CardId, lane, LaneStance(lane)));
                        PlayStance other = LaneStance(1 - lane);
                        if (StanceAllowed(seat, lane, other)) list.Add(new PlayOption(card.InstanceId, card.CardId, lane, other));
                    }
            return list;
        }

        /// <summary>The mode every card played into this lane takes: lane 0 is the Offense lane, lane 1 the Defense lane.</summary>
        public static PlayStance LaneStance(int lane) => lane == 0 ? PlayStance.Offense : PlayStance.Defense;

        /// <summary>"Offense lane" or "Defense lane".</summary>
        public static string LaneName(int lane) => lane == 0 ? "Offense lane" : "Defense lane";

        // ------------------------------------------------------------------ inputs

        public MythicResult Play(int seat, int instanceId, int lane, PlayStance stance)
        {
            string error = WhyCannotPlay(seat, instanceId, lane);
            if (error != null) return MythicResult.Fail(error);
            if (stance != PlayStance.Offense && stance != PlayStance.Defense) return MythicResult.Fail("Choose Offense or Defense.");
            if (!StanceAllowed(seat, lane, stance)) return MythicResult.Fail("Cards played in the " + LaneName(lane) + " use " + LaneStance(lane) + ".");
            int first = BeginAction(MythicAction.Play(seat, instanceId, lane, stance));
            playingSeat = seat;
            MythicSeat s = Seats[seat];
            MythicHandCard card = FindPlayable(seat, instanceId);
            int before = s.Energy;
            s.Energy -= card.Card.Cost;
            s.Hand.Remove(card);
            s.PlaysThisRound++;
            MythicUnit unit = CreateUnit(card.Card, seat, lane);
            unit.Stance = stance;
            Emit(new MythicEvent
            {
                Kind = MythicEventKind.CardPlayed, Seat = seat, SourceUnitId = unit.Id, CardId = card.CardId, CardInstanceId = instanceId,
                Lane = lane, Stance = stance, Before = before, After = s.Energy, Amount = card.Card.Cost,
                Ability = stance == PlayStance.Offense ? card.Card.OffenseName : card.Card.DefenseName,
                Text = s.Name + " played " + card.Card.Name + " in the " + LaneName(lane) + (stance != LaneStance(lane) ? " (" + stance + ")" : "") + "."
            });
            EnterBoard(unit, true);
            PatronsOnPlay(unit);
            unit.LastDeedArmed = stance == PlayStance.Offense && (card.CardId == "NO04" || card.CardId == "NO07");
            MythicAbilities.Script script = MythicAbilities.For(card.CardId, stance);
            var ctx = new AbilityContext(this, unit, stance == PlayStance.Offense ? card.Card.OffenseName : card.Card.DefenseName);
            Emit(new MythicEvent { Kind = MythicEventKind.AbilityUsed, Seat = seat, SourceUnitId = unit.Id, CardId = unit.CardId, Lane = lane, Stance = stance, Ability = ctx.Ability, Text = unit.Name + " used " + ctx.Ability + "." });
            Enqueue(ctx, script(ctx));
            RunScripts(FinishAction);
            return Done(first);
        }

        public MythicResult Choose(int seat, int[] picks)
        {
            if (Over) return MythicResult.Fail("The match is over.");
            if (Pending == null) return MythicResult.Fail("Nothing to choose.");
            if (seat != Pending.Seat) return MythicResult.Fail("It is not your choice.");
            picks = picks ?? new int[0];
            if (picks.Length < Pending.Min || picks.Length > Pending.Max)
                return MythicResult.Fail(Pending.Min == Pending.Max ? "Choose " + Pending.Min + "." : "Choose " + Pending.Min + " to " + Pending.Max + ".");
            if (picks.Distinct().Count() != picks.Length) return MythicResult.Fail("Choose different options.");
            foreach (int pick in picks)
                if (!Pending.Options.Contains(pick)) return MythicResult.Fail("That is not a legal choice.");
            int first = BeginAction(MythicAction.Choose(seat, picks));
            current.Context.Answer = picks;
            Pending = null;
            RunScripts(afterScripts);
            return Done(first);
        }

        public MythicResult Pass(int seat)
        {
            if (Over) return MythicResult.Fail("The match is over.");
            if (Pending != null) return MythicResult.Fail("Finish the current choice first.");
            if (seat != ActiveSeat) return MythicResult.Fail("It is not your turn.");
            if (Seats[seat].Done) return MythicResult.Fail("You are already done this round.");
            int first = BeginAction(MythicAction.Pass(seat));
            DoPass(seat);
            return Done(first);
        }

        /// <summary>The turn timer ran out. The turn goes to the opponent; a second timeout in a row passes.</summary>
        public MythicResult TimeOut(int seat)
        {
            if (Over) return MythicResult.Fail("The match is over.");
            if (seat != SeatToAct) return MythicResult.Fail("It is not your turn.");
            int first = BeginAction(MythicAction.TimeOut(seat));
            MythicSeat s = Seats[seat];
            s.ConsecutiveTimeouts++;
            Emit(new MythicEvent { Kind = MythicEventKind.TimedOut, Seat = seat, Amount = s.ConsecutiveTimeouts, Text = s.Name + " ran out of time." });
            if (Pending != null)
            {
                // Resolve the open choice with the first legal options so the play still finishes.
                ChoiceRequest request = Pending;
                current.Context.Answer = request.Options.Take(request.Min).ToArray();
                Pending = null;
                RunScripts(afterScripts);
            }
            else if (s.ConsecutiveTimeouts >= 2 || Seats[1 - seat].Done) DoPass(seat);
            else NextTurn(seat);
            return Done(first);
        }

        int BeginAction(MythicAction action)
        {
            Actions.Add(action);
            actionIndex = Actions.Count - 1;
            if (action.Kind != MythicActionKind.TimeOut) Seats[action.Seat].ConsecutiveTimeouts = 0;
            return Events.Count;
        }

        MythicResult Done(int firstEvent)
        {
            var result = new MythicResult { Ok = true };
            for (int i = firstEvent; i < Events.Count; i++) result.Events.Add(Events[i]);
            return result;
        }

        void DoPass(int seat)
        {
            MythicSeat s = Seats[seat];
            s.Passed = true;
            Emit(new MythicEvent { Kind = MythicEventKind.Passed, Seat = seat, Amount = s.SavableEnergy, Text = s.Name + " passed with " + s.SavableEnergy + " Energy saved." });
            NextTurn(seat);
        }

        void FinishAction()
        {
            EmitLeadChanges();
            NextTurn(lastActor);
        }

        int playingSeat;
        int lastActor => playingSeat;

        void NextTurn(int last)
        {
            if (Over) return;
            int other = 1 - last;
            if (!Seats[other].Done) ActiveSeat = other;
            else if (!Seats[last].Done) ActiveSeat = last;
            else { EndRound(); return; }
            Emit(new MythicEvent { Kind = MythicEventKind.TurnStarted, Seat = ActiveSeat, Text = Seats[ActiveSeat].Name + "'s turn." });
        }

        // ------------------------------------------------------------------ rounds

        void DealOpening(MythicSeat seat)
        {
            MythicDeckRules rules = DeckRules;
            int cheapCost = rules.CheapCardCost;
            for (int i = 0; i < rules.OpeningHand && seat.Deck.Count > 0; i++) DrawCard(seat, false);
            // Opening deal guarantee: at least two cards that cost 3 or less, when the deck has them.
            while (seat.Hand.Count(c => c.Card.Cost <= cheapCost) < rules.CheapCardsInOpening && seat.Hand.Any(c => c.Card.Cost > cheapCost))
            {
                List<MythicHandCard> cheap = seat.Deck.FindAll(c => c.Card.Cost <= cheapCost);
                if (cheap.Count == 0) break;
                MythicHandCard swapOut = seat.Hand.Where(c => c.Card.Cost > cheapCost).OrderByDescending(c => c.Card.Cost).ThenBy(c => c.InstanceId).First();
                MythicHandCard swapIn = cheap[random.Next(cheap.Count)];
                seat.Hand.Remove(swapOut);
                seat.Deck.Remove(swapIn);
                seat.Hand.Add(swapIn);
                seat.Deck.Insert(random.Next(seat.Deck.Count + 1), swapOut);
            }
            Emit(new MythicEvent
            {
                Kind = MythicEventKind.CardDrawn, Seat = seat.Index, Amount = seat.Hand.Count, VisibleTo = seat.Index,
                CardIds = seat.Hand.Select(c => c.CardId).ToList(), CardInstanceIds = seat.Hand.Select(c => c.InstanceId).ToList(),
                Text = seat.Name + " drew an opening hand of " + seat.Hand.Count + "."
            });
        }

        internal MythicHandCard DrawCard(MythicSeat seat, bool emit = true)
        {
            if (seat.Deck.Count == 0) return null;
            MythicHandCard card = seat.Deck[0];
            seat.Deck.RemoveAt(0);
            seat.Hand.Add(card);
            if (emit)
                Emit(new MythicEvent
                {
                    Kind = MythicEventKind.CardDrawn, Seat = seat.Index, Amount = 1, VisibleTo = seat.Index, CardId = card.CardId,
                    CardInstanceId = card.InstanceId, CardIds = new List<string> { card.CardId }, CardInstanceIds = new List<int> { card.InstanceId },
                    Text = seat.Name + " drew " + card.Card.Name + "."
                });
            return card;
        }

        void StartRound()
        {
            Round++;
            Emit(new MythicEvent { Kind = MythicEventKind.RoundStarted, Seat = Opener, Text = "Round " + Round + ". " + Seats[Opener].Name + " opens." });
            for (int s = 0; s < 2; s++)
            {
                MythicSeat seat = Seats[s];
                int saved = Round == 1 ? 0 : Math.Min(MaxSavedEnergy, seat.Energy);
                int catchUp = seat.Rally ? CatchUpEnergy : 0;
                seat.Energy = saved + RoundEnergy + catchUp;
                seat.PlaysThisRound = 0;
                seat.Passed = false;
                Emit(new MythicEvent { Kind = MythicEventKind.EnergyGained, Seat = s, Amount = RoundEnergy + catchUp, Before = saved, After = seat.Energy, Text = seat.Name + " has " + seat.Energy + " Energy (" + saved + " saved" + (catchUp > 0 ? ", +" + catchUp + " catch-up" : "") + ")." });
                if (Round > 1) DrawCard(seat);
                DivineFavour(seat);
                if (seat.Rally) Emit(new MythicEvent { Kind = MythicEventKind.Rally, Seat = s, Text = seat.Name + " lost the last round: Rally is on." });
            }
            foreach (MythicUnit unit in Units)
                unit.ArmorGrants.RemoveAll(g => g.Value < Round);
            LaneEffects.RemoveAll(e => !Active(e));
            foreach (LaneEffect effect in LaneEffects.ToList())
            {
                if ((effect.Kind != LaneEffectKind.Flood && effect.Kind != LaneEffectKind.Plague) || !effect.TriggerRounds.Contains(Round)) continue;
                bool flood = effect.Kind == LaneEffectKind.Flood;
                Emit(new MythicEvent { Kind = MythicEventKind.LaneEffectTriggered, Seat = effect.Seat, Lane = effect.Lane, Status = effect.Kind.ToString(), Text = (flood ? "The Flood" : "Apollo's plague") + " strikes the " + LaneName(effect.Lane) + "." });
                foreach (MythicUnit victim in UnitsIn(effect.Seat, effect.Lane))
                    if (victim.OnBoard)
                        DealDamage(null, effect.OwnerSeat, victim, 1, flood ? DamageKind.Water : DamageKind.Physical,
                            (flood ? DamageFlags.None : DamageFlags.Ranged) | DamageFlags.Repeating, flood ? "Tidal Wave" : "Plague Arrows");
            }
            LaneEffects.RemoveAll(e => !Active(e));
            PatronsAtRoundStart();
            EmitLeadChanges();
            RunScripts(BeginFirstTurn);
        }

        void BeginFirstTurn()
        {
            if (Over) return;
            ActiveSeat = Opener;
            Emit(new MythicEvent { Kind = MythicEventKind.TurnStarted, Seat = ActiveSeat, Text = Seats[ActiveSeat].Name + "'s turn." });
        }

        int RoundWinnerFor(out int[] laneWinners, out string reason)
        {
            laneWinners = new int[Lanes];
            int[] lanesWon = new int[2];
            for (int lane = 0; lane < Lanes; lane++)
            {
                int a = LaneScore(0, lane), b = LaneScore(1, lane);
                laneWinners[lane] = a > b ? 0 : b > a ? 1 : -1;
                if (laneWinners[lane] >= 0) lanesWon[laneWinners[lane]]++;
            }
            if (lanesWon[0] != lanesWon[1])
            {
                int w = lanesWon[0] > lanesWon[1] ? 0 : 1;
                reason = lanesWon[w] == Lanes ? "both lanes" : "more lanes";
                return w;
            }
            int t0 = TotalPower(0), t1 = TotalPower(1);
            if (t0 != t1)
            {
                reason = "Power " + Math.Max(t0, t1) + " to " + Math.Min(t0, t1);
                return t0 > t1 ? 0 : 1;
            }
            reason = "a full tie";
            return -1;
        }

        void EndRound()
        {
            PatronsAtRoundEnd();
            // Bloodied (Berserker): a wounded unit deals 1 to an enemy in its lane, before scoring.
            foreach (MythicUnit unit in Units.Where(u => u.OnBoard && u.Has(Passive.Bloodied)).OrderBy(u => u.Id).ToList())
            {
                if (!unit.OnBoard || !unit.Wounded) continue;
                MythicUnit target = BloodiedTarget(unit);
                if (target == null) continue;
                Emit(new MythicEvent { Kind = MythicEventKind.AbilityUsed, Seat = unit.Seat, SourceUnitId = unit.Id, CardId = unit.CardId, Lane = unit.Lane, Ability = "Bloodied", Text = unit.Name + " is Bloodied and lashes out." });
                DealDamage(unit, unit.Seat, target, 1, DamageKind.Physical, DamageFlags.Repeating, "Bloodied");
            }

            // Agamemnon's Mustered Host checks at round end, before scoring.
            foreach (MythicUnit unit in Units.ToList())
                if (unit.OnBoard && unit.Has(Passive.MusteredHost) && unit.PassiveBoostGained < 2 &&
                    UnitsIn(unit.Seat, unit.Lane).Count(u => u != unit && u.IsHuman && u.Card.Faction == MythicCatalog.Greek) >= 2)
                {
                    if (Boost(unit, unit, 1, "Mustered Host") > 0) unit.PassiveBoostGained++;
                }
            var record = new RoundRecord { Round = Round };
            record.Winner = RoundWinnerFor(out record.LaneWinners, out record.Reason);
            for (int s = 0; s < 2; s++)
            {
                for (int lane = 0; lane < Lanes; lane++) record.Scores[s, lane] = LaneScore(s, lane);
                record.Totals[s] = TotalPower(s);
            }
            Rounds.Add(record);
            if (record.Winner >= 0) Seats[record.Winner].RoundWins++;
            for (int s = 0; s < 2; s++) Seats[s].Rally = record.Winner >= 0 && record.Winner != s;
            Emit(new MythicEvent
            {
                Kind = MythicEventKind.RoundEnded, Winner = record.Winner, Seat = record.Winner,
                LaneScores = new[] { record.Scores[0, 0], record.Scores[0, 1], record.Scores[1, 0], record.Scores[1, 1] },
                Before = Seats[0].RoundWins, After = Seats[1].RoundWins, Status = record.Reason,
                Text = record.Winner < 0 ? "Round " + Round + " is a tie; nobody scores." :
                    Seats[record.Winner].Name + " wins Round " + Round + " (" + record.Reason + "). Score " + Seats[0].RoundWins + "-" + Seats[1].RoundWins + "."
            });
            if (Seats[0].RoundWins >= RoundsToWin || Seats[1].RoundWins >= RoundsToWin || Round >= MaxRounds)
            {
                EndMatch();
                return;
            }
            Opener = record.Winner >= 0 ? record.Winner : 1 - Opener;
            StartRound();
        }

        void EndMatch()
        {
            Over = true;
            Pending = null;
            int a = Seats[0].RoundWins, b = Seats[1].RoundWins;
            Winner = a > b ? 0 : b > a ? 1 : -1;
            Emit(new MythicEvent { Kind = MythicEventKind.MatchEnded, Winner = Winner, Seat = Winner, Before = a, After = b, Text = Winner < 0 ? "The match is a draw, " + a + "-" + b + "." : Seats[Winner].Name + " wins the match " + Math.Max(a, b) + "-" + Math.Min(a, b) + "." });
        }

        void EmitLeadChanges()
        {
            for (int lane = 0; lane < Lanes; lane++)
            {
                int a = LaneScore(0, lane), b = LaneScore(1, lane);
                int leader = a > b ? 0 : b > a ? 1 : -1;
                if (leader == laneLeaders[lane]) continue;
                laneLeaders[lane] = leader;
                Emit(new MythicEvent
                {
                    Kind = MythicEventKind.LaneLeadChanged, Lane = lane, Seat = leader, Winner = leader, LaneScores = new[] { a, b },
                    Text = leader < 0 ? "The " + LaneName(lane) + " is tied " + a + "-" + b + "." : "The " + LaneName(lane) + ": " + Seats[leader].Name + " leads " + Math.Max(a, b) + "-" + Math.Min(a, b) + "."
                });
            }
        }

        internal bool Active(LaneEffect effect)
        {
            if (effect.Used) return false;
            if (effect.Kind == LaneEffectKind.Flood || effect.Kind == LaneEffectKind.Plague) return effect.TriggerRounds.Exists(r => r >= Round);
            return effect.ThroughRound >= Round;
        }

        // ------------------------------------------------------------------ script runner

        sealed class Run
        {
            public IEnumerator<ChoiceRequest> Steps;
            public AbilityContext Context;
        }

        readonly List<Run> queue = new List<Run>();
        Run current;
        Action afterScripts;

        internal void Enqueue(AbilityContext context, IEnumerable<ChoiceRequest> steps)
        {
            queue.Add(new Run { Steps = steps.GetEnumerator(), Context = context });
        }

        void RunScripts(Action then)
        {
            afterScripts = then;
            while (!Over)
            {
                if (current == null)
                {
                    if (queue.Count == 0) break;
                    current = queue[0];
                    queue.RemoveAt(0);
                }
                if (!current.Steps.MoveNext())
                {
                    current = null;
                    continue;
                }
                ChoiceRequest request = current.Steps.Current;
                if (request == null || request.Options.Count == 0)
                {
                    current.Context.Answer = new int[0];
                    continue;
                }
                Pending = request;
                return;
            }
            Action next = afterScripts;
            afterScripts = null;
            if (!Over) next?.Invoke();
        }

        // ------------------------------------------------------------------ helpers

        internal Random Random => random;

        void Shuffle<T>(List<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                T t = list[i]; list[i] = list[j]; list[j] = t;
            }
        }

        internal MythicEvent Emit(MythicEvent e)
        {
            e.Index = Events.Count;
            e.ActionIndex = actionIndex;
            e.Round = Round;
            Events.Add(e);
            return e;
        }

        internal MythicUnit CreateUnit(MythicCard card, int seat, int lane)
        {
            var unit = new MythicUnit(nextId++, card, seat, lane, this) { EnteredRound = Round };
            Units.Add(unit);
            return unit;
        }
    }
}
