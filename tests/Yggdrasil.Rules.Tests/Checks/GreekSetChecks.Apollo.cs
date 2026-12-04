#nullable disable // Ported from the Unity client. Field layout matches the authored assets.
using Yggdrasil.Rules;
namespace Godwoven.Editor
{
    public static partial class GreekSetChecks
    {
        private static void Apollo(CardRules r,bool p,int lane)
        {
            var b=Fresh(r,p);var deck=p?b.PlayerDeck:b.OpponentDeck;deck.Add(r);deck.Add(r);deck.Add(r);
            var e=Unit(b,200,!p,lane);e.Armor=5;e.Ward=true;Deploy(b,r,PlayMode.Offense,lane);
            Check(b.ResolveStrike(e.Id,out int hit,out _)&&hit==0&&!e.Ward&&b.Phase==BattlePhase.ForecastChoice,"Ward blocks piercing shot; Forecast remains independent");
            Check(b.ForecastOptions.Count==2&&!b.ChooseForecast(2,false),"Only top two and atomic invalid index");
            Check(b.ChooseForecast(1,true)&&b.ChooseForecast(0,false)&&deck.Count==3,"Duplicate physical card names resolve by index without drawing");
            b=Fresh(r,p);deck=p?b.PlayerDeck:b.OpponentDeck;deck.Add(r);Deploy(b,r,PlayMode.Offense,lane);
            Check(b.Phase==BattlePhase.ForecastChoice&&b.ForecastOptions.Count==1&&b.ChooseForecast(0,true),"No damage target still Forecasts available one");
            b=Fresh(r,p);Deploy(b,r,PlayMode.Offense,lane);Check(b.Phase!=BattlePhase.ForecastChoice,"Empty deck no effect");
            b=Fresh(r,p);var a=Unit(b,200,p,lane,5,"God");var c=Unit(b,201,p,lane,5,"Summon",1);a.Power=2;c.Power=4;a.Silence(2);c.Silence(2);Deploy(b,r,PlayMode.Support,lane);
            Check(b.ApplySupport(a.Id)&&!b.CanTarget(a)&&b.ApplySupport(c.Id)&&a.IsSilenced&&c.IsSilenced&&a.Power==2,"Stage distinct targets before recovery");
            Check(b.FinishAbility()&&!a.IsSilenced&&!c.IsSilenced&&a.Power==4&&c.Power==5,"Cleanse all then capped healing");
            var aRule=new CardRules("a","A","GREEK","Human",1,1,r.Offense,r.Defense);var bRule=new CardRules("b","B","GREEK","Human",1,1,r.Offense,r.Defense);var cRule=new CardRules("c","C","GREEK","Human",1,1,r.Offense,r.Defense);
            var cards=new System.Collections.Generic.List<CardRules>{aRule,bRule,cRule};var f=new DeckForecast(cards,2);
            Check(f.Choose(0,true)&&f.Choose(0,false)&&cards[0]==bRule&&cards[1]==cRule&&cards[2]==aRule,"Exact top/bottom order with unseen remainder");
        }
    }
}
