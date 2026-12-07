#nullable disable // Ported from the Unity client. Field layout matches the authored assets.
using Yggdrasil.Rules;
namespace Godwoven.Editor
{
    public static partial class GreekSetChecks
    {
        private static void Athena(CardRules r,bool p,int lane)
        {
            var b=Fresh(r,p);var e=Unit(b,200,!p,lane);e.Ward=true;Deploy(b,r,PlayMode.Offense,lane);
            Check(b.ResolveStrike(e.Id,out int hit,out _)&&hit==1&&!e.Ward,"Remove Ward before damage");
            b=Fresh(r,p);e=Unit(b,200,!p,lane);e.Armor=1;e.Ward=true;Deploy(b,r,PlayMode.Offense,lane);
            Check(b.ResolveStrike(e.Id,out hit,out _)&&hit==0&&!e.Ward,"Armor prevents hit but Ward already removed");
            b=Fresh(r,p);var a=Unit(b,200,p,lane,6,"God");var source=Deploy(b,r,PlayMode.Support,lane);
            Check(b.ApplySupport(source.Id)&&!b.CanTarget(source)&&b.ApplySupport(a.Id)&&source.Ward&&a.Ward&&b.FinishAbility(),"Two distinct allies including self and God");
        }
    }
}
