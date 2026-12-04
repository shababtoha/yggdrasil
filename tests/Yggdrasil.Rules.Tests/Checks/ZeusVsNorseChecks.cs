#nullable disable // Ported from the Unity client. Field layout matches the authored assets.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using Yggdrasil.Rules;

namespace Godwoven.Editor
{
    public static class ZeusVsNorseChecks
    {
        public static void Validate()
        {
            int count=0;Action<bool,string> check=(ok,message)=>{if(!ok)throw new Exception("Random faction hands: "+message);count++;};
            var session=AssetDatabase.LoadAssetAtPath<CardPracticeSession>("Assets/Godwoven/Board/ZeusVsNorseSession.asset");
            var greek=Array.ConvertAll(session.cards,c=>c.CreateRules());var norse=Array.ConvertAll(session.opponentCards,c=>c.CreateRules());
            check(greek.Length==20&&norse.Length==20&&session.openingHandSize==10&&string.IsNullOrEmpty(session.startingSelectedCardId),"Twenty-card source pools, ten-card deal, no forced Zeus");
            var coverage=new HashSet<string>();var greekDeals=new HashSet<string>();var norseDeals=new HashSet<string>();var greekSeen=new HashSet<string>();var norseSeen=new HashSet<string>();int zeusDeals=0;
            for(int seed=0;seed<100;seed++)
            {
                var b=new BoardState(greek,2,10,true,true,norse,10,seed){PracticeRoundLimit=20,HandLimit=10};var random=new Random(seed);var opponent=new RandomOpponentPolicy(seed);
                check(b.Units.Count==0&&b.Hand.Count==10&&b.OpponentHand.Count==10&&b.Hand.All(c=>c.Faction=="GREEK")&&b.OpponentHand.All(c=>c.Faction=="NORSE"),"Empty independent ten-card faction opening");
                check(b.Hand.Select(c=>c.CardId).Distinct().Count()==10&&b.OpponentHand.Select(c=>c.CardId).Distinct().Count()==10,"No duplicate physical selections in either initial hand");
                string fingerprint=string.Join(",",b.Hand.Select(c=>c.CardId));greekDeals.Add(fingerprint);norseDeals.Add(string.Join(",",b.OpponentHand.Select(c=>c.CardId)));
                foreach(var card in b.Hand)greekSeen.Add(card.CardId);foreach(var card in b.OpponentHand)norseSeen.Add(card.CardId);if(b.ZeusInHand)zeusDeals++;
                var same=new BoardState(greek,2,10,true,true,norse,10,seed);
                check(fingerprint==string.Join(",",same.Hand.Select(c=>c.CardId)),"Explicit test seed reproduces opening deal");
                for(int action=0;action<10&&b.Hand.Count>0;action++)
                {
                    if(b.BothSidesHaveActed&&b.CanAdvanceRound)check(b.AdvanceRound(),"Round closes after both cards");
                    if(b.PracticeEnded)break;
                    for(int step=0;b.Phase==BattlePhase.DeathChoiceTargets&&step<64;step++)NorsePracticeFlowChecks.ResolveStep(b,new System.Random(1));
                    var card=b.Hand.Find(c=>c.Cost<=b.Energy);
                    if(card==null)
                    {
                        check(b.AdvanceRound(),"Energy refresh after completed replies");
                        for(int step=0;b.Phase==BattlePhase.DeathChoiceTargets&&step<64;step++)NorsePracticeFlowChecks.ResolveStep(b,random);
                        card=b.Hand.Find(c=>c.Cost<=b.Energy);check(card!=null,"Affordable card after round-end death choices");
                    }
                    var lanes=new List<int>();for(int lane=0;lane<2;lane++)if(b.Units.Count(u=>u.IsPlayer&&u.Lane==lane)<10)lanes.Add(lane);if(lanes.Count==0)break;
                    int chosen=lanes[random.Next(lanes.Count)];var mode=random.Next(2)==0?PlayMode.Offense:PlayMode.Support;
                    check(b.SelectCard(card.CardId)&&b.SelectMode(mode)&&b.DeployInserted(chosen,0,out _),"Greek legal arrival from dealt hand");
                    for(int step=0;!b.OpponentResponsePending&&step<64;step++)NorsePracticeFlowChecks.ResolveStep(b,random);
                    check(b.OpponentResponsePending&&b.BeginOpponentTurn(),"Greek complete before Norse action");
                    var play=opponent.ChoosePlay(b);
                    if(play==null)b.PassOpponentTurn();else
                    {
                        coverage.Add(play.CardId+"/"+play.Mode);check(b.SelectCard(play.CardId)&&b.SelectMode(play.Mode)&&b.DeployInserted(play.Lane,0,out _),"Norse legal arrival from independently dealt hand");
                        for(int step=0;!b.ActingPlayer&&step<64;step++)NorsePracticeFlowChecks.ResolveStep(b,random);
                    }
                    check(b.ActingPlayer&&!b.OpponentResponsePending,"Exactly one fully settled Norse reply");
                    foreach(var unit in b.Units)check(unit.Power>0&&unit.Power<=unit.MaximumPower&&b.At(unit.IsPlayer,unit.Lane,unit.Slot)==unit,"Live units and unique slots");
                }
                b.Reset();same.Reset();check(b.Hand.Count==10&&b.OpponentHand.Count==10&&b.Hand.All(c=>c.Faction=="GREEK")&&b.OpponentHand.All(c=>c.Faction=="NORSE")&&b.SelectedCardId==null,"Reset redeals independent factions without selection");
                check(string.Join(",",b.Hand.Select(c=>c.CardId))==string.Join(",",same.Hand.Select(c=>c.CardId))&&string.Join(",",b.Hand.Select(c=>c.CardId))!=fingerprint,"Reset advances shuffle state, with reproducible test seeds");
            }
            check(coverage.Count==40,"All twenty Norse cards in both opponent modes reached across random hands");
            check(greekSeen.Count==20&&norseSeen.Count==20&&greekDeals.Count>90&&norseDeals.Count>90&&zeusDeals>0&&zeusDeals<100,"All source cards sampled, varied independent deals, Zeus sometimes present and absent");
            var all=new BoardState(greek,2,10,true,true,norse);check(all.Hand.Count==20&&all.OpponentHand.Count==20,"Full-set diagnostic mode remains available");
            File.WriteAllText("QA/zeus-vs-norse-rules.txt","PASS: "+count+" random Greek10-of-20 versus Norse10-of-20 assertions across 100 seeded sessions; "+DateTime.UtcNow.ToString("O"));
        }
    }
}
