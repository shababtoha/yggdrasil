#nullable disable // Ported from the Unity client. Field layout matches the authored assets.
using UnityEditor;
using Yggdrasil.Rules;
namespace Godwoven.Editor
{
    public static partial class NorseRulesChecks
    {
        private static void ValidateNorseIntegration()
        {
            var poseidon=AssetDatabase.LoadAssetAtPath<CardDefinition>("Assets/Godwoven/Cards/Poseidon.asset").CreateRules();
            var berserker=AssetDatabase.LoadAssetAtPath<CardDefinition>("Assets/Godwoven/Cards/Norse/Berserker.asset").CreateRules();
            var hel=AssetDatabase.LoadAssetAtPath<CardDefinition>("Assets/Godwoven/Cards/Norse/Hel.asset").CreateRules();
            foreach(var passive in new[]{CardPassiveKind.Jarl,CardPassiveKind.Freyja})
            {
                var b=Fresh(poseidon,true);
                var listener=new UnitState {Id=200,IsPlayer=false,Lane=0,Slot=0,ClassTag=passive==CardPassiveKind.Jarl?"Human":"God",Faction="NORSE",Power=1,MaximumPower=3,PassiveKind=passive};
                var victim=new UnitState {Id=201,IsPlayer=false,Lane=0,Slot=1,ClassTag="Human",Faction="NORSE",Power=1,MaximumPower=3};b.Units.Add(listener);b.Units.Add(victim);
                Play(b,poseidon,PlayMode.Offense,0);
                Check(b.Floods.Count==1&&b.AdvanceRound(),"Actual Flood simultaneous listener casualties");
                Check(listener.Power==0&&listener.NorseDeathPowerGained==0&&b.Fallen.Contains(listener)&&b.Fallen.Contains(victim),"Dead-in-batch listener cannot gain before removal");
            }
            {
                var b=Fresh(poseidon,true);
                var victim=new UnitState {Id=200,IsPlayer=false,Lane=0,Slot=0,ClassTag="Human",Faction="NORSE",Power=1,MaximumPower=3,PassiveKind=CardPassiveKind.Berserker};
                var ally=new UnitState {Id=201,IsPlayer=true,Lane=0,Slot=0,ClassTag="Human",Faction="NORSE",Power=3,MaximumPower=3};b.Units.Add(victim);b.Units.Add(ally);
                var god=Play(b,poseidon,PlayMode.Offense,0);Check(b.Floods.Count==1,"Enemy-only row weather");
                Check(b.RemoveWithoutDefeat(god.Id)&&b.AdvanceRound()&&b.Phase==BattlePhase.DeathChoiceTargets&&!b.DeathChoosingPlayer&&b.Round==2,"Enemy Flood remains attributed after source departure and pauses round cleanup");
                Check(b.Defeats[0].SourceId==god.Id&&b.Defeats[0].ControllerIsPlayer==true&&b.ChooseDeathTarget(ally.Id)&&ally.Power==2&&b.Round==2,"Attributed Flood Last Deed settles before new round");
            }
            foreach(bool silenced in new[]{false,true})
            {
                var b=Fresh(berserker,true);var source=Play(b,berserker,PlayMode.Offense,0);
                if(silenced)source.Silence(2);
                var enemy=new UnitState {Id=200,IsPlayer=false,Lane=0,Slot=0,ClassTag="Human",Power=2,MaximumPower=2,Armor=1,Ward=true};b.Units.Add(enemy);
                b.ApplyDamage(source.Id,2,DamageType.Arcane,out _,out _,false,enemy.Id);
                if(silenced)Check(b.Phase!=BattlePhase.DeathChoiceTargets&&!source.BerserkerLastDeedSpent,"Silenced Berserker death suppresses allowance");
                else Check(b.ChooseDeathTarget(enemy.Id)&&enemy.Power==2&&enemy.Ward&&source.BerserkerLastDeedSpent,"Armor erases final chip before Ward, allowance still spent");
            }
            {
                var b=Fresh(hel,true);
                for(int lane=0;lane<2;lane++)for(int slot=0;slot<(lane==0?8:10);slot++)b.Units.Add(new UnitState {Id=200+lane*10+slot,IsPlayer=true,Lane=lane,Slot=slot,ClassTag="Human",Power=1,MaximumPower=1});
                var first=new UnitState {Id=500,IsPlayer=true,ClassTag="Human",PrintedPower=3,MaximumPower=3};var second=new UnitState {Id=501,IsPlayer=true,ClassTag="Human",PrintedPower=3,MaximumPower=3};b.Fallen.Add(first);b.Fallen.Add(second);
                Play(b,hel,PlayMode.Support,0);
                Check(b.Resurrect(first.Id,0,9)&&b.Units.Count==20&&b.Phase!=BattlePhase.ResurrectionTarget&&b.Fallen.Contains(second),"Hel checks fresh space after first revive and leaves second corpse unspent");
            }
            var session=AssetDatabase.LoadAssetAtPath<CardPracticeSession>("Assets/Godwoven/Board/NorsePracticeSession.asset");
            Check(session.cards.Length==20&&session.practiceRoundLimit==20&&session.handLimit==20,"Complete diagnostic profile has twenty cards and explicit practice limits");
            int humans=0,heroes=0,gods=0;var ids=new System.Collections.Generic.HashSet<string>();
            foreach(var card in session.cards){Check(card.artwork!=null&&ids.Add(card.cardId),"Unique executable Norse card with portrait");if(card.classTag=="Human")humans++;else if(card.classTag=="Hero")heroes++;else if(card.classTag=="God")gods++;}
            Check(humans==8&&heroes==6&&gods==6,"Norse 8 Human / 6 Hero / 6 God distribution");
        }
    }
}
