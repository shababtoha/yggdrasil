#nullable disable
using System;
using System.Collections.Generic;
using System.Linq;

namespace Yggdrasil.Rules.Mythic
{
    /// <summary>
    /// Every v0.3 card's two modes as a script. A script yields a <see cref="ChoiceRequest"/>
    /// whenever it needs a decision, then reads the answer from the context.
    /// "Here" always means the acting unit's lane; only Ranged or either-lane text reaches the other lane.
    /// </summary>
    public static partial class MythicAbilities
    {
        public delegate IEnumerable<ChoiceRequest> Script(AbilityContext c);

        static readonly Dictionary<string, Script[]> scripts = new Dictionary<string, Script[]>(StringComparer.Ordinal);

        public static bool Has(string cardId) => scripts.ContainsKey(cardId);

        public static Script For(string cardId, PlayStance stance)
        {
            if (!scripts.TryGetValue(cardId, out Script[] pair)) throw new InvalidOperationException("No v0.3 script for " + cardId);
            return pair[stance == PlayStance.Offense ? 0 : 1];
        }

        static void Add(string id, Script offense, Script defense) => scripts.Add(id, new[] { offense, defense });

        static MythicAbilities()
        {
            Greek();
            Norse();
            Roman();
        }

        internal static IEnumerable<ChoiceRequest> LastDeed(AbilityContext c)
        {
            if (c.Me.CardId == "NO04")
            {
                yield return c.AskAlly("Skald's Last Deed: choose a Hero to Boost 1.", "Boost", u => u.IsHero);
                foreach (MythicUnit hero in c.Picked) c.M.Boost(hero, c.Me, 1, c.Ability);
            }
            else if (c.Me.CardId == "NO07")
            {
                yield return c.AskDamage(prompt: "Berserker's Last Deed: choose an enemy to deal 1.");
                foreach (MythicUnit target in c.Picked) c.Hit(target, 1);
            }
        }

        // ------------------------------------------------------------ shared pieces

        static IEnumerable<ChoiceRequest> Nothing(AbilityContext c) { yield break; }

        /// <summary>A unit makes its Strike N at an enemy in its lane (Ranged strikers and Offense reach: either lane).</summary>
        static IEnumerable<ChoiceRequest> StrikeWith(AbilityContext c, MythicUnit striker, int strike, DamageKind kind = DamageKind.Physical, DamageFlags flags = DamageFlags.None, bool eitherLane = false, int lane = -1)
        {
            if (striker == null || !striker.OnBoard) yield break;
            int bonus = c.M.StrikeBonus(striker);
            bool reach = eitherLane || striker.Card.Ranged || c.Reaches(1, "Damage");
            yield return c.AskDamage(source: striker, eitherLane: reach,
                prompt: striker.Name + ": choose an enemy" + (reach ? " in either lane" : "") + " for Strike " + strike + (bonus > 0 ? "+" + bonus : "") + ".");
            foreach (MythicUnit target in c.Picked) c.StrikeAt(target, strike, kind, flags, striker);
        }

        /// <summary>Command: another Roman here makes its Strike 1.</summary>
        static IEnumerable<ChoiceRequest> Command(AbilityContext c, DamageKind kind, int times = 1)
        {
            List<MythicUnit> pool = c.M.RomansFor(c.Seat, c.Lane).Where(u => u != c.Me).ToList();
            yield return c.AskAlly(times > 1 ? "Choose up to " + times + " different Romans to Strike." : "Choose another Roman to Strike.", "Command", max: times, pool: pool);
            List<MythicUnit> strikers = c.Picked;
            foreach (MythicUnit striker in strikers)
                foreach (ChoiceRequest r in StrikeAtLane(c, striker, kind, c.Lane)) yield return r;
        }

        static IEnumerable<ChoiceRequest> StrikeAtLane(AbilityContext c, MythicUnit striker, DamageKind kind, int lane)
        {
            if (striker == null || !striker.OnBoard) yield break;
            string blocked = c.M.CannotDeal(striker);
            if (blocked != null)
            {
                c.M.Emit(new MythicEvent { Kind = MythicEventKind.CannotDealDamage, Seat = c.Seat, SourceUnitId = striker.Id, Ability = c.Ability, Text = blocked });
                yield break;
            }
            bool reach = striker.Card.Ranged || c.Reaches(1, "Damage");
            int[] lanes = reach ? new[] { 0, 1 } : new[] { lane };
            List<MythicUnit> targets = c.M.DamageTargets(c.Seat, lanes, null, out int forcedBy);
            if (targets.Count == 0)
            {
                c.M.Emit(new MythicEvent { Kind = MythicEventKind.NoTarget, Seat = c.Seat, SourceUnitId = striker.Id, Ability = c.Ability, Text = striker.Name + " found no enemy to Strike." });
                yield break;
            }
            int bonus = c.M.StrikeBonus(striker);
            var request = new ChoiceRequest { Seat = c.Seat, Kind = ChoiceKind.Unit, Prompt = striker.Name + ": choose an enemy" + (reach ? " in either lane" : "") + " for Strike 1" + (bonus > 0 ? "+" + bonus : "") + ".", Min = 1, Max = 1, SourceUnitId = striker.Id, Ability = c.Ability, Effect = "Damage", ForcedBy = forcedBy };
            request.Options.AddRange(targets.Select(u => u.Id));
            yield return request;
            foreach (MythicUnit target in c.Picked) c.StrikeAt(target, 1, kind, DamageFlags.None, striker);
        }

        static IEnumerable<ChoiceRequest> Highest(AbilityContext c, bool eitherLane, Action<MythicUnit> hit)
        {
            string blocked = c.M.CannotDeal(c.Me);
            if (blocked != null)
            {
                c.M.Emit(new MythicEvent { Kind = MythicEventKind.CannotDealDamage, Seat = c.Seat, SourceUnitId = c.Me.Id, Ability = c.Ability, Text = blocked });
                yield break;
            }
            List<MythicUnit> pool = c.M.Units.Where(u => u.Seat == c.Foe && !u.IsUntargetable && !c.M.PeaceIn(u.Lane) && (eitherLane || u.Lane == c.Lane)).ToList();
            if (pool.Count == 0)
            {
                c.M.Emit(new MythicEvent { Kind = MythicEventKind.NoTarget, Seat = c.Seat, SourceUnitId = c.Me.Id, Ability = c.Ability, Text = c.Me.Name + "'s " + c.Ability + " found no target." });
                yield break;
            }
            int top = pool.Max(u => u.Power);
            List<MythicUnit> tied = pool.Where(u => u.Power == top).ToList();
            MythicUnit target = tied[0];
            if (tied.Count > 1)
            {
                yield return c.AskEnemy("Several enemies share the highest Power: choose one.", "Damage", u => tied.Contains(u), eitherLane: true);
                target = c.First ?? tied[0];
            }
            hit(c.M.Redirect(c.Seat, target));
        }

        static IEnumerable<ChoiceRequest> MoveRomansOutThenWardOne(AbilityContext c)
        {
            yield return c.AskAlly("Choose two Romans here to move to your other lane.", "Move", u => u.IsRoman && c.CanMoveToOther(u), max: 2);
            var moved = new List<MythicUnit>();
            foreach (MythicUnit roman in c.Picked)
                if (c.M.Move(roman, 1 - roman.Lane, c.Me, c.Ability)) moved.Add(roman);
            if (moved.Count == 0) yield break;
            yield return c.AskAlly("Give one of the moved Romans Ward.", "Ward", pool: moved, lane: -1);
            foreach (MythicUnit roman in c.Picked) c.M.GiveWard(roman, c.Me, c.Ability);
        }
    }
}
