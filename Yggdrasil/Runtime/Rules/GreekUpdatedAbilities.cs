#nullable disable
using System;
using System.Collections.Generic;

namespace Yggdrasil.Rules
{
    public interface ILaneChoiceAbility
    {
        void Apply(BoardState board, int lane);
    }

    /// <summary>Plain record the server can turn into a match event.</summary>
    public sealed class RulesNotice
    {
        public string Kind;
        public int SourceId = -1;
        public int TargetId = -1;
        public int Lane = -1;
        public int Amount;
        public string Detail;
    }

    public sealed class DuelRecord
    {
        public int FirstId, SecondId, DamageToFirst, DamageToSecond;
    }

    public sealed class BurnMark
    {
        public int Lane, TicksLeft = 3, SourceId;
        public bool SourceIsPlayer;
    }

    public sealed class BurnHit
    {
        public int UnitId, Damage;
    }

    public sealed class BurnTick
    {
        public int Lane, Round;
        public readonly List<BurnHit> Hits = new List<BurnHit>();
    }

    public sealed class LaneAura
    {
        public int Lane, ExpiresAfterRound;
        public DamageType Immunity;
    }

    public sealed class NoAbility : TargetedCardAbility
    {
        public override BattlePhase Phase => BattlePhase.SupportTarget;
        public NoAbility(string name) : base(name, CardTargetScope.SourceLaneAllies, 0, 1, true, false) { }
        public override bool CanTarget(UnitState source, UnitState target) => false;
        public override int Resolve(BoardState board, UnitState target, int targetIndex) => 0;
    }

    public sealed class HealToFullAbility : TargetedCardAbility
    {
        public override BattlePhase Phase => BattlePhase.SupportTarget;
        public HealToFullAbility(string name) : base(name, CardTargetScope.AnyAlly, 0, 1, true, false) { }
        public override int Resolve(BoardState board, UnitState target, int targetIndex)
        {
            int restored = Math.Max(0, target.MaximumPower - target.Power);
            target.Power += restored;
            return restored;
        }
    }

    public sealed class DispelPositiveAbility : TargetedCardAbility
    {
        public override BattlePhase Phase => BattlePhase.PrimaryTarget;
        public DispelPositiveAbility(string name) : base(name, CardTargetScope.AnyEnemy, 0, 1, true, false, CardTargetClass.Mortal) { }
        public override int Resolve(BoardState board, UnitState target, int targetIndex)
        {
            target.Ward = false;
            target.Shield = false;
            target.Protection.Clear();
            if (target.PrintedPower > 0 && target.MaximumPower > target.PrintedPower)
            {
                target.MaximumPower = target.PrintedPower;
                if (target.Power > target.MaximumPower) target.Power = target.MaximumPower;
            }
            board.Notices.Add(new RulesNotice { Kind = "DispelPositive", SourceId = board.AbilitySource != null ? board.AbilitySource.Id : -1, TargetId = target.Id });
            return 0;
        }
    }

    public sealed class DispelNegativeAbility : TargetedCardAbility
    {
        public override BattlePhase Phase => BattlePhase.SupportTarget;
        public DispelNegativeAbility(string name) : base(name, CardTargetScope.AnyAlly, 0, 1, true, false, CardTargetClass.Mortal) { }
        public override bool CanTarget(UnitState source, UnitState target)
        {
            return target != null && target.Power > 0 && (target.ClassTag == "Human" || target.ClassTag == "Hero");
        }
        public override int Resolve(BoardState board, UnitState target, int targetIndex)
        {
            target.Cleanse();
            target.ClearArmorSuspension();
            board.Notices.Add(new RulesNotice { Kind = "DispelNegative", SourceId = board.AbilitySource != null ? board.AbilitySource.Id : -1, TargetId = target.Id });
            return 0;
        }
    }

    public sealed class MoveUnitsAbility : TargetedCardAbility
    {
        public override BattlePhase Phase { get; }
        private readonly bool allies;
        public MoveUnitsAbility(string name, bool allies)
            : base(name, allies ? CardTargetScope.AnyAlly : CardTargetScope.AnyEnemy, 0, BoardState.LaneCount * BoardState.SlotsPerSide, true, false)
        {
            this.allies = allies;
            Phase = allies ? BattlePhase.SupportTarget : BattlePhase.PrimaryTarget;
        }
        public override int Resolve(BoardState board, UnitState target, int targetIndex)
        {
            bool moved = board.TryMoveUnit(target.Id, 1 - target.Lane, !allies);
            if (moved) board.Notices.Add(new RulesNotice { Kind = allies ? "MoveAlly" : "MoveEnemy", TargetId = target.Id, Lane = target.Lane });
            return 0;
        }
    }

    public sealed class HighestPowerStrikeAbility : DamageCardAbility, IBoardTargetingAbility
    {
        public HighestPowerStrikeAbility(string name)
            : base(name, CardTargetScope.AnyEnemy, DamageType.Lightning, 5, minTargets: 0) { }
        public bool CanFinish(BoardState board) => true;
        public bool CanTarget(BoardState board, UnitState target)
        {
            int max = 0;
            UnitState source = board.AbilitySource;
            if (source == null) return false;
            foreach (UnitState unit in board.Units)
                if (unit.Power > max && unit.IsPlayer != source.IsPlayer) max = unit.Power;
            return max > 0 && target.Power == max;
        }
    }

    public sealed class LaneLightningAbility : TargetedCardAbility, ILaneChoiceAbility
    {
        public override BattlePhase Phase => BattlePhase.LaneChoice;
        public LaneLightningAbility(string name) : base(name, CardTargetScope.AnyAlly, 1, 1, true, false) { }
        public override bool CanPlay(BoardState board, int lane) => true;
        public override bool CanTarget(UnitState source, UnitState target) => false;
        public override int Resolve(BoardState board, UnitState target, int targetIndex) => 0;
        public void Apply(BoardState board, int lane)
        {
            board.LaneAuras.RemoveAll(aura => aura.Lane == lane && aura.Immunity == DamageType.Lightning);
            board.LaneAuras.Add(new LaneAura { Lane = lane, ExpiresAfterRound = board.Round + 1, Immunity = DamageType.Lightning });
            board.BindUnits();
            board.Notices.Add(new RulesNotice { Kind = "LaneLightning", Lane = lane, SourceId = board.AbilitySource != null ? board.AbilitySource.Id : -1, Amount = board.Round + 1 });
        }
    }

    public sealed class BurnRowAbility : TargetedCardAbility, ILaneChoiceAbility
    {
        public override BattlePhase Phase => BattlePhase.LaneChoice;
        public BurnRowAbility(string name) : base(name, CardTargetScope.AnyEnemy, 1, 1, true, false) { }
        public override bool CanPlay(BoardState board, int lane) => true;
        public override bool CanTarget(UnitState source, UnitState target) => false;
        public override int Resolve(BoardState board, UnitState target, int targetIndex) => 0;
        public void Apply(BoardState board, int lane)
        {
            UnitState source = board.AbilitySource;
            board.CreateBurn(lane, source != null ? source.Id : -1, source != null && source.IsPlayer);
        }
    }

    public sealed class DuelAbility : TargetedCardAbility
    {
        public override BattlePhase Phase => BattlePhase.PrimaryTarget;
        public DuelAbility(string name) : base(name, CardTargetScope.AnyEnemy, 0, 1, true, false) { }
        public override int Resolve(BoardState board, UnitState target, int targetIndex)
        {
            return board.Duel(board.AbilitySource, target);
        }
    }

    public sealed class StripShieldDamageAbility : DamageCardAbility
    {
        private readonly int amount;
        public StripShieldDamageAbility(string name, int amount)
            : base(name, CardTargetScope.AnyEnemy, DamageType.Physical, amount, minTargets: 0)
        { this.amount = amount; }
        public override int Resolve(BoardState board, UnitState target, int targetIndex)
        {
            if (target.Shield)
            {
                target.Shield = false;
                board.Notices.Add(new RulesNotice { Kind = "ShieldRemoved", TargetId = target.Id, SourceId = board.AbilitySource != null ? board.AbilitySource.Id : -1 });
            }
            return target.ApplyDamage(amount, DamageType.Physical);
        }
    }

    public sealed class ArmInterceptAbility : TargetedCardAbility, IDeploymentAbility
    {
        public override BattlePhase Phase => BattlePhase.SupportTarget;
        public ArmInterceptAbility(string name) : base(name, CardTargetScope.SourceLaneAllies, 0, 1, true, false) { }
        public override bool CanTarget(UnitState source, UnitState target) => false;
        public void OnDeployed(BoardState board, UnitState source) { source.InterceptArmed = true; }
        public override int Resolve(BoardState board, UnitState target, int targetIndex) => 0;
    }

    public sealed class CloseTheGatesAbility : TargetedCardAbility
    {
        public override BattlePhase Phase => BattlePhase.PrimaryTarget;
        public CloseTheGatesAbility(string name) : base(name, CardTargetScope.AnyEnemy, 0, 1, true, false) { }
        public override int Resolve(BoardState board, UnitState target, int targetIndex)
        {
            if (target.ClassTag == "God")
            {
                if (target.Power > 1) target.Power = 1;
                board.Notices.Add(new RulesNotice { Kind = "PowerReduced", TargetId = target.Id, Amount = target.Power, SourceId = board.AbilitySource != null ? board.AbilitySource.Id : -1 });
                return 0;
            }
            board.ForceBanish(target.Id);
            target.Power = 0;
            board.Notices.Add(new RulesNotice { Kind = "Destroy", TargetId = target.Id, SourceId = board.AbilitySource != null ? board.AbilitySource.Id : -1 });
            return 0;
        }
    }

    public sealed partial class BoardState
    {
        public readonly List<RulesNotice> Notices = new List<RulesNotice>();
        public readonly List<DuelRecord> Duels = new List<DuelRecord>();
        public readonly List<BurnMark> Burns = new List<BurnMark>();
        public readonly List<BurnTick> BurnTicks = new List<BurnTick>();
        public readonly List<LaneAura> LaneAuras = new List<LaneAura>();
        private readonly HashSet<int> forceBanish = new HashSet<int>();
        private bool resolvingDuel;
        private int deathWaveDepth;
        private bool deathWaveHades;

        public void BindUnits()
        {
            foreach (UnitState unit in Units) unit.Board = this;
            foreach (UnitState unit in Fallen) unit.Board = this;
        }

        public bool LaneGrantsLightningImmunity(int lane)
        {
            return LaneAuras.Exists(aura => aura.Lane == lane && aura.Immunity == DamageType.Lightning && aura.ExpiresAfterRound >= Round);
        }

        public void ForceBanish(int unitId) { forceBanish.Add(unitId); }

        public bool ChooseLane(int lane)
        {
            if (Phase != BattlePhase.LaneChoice || !(activeAbility is ILaneChoiceAbility choice) || lane < 0 || lane >= LaneTotal) return false;
            choice.Apply(this, lane);
            CompletePlay();
            return true;
        }

        public void CreateBurn(int lane, int sourceId, bool sourceIsPlayer)
        {
            if (lane < 0 || lane >= LaneTotal) return;
            Burns.RemoveAll(burn => burn.Lane == lane);
            Burns.Add(new BurnMark { Lane = lane, SourceId = sourceId, SourceIsPlayer = sourceIsPlayer });
            Notices.Add(new RulesNotice { Kind = "Burn", Lane = lane, SourceId = sourceId, Amount = 3 });
        }

        public int Duel(UnitState first, UnitState second)
        {
            if (first == null || second == null || first == second || first.Power <= 0 || second.Power <= 0) return 0;
            int firstPower = first.Power, secondPower = second.Power;
            first.Board = this; second.Board = this;
            BeginDeathWave();
            try
            {
                resolvingDuel = true;
                int toSecond = second.ApplyDamage(firstPower, DamageType.Physical);
                int toFirst = first.ApplyDamage(secondPower, DamageType.Physical);
                resolvingDuel = false;
                Duels.Add(new DuelRecord { FirstId = first.Id, SecondId = second.Id, DamageToFirst = toFirst, DamageToSecond = toSecond });
                Notices.Add(new RulesNotice { Kind = "Duel", SourceId = first.Id, TargetId = second.Id, Amount = toSecond, Detail = toFirst.ToString() });
                if (second.Power == 0 && Units.Contains(second)) RemoveDefeated(second, DefeatCause.Damage, first.Id, first.IsPlayer, DamageType.Physical);
                if (first.Power == 0 && Units.Contains(first)) RemoveDefeated(first, DefeatCause.Damage, second.Id, second.IsPlayer, DamageType.Physical);
                return toSecond;
            }
            finally
            {
                resolvingDuel = false;
                EndDeathWave();
            }
        }

        public int ApplyArtemisHit(UnitState artemis, UnitState target)
        {
            if (artemis == null || target == null || target.Power <= 0) return 0;
            bool wounded = target.Power < target.MaximumPower;
            if (wounded)
            {
                target.Power = 0;
                Notices.Add(new RulesNotice { Kind = "Destroy", SourceId = artemis.Id, TargetId = target.Id, Detail = "wounded" });
                return 0;
            }
            target.Board = this;
            int dealt = target.ApplyDamage(3, DamageType.Physical);
            if (dealt > 0 && target.Power > 0) EchoHunters(artemis, target, 3, DamageType.Physical);
            return dealt;
        }

        public void EchoHunters(UnitState master, UnitState target, int amount, DamageType type)
        {
            if (master == null || target == null || amount <= 0) return;
            List<UnitState> hunters = Units.FindAll(unit => unit.HunterMasterId == master.Id && unit.Power > 0);
            foreach (UnitState hunter in hunters)
            {
                if (target.Power <= 0 || !Units.Contains(target)) break;
                target.Board = this;
                int dealt = target.ApplyDamage(amount, type);
                Notices.Add(new RulesNotice { Kind = "HunterStrike", SourceId = hunter.Id, TargetId = target.Id, Amount = dealt });
            }
        }

        public List<UnitState> SpawnHunters(UnitState artemis)
        {
            var spawned = new List<UnitState>();
            if (artemis == null || artemis.Power <= 0) return spawned;
            foreach (int slot in new[] { artemis.Slot - 1, artemis.Slot + 1 })
            {
                if (slot < 0 || slot >= LaneCapacity || At(artemis.IsPlayer, artemis.Lane, slot) != null) continue;
                var hunter = new UnitState
                {
                    Id = nextUnitId++, CardId = "GR20H", Name = "ARTEMIS HUNTER", Faction = artemis.Faction,
                    ClassTag = "Summon", IsPlayer = artemis.IsPlayer, Lane = artemis.Lane, Slot = slot,
                    Power = 2, MaximumPower = 2, PrintedPower = 2, HunterMasterId = artemis.Id, Board = this
                };
                Units.Add(hunter);
                spawned.Add(hunter);
                Notices.Add(new RulesNotice { Kind = "HunterSpawn", SourceId = artemis.Id, TargetId = hunter.Id, Lane = artemis.Lane, Amount = slot });
            }
            return spawned;
        }

        private void SettlePendingHunters()
        {
            List<UnitState> pending = Units.FindAll(unit => unit.PendingHunterSpawn && unit.Power > 0);
            foreach (UnitState unit in pending)
            {
                unit.PendingHunterSpawn = false;
                SpawnHunters(unit);
            }
        }

        private void OnLaneChanged(UnitState unit)
        {
            if (unit == null || unit.PassiveKind != CardPassiveKind.ArtemisStrategy || unit.IsSilenced || unit.Power <= 0) return;
            Notices.Add(new RulesNotice { Kind = "ArtemisLane", SourceId = unit.Id, Lane = unit.Lane, Detail = unit.DeployedMode.ToString() });
            if (unit.DeployedMode == PlayMode.Support)
            {
                SpawnHunters(unit);
                return;
            }
            UnitState best = null;
            foreach (UnitState enemy in Units)
            {
                if (enemy.Power <= 0 || enemy.Lane != unit.Lane || enemy.IsPlayer == unit.IsPlayer) continue;
                if (best == null || enemy.Power < best.Power || (enemy.Power == best.Power && enemy.Slot < best.Slot)) best = enemy;
            }
            if (best == null) return;
            int dealt = ApplyArtemisHit(unit, best);
            if (best.Power == 0 && Units.Contains(best)) RemoveDefeated(best, DefeatCause.Damage, unit.Id, unit.IsPlayer, DamageType.Physical);
            if (dealt > 0) MaybeIntercept(best, unit.Id, dealt);
        }

        private void MaybeIntercept(UnitState victim, int sourceId, int applied)
        {
            if (resolvingDuel || applied <= 0 || victim == null) return;
            UnitState source = Units.Find(unit => unit.Id == sourceId && unit.Power > 0);
            if (source == null || source.IsPlayer == victim.IsPlayer) return;
            UnitState guard = Units.Find(unit => unit.InterceptArmed && !unit.IsSilenced && unit.Power > 0 && unit.IsPlayer == victim.IsPlayer);
            if (guard == null || guard.Id == source.Id) return;
            guard.InterceptArmed = false;
            Notices.Add(new RulesNotice { Kind = "Intercept", SourceId = guard.Id, TargetId = source.Id });
            Duel(guard, source);
        }

        private void BeginDeathWave()
        {
            if (deathWaveDepth == 0)
                deathWaveHades = Units.Exists(candidate => candidate.Power > 0 && !candidate.IsSilenced && candidate.PassiveKind == CardPassiveKind.Underworld);
            deathWaveDepth++;
        }

        private void EndDeathWave()
        {
            if (deathWaveDepth == 0) return;
            deathWaveDepth--;
            if (deathWaveDepth == 0) deathWaveHades = false;
        }

        private void ApplyDeathBanish(UnitState unit, int sourceId)
        {
            bool mortal = unit.ClassTag == "Human" || unit.ClassTag == "Hero";
            bool hadesPresent = deathWaveHades || Units.Exists(candidate => candidate.Power > 0 && !candidate.IsSilenced && candidate.PassiveKind == CardPassiveKind.Underworld);
            bool forced = forceBanish.Remove(unit.Id);
            if ((!mortal || !hadesPresent) && !forced) return;
            Fallen.Remove(unit);
            ForgetGraveyard(unit);
            if (!Banished.Contains(unit)) Banished.Add(unit);
            Notices.Add(new RulesNotice { Kind = "Banish", SourceId = sourceId, TargetId = unit.Id, Detail = forced ? "ability" : "hades" });
        }

        private void ExpireLaneAuras()
        {
            LaneAuras.RemoveAll(aura => aura.ExpiresAfterRound <= Round);
        }

        private void ResolveBurnRoundStart()
        {
            BeginDeathWave();
            try { ResolveBurnRoundStartCore(); }
            finally { EndDeathWave(); }
        }

        private void ResolveBurnRoundStartCore()
        {
            var dead = new Dictionary<UnitState, BurnMark>();
            foreach (BurnMark burn in Burns)
            {
                var tick = new BurnTick { Lane = burn.Lane, Round = Round };
                foreach (UnitState unit in Units.ToArray())
                {
                    if (unit.Power <= 0 || unit.Lane != burn.Lane) continue;
                    unit.Board = this;
                    int damage = unit.ApplyDamage(1, DamageType.Fire);
                    tick.Hits.Add(new BurnHit { UnitId = unit.Id, Damage = damage });
                    if (unit.Power == 0 && !dead.ContainsKey(unit)) dead.Add(unit, burn);
                }
                BurnTicks.Add(tick);
                burn.TicksLeft--;
            }
            foreach (KeyValuePair<UnitState, BurnMark> entry in dead)
                RemoveDefeated(entry.Key, DefeatCause.Damage, entry.Value.SourceId, entry.Value.SourceIsPlayer, DamageType.Fire);
            Burns.RemoveAll(burn => burn.TicksLeft <= 0);
        }

        private void ClearGreekState()
        {
            Notices.Clear();
            Duels.Clear();
            Burns.Clear();
            BurnTicks.Clear();
            LaneAuras.Clear();
            forceBanish.Clear();
            resolvingDuel = false;
            deathWaveDepth = 0;
            deathWaveHades = false;
        }
    }
}
