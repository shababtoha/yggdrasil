#nullable disable // Ported from the Unity client. Field layout matches the authored assets.
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using Yggdrasil.Rules;
namespace Godwoven.Editor
{
    public static partial class GreekSetChecks
    {
        public static void ValidateCompleteSet()
        {
            var session=AssetDatabase.LoadAssetAtPath<CardPracticeSession>("Assets/Godwoven/Board/GreekPracticeSession.asset");if(session.cards.Length<20)return;
            count=0;Check(session.cards.Length==20,"Exactly twenty Greek cards");var pool=new List<CardRules>();var ids=new HashSet<string>();
            foreach(var asset in session.cards){var r=asset.CreateRules();Check(ids.Add(r.Id)&&r.Faction=="GREEK"&&asset.artwork!=null,"Unique Greek card and portrait");pool.Add(r);}
            for(int i=1;i<=20;i++)Check(ids.Contains("GR"+i.ToString("00")),"No missing Greek ID");
            foreach(var r in pool)foreach(bool player in new[]{true,false})foreach(int lane in new[]{0,1})foreach(PlayMode mode in new[]{PlayMode.Offense,PlayMode.Support})
            {
                var b=new BoardState(pool,2,10,true,true);Check(b.Units.Count==0&&b.Hand.Count==20&&b.OpponentHand.Count==20,"Empty mirrored twenty-card opening");
                if(!player){b.SelectCard("GR05");b.SelectMode(PlayMode.Offense);b.DeployInserted(0,0,out _);Check(b.BeginOpponentTurn(),"Opponent setup priority");b.Units.Clear();}
                Check(b.SelectCard(r.Id)&&b.SelectMode(mode)&&b.DeployInserted(lane,0,out _),"Every mode available in either lane from initial Energy");
                var source=b.Units.Find(u=>u.IsPlayer==player&&u.CardId==r.Id);Check(source!=null&&source.Power==r.Power,"Exact printed body");
                for(int step=0;step<10&&((player&&!b.OpponentResponsePending)||(!player&&!b.ActingPlayer));step++)
                {
                    if(b.Phase==BattlePhase.FloodMarkTargets)Check(b.ChooseFloodMark(b.Units.Find(b.CanTarget).Id),"Mandatory mark choice");
                    else if(b.Phase==BattlePhase.SelfMoveChoice)Check(b.ChooseSelfMove(false,out _),"Optional self move can stay");
                    else if(b.Phase==BattlePhase.LaneChoice)Check(b.ChooseLane(lane),"A lane must be chosen");
                    else Check(b.FinishAbility(),"Optional empty arrival can finish");
                }
                Check(player?b.OpponentResponsePending:b.ActingPlayer,"Exactly one resolution returns priority");
                Check((player?b.Hand:b.OpponentHand).Count==19,"Physical copy consumed exactly once");
            }
            var poseidon=pool.Find(r=>r.Id=="GR16");var board=Fresh(poseidon,true);
            while(board.Round<10)Check(board.AdvanceRound(),"Reach last practice round");
            var target=Unit(board,200,false,0,5);Deploy(board,poseidon,PlayMode.Offense,0);board.ResolveStrike(target.Id,out _,out _);MarkAll(board);
            Check(board.AdvanceRound()&&target.Power==5&&board.Round==10&&board.PracticeEnded&&!board.SelectCard("GR05")&&!board.AdvanceRound(),"Final round has no following round-start tick and no post-terminal play");
            board=Fresh(poseidon,true);var fragile=Unit(board,200,false,0,1);var enemy=Unit(board,203,false,0,3,"Human",1);var king=Unit(board,201,true,0,3,"Human",1);king.PassiveKind=CardPassiveKind.MusteredHost;
            Unit(board,202,true,0,3,"Human",2);Unit(board,204,true,0,2,"Human",3);
            var sea=Deploy(board,poseidon,PlayMode.Offense,0);board.ApplyDamage(sea.Id,100,DamageType.Arcane,out _,out _);
            Check(board.AdvanceRound()&&board.Fallen.Contains(fragile)&&king.Power==4&&enemy.Power==2,"Enemy-row Flood outlives source; allied formation is safe");
            board.Fallen.Remove(fragile);new ResurrectionCardAbility("Fixture",3,false).Resolve(board,fragile,0);fragile.Slot=0;board.Units.Add(fragile);
            Check(board.IsFloodMarked(fragile)&&board.AdvanceRound()&&board.Fallen.Contains(fragile)&&board.Floods.Count==0,"A revived enemy in the row is affected by the next tick");
            Directory.CreateDirectory("QA");File.WriteAllText("QA/greek-set-integration.txt","PASS: "+count+" full-set integration assertions; "+DateTime.UtcNow.ToString("O"));
        }
    }
}
