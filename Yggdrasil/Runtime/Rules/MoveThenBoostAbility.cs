#nullable disable // Ported from the Unity client. Field layout matches the authored assets.
using System;

namespace Yggdrasil.Rules
{
    public sealed class MoveThenBoostAbility : TargetedCardAbility
    {
        public override BattlePhase Phase => BattlePhase.SupportTarget;
        private readonly int boost;

        public MoveThenBoostAbility(string name, int boost, CardTargetClass targetClass = CardTargetClass.Human)
            : base(name, CardTargetScope.SourceLaneAllies, 0, 1, true, true, targetClass)
        {
            if (boost < 0) throw new ArgumentOutOfRangeException(nameof(boost));
            this.boost = boost;
        }

        public override int Resolve(BoardState board, UnitState target, int targetIndex)
        {
            if (board.TryMoveUnit(target.Id, 1 - target.Lane, false) && target.Power > 0 && board.Units.Contains(target))
            {
                target.Power += boost;
                target.MaximumPower += boost;
            }
            return 0;
        }
    }
}
