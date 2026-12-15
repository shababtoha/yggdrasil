#nullable disable
namespace Yggdrasil.Rules
{
    public sealed class WoundedDamageAbility : DamageCardAbility
    {
        public WoundedDamageAbility(string name) : base(name, CardTargetScope.SourceLaneEnemies, DamageType.Physical, 3, minTargets: 0) { }
        public override int Resolve(BoardState board, UnitState target, int index) => board.ApplyArtemisHit(board.AbilitySource, target);
    }

    public sealed class SanctuaryAbility : TargetedCardAbility, IDeploymentAbility
    {
        public override BattlePhase Phase => BattlePhase.SupportTarget;
        public SanctuaryAbility(string name) : base(name, CardTargetScope.SourceLaneAllies, 0, 1, true, false) { }
        public override bool CanTarget(UnitState source, UnitState target) => false;
        public void OnDeployed(BoardState board, UnitState source)
        {
            if (board.Units.Exists(unit => unit != source && unit.IsPlayer == source.IsPlayer && unit.Lane == source.Lane && unit.Slot < 0))
                source.PendingHunterSpawn = true;
            else board.SpawnHunters(source);
        }
        public override int Resolve(BoardState board, UnitState target, int index) => 0;
    }
}
