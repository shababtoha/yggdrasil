#nullable disable
using System;
using System.Collections.Generic;

namespace Yggdrasil.Rules.Mythic
{
    /// <summary>A card in a hand, deck, or God reserve. The instance id is unique within one match.</summary>
    public sealed class MythicHandCard
    {
        public int InstanceId { get; }
        public MythicCard Card { get; }
        public string CardId => Card.Id;
        internal MythicHandCard(int instanceId, MythicCard card) { InstanceId = instanceId; Card = card; }
        public override string ToString() => Card.Name + "#" + InstanceId;
    }

    public readonly struct UnitStatus
    {
        public readonly string Name;
        public readonly int Amount;
        /// <summary>Last round the status lasts; 0 for permanent or until used.</summary>
        public readonly int ThroughRound;
        public UnitStatus(string name, int amount, int throughRound) { Name = name; Amount = amount; ThroughRound = throughRound; }
        public override string ToString() => Amount > 0 ? Name + " " + Amount : Name;
    }

    /// <summary>
    /// A unit on the board. Power = printed + Boost - Damage, never below 0.
    /// Wounded means it has taken damage (including paid Power) that has not been healed.
    /// </summary>
    public sealed class MythicUnit
    {
        public int Id { get; }
        public MythicCard Card { get; }
        public string CardId => Card.Id;
        public string Name => Card.Name;
        public int Seat { get; }
        public int Lane { get; internal set; }
        /// <summary>Printed Power, or 2 for a revived unit ("returns at 2 Power").</summary>
        public int BasePower { get; internal set; }
        /// <summary>Total Weaken taken: already removed from BasePower. Not damage, so not a wound.</summary>
        public int Weakened { get; internal set; }
        /// <summary>Last round this unit took repeating passive damage (Bloodied, Flood, Plague): at most once a round.</summary>
        internal int RepeatingHitRound { get; set; }
        public int Boost { get; internal set; }
        public int Damage { get; internal set; }
        public int Power => Math.Max(0, BasePower + Boost - Damage);
        public bool Wounded => Damage > 0;
        public bool OnBoard { get; internal set; } = true;
        public bool Banished { get; internal set; }
        public PlayStance? Stance { get; internal set; }
        public bool Revived { get; internal set; }
        public int EnteredRound { get; internal set; }
        /// <summary>For Illusions: the Loki they die with.</summary>
        public int LinkedTo { get; internal set; } = -1;

        public bool Ward { get; internal set; }
        public bool LastDeedArmed { get; internal set; }
        public bool UnbrokenSpent { get; internal set; }
        public bool PrintedArmorStripped { get; internal set; }
        public int PassiveBoostGained { get; internal set; }
        public int SilencedThrough { get; internal set; }
        public int PetrifiedThrough { get; internal set; }
        public int CannotDealDamageThrough { get; internal set; }
        public int AnchorThrough { get; internal set; }
        public int EnemyAnchorThrough { get; internal set; }
        public int UntargetableThrough { get; internal set; }
        public int WaterResistanceBonus { get; internal set; }
        internal bool RagnarokSeen, RagnarokPrimed;
        internal readonly List<KeyValuePair<int, int>> ArmorGrants = new List<KeyValuePair<int, int>>(); // amount, through round
        internal MythicMatch Match;

        internal MythicUnit(int id, MythicCard card, int seat, int lane, MythicMatch match)
        {
            Id = id; Card = card; Seat = seat; Lane = lane; BasePower = card.Power; Match = match;
        }

        int Round => Match == null ? 1 : Match.Round;
        public bool IsSilenced => SilencedThrough >= Round;
        public bool IsPetrified => PetrifiedThrough >= Round;
        public bool IsAnchored => AnchorThrough >= Round || EnemyAnchorThrough >= Round;
        public bool IsUntargetable => UntargetableThrough >= Round;
        public bool CannotDealDamage => CannotDealDamageThrough >= Round;
        public bool Has(Passive passive) => !IsSilenced && Card.Has(passive);
        public bool IsRoman => Card.Faction == MythicCatalog.Roman;
        public bool IsGod => Card.IsGod;
        public bool IsMortal => Card.IsMortal;
        public bool IsHuman => Card.Class == CardClass.Human;
        public bool IsHero => Card.Class == CardClass.Hero;
        public bool IsToken => Card.IsToken;
        public bool IsUnchanging => Has(Passive.Unchanging);
        /// <summary>Invulnerable or Unchanging right now: what Loki's Mistletoe Destroys.</summary>
        public bool CannotBeDamaged => Has(Passive.InvulnerableExceptRanged) || Has(Passive.Unchanging);

        public int Armor
        {
            get
            {
                // Armor doesn't stack: the highest single source applies.
                int best = 0;
                if (!IsSilenced && !PrintedArmorStripped) best = Card.Armor;
                for (int i = 0; i < ArmorGrants.Count; i++)
                    if (ArmorGrants[i].Value >= Round) best = Math.Max(best, ArmorGrants[i].Key);
                return Math.Min(MythicMatch.ArmorCap, best);
            }
        }

        public int WaterResistance => (IsSilenced ? 0 : Card.WaterResistance) + WaterResistanceBonus;
        public int LightningResistance => IsSilenced ? 0 : Card.LightningResistance;
        public int ArcaneResistance => IsSilenced ? 0 : Card.ArcaneResistance;

        /// <summary>Current statuses for display, in a stable order.</summary>
        public List<UnitStatus> Statuses()
        {
            var list = new List<UnitStatus>();
            if (Ward) list.Add(new UnitStatus("Ward", 0, 0));
            if (Armor > 0) list.Add(new UnitStatus("Armor", Armor, 0));
            if (IsAnchored) list.Add(new UnitStatus("Anchor", 0, Math.Max(AnchorThrough, EnemyAnchorThrough)));
            if (IsPetrified) list.Add(new UnitStatus("Petrify", 0, PetrifiedThrough));
            else if (IsSilenced) list.Add(new UnitStatus("Silence", 0, SilencedThrough));
            if (CannotDealDamage) list.Add(new UnitStatus("Bound", 0, CannotDealDamageThrough));
            if (IsUntargetable) list.Add(new UnitStatus("Untargetable", 0, UntargetableThrough));
            if (WaterResistance > 0) list.Add(new UnitStatus("WaterResistance", WaterResistance, 0));
            if (LastDeedArmed && !IsSilenced) list.Add(new UnitStatus("LastDeed", 0, 0));
            if (Wounded) list.Add(new UnitStatus("Wounded", Damage, 0));
            if (Weakened > 0) list.Add(new UnitStatus("Weakened", Weakened, 0));
            return list;
        }

        public override string ToString() => Name + "#" + Id + "(" + Power + ")";
    }
}
