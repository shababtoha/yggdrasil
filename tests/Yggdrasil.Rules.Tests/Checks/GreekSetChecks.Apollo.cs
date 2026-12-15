#nullable disable // Ported from the Unity client. Field layout matches the authored assets.
using Yggdrasil.Rules;
namespace Godwoven.Editor
{
    public static partial class GreekSetChecks
    {
        private static void Apollo(CardRules r,bool p,int lane)
        {
            Check(r.FireImmune,"Fire Immunity");
            var b=Fresh(r,p);var foe=Unit(b,200,!p,lane,4);var ally=Unit(b,201,p,lane,4,"Human",1);var other=Unit(b,202,!p,1-lane,4);var apollo=Deploy(b,r,PlayMode.Offense,lane);
            Check(apollo.FireImmune&&apollo.ApplyDamage(3,DamageType.Fire)==0,"Apollo ignores Fire");
            Check(b.Phase==BattlePhase.LaneChoice&&b.ChooseLane(lane),"Burn chooses a lane");
            Check(b.Burns.Count==1&&b.AdvanceRound()&&foe.Power==3&&ally.Power==3&&other.Power==4&&apollo.Power==r.Power,"The first tick hits every unit in that lane, allies included");
            Check(b.AdvanceRound()&&foe.Power==2&&b.AdvanceRound()&&foe.Power==1&&b.Burns.Count==0&&b.AdvanceRound()&&foe.Power==1,"Three ticks, then the row goes out");
            b=Fresh(r,p);var immune=Unit(b,200,!p,lane,4);immune.FireImmune=true;Deploy(b,r,PlayMode.Offense,lane);b.ChooseLane(lane);
            Check(b.AdvanceRound()&&immune.Power==4,"Fire Immunity stops Burn");
            b=Fresh(r,p);var a=Unit(b,200,p,lane,5,"God");var c=Unit(b,201,p,lane,5,"Summon",1);a.Power=2;c.Power=4;a.Silence(2);c.Silence(2);Deploy(b,r,PlayMode.Support,lane);
            Check(b.ApplySupport(a.Id)&&!b.CanTarget(a)&&b.ApplySupport(c.Id)&&a.IsSilenced&&c.IsSilenced&&a.Power==2,"Stage distinct targets before recovery");
            Check(b.FinishAbility()&&!a.IsSilenced&&!c.IsSilenced&&a.Power==4&&c.Power==5,"Cleanse all then capped healing");
            var aRule=new CardRules("a","A","GREEK","Human",1,1,r.Offense,r.Defense);var bRule=new CardRules("b","B","GREEK","Human",1,1,r.Offense,r.Defense);var cRule=new CardRules("c","C","GREEK","Human",1,1,r.Offense,r.Defense);
            var cards=new System.Collections.Generic.List<CardRules>{aRule,bRule,cRule};var f=new DeckForecast(cards,2);
            Check(f.Choose(0,true)&&f.Choose(0,false)&&cards[0]==bRule&&cards[1]==cRule&&cards[2]==aRule,"Exact top/bottom order with unseen remainder");
        }
    }
}
