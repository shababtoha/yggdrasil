#nullable disable // Ported from the Unity client. Field layout matches the authored assets.
using Yggdrasil.Rules;
namespace Godwoven.Editor
{
    public static partial class GreekSetChecks
    {
        private static void MarkAll(BoardState b){}
        private static void ReplyPass(BoardState b){if(b.OpponentResponsePending){b.BeginOpponentTurn();b.PassOpponentTurn();}}
        private static void Poseidon(CardRules r,bool p,int lane)
        {
            var b=Fresh(r,p);var ally=Unit(b,200,p,lane,5);var enemy=Unit(b,210,!p,lane,5);var god=Deploy(b,r,PlayMode.Offense,lane);
            Check(god.WaterImmune&&god.ApplyDamage(9,DamageType.Water)==0,"Poseidon Water immunity");
            Check(b.Floods.Count==1&&enemy.Power==5&&!b.CanTarget(enemy)&&b.Phase!=BattlePhase.FloodMarkTargets,"Whole enemy row Flood, no immediate hit or mark choices");ReplyPass(b);
            var newcomer=Unit(b,220,!p,lane,5,"Human",2);
            Check(b.AdvanceRound()&&b.Round==2&&ally.Power==5&&god.Power==4&&enemy.Power==4&&newcomer.Power==4,"Round-start tick hits every current enemy, including newcomers, never allies");
            b.TryMoveUnit(enemy.Id,1-lane,false);Check(b.AdvanceRound()&&b.Round==3&&enemy.Power==4&&newcomer.Power==3&&b.Floods.Count==0,"Moving out avoids second tick; exactly two round starts");
            b=Fresh(r,p);ally=Unit(b,200,p,lane,3);enemy=Unit(b,210,p,lane,3,"Hero",1);god=Deploy(b,r,PlayMode.Support,lane);
            Check(!b.CanTarget(god)&&b.ApplySupport(ally.Id)&&b.ApplySupport(enemy.Id)&&ally.Lane==1-lane&&enemy.Lane==1-lane&&ally.Ward&&enemy.Ward&&b.FinishAbility(),"Safe Passage unchanged");
        }
    }
}
