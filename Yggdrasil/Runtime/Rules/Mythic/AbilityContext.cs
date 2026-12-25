#nullable disable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Yggdrasil.Rules.Mythic
{
    /// <summary>
    /// What a card script sees while it resolves: the match, the unit whose ability it is, and the
    /// answer to the last choice it asked for. Ask helpers return null when there is nothing to
    /// choose; the engine then answers with an empty pick and resolution continues.
    /// </summary>
    public sealed class AbilityContext
    {
        internal readonly MythicMatch M;
        public MythicUnit Me { get; }
        public string Ability { get; }
        internal int[] Answer = new int[0];

        internal AbilityContext(MythicMatch match, MythicUnit me, string ability)
        {
            M = match; Me = me; Ability = ability;
        }

        public int Seat => Me.Seat;
        public int Foe => 1 - Me.Seat;
        public int Lane => Me.Lane;
        public int OtherLane => 1 - Me.Lane;
        public int Round => M.Round;
        public bool Rally => M.Seats[Seat].Rally;

        public List<MythicUnit> Allies(int lane) => M.UnitsIn(Seat, lane);
        public List<MythicUnit> AlliesHere => Allies(Lane);
        public List<MythicUnit> EnemiesHere => M.UnitsIn(Foe, Lane);
        public List<MythicUnit> RomansHere(bool includeSelf) => AlliesHere.Where(u => u.IsRoman && (includeSelf || u != Me)).ToList();

        public List<MythicUnit> Picked
        {
            get
            {
                var list = new List<MythicUnit>();
                foreach (int id in Answer)
                {
                    MythicUnit unit = M.Unit(id) ?? M.FallenUnit(id);
                    if (unit != null) list.Add(unit);
                }
                return list;
            }
        }

        public MythicUnit First => Picked.FirstOrDefault();
        public bool Yes => Answer.Length > 0 && Answer[0] == 1;

        public void NoTarget(MythicUnit source, string what)
        {
            M.Emit(new MythicEvent { Kind = MythicEventKind.NoTarget, Seat = Seat, SourceUnitId = (source ?? Me).Id, CardId = (source ?? Me).CardId, Lane = (source ?? Me).Lane, Ability = Ability, Text = (source ?? Me).Name + "'s " + Ability + " found no " + what + "." });
        }

        ChoiceRequest Request(ChoiceKind kind, string prompt, IEnumerable<int> options, int min, int max, string effect, MythicUnit source = null, int forcedBy = -1)
        {
            var request = new ChoiceRequest
            {
                Seat = Seat, Kind = kind, Prompt = prompt, Min = 0, Max = max, SourceUnitId = (source ?? Me).Id,
                Ability = Ability, Effect = effect, ForcedBy = forcedBy
            };
            request.Options.AddRange(options);
            request.Max = Math.Min(max, request.Options.Count);
            request.Min = Math.Min(Math.Max(0, min), request.Max);
            return request;
        }

        /// <summary>
        /// Ask for enemies to damage. "Here" is the source's lane; Ranged and either-lane cards reach both.
        /// Taunts narrow a lane to its taunter. A source that can't deal damage asks nothing.
        /// </summary>
        public ChoiceRequest AskDamage(int max = 1, bool eitherLane = false, Func<MythicUnit, bool> filter = null, MythicUnit source = null, int min = -1, string prompt = null)
        {
            Answer = new int[0];
            source = source ?? Me;
            string blocked = M.CannotDeal(source);
            if (blocked != null)
            {
                M.Emit(new MythicEvent { Kind = MythicEventKind.CannotDealDamage, Seat = Seat, SourceUnitId = source.Id, Ability = Ability, Text = blocked });
                return null;
            }
            if (!eitherLane && Reaches(max, "Damage")) { eitherLane = true; prompt = ReachPrompt(prompt); }
            IEnumerable<int> lanes = eitherLane ? new[] { 0, 1 } : new[] { source.Lane };
            List<MythicUnit> targets = M.DamageTargets(source.Seat, lanes, filter, out int forcedBy);
            if (targets.Count == 0) { NoTarget(source, "enemy to hit"); return null; }
            return Request(ChoiceKind.Unit, prompt ?? (source.Name + ": choose " + (max > 1 ? "up to " + max + " enemies" : "an enemy") + " to hit."),
                targets.Select(u => u.Id), min < 0 ? max : min, max, "Damage", source, forcedBy);
        }

        /// <summary>
        /// Offense reach: an Offense ability that picks exactly one enemy may pick it in either lane.
        /// Picks of several enemies, moves of enemies, area effects and automatic targeting stay in their lane.
        /// </summary>
        internal bool Reaches(int max, string effect) =>
            M.GodRules.OffenseReach && max == 1 && effect != "Move" && Ability != null && Ability == Me.Card.OffenseName;

        static string ReachPrompt(string prompt) =>
            prompt == null ? null : Regex.Replace(prompt, @"\b(enem(?:y|ies)\b[^.;:]*?) here\b", "$1 in either lane");

        /// <summary>Ask for enemies for a non-damage effect (Silence, Destroy, move). Untargetable units are out; taunts don't apply.</summary>
        public ChoiceRequest AskEnemy(string prompt, string effect, Func<MythicUnit, bool> filter = null, bool eitherLane = false, int max = 1, int min = -1)
        {
            Answer = new int[0];
            if (!eitherLane && Reaches(max, effect)) { eitherLane = true; prompt = ReachPrompt(prompt); }
            IEnumerable<MythicUnit> pool = eitherLane ? M.Units.Where(u => u.Seat == Foe) : EnemiesHere;
            List<MythicUnit> targets = pool.Where(u => !u.IsUntargetable && (filter == null || filter(u))).ToList();
            if (targets.Count == 0) { NoTarget(null, "enemy target"); return null; }
            return Request(ChoiceKind.Unit, prompt, targets.Select(u => u.Id), min < 0 ? max : min, max, effect);
        }

        /// <summary>Ask for allies. Defaults to this lane, self included.</summary>
        public ChoiceRequest AskAlly(string prompt, string effect, Func<MythicUnit, bool> filter = null, int max = 1, int min = -1, bool includeSelf = true, int lane = -1, IEnumerable<MythicUnit> pool = null)
        {
            Answer = new int[0];
            pool = pool ?? Allies(lane < 0 ? Lane : lane);
            List<MythicUnit> targets = pool.Where(u => u.OnBoard && (includeSelf || u != Me) && (filter == null || filter(u))).ToList();
            if (targets.Count == 0) { NoTarget(null, "ally to choose"); return null; }
            return Request(ChoiceKind.Unit, prompt, targets.Select(u => u.Id), min < 0 ? max : min, max, effect);
        }

        /// <summary>Ask for your own defeated units (Banished ones are gone). Needs room in the lane they return to.</summary>
        public ChoiceRequest AskFallen(string prompt, Func<MythicUnit, bool> filter, int max = 1)
        {
            Answer = new int[0];
            int room = MythicMatch.LaneCapacity - AlliesHere.Count;
            List<MythicUnit> fallen = M.Seats[Seat].Fallen.Where(u => filter == null || filter(u)).ToList();
            if (fallen.Count == 0 || room <= 0) { NoTarget(null, fallen.Count == 0 ? "fallen unit to revive" : "room to revive"); return null; }
            return Request(ChoiceKind.FallenUnit, prompt, fallen.Select(u => u.Id), Math.Min(max, room), Math.Min(max, room), "Revive");
        }

        public ChoiceRequest AskYesNo(string prompt, string effect)
        {
            Answer = new int[0];
            return Request(ChoiceKind.YesNo, prompt, new[] { 0, 1 }, 1, 1, effect);
        }

        public ChoiceRequest AskHandCard(string prompt, string effect, Func<MythicHandCard, bool> filter = null)
        {
            Answer = new int[0];
            return Request(ChoiceKind.HandCard, prompt, M.Seats[Seat].Hand.Where(c => filter == null || filter(c)).Select(c => c.InstanceId), 1, 1, effect);
        }

        public ChoiceRequest AskDeckCard(string prompt, IEnumerable<MythicHandCard> cards, string effect)
        {
            Answer = new int[0];
            return Request(ChoiceKind.DeckCard, prompt, cards.Select(c => c.InstanceId), 1, 1, effect);
        }

        // ------------------------------------------------------------ shorthand effects

        public DamageResult Hit(MythicUnit target, int amount, DamageKind kind = DamageKind.Physical, DamageFlags flags = DamageFlags.None, MythicUnit source = null)
        {
            source = source ?? Me;
            return M.DealDamage(source, source.Seat, target, amount, kind, flags, Ability);
        }

        public DamageResult StrikeAt(MythicUnit target, int strike, DamageKind kind = DamageKind.Physical, DamageFlags flags = DamageFlags.None, MythicUnit striker = null)
        {
            return M.Strike(striker ?? Me, target, strike, kind, flags, Ability);
        }

        public bool CanMoveToOther(MythicUnit unit) => M.CanMove(unit, 1 - unit.Lane);
        public bool CanMoveHere(MythicUnit unit) => M.CanMove(unit, Lane);

        public void RevealOpponentHand(int count)
        {
            MythicSeat foe = M.Seats[Foe];
            List<MythicHandCard> cards = foe.Hand.ToList();
            if (count >= 0 && count < cards.Count)
            {
                var chosen = new List<MythicHandCard>();
                while (chosen.Count < count)
                {
                    MythicHandCard pick = cards[M.Random.Next(cards.Count)];
                    cards.Remove(pick);
                    chosen.Add(pick);
                }
                cards = chosen;
            }
            foreach (MythicHandCard card in cards) M.Seats[Seat].KnownOpponentCards.Add(card.InstanceId);
            M.Emit(new MythicEvent
            {
                Kind = MythicEventKind.HandRevealed, Seat = Seat, SourceUnitId = Me.Id, Ability = Ability, VisibleTo = Seat, Amount = cards.Count,
                CardIds = cards.Select(c => c.CardId).ToList(), CardInstanceIds = cards.Select(c => c.InstanceId).ToList(),
                Text = Me.Name + " revealed " + (count < 0 ? "the opponent's hand" : cards.Count + " cards in the opponent's hand") + ": " + string.Join(", ", cards.Select(c => c.Card.Name)) + "."
            });
            M.Emit(new MythicEvent { Kind = MythicEventKind.HandRevealed, Seat = Seat, SourceUnitId = Me.Id, Ability = Ability, VisibleTo = Foe, Amount = cards.Count, Text = Me.Name + " looked at " + (count < 0 ? "your hand" : cards.Count + " cards in your hand") + "." });
        }
    }
}
