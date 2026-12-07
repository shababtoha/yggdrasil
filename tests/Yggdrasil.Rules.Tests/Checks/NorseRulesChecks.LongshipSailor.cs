#nullable disable // Ported from the Unity client. Field layout matches the authored assets.
using UnityEditor;
using Yggdrasil.Rules;

namespace Godwoven.Editor
{
    public static partial class NorseRulesChecks
    {
        private static void ValidateLongshipSailor()
        {
            var asset = AssetDatabase.LoadAssetAtPath<CardDefinition>("Assets/Godwoven/Cards/Norse/LongshipSailor.asset");
            Check(asset.artwork != null, "Longship Sailor portrait");
            var rules = asset.CreateRules();
            Check(rules.Cost == 3 && rules.Power == 3 && rules.WaterResistance == 1, "Sailor printed stats");
            foreach (bool player in new[] { true, false }) foreach (int lane in new[] { 0, 1 })
            {
                var board = Fresh(rules, player);
                var ally = Fixture(board, player, 1-lane, "Hero", 2, 4);
                ally.Ward = true; ally.Silence(2); ally.Protection.Add(1, true, 2);
                var singer = new UnitState { Id=201, IsPlayer=player, Lane=lane, Slot=1, ClassTag="Human", PassiveKind=CardPassiveKind.Skald, Power=1, MaximumPower=1 };
                board.Units.Add(singer);
                var source = Play(board, rules, PlayMode.Offense, lane);
                Check(!board.CanTarget(source) && !board.CanTarget(singer) && board.CanTarget(ally), "Pull other-lane mortal only");
                ally.ClassTag="God"; Check(!board.CanTarget(ally), "Pull excludes Gods");
                ally.ClassTag="Summon"; Check(!board.CanTarget(ally), "Pull excludes tokens"); ally.ClassTag="Hero";
                Check(board.ApplySupport(ally.Id) && ally.Lane==lane && ally.Power==3 && ally.MaximumPower==5 && ally.IsSilenced && ally.Ward, "Pull then Boost, friendly Anchor permits movement");
                Check(!singer.SkaldEntrySpent && singer.Power==1 && board.FinishAbility(), "Movement is not Hero arrival from hand");
                Check(source.ApplyDamage(1,DamageType.Water)==0 && source.Power==3, "Printed Water resistance");
                source.Ward=true; Check(source.ApplyDamage(1,DamageType.Water)==0 && source.Ward, "Zero damage keeps Ward");
                source.Silence(2); Check(source.ApplyDamage(1,DamageType.Water)==0 && !source.Ward && source.Power==3, "Silence suppresses resistance before Ward");
                Check(source.ApplyDamage(1,DamageType.Water)==1 && source.Power==2, "Suppressed resistance exposes Water hit");

                board=Fresh(rules,player); ally=Fixture(board,player,lane,"Hero",2,4); ally.Silence(2); ally.Ward=true;
                board.Floods.Add(new MarkedFlood { Lane=1-lane }); source=Play(board,rules,PlayMode.Support,lane);
                Check(source.Power==3 && board.Floods.Count==1 && !board.CanTarget(source) && board.CanTarget(ally), "Wrong-lane weather retained, no self boost, heal independently available");
                Check(board.ApplySupport(ally.Id) && ally.Power==3 && ally.MaximumPower==4 && ally.IsSilenced && ally.Ward && board.FinishAbility(), "Heal one without Cleanse, overheal, or protection removal");
                board=Fresh(rules,player); board.Floods.Add(new MarkedFlood {Lane=lane}); source=Play(board,rules,PlayMode.Support,lane);
                Check(source.Power==4 && source.MaximumPower==4 && board.Floods.Count==0 && board.Phase!=BattlePhase.SupportTarget, "Clear/self boost persists without heal targets");
                Check(!board.RemoveFlood(lane) && !board.RemoveFlood(-1) && source.Power==4, "No repeated clearing reward");

                board=Fresh(rules,player);
                for(int i=0;i<9;i++)board.Units.Add(new UnitState {Id=200+i,IsPlayer=player,Lane=lane,Slot=i,ClassTag="Human",Power=1,MaximumPower=1});
                ally=new UnitState {Id=300,IsPlayer=player,Lane=1-lane,Slot=0,ClassTag="Human",Power=2,MaximumPower=2};board.Units.Add(ally);
                source=Play(board,rules,PlayMode.Offense,lane);
                Check(board.ApplySupport(ally.Id) && ally.Lane==1-lane && ally.Power==2 && ally.MaximumPower==2 && board.FinishAbility(), "Entry fills tenth space; failed pull grants no boost");
                Check(board.Units.FindAll(u=>u.IsPlayer==player&&u.Lane==lane).Count==10, "Capacity remains ten");
            }
            ValidateSailorRealWeather(rules);
        }

        private static void ValidateSailorRealWeather(CardRules sailor)
        {
            var poseidon=AssetDatabase.LoadAssetAtPath<CardDefinition>("Assets/Godwoven/Cards/Poseidon.asset").CreateRules();
            foreach(bool player in new[]{true,false}) foreach(int lane in new[]{0,1})
            {
                var board=new BoardState(new[]{poseidon,sailor},2,10,true,true);
                var human=Hero(board,200,true,lane);var opponent=Hero(board,201,false,lane);
                var source=Play(board,poseidon,PlayMode.Offense,lane);
                Check(board.Floods.Count==1&&!board.IsFloodMarked(human)&&board.IsFloodMarked(opponent),"Actual enemy-row weather coverage");
                Check(board.BeginOpponentTurn(),"Weather opponent priority");
                if(player){Check(board.PassOpponentTurn()&&board.AdvanceRound(),"Reach next player round after real first tick");}
                var target=player?human:opponent;int before=target.Power;
                var ship=Play(board,sailor,PlayMode.Support,lane);
                Check(ship.Power==4&&board.Floods.Count==0&&!board.IsFloodMarked(human)&&!board.IsFloodMarked(opponent),"Either owner clears all marks and remaining ticks");
                Check(board.ApplySupport(target.Id)&&target.Power==System.Math.Min(before+1,target.MaximumPower)&&board.FinishAbility(),"Independent heal after weather removal");
                if(player){Check(board.BeginOpponentTurn()&&board.PassOpponentTurn(),"Finish response before cleared-weather round end");}
                int oldHuman=human.Power,oldOpponent=opponent.Power;
                Check(board.AdvanceRound()&&human.Power==oldHuman&&opponent.Power==oldOpponent,"Cleared weather never ticks again");
            }
        }
    }
}
