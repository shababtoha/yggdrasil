#nullable disable // Ported from the Unity client. Field layout matches the authored assets.
using UnityEditor;
using Yggdrasil.Rules;
namespace Godwoven.Editor
{
    public static partial class NorseRulesChecks
    {
        private static void ValidateShieldbearer()
        {
            var asset=AssetDatabase.LoadAssetAtPath<CardDefinition>("Assets/Godwoven/Cards/Norse/Shieldbearer.asset");Check(asset.artwork!=null,"Shield portrait");var r=asset.CreateRules();Check(r.Cost==2&&r.Power==2,"Shield stats");
            foreach(bool p in new[]{true,false})foreach(int lane in new[]{0,1})
            {
                foreach(string kind in new[]{"Human","Hero","God","Summon"})
                {
                    var b=Fresh(r,p);var enemy=Fixture(b,!p,lane,kind);enemy.Silence(2);var source=Play(b,r,PlayMode.Offense,lane);
                    Check(source.Power==(kind=="Hero"||kind=="God"?4:2),"Class presence not suppressed; only one bonus");
                }
                var board=Fresh(r,p);var target=Fixture(board,p,lane,"Hero");var shield=Play(board,r,PlayMode.Support,lane);
                Check(!board.CanTarget(shield)&&board.ApplySupport(target.Id)&&target.Ward&&target.Anchor&&board.FinishAbility(),"Other mortal Ward Anchor");
                if(board.OpponentResponsePending){board.BeginOpponentTurn();board.PassOpponentTurn();}
                Check(board.AdvanceRound()&&target.Anchor&&board.AdvanceRound()&&!target.Anchor&&target.Ward,"Independent timed Anchor and persistent Ward");
                board=Fresh(r,p);target=Fixture(board,p,lane,"Human");shield=Play(board,r,PlayMode.Support,lane);target.ClassTag="God";Check(!board.CanTarget(target),"Cannot guard God");target.ClassTag="Summon";Check(!board.CanTarget(target),"Cannot guard token");
            }
        }
    }
}
