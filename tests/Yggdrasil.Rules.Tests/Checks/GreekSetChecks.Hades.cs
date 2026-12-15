#nullable disable // Ported from the Unity client. Field layout matches the authored assets.
using Yggdrasil.Rules;
namespace Godwoven.Editor
{
    public static partial class GreekSetChecks
    {
        private static UnitState FallenUnit(BoardState b,int id,bool p,string kind="Human")
        {
            var u=new UnitState {Id=id,IsPlayer=p,Name="Fallen fixture",ClassTag=kind,Power=0,MaximumPower=9,PrintedPower=5,Ward=true,Armor=4,PrintedArmor=1,MusteredPowerGained=2};u.Silence(3);b.Fallen.Add(u);return u;
        }
        private static void Hades(CardRules r,bool p,int lane)
        {
            var b=Fresh(r,p);var mortal=Unit(b,210,!p,lane,2);var ally=Unit(b,211,p,lane,2,"Hero",1);var god=Unit(b,212,!p,lane,4,"God",2);
            var hades=Deploy(b,r,PlayMode.Support,lane);
            Check(b.ApplyDamage(mortal.Id,9,DamageType.Arcane,out _,out _,sourceId:hades.Id)&&b.Banished.Contains(mortal)&&!b.Fallen.Contains(mortal),"An enemy mortal is banished");
            Check(b.ApplyDamage(ally.Id,9,DamageType.Arcane,out _,out _)&&b.Banished.Contains(ally),"An allied mortal is banished too");
            Check(b.ApplyDamage(god.Id,9,DamageType.Arcane,out _,out _)&&b.Fallen.Contains(god)&&!b.Banished.Contains(god),"Gods are not banished by the passive");
            b=Fresh(r,p);hades=Deploy(b,r,PlayMode.Support,lane);b.FinishAbility();hades.Silence(2);mortal=Unit(b,210,!p,lane,2);
            Check(b.ApplyDamage(mortal.Id,9,DamageType.Arcane,out _,out _)&&b.Fallen.Contains(mortal)&&!b.Banished.Contains(mortal),"Silence suppresses the passive");
            b=Fresh(r,p);var foe=Unit(b,210,!p,lane,4);Deploy(b,r,PlayMode.Offense,lane);
            Check(b.ResolveStrike(foe.Id,out _,out _)&&b.Banished.Contains(foe)&&!b.Fallen.Contains(foe),"Close the Gates destroys and banishes");
            b=Fresh(r,p);var deity=Unit(b,211,!p,lane,6,"God");Deploy(b,r,PlayMode.Offense,lane);
            Check(b.ResolveStrike(deity.Id,out _,out _)&&deity.Power==1&&deity.MaximumPower==6&&b.Units.Contains(deity),"A God is reduced to 1 Power and stays");
            b=Fresh(r,p);var a=FallenUnit(b,200,p);god=FallenUnit(b,201,p,"God");var summon=FallenUnit(b,202,p,"Summon");var used=FallenUnit(b,203,p);used.HasBeenResurrected=true;
            Deploy(b,r,PlayMode.Support,lane);Check(b.IsEligibleFallen(a)&&!b.IsEligibleFallen(god)&&!b.IsEligibleFallen(summon)&&!b.IsEligibleFallen(used),"Revival exact eligibility");
            Check(!b.CanResurrect(a.Id,1-lane,0)&&b.CanResurrect(a.Id,lane,0),"Only source lane");
            Check(b.Resurrect(a.Id,lane,0)&&a.Power==1&&a.MaximumPower==5&&!a.Ward&&!a.IsSilenced&&a.Armor==1&&a.MusteredPowerGained==2&&a.HasBeenResurrected,"Up to 1 printed Power, status cleanup and spent flag preservation without Ward");
            b=Fresh(r,p);a=FallenUnit(b,200,p);for(int slot=0;slot<9;slot++)Unit(b,300+slot,p,lane,1,"Human",slot);
            Check(b.SelectCard(r.Id)&&b.SelectMode(PlayMode.Support)&&b.DeployInserted(lane,0,out _)&&b.Fallen.Contains(a),"Full after source enters: body legal, optional revival skipped");
        }
    }
}
