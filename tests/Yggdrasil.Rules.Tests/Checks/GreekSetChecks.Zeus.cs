#nullable disable // Ported from the Unity client. Field layout matches the authored assets.
using Yggdrasil.Rules;
namespace Godwoven.Editor
{
    public static partial class GreekSetChecks
    {
        private static void Zeus(CardRules r,bool p,int lane)
        {
            Check(r.Cost==5&&r.Power==5&&r.LightningImmune,"New Zeus stats");
            var b=Fresh(r,p);var a=Unit(b,200,!p,lane);var c=Unit(b,201,!p,lane,6,"Human",1);var z=Deploy(b,r,PlayMode.Offense,lane);
            Check(b.ResolveStrike(a.Id,out int hit,out _)&&hit==3&&!b.CanTarget(a),"First hit three; distinct second");Check(b.ResolveStrike(c.Id,out hit,out _)&&hit==1,"Second hit one");
            Check(z.ApplyDamage(3,DamageType.Lightning)==0,"Printed immunity");z.Silence(1);Check(z.ApplyDamage(1,DamageType.Lightning)==1,"Silenced immunity");
            b=Fresh(r,p);z=Deploy(b,r,PlayMode.Offense,lane);Check(b.Phase!=BattlePhase.PrimaryTarget,"Legal empty offense");
            b=Fresh(r,p);a=Unit(b,200,p,lane);c=Unit(b,201,p,lane,6,"God",1);z=Deploy(b,r,PlayMode.Support,lane);
            Check(!b.CanTarget(z)&&b.ApplySupport(a.Id)&&!b.CanTarget(a)&&b.ApplySupport(c.Id)&&a.Ward&&c.Ward&&b.FinishAbility(),"Two other distinct allies");
        }
    }
}
