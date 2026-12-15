#nullable disable // Ported from the Unity client. Field layout matches the authored assets.
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using Yggdrasil.Rules;
namespace Godwoven.Editor
{
    public static class NorsePracticeFlowChecks
    {
        public static void Validate()
        {
            int count=0;Action<bool,string> check=(v,m)=>{if(!v)throw new Exception("Norse mirrored: "+m);count++;};
            var session=AssetDatabase.LoadAssetAtPath<CardPracticeSession>("Assets/Godwoven/Board/NorsePracticeSession.asset");var pool=new List<CardRules>();foreach(var c in session.cards)pool.Add(c.CreateRules());
            var coverage=new HashSet<string>();
            for(int seed=0;seed<40;seed++)
            {
                var b=new BoardState(pool,2,10,true,true);b.PracticeRoundLimit=20;b.HandLimit=20;b.CountMortalsForHandLimit=false;var random=new Random(seed);var policy=new RandomOpponentPolicy(seed);
                check(b.Units.Count==0&&b.Hand.Count==pool.Count&&b.OpponentHand.Count==pool.Count,"Empty independent mirrored opening");
                for(int action=0;action<pool.Count;action++)
                {
                    if(b.Hand.Count==0)break;
                    if(b.BothSidesHaveActed)check(b.AdvanceRound(),"Round closes after both cards");
                    for(int step=0;b.Phase==BattlePhase.DeathChoiceTargets&&step<64;step++)ResolveStep(b,random);
                    var card=b.Hand.Find(c=>c.Cost<=b.Energy);if(card==null){check(b.AdvanceRound(),"Resource refresh");card=b.Hand.Find(c=>c.Cost<=b.Energy);}
                    var mode=random.Next(2)==0?PlayMode.Offense:PlayMode.Support;var lanes=new List<int>();for(int l=0;l<2;l++)if(b.Units.FindAll(u=>u.IsPlayer&&u.Lane==l).Count<b.LaneCapacity)lanes.Add(l);if(lanes.Count==0){check(b.Units.FindAll(u=>u.IsPlayer).Count==20,"Legitimate full-board stop");break;}int lane=lanes[random.Next(lanes.Count)];
                    check(b.SelectCard(card.CardId)&&b.SelectMode(mode)&&b.DeployInserted(lane,0,out _),"Human entry seed="+seed+" action="+action+" card="+card.CardId+" round="+b.Round+" phase="+b.Phase+" energy="+b.Energy);
                    for(int step=0;!b.OpponentResponsePending&&step<10;step++)ResolveStep(b,random);
                    check(b.OpponentResponsePending&&b.BeginOpponentTurn(),"One complete human resolution before reply");
                    var play=policy.ChoosePlay(b);
                    if(play==null)b.PassOpponentTurn();else
                    {
                        coverage.Add(play.CardId+"/"+play.Mode);check(b.SelectCard(play.CardId)&&b.SelectMode(play.Mode)&&b.DeployInserted(play.Lane,0,out _),"Opponent entry");
                        for(int step=0;!b.ActingPlayer&&step<10;step++)ResolveStep(b,random);
                    }
                    check(b.ActingPlayer&&!b.OpponentResponsePending,"Exactly one bounded opponent reply");
                    foreach(var unit in b.Units)check(unit.Power>0&&unit.Power<=unit.MaximumPower&&b.At(unit.IsPlayer,unit.Lane,unit.Slot)==unit,"Live Power and unique owner slots");
                    foreach(var death in b.Defeats)check(death.Cause==DefeatCause.Sacrifice?death.ControllerIsPlayer==death.OwnerIsPlayer:death.ControllerIsPlayer.HasValue&&death.ControllerIsPlayer!=death.OwnerIsPlayer,"Real-play defeat attribution");
                }
                b.Reset();check(b.Units.Count==0&&b.Defeats.Count==0&&b.Hand.Count==pool.Count&&b.OpponentHand.Count==pool.Count,"Complete reset");
            }
            check(coverage.Count==pool.Count*2,"Every implemented opponent card and mode covered");
            Directory.CreateDirectory("QA");File.WriteAllText("QA/norse-mirrored.txt","PASS: "+count+" Norse mirrored assertions across 40 seeded sessions; "+DateTime.UtcNow.ToString("O"));
        }
        internal static void ResolveStep(BoardState b,Random random)
        {
            if(b.Phase==BattlePhase.SelfMoveChoice){b.ChooseSelfMove(random.Next(2)==0,out _);return;}
            if(b.Phase==BattlePhase.FloodMarkTargets){var marks=b.Units.FindAll(b.CanTarget);if(marks.Count>0)b.ChooseFloodMark(marks[random.Next(marks.Count)].Id);return;}
            if(b.Phase==BattlePhase.BanishTarget){var fallen=b.Fallen.Find(b.CanBanish);if(fallen!=null)b.Banish(fallen.Id);else b.FinishBanish();return;}
            if(b.Phase==BattlePhase.ResurrectionTarget){var fallen=b.Fallen.Find(b.IsEligibleFallen);bool done=false;if(fallen!=null)for(int l=0;l<2&&!done;l++)for(int s=0;s<10&&!done;s++)if(b.CanResurrect(fallen.Id,l,s))done=b.Resurrect(fallen.Id,l,s);if(!done)b.FinishAbility();return;}
            if(b.Phase==BattlePhase.MortalHandChoice){b.ChooseMortalHand(random.Next(b.MortalHandOptions.Count));return;}
            if(b.Phase==BattlePhase.ForecastChoice){b.ChooseForecast(0,random.Next(2)==0);return;}
            if(b.Phase==BattlePhase.LaneChoice){b.ChooseLane(random.Next(b.LaneTotal));return;}
            if(b.Phase==BattlePhase.DeathChoiceTargets){var choices=b.Units.FindAll(b.CanTarget);b.ChooseDeathTarget(choices.Count>0?(int?)choices[random.Next(choices.Count)].Id:null);return;}
            var targets=b.Units.FindAll(b.CanTarget);
            if(targets.Count==0){if(!b.FinishAbility())throw new Exception("Unfinishable Norse stage");return;}
            var target=targets[random.Next(targets.Count)];
            if(b.Phase==BattlePhase.SupportTarget){b.ApplySupport(target.Id);if(b.SupportTargetsChosen>=b.TargetLimit)b.FinishAbility();}
            else b.ResolveStrike(target.Id,out _,out _);
        }
    }
}
