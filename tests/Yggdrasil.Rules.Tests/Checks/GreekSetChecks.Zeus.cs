#nullable disable // Ported from the Unity client. Field layout matches the authored assets.
using Yggdrasil.Rules;
namespace Godwoven.Editor
{
    public static partial class GreekSetChecks
    {
        private static void Zeus(CardRules r,bool p,int lane)
        {
            Check(r.Cost==5&&r.Power==5&&r.LightningImmune,"New Zeus stats");
            var b=Fresh(r,p);var low=Unit(b,200,!p,lane,4);var high=Unit(b,201,!p,1-lane,6);var tied=Unit(b,202,!p,lane,6,"Human",1);var z=Deploy(b,r,PlayMode.Offense,lane);
            Check(!b.CanTarget(low)&&b.CanTarget(high)&&b.CanTarget(tied),"Only enemies at the highest Power");
            Check(b.ResolveStrike(high.Id,out int hit,out _)&&hit==5&&high.Power==1,"Five Lightning");
            Check(z.ApplyDamage(3,DamageType.Lightning)==0,"Printed immunity");z.Silence(1);Check(z.ApplyDamage(1,DamageType.Lightning)==1,"Silenced immunity");
            b=Fresh(r,p);Deploy(b,r,PlayMode.Offense,lane);Check(b.Phase!=BattlePhase.PrimaryTarget,"Legal empty offense");
            b=Fresh(r,p);var ally=Unit(b,200,p,lane,4);var foe=Unit(b,201,!p,1-lane,4);z=Deploy(b,r,PlayMode.Support,lane);
            Check(b.Phase==BattlePhase.LaneChoice&&b.ChooseLane(1-lane),"Stormguard chooses a lane");
            ally.Board=b;foe.Board=b;
            Check(ally.ApplyDamage(3,DamageType.Lightning)==3&&foe.ApplyDamage(3,DamageType.Lightning)==0,"The chosen lane, both sides");
            var arrival=Unit(b,202,!p,1-lane,4,"Human",1);arrival.Board=b;
            Check(arrival.ApplyDamage(2,DamageType.Lightning)==0,"New arrivals share the aura");
            arrival.Silence(1);Check(arrival.ApplyDamage(2,DamageType.Lightning)==0,"Silence does not remove a lane aura");
            Check(b.AdvanceRound()&&arrival.ApplyDamage(2,DamageType.Lightning)==0,"Aura survives the first round end");
            Check(b.AdvanceRound(),"Second round end");arrival.Cleanse();
            Check(arrival.ApplyDamage(2,DamageType.Lightning)==2,"Aura lasts through the next round");
        }
    }
}
