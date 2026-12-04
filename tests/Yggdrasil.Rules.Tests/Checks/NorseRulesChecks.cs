#nullable disable // Ported from the Unity client. Field layout matches the authored assets.
using System;
using System.IO;
using UnityEditor;
using Yggdrasil.Rules;
namespace Godwoven.Editor
{
    public static partial class NorseRulesChecks
    {
        private static int count;
        private static void Check(bool value,string message){if(!value)throw new Exception("Norse rules: "+message);count++;}
        private static BoardState PoolBoard(CardRules[] pool,bool player)
        {
            var b=new BoardState(pool,2,10,true,!player);b.Units.Clear();b.Fallen.Clear();
            if(!player){var opening=pool[0];b.SelectCard(opening.Id);b.SelectMode(PlayMode.Offense);b.DeployInserted(1,0,out _);while(!b.OpponentResponsePending&&b.CanFinishAbility)b.FinishAbility();Check(b.BeginOpponentTurn(),"Opponent pool setup");b.Units.Clear();b.Floods.Clear();}
            return b;
        }
        private static BoardState Fresh(CardRules r,bool player)
        {
            var b=new BoardState(new[]{r},2,10,true,!player);b.Units.Clear();b.Fallen.Clear();
            if(!player){b.SelectCard(r.Id);b.SelectMode(PlayMode.Offense);b.DeployInserted(0,0,out _);while(!b.OpponentResponsePending&&b.CanFinishAbility)b.FinishAbility();Check(b.BeginOpponentTurn(),"Opponent setup");b.Units.Clear();b.Floods.Clear();}
            return b;
        }
        private static UnitState Fixture(BoardState b,bool p,int lane,string kind="Human",int power=3,int maximum=3)
        {var u=new UnitState {Id=200,IsPlayer=p,Lane=lane,Slot=0,ClassTag=kind,Faction="GREEK",Power=power,MaximumPower=maximum,PrintedPower=maximum,Name="Fixture"};b.Units.Add(u);return u;}
        private static UnitState Play(BoardState b,CardRules r,PlayMode mode,int lane)
        {bool player=b.ActingPlayer;Check(b.SelectCard(r.Id)&&b.SelectMode(mode)&&b.DeployInserted(lane,0,out _),"Legal entry");return b.Units.Find(u=>u.CardId==r.Id&&u.IsPlayer==player);}
        public static void Validate()
        {
            count=0;var asset=AssetDatabase.LoadAssetAtPath<CardDefinition>("Assets/Godwoven/Cards/Norse/Raider.asset");Check(asset!=null&&asset.artwork!=null,"Raider art and asset");var r=asset.CreateRules();Check(r.Cost==2&&r.Power==3&&r.Faction=="NORSE"&&r.ClassTag=="Human","Printed Raider stats");
            foreach(bool p in new[]{true,false})foreach(int lane in new[]{0,1})
            {
                var b=Fresh(r,p);var a=Fixture(b,p,lane);a.Ward=true;a.Armor=99;a.PhysicalImmune=true;a.MusteredPowerGained=2;a.Silence(2);var source=Play(b,r,PlayMode.Offense,lane);
                Check(!b.CanTarget(source),"Exclude source");a.ClassTag="Hero";Check(!b.CanTarget(a),"Exclude Hero sacrifice");a.ClassTag="God";Check(!b.CanTarget(a),"Exclude God sacrifice");a.ClassTag="Summon";Check(!b.CanTarget(a),"Exclude token fuel");a.ClassTag="Human";
                Check(b.ApplySupport(a.Id)&&!b.Units.Contains(a)&&b.Fallen.Contains(a)&&source.Power==5&&source.MaximumPower==5&&a.Power==0,"Sacrifice ignores protection and boosts source");
                Check(b.Defeats.Count==1&&b.Defeats[0].Cause==DefeatCause.Sacrifice&&b.Defeats[0].ControllerIsPlayer==p&&b.Defeats[0].OwnerIsPlayer==p&&b.Defeats[0].SourceId==source.Id&&b.Defeats[0].WasSilenced&&b.Defeats[0].DamageType==null,"Typed defeat snapshot with cause owner and suppression");
                Check(!b.ApplySupport(a.Id)&&!b.TrySacrificeHuman(a.Id,source.Id)&&source.Power==5&&b.FinishAbility(),"No duplicate sacrifice/reward");
                new ResurrectionCardAbility("Fixture",3).Resolve(b,a,0);Check(a.HasBeenResurrected&&a.MusteredPowerGained==2&&b.Defeats[0].WasSilenced,"Revival preserves spent flags and immutable death snapshot");
                b=Fresh(r,p);a=Fixture(b,p,lane,"Hero",2,5);a.Protection.Add(1,true,2);a.Silence(2);source=Play(b,r,PlayMode.Support,lane);
                Check(!b.CanTarget(source)&&b.CanTarget(a),"Wounded other mortal");Check(b.ApplySupport(a.Id)&&a.Lane==1-lane&&a.Power==3&&a.MaximumPower==5&&a.IsSilenced&&b.Defeats.Count==0&&b.FinishAbility(),"Friendly move plus capped heal without Cleanse or defeat");
                b=Fresh(r,p);a=Fixture(b,p,lane,"Human",2,3);source=Play(b,r,PlayMode.Support,lane);for(int s=0;s<10;s++)b.Units.Add(new UnitState {Id=300+s,IsPlayer=p,Lane=1-lane,Slot=s,Power=1});
                Check(b.ApplySupport(a.Id)&&a.Lane==lane&&a.Power==2&&b.FinishAbility(),"Full destination means no move and no heal");
                b=Fresh(r,p);a=Fixture(b,p,lane,"Human",2,3);source=Play(b,r,PlayMode.Support,lane);a.Power=3;Check(!b.CanTarget(a)&&b.FinishAbility(),"Healthy target rejected after selection phase begins");
                b=Fresh(r,p);a=Fixture(b,!p,lane);source=Play(b,r,PlayMode.Offense,lane);Check(!b.TrySacrificeHuman(a.Id,source.Id),"No enemy sacrifice");
            }
            var damageBoard=Fresh(r,true);var victim=Fixture(damageBoard,false,0,"Human",1,1);
            Check(damageBoard.ApplyDamage(victim.Id,1,DamageType.Arcane,out _,out _,true,123)&&damageBoard.Defeats[0].Cause==DefeatCause.Damage&&damageBoard.Defeats[0].ControllerIsPlayer==true,"Explicit enemy damage attribution");damageBoard.Reset();Check(damageBoard.Defeats.Count==0,"Reset clears event history");
            var limited=Fresh(r,true);for(int s=0;s<10;s++)limited.Units.Add(new UnitState {Id=300+s,IsPlayer=true,Lane=0,Slot=s,Power=1,ClassTag="Human"});limited.SelectCard(r.Id);limited.SelectMode(PlayMode.Offense);
            Check(!limited.DeployInserted(0,0,out _)&&limited.Energy==5&&limited.Hand.Count==1&&limited.Defeats.Count==0,"Sacrifice cannot create initial entry space");
            if(AssetDatabase.LoadAssetAtPath<CardDefinition>("Assets/Godwoven/Cards/Norse/Shieldbearer.asset")!=null) ValidateShieldbearer();
            if(AssetDatabase.LoadAssetAtPath<CardDefinition>("Assets/Godwoven/Cards/Norse/Hunter.asset")!=null) ValidateHunter();
            if(AssetDatabase.LoadAssetAtPath<CardDefinition>("Assets/Godwoven/Cards/Norse/Skald.asset")!=null) ValidateSkald();
            if(AssetDatabase.LoadAssetAtPath<CardDefinition>("Assets/Godwoven/Cards/Norse/LongshipSailor.asset")!=null) ValidateLongshipSailor();
            if(AssetDatabase.LoadAssetAtPath<CardDefinition>("Assets/Godwoven/Cards/Norse/RuneCarver.asset")!=null) ValidateRuneCarver();
            ValidateAdvancedNorse();
            Directory.CreateDirectory("QA");File.WriteAllText("QA/norse-rules.txt","PASS: "+count+" Norse assertions; "+DateTime.UtcNow.ToString("O"));
        }
    }
}
