#nullable disable // Ported from the Unity client. Field layout matches the authored assets.
using Yggdrasil.Rules;
namespace Godwoven.Editor
{
    public static partial class GreekSetChecks
    {
        private static void Athena(CardRules r,bool p,int lane)
        {
            var b=Fresh(r,p);var source=Deploy(b,r,PlayMode.Offense,lane);
            Check(source.HalveAllDamage,"Aegis is present");
            source.Silence(1);Check(source.ApplyDamage(2,DamageType.Fire)==2,"Silence suppresses Aegis");
            b=Fresh(r,p);source=Deploy(b,r,PlayMode.Offense,lane);
            Check(source.ApplyDamage(3,DamageType.Physical)==1&&source.ApplyDamage(2,DamageType.Lightning)==1,"Aegis halves every damage type");
            b=Fresh(r,p);var enemy=Unit(b,200,!p,lane);enemy.Protection.Add(0,true,2);Deploy(b,r,PlayMode.Offense,lane);
            Check(b.ResolveStrike(enemy.Id,out _,out _)&&enemy.Lane==lane,"Anchor blocks an enemy move");
            b=Fresh(r,p);enemy=Unit(b,200,!p,lane);var other=Unit(b,201,!p,lane,4,"Human",1);source=Deploy(b,r,PlayMode.Offense,lane);
            Check(b.ResolveStrike(enemy.Id,out _,out _)&&enemy.Lane==1-lane&&b.ResolveStrike(other.Id,out _,out _)&&other.Lane==1-lane,"Enemy units move to the other lane");
            b=Fresh(r,p);var ally=Unit(b,200,p,lane,6,"God");ally.Protection.Add(0,true,2);source=Deploy(b,r,PlayMode.Support,lane);
            Check(b.ApplySupport(source.Id)&&source.Lane==1-lane&&b.ApplySupport(ally.Id)&&ally.Lane==1-lane&&b.FinishAbility(),"Selected allies, including Athena, move; their own Anchor does not stop them");
        }
    }
}
