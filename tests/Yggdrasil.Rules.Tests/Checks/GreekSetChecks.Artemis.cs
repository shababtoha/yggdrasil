#nullable disable // Ported from the Unity client. Field layout matches the authored assets.
using Yggdrasil.Rules;
namespace Godwoven.Editor
{
    public static partial class GreekSetChecks
    {
        private static void Artemis(CardRules r,bool p,int lane)
        {
            var b=Fresh(r,p);var e=Unit(b,200,!p,lane,8);Deploy(b,r,PlayMode.Offense,lane);Check(b.ResolveStrike(e.Id,out int hit,out _)&&hit==3,"Healthy target three");
            b=Fresh(r,p);e=Unit(b,200,!p,lane,8);e.Power=7;e.Power++;e.MaximumPower++;Deploy(b,r,PlayMode.Offense,lane);Check(b.ResolveStrike(e.Id,out hit,out _)&&hit==5,"Boosted target remains wounded: five");
            b=Fresh(r,p);e=Unit(b,200,!p,lane,8);e.Power=7;e.Armor=2;e.Ward=true;Deploy(b,r,PlayMode.Offense,lane);Check(b.ResolveStrike(e.Id,out hit,out _)&&hit==0&&!e.Ward,"Ward blocks the single larger hit");
            foreach(int targetLane in new[]{0,1})
            {
                b=Fresh(r,p);var a=Unit(b,200,p,targetLane,3,"Hero");var source=Deploy(b,r,PlayMode.Support,lane);
                Check(source.Ward&&!b.CanTarget(source)&&b.CanTarget(a),"Independent self Ward and either-lane mortal");
                Check(b.ApplySupport(a.Id)&&a.Lane==1-targetLane&&a.Ward&&source.Ward&&b.FinishAbility(),"Successful rescue grants both Wards");
            }
            b=Fresh(r,p);var mortal=Unit(b,200,p,lane);var s=Deploy(b,r,PlayMode.Support,lane);for(int slot=0;slot<10;slot++)Unit(b,300+slot,p,1-lane,1,"Human",slot);
            Check(b.ApplySupport(mortal.Id)&&mortal.Lane==lane&&!mortal.Ward&&s.Ward&&b.FinishAbility(),"Failed move no mortal Ward; self Ward remains");
            b=Fresh(r,p);s=Deploy(b,r,PlayMode.Support,lane);s=b.Units.Find(u=>u.CardId==r.Id);Check(s.Ward,"Empty defense still grants self Ward");
        }
    }
}
