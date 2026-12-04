#nullable disable // Ported from the Unity client. Field layout matches the authored assets.
using UnityEditor;
using Yggdrasil.Rules;
namespace Godwoven.Editor
{
    public static partial class NorseRulesChecks
    {
        private static UnitState Hero(BoardState b,int id,bool p,int lane,int slot=0)
        {var unit=new UnitState {Id=id,IsPlayer=p,Lane=lane,Slot=slot,ClassTag="Hero",Faction="GREEK",Power=3,MaximumPower=3,PrintedPower=3,Name="Hero fixture"};b.Units.Add(unit);return unit;}
        private static void ValidateSkald()
        {
            var asset=AssetDatabase.LoadAssetAtPath<CardDefinition>("Assets/Godwoven/Cards/Norse/Skald.asset");Check(asset.artwork!=null,"Skald art");var r=asset.CreateRules();Check(r.Cost==1&&r.Power==1&&r.PassiveKind==CardPassiveKind.Skald,"Skald stats");
            var raider=AssetDatabase.LoadAssetAtPath<CardDefinition>("Assets/Godwoven/Cards/Norse/Raider.asset").CreateRules();
            foreach(bool p in new[]{true,false})foreach(int lane in new[]{0,1})
            {
                foreach(var mode in new[]{PlayMode.Offense,PlayMode.Support})
                {
                    var b=Fresh(r,p);var hero=Hero(b,200,p,lane);hero.Silence(2);var skald=Play(b,r,mode,lane);Check(!b.CanTarget(skald)&&b.CanTarget(hero),"Hero only, either faction");
                    Check(b.ApplySupport(hero.Id)&&b.FinishAbility(),"Skald mode completes");Check(mode==PlayMode.Offense?hero.Power==4&&hero.MaximumPower==4&&hero.IsSilenced:hero.Power==3&&!hero.IsSilenced&&hero.Ward,"Boost or Cleanse/Ward, no healing");
                    b.ApplyDamage(skald.Id,1,DamageType.Arcane,out _,out _);Check(b.Phase==BattlePhase.DeathChoiceTargets&&b.DeathChoosingPlayer==p&&skald.SkaldLastDeedSpent,"Owner receives queued spent-once Last Deed");
                    Check(!b.AdvanceRound()&&!b.ChooseDeathTarget(skald.Id),"No premature round or invalid target");int before=hero.Power;
                    Check(b.ChooseDeathTarget(hero.Id)&&hero.Power==before+1&&!b.ChooseDeathTarget(hero.Id),"Exactly one chosen Hero buff");
                    b.Fallen.Remove(skald);new ResurrectionCardAbility("Fixture",3,false).Resolve(b,skald,0);skald.Slot=9;b.Units.Add(skald);b.ApplyDamage(skald.Id,1,DamageType.Arcane,out _,out _);
                    Check(b.Phase!=BattlePhase.DeathChoiceTargets&&hero.Power==before+1&&skald.SkaldLastDeedSpent,"Revived copy cannot repeat Last Deed");
                }
                var board=PoolBoard(new[]{r,raider},p);var h=Hero(board,200,p,lane);var singer=Play(board,r,PlayMode.Offense,lane);board.FinishAbility();
                if(!p){if(board.BothSidesHaveActed&&board.CanAdvanceRound)board.AdvanceRound();board.SelectCard(raider.Id);board.SelectMode(PlayMode.Offense);board.DeployInserted(1-lane,0,out _);Check(board.BeginOpponentTurn(),"Second opponent priority");}
                var attacker=Play(board,raider,PlayMode.Offense,lane);Check(board.ApplySupport(singer.Id)&&board.Phase==BattlePhase.DeathChoiceTargets&&attacker.Power==3,"Sacrifice pauses before deferred source gain");
                Check(board.ChooseDeathTarget(h.Id)&&h.Power==4&&attacker.Power==5&&board.FinishAbility(),"Hero gift then Raider gain, one action resolution");
                board=Fresh(r,p);h=Hero(board,200,p,lane);singer=Play(board,r,PlayMode.Offense,lane);board.FinishAbility();singer.Silence(2);board.ApplyDamage(singer.Id,1,DamageType.Arcane,out _,out _);
                Check(!singer.SkaldLastDeedSpent&&board.Phase!=BattlePhase.DeathChoiceTargets,"Silence denies death reward without consuming unused flag");
                board.Fallen.Remove(singer);new ResurrectionCardAbility("Fixture",3,false).Resolve(board,singer,0);singer.Slot=9;board.Units.Add(singer);board.ApplyDamage(singer.Id,1,DamageType.Arcane,out _,out _);
                Check(board.Phase==BattlePhase.DeathChoiceTargets&&board.ChooseDeathTarget(null)&&singer.SkaldLastDeedSpent&&h.Power==3,"Skipped reward still spent; unused suppressed life can later trigger");
                board=Fresh(r,p);singer=Play(board,r,PlayMode.Offense,lane);singer=board.Units.Find(u=>u.CardId==r.Id&&u.IsPlayer==p);board.ApplyDamage(singer.Id,1,DamageType.Arcane,out _,out _);Check(singer.SkaldLastDeedSpent&&board.Phase!=BattlePhase.DeathChoiceTargets,"No Hero consumes queued allowance without blocking");
                var heroRules=AssetDatabase.LoadAssetAtPath<CardDefinition>("Assets/Godwoven/Cards/Heracles.asset").CreateRules();board=PoolBoard(new[]{r,heroRules},p);
                var listener=new UnitState {Id=200,CardId=r.Id,IsPlayer=p,Lane=lane,Slot=0,ClassTag="Human",PassiveKind=CardPassiveKind.Skald,Power=1,MaximumPower=1,PrintedPower=1};board.Units.Add(listener);
                var spent=new UnitState {Id=201,IsPlayer=p,Lane=lane,Slot=1,ClassTag="Human",PassiveKind=CardPassiveKind.Skald,Power=2,MaximumPower=2,SkaldEntrySpent=true};board.Units.Add(spent);
                var muted=new UnitState {Id=202,IsPlayer=p,Lane=lane,Slot=2,ClassTag="Human",PassiveKind=CardPassiveKind.Skald,Power=1,MaximumPower=1};muted.Silence(2);board.Units.Add(muted);
                var entering=Play(board,heroRules,PlayMode.Support,lane);Check(listener.Power==2&&listener.SkaldEntrySpent&&spent.Power==2&&muted.Power==1&&!muted.SkaldEntrySpent,"Hero from hand triggers only eligible unused listener");board.FinishAbility();
                board.TryMoveUnit(entering.Id,1-lane,false);board.TryMoveUnit(entering.Id,lane,false);new ResurrectionCardAbility("Fixture",3,false).Resolve(board,entering,0);Check(listener.Power==2&&listener.SkaldEntrySpent,"Movement and revival do not replay Hero entry");
            }
            var poseidon=AssetDatabase.LoadAssetAtPath<CardDefinition>("Assets/Godwoven/Cards/Poseidon.asset").CreateRules();
            var floodBoard=Fresh(poseidon,true);var floodHero=Hero(floodBoard,200,true,0);
            var floodSkald=new UnitState {Id=201,CardId=r.Id,Name="Skald",IsPlayer=true,Lane=0,Slot=1,ClassTag="Human",Power=1,MaximumPower=1,PrintedPower=1,PassiveKind=CardPassiveKind.Skald};floodBoard.Units.Add(floodSkald);
            Play(floodBoard,poseidon,PlayMode.Offense,0);Check(floodBoard.CreateFlood(0,false,900),"Enemy-created whole-row Flood");
            Check(floodBoard.AdvanceRound()&&floodBoard.Round==2&&floodBoard.Phase==BattlePhase.DeathChoiceTargets&&floodHero.Power==2,"Round-start Flood pauses for owner-controlled death choice");
            Check(floodBoard.ChooseDeathTarget(floodHero.Id)&&floodHero.Power==3&&floodBoard.Round==2&&floodSkald.SkaldLastDeedSpent,"Death gift then round advances exactly once");
        }
    }
}
