#nullable disable // Ported from the Unity client. Field layout matches the authored assets.
using Yggdrasil.Rules;
namespace Godwoven.Editor
{
    public static partial class GreekSetChecks
    {
        private static void Artemis(CardRules r,bool p,int lane)
        {
            var b=Fresh(r,p);var e=Unit(b,200,!p,lane,8);Deploy(b,r,PlayMode.Offense,lane);Check(b.ResolveStrike(e.Id,out int hit,out _)&&hit==3&&e.Power==5,"Healthy target takes 3");
            b=Fresh(r,p);e=Unit(b,200,!p,lane,8);e.Power=7;Deploy(b,r,PlayMode.Offense,lane);Check(b.ResolveStrike(e.Id,out hit,out _)&&hit==0&&e.Power==0&&b.Fallen.Contains(e),"A wounded target is destroyed");
            b=Fresh(r,p);var source=Deploy(b,r,PlayMode.Support,lane);
            var hunters=b.Units.FindAll(u=>u.CardId=="GR20H"&&u.HunterMasterId==source.Id);
            Check(hunters.Count==2&&hunters.Exists(u=>u.Slot==source.Slot-1)&&hunters.Exists(u=>u.Slot==source.Slot+1)&&hunters.TrueForAll(u=>u.Power==2&&u.Lane==lane&&u.ClassTag=="Summon"),"One hunter on each open side");
            var bulky=Unit(b,210,!p,lane,20,"Human",8);
            Check(b.ApplyArtemisHit(source,bulky)==3&&bulky.Power==20-3-hunters.Count*3,"Each living hunter deals the same 3 Physical");
            var hurt=Unit(b,211,!p,lane,8,"Human",9);hurt.Power=4;
            Check(b.ApplyArtemisHit(source,hurt)==0&&hurt.Power==0&&hunters.TrueForAll(u=>u.Power==2),"Destroying a wounded target does not echo");
            Check(b.TryMoveUnit(source.Id,1-lane,false)&&source.Lane==1-lane,"Defense mode switches lanes");
            Check(b.Units.FindAll(u=>u.CardId=="GR20H"&&u.Lane==source.Lane&&u.HunterMasterId==source.Id).Count>=1,"Switching lanes in defense spawns again");
            b=Fresh(r,p);e=Unit(b,200,!p,lane,3);var tough=Unit(b,201,!p,lane,6,"Human",1);source=Deploy(b,r,PlayMode.Offense,lane);
            Check(b.FinishAbility()&&b.TryMoveUnit(source.Id,1-lane,false)&&b.TryMoveUnit(source.Id,lane,false)&&e.Power==0&&tough.Power==6,"Switching lanes in offense hits the lowest Power enemy");
        }
    }
}
