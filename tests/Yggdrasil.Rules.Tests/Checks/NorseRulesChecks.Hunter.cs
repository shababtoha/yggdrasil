#nullable disable // Ported from the Unity client. Field layout matches the authored assets.
using UnityEditor;
using Yggdrasil.Rules;
namespace Godwoven.Editor
{
    public static partial class NorseRulesChecks
    {
        private static UnitState Ally(BoardState b,bool p,int lane)
        {var u=new UnitState {Id=201,IsPlayer=p,Lane=lane,Slot=1,ClassTag="Human",Power=2,MaximumPower=5,PrintedPower=5,Name="Wounded ally"};u.Silence(2);b.Units.Add(u);return u;}
        private static void ValidateHunter()
        {
            var asset=AssetDatabase.LoadAssetAtPath<CardDefinition>("Assets/Godwoven/Cards/Norse/Hunter.asset");Check(asset.artwork!=null,"Hunter portrait");var r=asset.CreateRules();Check(r.Cost==3&&r.Power==3,"Hunter stats");
            foreach(bool p in new[]{true,false})foreach(int lane in new[]{0,1})
            {
                var b=Fresh(r,p);var e=Fixture(b,!p,lane,"God",4,5);Play(b,r,PlayMode.Offense,lane);e.Power=5;Check(!b.CanTarget(e),"Healthy enemy excluded");e.Power=4;Check(b.ResolveStrike(e.Id,out int hit,out _)&&hit==3&&e.Power==1,"Wounded target three Physical");
                b=Fresh(r,p);e=Fixture(b,!p,lane,"Human",4,5);e.Ward=true;var a=Ally(b,p,lane);Play(b,r,PlayMode.Support,lane);
                Check(b.ResolveStrike(e.Id,out hit,out _)&&hit==0&&!e.Ward&&b.Phase==BattlePhase.SupportTarget,"Prevented shot still advances independently to heal");
                Check(b.ActingPlayer==p&&!b.OpponentResponsePending&&!b.BeginOpponentTurn(),"No reply between stages");a.ClassTag="Hero";Check(!b.CanTarget(a),"Heal Human only");a.ClassTag="Human";
                Check(b.ApplySupport(a.Id)&&a.Power==4&&a.MaximumPower==5&&a.IsSilenced&&b.FinishAbility(),"Heal two without Cleanse or maximum increase");Check(!b.ResolveStrike(e.Id,out _,out _),"No repeated shot after sequence");
                b=Fresh(r,p);e=Fixture(b,!p,lane,"Human",4,5);a=Ally(b,p,lane);Play(b,r,PlayMode.Support,lane);
                Check(b.FinishAbility()&&b.Phase==BattlePhase.SupportTarget&&e.Power==4,"Skip shot but keep independent heal");Check(b.ApplySupport(a.Id)&&a.Power==4&&b.FinishAbility(),"Heal after skipped shot");
                b=Fresh(r,p);a=Ally(b,p,lane);var source=Play(b,r,PlayMode.Support,lane);Check(b.Phase==BattlePhase.SupportTarget,"No enemies skips shot automatically");
                b.ApplyDamage(source.Id,100,DamageType.Arcane,out _,out _);Check(b.ApplySupport(a.Id)&&a.Power==4&&b.FinishAbility(),"Committed independent heal uses last-known lane even if source leaves");
                b=Fresh(r,p);source=Play(b,r,PlayMode.Support,lane);Check(b.CanTarget(source)&&b.ApplySupport(source.Id)&&source.Power==3&&b.FinishAbility(),"Healthy self heal legal without overheal");
            }
        }
    }
}
