#nullable disable
using System;
using System.Collections.Generic;
using System.Linq;

namespace Yggdrasil.Rules.Mythic
{
    [Flags]
    public enum DamageFlags
    {
        None = 0,
        IgnoreArmor = 1,
        /// <summary>Odin's Gungnir: Ward and Armor can't block it.</summary>
        Unblockable = 2,
        /// <summary>Counts as Ranged even when the source is not a Ranged unit (Apollo's delayed arrows).</summary>
        Ranged = 4,
        /// <summary>Repeating passive damage (Bloodied, Flood, Plague): a unit takes at most one such hit a round.</summary>
        Repeating = 8,
    }

    public struct DamageResult
    {
        public int Dealt;
        public bool Defeated;
        public bool Blocked;
        public bool Prevented;
        public bool Survived => !Defeated;
    }

    /// <summary>
    /// Primitive rules operations. Card scripts compose these; each emits its own events so the
    /// screen can play cause and effect in order.
    /// </summary>
    public sealed partial class MythicMatch
    {
        // ------------------------------------------------------------ entering the board

        internal void EnterBoard(MythicUnit unit, bool played)
        {
            MythicSeat seat = Seats[unit.Seat];
            MythicCard card = unit.Card;
            int formation = seat.Rally && card.RallyFormation > 0 ? card.RallyFormation : card.Formation;
            if (formation > 0)
            {
                int romans = RomansFor(unit.Seat, unit.Lane).Count(u => u != unit);
                if (seat.Rally && card.RallyFormation > 0)
                    Emit(new MythicEvent { Kind = MythicEventKind.Rally, Seat = unit.Seat, SourceUnitId = unit.Id, CardId = unit.CardId, Text = unit.Name + " rallies: Formation " + formation + "." });
                int amount = Math.Min(formation, romans);
                if (amount > 0) Boost(unit, unit, amount, "Formation " + formation);
            }
            if (card.Has(Passive.IllusionArrival))
            {
                for (int i = 0; i < 2; i++)
                {
                    MythicUnit illusion = Summon(MythicCatalog.IllusionTokenId, unit.Seat, unit.Lane, unit, "Arrival");
                    if (illusion != null) illusion.LinkedTo = unit.Id;
                }
            }
            if (card.Id == "RO17")
                foreach (MythicUnit twin in UnitsIn(unit.Seat, unit.Lane).Where(u => u.CardId == "RO10" || u.CardId == "RO11").ToList())
                {
                    MythMoment("Sons of Mars", unit, twin.Name + " gains 1 Power.");
                    Boost(twin, unit, 1, "Sons of Mars");
                }
            if (card.Id == "NO16" || card.Id == "NO17") PrimeRagnarok();
        }

        void PrimeRagnarok()
        {
            foreach (MythicUnit thor in Units.Where(u => u.CardId == "NO16" && !u.RagnarokSeen).ToList())
                if (Units.Any(l => l.CardId == "NO17" && l.Seat != thor.Seat))
                {
                    thor.RagnarokSeen = true;
                    thor.RagnarokPrimed = true;
                    MythMoment("Ragnarok Foretold", thor, "Thor's next hit deals 1 extra.");
                }
        }

        internal void MythMoment(string name, MythicUnit unit, string text)
        {
            Emit(new MythicEvent { Kind = MythicEventKind.MythMoment, Seat = unit?.Seat ?? -1, SourceUnitId = unit?.Id ?? -1, CardId = unit?.CardId, Ability = name, Status = name, Text = "Myth Moment, " + name + ": " + text });
        }

        /// <summary>Romans that count for this seat in this lane: Romans there, plus an unsilenced Janus in either lane.</summary>
        internal List<MythicUnit> RomansFor(int seat, int lane)
        {
            return Units.Where(u => u.Seat == seat && u.OnBoard && u.IsRoman && (u.Lane == lane || u.Has(Passive.TwoFaces))).ToList();
        }

        internal MythicUnit Summon(string cardId, int seat, int lane, MythicUnit source, string ability)
        {
            if (!LaneHasRoom(seat, lane))
            {
                Emit(new MythicEvent { Kind = MythicEventKind.NoTarget, Seat = seat, SourceUnitId = source?.Id ?? -1, Lane = lane, Ability = ability, Text = "Lane " + LaneName(lane) + " is full; nothing was summoned." });
                return null;
            }
            MythicUnit unit = CreateUnit(MythicCatalog.Get(cardId), seat, lane);
            Emit(new MythicEvent { Kind = MythicEventKind.Summoned, Seat = seat, SourceUnitId = source?.Id ?? -1, TargetUnitId = unit.Id, CardId = cardId, Lane = lane, After = unit.Power, Ability = ability, Text = (source != null ? source.Name + " summoned " : "Summoned ") + unit.Name + " in Lane " + LaneName(lane) + "." });
            return unit;
        }

        internal MythicUnit Revive(MythicUnit fallen, int lane, int power, MythicUnit source, string ability)
        {
            MythicSeat seat = Seats[fallen.Seat];
            if (!seat.Fallen.Contains(fallen) || !LaneHasRoom(fallen.Seat, lane)) return null;
            seat.Fallen.Remove(fallen);
            MythicUnit unit = CreateUnit(fallen.Card, fallen.Seat, lane);
            unit.BasePower = power;
            unit.Revived = true;
            Emit(new MythicEvent { Kind = MythicEventKind.Revived, Seat = unit.Seat, SourceUnitId = source?.Id ?? -1, TargetUnitId = unit.Id, CardId = unit.CardId, Amount = fallen.Id, Lane = lane, After = unit.Power, Ability = ability, Text = unit.Name + " returned at " + power + " Power in Lane " + LaneName(lane) + "." });
            return unit;
        }

        // ------------------------------------------------------------ damage

        internal bool PeaceIn(int lane) => LaneEffects.Exists(e => e.Kind == LaneEffectKind.Peace && e.Lane == lane && Active(e));

        /// <summary>Why this unit can't deal damage right now, or null.</summary>
        internal string CannotDeal(MythicUnit source)
        {
            if (source == null) return null;
            if (source.CannotDealDamage) return source.Name + " is bound and can't deal damage.";
            if (PeaceIn(source.Lane)) return "Pax Numae: no unit in Lane " + LaneName(source.Lane) + " can deal damage this round.";
            return null;
        }

        internal int StrikeBonus(MythicUnit striker)
        {
            int cap = Units.Any(u => u.Seat == striker.Seat && u.Has(Passive.FatherOfRome)) ? MarsStrikeBonusCap : StrikeBonusCap;
            return Math.Max(0, Math.Min(cap, striker.Boost));
        }

        internal DamageResult Strike(MythicUnit striker, MythicUnit target, int strike, DamageKind kind, DamageFlags flags, string ability)
        {
            int bonus = StrikeBonus(striker);
            return DealDamage(striker, striker.Seat, target, strike + bonus, kind, flags, ability + (bonus > 0 ? " (Strike " + strike + "+" + bonus + ")" : ""));
        }

        internal DamageResult DealDamage(MythicUnit source, int sourceSeat, MythicUnit target, int amount, DamageKind kind, DamageFlags flags, string ability)
        {
            var result = new DamageResult();
            if (target == null || !target.OnBoard || amount <= 0) return result;
            string blocked = CannotDeal(source);
            if (blocked != null)
            {
                Emit(new MythicEvent { Kind = MythicEventKind.CannotDealDamage, Seat = sourceSeat, SourceUnitId = source.Id, TargetUnitId = target.Id, Ability = ability, Text = blocked });
                result.Prevented = true;
                return result;
            }
            bool ranged = (flags & DamageFlags.Ranged) != 0 || (source != null && source.Card.Ranged);
            bool unblockable = (flags & DamageFlags.Unblockable) != 0;
            int remaining = amount;
            string sourceName = source != null ? source.Name : ability;

            if (PeaceIn(target.Lane)) return Immune(source, sourceSeat, target, ability, "Pax Numae: no damage can be dealt to units in Lane " + LaneName(target.Lane) + " this round.");
            if ((flags & DamageFlags.Repeating) != 0)
            {
                if (target.RepeatingHitRound == Round) return Immune(source, sourceSeat, target, ability, target.Name + " already took repeating damage this round.");
            }
            // Ragnarok's +1 and the once-a-round repeating hit are used up only when the hit lands.
            bool ragnarok = false;
            if (source != null && source.RagnarokPrimed)
            {
                ragnarok = true;
                remaining += 1;
            }
            bool parisArrow = false;
            if (target.Has(Passive.InvulnerableExceptRanged))
            {
                if (!ranged) return Immune(source, sourceSeat, target, ability, target.Name + " is Invulnerable except to Ranged damage.");
                remaining += 1;
                parisArrow = true;
            }
            if (target.IsUnchanging) return Immune(source, sourceSeat, target, ability, target.Name + " is Unchanging; nothing can harm him.");
            if (kind == DamageKind.Lightning && target.Card.LightningImmune && !target.IsSilenced) return Immune(source, sourceSeat, target, ability, target.Name + " is immune to Lightning.");
            if (kind == DamageKind.Water && target.Card.WaterImmune && !target.IsSilenced) return Immune(source, sourceSeat, target, ability, target.Name + " is immune to Water.");
            int before = remaining;
            if (kind == DamageKind.Lightning) remaining -= target.LightningResistance;
            if (kind == DamageKind.Water) remaining -= target.WaterResistance;
            if (kind == DamageKind.Arcane) remaining -= target.ArcaneResistance;
            if (kind == DamageKind.Physical && !unblockable && (flags & DamageFlags.IgnoreArmor) == 0) remaining -= target.Armor;
            remaining = Math.Max(0, remaining);
            if (remaining > 0 && (target.Has(Passive.HalveAll) || (kind == DamageKind.Physical && target.Has(Passive.HalvePhysical)))) remaining = (remaining + 1) / 2;
            if (remaining <= 0)
            {
                Emit(new MythicEvent { Kind = MythicEventKind.Blocked, Seat = sourceSeat, SourceUnitId = source?.Id ?? -1, TargetUnitId = target.Id, Amount = 0, Before = before, DamageKind = kind, Ability = ability, Status = "Reduced", Text = target.Name + " shrugged off " + sourceName + "'s hit (" + before + " reduced to 0)." });
                result.Blocked = true;
                return result;
            }
            if (target.Ward && !unblockable)
            {
                target.Ward = false;
                Emit(new MythicEvent { Kind = MythicEventKind.Blocked, Seat = sourceSeat, SourceUnitId = source?.Id ?? -1, TargetUnitId = target.Id, Amount = remaining, DamageKind = kind, Ability = ability, Status = "Ward", Text = "Ward blocked " + sourceName + "'s " + remaining + " damage to " + target.Name + "." });
                result.Blocked = true;
                return result;
            }
            int incoming = remaining;
            if (remaining >= target.Power && target.Has(Passive.Unbroken) && !target.UnbrokenSpent)
            {
                target.UnbrokenSpent = true;
                remaining = target.Power - 1;
                Emit(new MythicEvent { Kind = MythicEventKind.StatusRemoved, Seat = target.Seat, TargetUnitId = target.Id, Status = "Unbroken", Text = target.Name + " is Unbroken and survives at 1." });
                if (remaining <= 0)
                {
                    // Already at 1: Unbroken absorbs the whole hit, so it counts as blocked (Ragnarok and the repeating hit are kept).
                    result.Blocked = true;
                    return result;
                }
            }
            if (ragnarok)
            {
                source.RagnarokPrimed = false;
                MythMoment("Ragnarok Foretold", source, "the hit deals 1 extra.");
            }
            if ((flags & DamageFlags.Repeating) != 0) target.RepeatingHitRound = Round;
            if (parisArrow) MythMoment("Paris's Arrow", target, "a Ranged hit finds Achilles's heel and deals 1 extra.");
            int powerBefore = target.Power;
            int applied = Math.Min(target.Power, remaining);
            target.Damage += applied;
            result.Dealt = applied;
            Emit(new MythicEvent
            {
                Kind = MythicEventKind.Damaged, Seat = sourceSeat, SourceUnitId = source?.Id ?? -1, TargetUnitId = target.Id, CardId = target.CardId,
                Amount = applied, Incoming = incoming, Before = powerBefore, After = target.Power, DamageKind = kind, Ability = ability, Lane = target.Lane,
                Text = target.Name + " took " + incoming + (kind == DamageKind.Physical ? "" : " " + kind) + " from " + sourceName + " (" + powerBefore + " → " + target.Power + ")."
            });
            if (target.Power <= 0)
            {
                result.Defeated = true;
                Defeat(target, sourceSeat, sourceName, false);
            }
            return result;
        }

        DamageResult Immune(MythicUnit source, int sourceSeat, MythicUnit target, string ability, string text)
        {
            Emit(new MythicEvent { Kind = MythicEventKind.Immune, Seat = sourceSeat, SourceUnitId = source?.Id ?? -1, TargetUnitId = target.Id, Ability = ability, Text = text });
            return new DamageResult { Blocked = true };
        }

        /// <summary>Destroy: Ward blocks it, nothing else does. The caller decides who may be Destroyed.</summary>
        internal bool Destroy(MythicUnit source, int sourceSeat, MythicUnit target, bool banish, string ability)
        {
            if (target == null || !target.OnBoard) return false;
            string sourceName = source != null ? source.Name : ability;
            if (target.Ward)
            {
                target.Ward = false;
                Emit(new MythicEvent { Kind = MythicEventKind.Blocked, Seat = sourceSeat, SourceUnitId = source?.Id ?? -1, TargetUnitId = target.Id, Ability = ability, Status = "Ward", Text = "Ward blocked " + sourceName + "'s Destroy on " + target.Name + "." });
                return false;
            }
            Emit(new MythicEvent { Kind = MythicEventKind.Destroyed, Seat = sourceSeat, SourceUnitId = source?.Id ?? -1, TargetUnitId = target.Id, CardId = target.CardId, Before = target.Power, After = 0, Lane = target.Lane, Ability = ability, Text = sourceName + " destroyed " + target.Name + "." });
            Defeat(target, sourceSeat, sourceName, banish);
            return true;
        }

        internal void Defeat(MythicUnit unit, int killerSeat, string cause, bool banish)
        {
            if (unit == null || !unit.OnBoard) return;
            unit.OnBoard = false;
            Units.Remove(unit);
            MythicSeat seat = Seats[unit.Seat];
            bool byEnemy = killerSeat >= 0 && killerSeat != unit.Seat;
            bool hades = Units.Any(h => h.Has(Passive.LordOfTheDead));
            banish = (banish || hades) && !unit.IsToken;
            Emit(new MythicEvent { Kind = MythicEventKind.Defeated, Seat = unit.Seat, TargetUnitId = unit.Id, CardId = unit.CardId, Lane = unit.Lane, Text = unit.Name + " was defeated" + (cause != null ? " by " + cause : "") + "." });
            if (unit.IsToken) { }
            else if (banish)
            {
                unit.Banished = true;
                seat.Banished.Add(unit);
                Emit(new MythicEvent { Kind = MythicEventKind.Banished, Seat = unit.Seat, TargetUnitId = unit.Id, CardId = unit.CardId, Status = hades ? "Lord of the Dead" : "Banish", Text = unit.Name + " was Banished and can never return." });
            }
            else seat.Fallen.Add(unit);

            if (!banish && unit.IsHero)
            {
                LaneEffect watch = LaneEffects.Find(e => e.Kind == LaneEffectKind.ChooserOfTheSlain && e.Seat == unit.Seat && e.Lane == unit.Lane && Active(e));
                if (watch != null && seat.Fallen.Contains(unit))
                {
                    watch.Used = true;
                    Emit(new MythicEvent { Kind = MythicEventKind.LaneEffectTriggered, Seat = unit.Seat, Lane = unit.Lane, Status = "ChooserOfTheSlain", Text = "Brynhildr chose " + unit.Name + " to return." });
                    Revive(unit, unit.Lane, 2, Unit(watch.SourceUnitId), "Chooser of the Slain");
                }
            }
            if (unit.LastDeedArmed && !unit.IsSilenced && byEnemy)
            {
                var ctx = new AbilityContext(this, unit, "Last Deed");
                Emit(new MythicEvent { Kind = MythicEventKind.AbilityUsed, Seat = unit.Seat, SourceUnitId = unit.Id, CardId = unit.CardId, Lane = unit.Lane, Ability = "Last Deed", Text = unit.Name + "'s Last Deed." });
                Enqueue(ctx, MythicAbilities.LastDeed(ctx));
            }
            foreach (MythicUnit illusion in Units.Where(u => u.LinkedTo == unit.Id).ToList())
                Defeat(illusion, -1, "Loki's fall", false);
            if (unit.Has(Passive.LostEagle))
                foreach (MythicUnit roman in UnitsIn(unit.Seat, unit.Lane).Where(u => u.IsRoman).ToList())
                    Weaken(roman, unit, 1, "Lost Eagle");
            if (unit.IsHuman && unit.Card.Faction == MythicCatalog.Norse)
                foreach (MythicUnit jarl in UnitsIn(unit.Seat, unit.Lane).Where(u => u.Has(Passive.RememberTheFallen) && u.PassiveBoostGained < 2).ToList())
                    if (Boost(jarl, jarl, 1, "Remember the Fallen") > 0) jarl.PassiveBoostGained++;
            if (unit.IsMortal && unit.Card.Faction == MythicCatalog.Norse)
                foreach (MythicUnit freyja in Units.Where(u => u.Seat == unit.Seat && u.Has(Passive.Folkvangr) && u.PassiveBoostGained < 2).ToList())
                    if (Boost(freyja, freyja, 1, "Folkvangr") > 0) freyja.PassiveBoostGained++;
        }

        // ------------------------------------------------------------ power changes

        internal int Boost(MythicUnit unit, MythicUnit source, int amount, string ability)
        {
            if (unit == null || !unit.OnBoard || amount <= 0) return 0;
            if (unit.IsUnchanging || unit.IsPetrified)
            {
                Emit(new MythicEvent { Kind = MythicEventKind.Immune, Seat = unit.Seat, SourceUnitId = source?.Id ?? -1, TargetUnitId = unit.Id, Ability = ability, Text = unit.Name + (unit.IsPetrified ? " is Petrified and can't gain Power." : " is Unchanging and can't be Boosted.") });
                return 0;
            }
            int before = unit.Power;
            unit.Boost += amount;
            Emit(new MythicEvent { Kind = MythicEventKind.Boosted, Seat = unit.Seat, SourceUnitId = source?.Id ?? -1, TargetUnitId = unit.Id, Amount = amount, Before = before, After = unit.Power, Ability = ability, Text = unit.Name + " gained " + amount + " Power (" + before + " → " + unit.Power + ")." });
            return amount;
        }

        internal int Heal(MythicUnit unit, MythicUnit source, int amount, string ability)
        {
            if (unit == null || !unit.OnBoard || amount <= 0 || unit.Damage <= 0) return 0;
            if (unit.IsUnchanging || unit.IsPetrified) return 0;
            int healed = Math.Min(amount, unit.Damage);
            int before = unit.Power;
            unit.Damage -= healed;
            Emit(new MythicEvent { Kind = MythicEventKind.Healed, Seat = unit.Seat, SourceUnitId = source?.Id ?? -1, TargetUnitId = unit.Id, Amount = healed, Before = before, After = unit.Power, Ability = ability, Text = unit.Name + " healed " + healed + " (" + before + " → " + unit.Power + ")." });
            return healed;
        }

        /// <summary>Pay N Power: the unit loses Power and becomes wounded (Bloodied). Ward and Armor don't apply.</summary>
        internal void PayPower(MythicUnit unit, int amount, string ability)
        {
            if (unit == null || !unit.OnBoard || amount <= 0 || unit.IsUnchanging) return;
            int before = unit.Power;
            unit.Damage += Math.Min(amount, unit.Power);
            Emit(new MythicEvent { Kind = MythicEventKind.PowerPaid, Seat = unit.Seat, SourceUnitId = unit.Id, TargetUnitId = unit.Id, Amount = amount, Before = before, After = unit.Power, Ability = ability, Text = unit.Name + " paid " + amount + " Power (" + before + " → " + unit.Power + ")." });
            if (unit.Power <= 0) Defeat(unit, unit.Seat, "its own price", false);
        }

        /// <summary>Weaken N: lowers current and max Power by N, never below 1. Not damage: no wound, Ward and Armor don't apply.</summary>
        internal int Weaken(MythicUnit unit, MythicUnit source, int amount, string ability)
        {
            if (unit == null || !unit.OnBoard || amount <= 0 || unit.IsUnchanging) return 0;
            int before = unit.Power;
            int lost = Math.Min(amount, Math.Max(0, unit.Power - 1));
            if (lost <= 0) return 0;
            unit.BasePower -= lost;
            unit.Weakened += lost;
            Emit(new MythicEvent { Kind = MythicEventKind.PowerLost, Seat = unit.Seat, SourceUnitId = source?.Id ?? -1, TargetUnitId = unit.Id, Amount = lost, Before = before, After = unit.Power, Status = "Weakened", Ability = ability, Text = unit.Name + " is Weakened " + lost + " by " + ability + " (" + before + " → " + unit.Power + ")." });
            return lost;
        }

        // ------------------------------------------------------------ movement

        internal string WhyCannotMove(MythicUnit unit, int toLane)
        {
            if (unit == null || !unit.OnBoard) return "That unit is gone.";
            if (unit.Lane == toLane) return unit.Name + " is already there.";
            if (unit.IsAnchored) return unit.Name + " is Anchored.";
            if (!LaneHasRoom(unit.Seat, toLane)) return "Lane " + LaneName(toLane) + " is full.";
            return null;
        }

        internal bool CanMove(MythicUnit unit, int toLane) => WhyCannotMove(unit, toLane) == null;

        internal bool Move(MythicUnit unit, int toLane, MythicUnit source, string ability)
        {
            string why = WhyCannotMove(unit, toLane);
            if (why != null)
            {
                if (unit != null && unit.OnBoard)
                    Emit(new MythicEvent { Kind = MythicEventKind.MoveFailed, Seat = unit.Seat, SourceUnitId = source?.Id ?? -1, TargetUnitId = unit.Id, Lane = unit.Lane, ToLane = toLane, Ability = ability, Text = why });
                return false;
            }
            int from = unit.Lane;
            unit.Lane = toLane;
            Emit(new MythicEvent { Kind = MythicEventKind.Moved, Seat = unit.Seat, SourceUnitId = source?.Id ?? -1, TargetUnitId = unit.Id, CardId = unit.CardId, Lane = from, ToLane = toLane, Ability = ability, Text = (source != null && source != unit ? source.Name + " moved " : "") + unit.Name + (source != null && source != unit ? "" : " moved") + " to Lane " + LaneName(toLane) + "." });
            return true;
        }

        // ------------------------------------------------------------ statuses

        void Status(MythicUnit unit, MythicUnit source, string status, int amount, int through, string ability, string text)
        {
            Emit(new MythicEvent { Kind = MythicEventKind.StatusGained, Seat = unit.Seat, SourceUnitId = source?.Id ?? -1, TargetUnitId = unit.Id, Status = status, Amount = amount, After = through, Ability = ability, Text = text });
        }

        internal void GiveWard(MythicUnit unit, MythicUnit source, string ability)
        {
            if (unit == null || !unit.OnBoard) return;
            unit.Ward = true;
            Status(unit, source, "Ward", 0, 0, ability, unit.Name + " gained Ward.");
        }

        internal void GiveArmor(MythicUnit unit, MythicUnit source, int amount, string ability)
        {
            if (unit == null || !unit.OnBoard || amount <= 0) return;
            unit.ArmorGrants.Add(new KeyValuePair<int, int>(amount, Round + 1));
            Status(unit, source, "Armor", amount, Round + 1, ability, unit.Name + " gained Armor " + amount + " through next round.");
        }

        internal void GiveAnchor(MythicUnit unit, MythicUnit source, bool byEnemy, string ability)
        {
            if (unit == null || !unit.OnBoard) return;
            if (byEnemy) unit.EnemyAnchorThrough = Math.Max(unit.EnemyAnchorThrough, Round + 1);
            else unit.AnchorThrough = Math.Max(unit.AnchorThrough, Round + 1);
            Status(unit, source, "Anchor", 0, Round + 1, ability, unit.Name + " is Anchored through next round.");
        }

        internal void SilenceUnit(MythicUnit unit, MythicUnit source, string ability)
        {
            if (unit == null || !unit.OnBoard) return;
            unit.SilencedThrough = Math.Max(unit.SilencedThrough, Round + 1);
            Status(unit, source, "Silence", 0, Round + 1, ability, unit.Name + " is Silenced through next round.");
        }

        internal void Petrify(MythicUnit unit, MythicUnit source, string ability)
        {
            if (unit == null || !unit.OnBoard) return;
            unit.SilencedThrough = Math.Max(unit.SilencedThrough, Round + 1);
            unit.PetrifiedThrough = Math.Max(unit.PetrifiedThrough, Round + 1);
            Status(unit, source, "Petrify", 0, Round + 1, ability, unit.Name + " is Petrified: Silenced and can't gain Power through next round.");
        }

        internal void Bind(MythicUnit unit, MythicUnit source, string ability)
        {
            if (unit == null || !unit.OnBoard) return;
            unit.SilencedThrough = Math.Max(unit.SilencedThrough, Round + 1);
            unit.EnemyAnchorThrough = Math.Max(unit.EnemyAnchorThrough, Round + 1);
            unit.CannotDealDamageThrough = Math.Max(unit.CannotDealDamageThrough, Round + 1);
            Status(unit, source, "Bound", 0, Round + 1, ability, unit.Name + " is Bound: Silenced, Anchored and can't deal damage through next round.");
        }

        internal void MakeUntargetable(MythicUnit unit, MythicUnit source, string ability)
        {
            unit.UntargetableThrough = Math.Max(unit.UntargetableThrough, Round + 1);
            Status(unit, source, "Untargetable", 0, Round + 1, ability, unit.Name + " can't be targeted by enemies through next round.");
        }

        internal void GiveWaterResistance(MythicUnit unit, MythicUnit source, int amount, string ability)
        {
            if (unit == null || !unit.OnBoard) return;
            unit.WaterResistanceBonus += amount;
            Status(unit, source, "WaterResistance", amount, 0, ability, unit.Name + " gained Water Resistance " + amount + ".");
        }

        /// <summary>Removes Silence, Petrify, Bound, an enemy's Anchor, and stripped Armor.</summary>
        internal void Cleanse(MythicUnit unit, MythicUnit source, string ability)
        {
            if (unit == null || !unit.OnBoard) return;
            unit.SilencedThrough = 0;
            unit.PetrifiedThrough = 0;
            unit.CannotDealDamageThrough = 0;
            unit.EnemyAnchorThrough = 0;
            unit.PrintedArmorStripped = false;
            Emit(new MythicEvent { Kind = MythicEventKind.Cleansed, Seat = unit.Seat, SourceUnitId = source?.Id ?? -1, TargetUnitId = unit.Id, Ability = ability, Text = unit.Name + " was Cleansed." });
        }

        /// <summary>Removes Ward and all Armor (printed Armor stays off until Cleansed).</summary>
        internal void StripProtection(MythicUnit unit, MythicUnit source, string ability)
        {
            if (unit == null || !unit.OnBoard) return;
            unit.Ward = false;
            unit.ArmorGrants.Clear();
            unit.PrintedArmorStripped = true;
            Emit(new MythicEvent { Kind = MythicEventKind.StatusRemoved, Seat = unit.Seat, SourceUnitId = source?.Id ?? -1, TargetUnitId = unit.Id, Status = "Ward,Armor", Ability = ability, Text = unit.Name + " lost its Ward and Armor." });
        }

        internal LaneEffect AddLaneEffect(LaneEffectKind kind, int seat, int lane, MythicUnit source, int throughRound, string text, params int[] triggerRounds)
        {
            if (kind == LaneEffectKind.Oath || kind == LaneEffectKind.Bridge || kind == LaneEffectKind.ChooserOfTheSlain)
                LaneEffects.RemoveAll(e => e.Kind == kind && e.Seat == seat && e.Lane == lane);
            var effect = new LaneEffect { Kind = kind, Seat = seat, Lane = lane, OwnerSeat = source?.Seat ?? seat, SourceUnitId = source?.Id ?? -1, ThroughRound = throughRound };
            effect.TriggerRounds.AddRange(triggerRounds);
            LaneEffects.Add(effect);
            Emit(new MythicEvent { Kind = MythicEventKind.LaneEffectAdded, Seat = seat, SourceUnitId = source?.Id ?? -1, Lane = lane, Status = kind.ToString(), Amount = effect.RoundsLeft(Round), After = throughRound, Text = text });
            return effect;
        }

        // ------------------------------------------------------------ targeting

        /// <summary>The active Baldr or Horatius taunt protecting this side of this lane, if its source still stands there.</summary>
        internal MythicUnit Taunter(int seat, int lane)
        {
            for (int i = LaneEffects.Count - 1; i >= 0; i--)
            {
                LaneEffect e = LaneEffects[i];
                if ((e.Kind != LaneEffectKind.Oath && e.Kind != LaneEffectKind.Bridge) || e.Seat != seat || e.Lane != lane || !Active(e)) continue;
                MythicUnit source = Unit(e.SourceUnitId);
                if (source != null && source.OnBoard && source.Lane == lane && source.Seat == seat) return source;
            }
            return null;
        }

        /// <summary>Enemies a damage effect may aim at: untargetable units are out, and a taunt narrows a lane to its taunter.</summary>
        /// <summary>Bloodied picks its own target: a taunter if one applies, else the weakest enemy here (finish it off), lowest id on ties. It skips enemies that already took repeating damage this round, and hits nothing in a Pax lane.</summary>
        internal MythicUnit BloodiedTarget(MythicUnit unit)
        {
            if (PeaceIn(unit.Lane)) return null;
            List<MythicUnit> targets = DamageTargets(unit.Seat, new[] { unit.Lane }, u => u.RepeatingHitRound != Round, out _);
            return targets.OrderBy(u => u.Power).ThenBy(u => u.Id).FirstOrDefault();
        }

        internal List<MythicUnit> DamageTargets(int attackerSeat, IEnumerable<int> lanes, Func<MythicUnit, bool> filter, out int forcedBy)
        {
            forcedBy = -1;
            var list = new List<MythicUnit>();
            foreach (int lane in lanes)
            {
                MythicUnit taunter = Taunter(1 - attackerSeat, lane);
                if (taunter != null)
                {
                    forcedBy = taunter.Id;
                    if (!taunter.IsUntargetable && (filter == null || filter(taunter))) list.Add(taunter);
                    continue;
                }
                list.AddRange(UnitsIn(1 - attackerSeat, lane).Where(u => !u.IsUntargetable && (filter == null || filter(u))));
            }
            return list;
        }

        /// <summary>For an automatically chosen damage target: a taunt in its lane redirects the hit.</summary>
        internal MythicUnit Redirect(int attackerSeat, MythicUnit target)
        {
            if (target == null) return null;
            MythicUnit taunter = Taunter(target.Seat, target.Lane);
            if (taunter == null || taunter == target || taunter.IsUntargetable || taunter.Seat == attackerSeat) return target;
            Emit(new MythicEvent { Kind = MythicEventKind.LaneEffectTriggered, Seat = taunter.Seat, SourceUnitId = taunter.Id, TargetUnitId = target.Id, Lane = target.Lane, Status = "Taunt", Text = "The hit aimed at " + target.Name + " must target " + taunter.Name + " instead." });
            return taunter;
        }
    }
}
