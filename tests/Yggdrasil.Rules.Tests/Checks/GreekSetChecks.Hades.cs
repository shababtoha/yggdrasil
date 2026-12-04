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
            var b=Fresh(r,p);var a=FallenUnit(b,200,!p);var c=FallenUnit(b,201,!p,"Hero");var god=FallenUnit(b,202,!p,"God");var own=FallenUnit(b,203,p);var enemy=Unit(b,210,!p,lane);
            Deploy(b,r,PlayMode.Offense,lane);Check(b.Phase==BattlePhase.BanishTarget&&!b.CanBanish(own)&&!b.CanBanish(god),"Only enemy fallen mortals");
            Check(b.Banish(a.Id)&&!b.Banish(a.Id)&&b.Banish(c.Id)&&b.Banished.Count==2&&b.Phase==BattlePhase.PrimaryTarget,"Two distinct banishments then damage");
            Check(b.ResolveStrike(enemy.Id,out int hit,out _)&&hit==2,"Independent Arcane hit");
            b=Fresh(r,p);enemy=Unit(b,210,!p,lane);Deploy(b,r,PlayMode.Offense,lane);Check(b.Phase==BattlePhase.PrimaryTarget&&b.ResolveStrike(enemy.Id,out hit,out _)&&hit==2,"No fallen still permits damage");
            b=Fresh(r,p);a=FallenUnit(b,200,!p);Deploy(b,r,PlayMode.Offense,lane);Check(b.Banish(a.Id)&&b.Banished.Contains(a),"No living enemy still permits banishment");
            b=Fresh(r,p);a=FallenUnit(b,200,p);god=FallenUnit(b,201,p,"God");c=FallenUnit(b,202,p,"Summon");var used=FallenUnit(b,203,p);used.HasBeenResurrected=true;
            Deploy(b,r,PlayMode.Support,lane);Check(b.IsEligibleFallen(a)&&!b.IsEligibleFallen(god)&&!b.IsEligibleFallen(c)&&!b.IsEligibleFallen(used),"Revival exact eligibility");
            Check(!b.CanResurrect(a.Id,1-lane,0)&&b.CanResurrect(a.Id,lane,0),"Only source lane");
            Check(b.Resurrect(a.Id,lane,0)&&a.Power==3&&a.MaximumPower==5&&!a.Ward&&!a.IsSilenced&&a.Armor==1&&a.MusteredPowerGained==2&&a.HasBeenResurrected,"Printed cap, status cleanup and spent flag preservation without Ward");
            b=Fresh(r,p);a=FallenUnit(b,200,p);for(int slot=0;slot<9;slot++)Unit(b,300+slot,p,lane,1,"Human",slot);
            Check(b.SelectCard(r.Id)&&b.SelectMode(PlayMode.Support)&&b.DeployInserted(lane,0,out _)&&b.Fallen.Contains(a),"Full after source enters: body legal, optional revival skipped");
        }
    }
}
