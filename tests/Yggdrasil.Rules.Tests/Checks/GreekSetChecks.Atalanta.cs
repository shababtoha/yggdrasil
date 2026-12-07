#nullable disable // Ported from the Unity client. Field layout matches the authored assets.
using System;
using Yggdrasil.Rules;
namespace Godwoven.Editor
{
    public static partial class GreekSetChecks
    {
        private static void Atalanta(CardRules r,bool p,int lane)
        {
            var b=Fresh(r,p); var e=Unit(b,200,!p,lane); e.Armor=5; Deploy(b,r,PlayMode.Offense,lane);
            Check(b.ResolveStrike(e.Id,out int hit,out _) && hit==2,"Pierces Armor");
            b=Fresh(r,p); e=Unit(b,200,!p,lane); e.Ward=true; e.Armor=5; Deploy(b,r,PlayMode.Offense,lane);
            Check(b.ResolveStrike(e.Id,out hit,out _) && hit==0 && !e.Ward,"Piercing retains Ward counter");
            b=Fresh(r,p); var source=Deploy(b,r,PlayMode.Support,lane);
            Check(source.Ward && b.Phase==BattlePhase.SelfMoveChoice,"Ward before optional movement"); Check(b.ChooseSelfMove(false,out bool moved)&&!moved&&source.Lane==lane&&source.Ward,"Stay retains Ward");
            b=Fresh(r,p); source=Deploy(b,r,PlayMode.Support,lane); Check(b.ChooseSelfMove(true,out moved)&&moved&&source.Lane==1-lane&&source.Ward,"Retreat retains Ward");
            b=Fresh(r,p); source=Deploy(b,r,PlayMode.Support,lane); for(int slot=0;slot<10;slot++)Unit(b,200+slot,p,1-lane,1,"Human",slot);
            Check(b.ChooseSelfMove(true,out moved)&&!moved&&source.Ward&&source.Lane==lane,"Full destination still keeps Ward");
        }
    }
}
