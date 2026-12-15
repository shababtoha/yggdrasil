#nullable disable // Ported from the Unity client. Field layout matches the authored assets.
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using Yggdrasil.Rules;

namespace Godwoven.Editor
{
    public static class MirroredPracticeChecks
    {
        public static void Validate()
        {
            int count = 0;
            Action<bool, string> check = (v, s) => { if (!v) throw new Exception("Mirrored practice: " + s); count++; };
            var cards = new List<CardRules>();
            foreach (string name in new[] { "Hoplite", "Peltast", "GreekArcher", "FieldHealer", "GrainFarmer", "TemplePriest", "AegeanSailor", "KingAgamemnon", "Heracles", "Achilles", "Perseus", "Theseus", "Odysseus", "Atalanta", "Zeus", "Poseidon", "Athena", "Hades", "Apollo", "Artemis" })
                cards.Add(AssetDatabase.LoadAssetAtPath<CardDefinition>("Assets/Godwoven/Cards/" + name + ".asset").CreateRules());
            Func<BoardState> fresh = () => new BoardState(cards, 2, 10, true, true);
            BoardState board = fresh();
            check(board.Units.Count == 0 && board.Fallen.Count == 0, "Empty opening");
            check(board.Hand.Count == cards.Count && board.OpponentHand.Count == cards.Count && board.Energy == 5 && board.OpponentEnergy == 5, "Matching independent hands and Energy");
            check(!ReferenceEquals(board.Hand[0], board.OpponentHand[0]), "Independent physical copies");
            foreach (CardRules card in cards.FindAll(c => int.Parse(c.Id.Substring(2)) <= 12))
            foreach (PlayMode mode in new[] { PlayMode.Offense, PlayMode.Support })
            {
                board = fresh();
                board.Units.Add(new UnitState { Id = 90, CardId = "fixture", Faction = "GREEK", ClassTag = "Human", Lane = 0, Power = 4, MaximumPower = 4, PrintedPower = 4, Slot = 0 });
                board.Units.Add(new UnitState { Id = 91, CardId = "fixture", ClassTag = "Human", Lane = 0, IsPlayer = true, Power = 4, MaximumPower = 4, PrintedPower = 4, Slot = 0 });
                board.SelectCard("GR01"); board.SelectMode(PlayMode.Offense); board.DeployInserted(0, 0, out _);
                check(!board.OpponentResponsePending && !board.BeginOpponentTurn(), "No response until player ability finishes");
                board.ResolveStrike(90, out _, out _);
                if (card.Id == "GR12" && mode == PlayMode.Offense) board.Units.Find(u => u.Id == 90).Lane = 1;
                check(board.OpponentResponsePending && !board.SelectCard("GR02") && !board.AdvanceRound(), "Pending reply locks player actions and round");
                check(board.BeginOpponentTurn() && board.SelectCard(card.Id) && board.SelectMode(mode) && board.DeployInserted(0, 0, out _), "Opponent uses shared deployment");
                UnitState source = board.Units.Find(u => !u.IsPlayer && u.CardId == card.Id);
                check(source != null && board.Energy == 3 && board.OpponentEnergy == 5 - card.Cost, "Owner and resources correct");
                if (card.Id == "GR12")
                {
                    var target = board.Units.Find(u => u.Id == 90); int before = target.Power;
                    board.ApplySupport(target.Id); board.FinishAbility();
                    check(mode == PlayMode.Offense ? target.Lane == 0 && target.Power == before + 1 : target.Lane == 1 && target.Power == 4, "Opponent directed movement and conditional reward");
                }
                else if (card.Id == "GR11")
                {
                    var target = board.Units.Find(u => u.Id == (mode == PlayMode.Offense ? 91 : 90));
                    if (mode == PlayMode.Offense) { target.ClassTag = "God"; target.Shield = true; target.Ward = true; board.ResolveStrike(target.Id, out int dealt, out _); check(dealt == 0 && !target.Shield && !target.Ward && !target.IsSilenced, "Opponent removes Shield and Ward stops the hit"); }
                    else { board.ApplySupport(target.Id); board.FinishAbility(); check(target.Lane == 1 && target.Ward, "Opponent rescue with Ward"); }
                }
                else if (card.Id == "GR10")
                {
                    var target = board.Units.Find(u => u.Id == (mode == PlayMode.Offense ? 91 : 90));
                    if (mode == PlayMode.Offense) { board.ResolveStrike(target.Id, out int dealt, out _); check(dealt == 4 && board.Duels.Count == 1, "Opponent duels"); }
                    else { check(source.Shield && source.InterceptArmed, "Opponent enters with Shield and an armed intercept"); }
                }
                else if (card.Id == "GR09")
                {
                    check(source.HalvePhysicalDamage && source.Armor == 0, "Opponent halves Physical damage");
                    if (mode == PlayMode.Offense)
                    { var target = board.Units.Find(u => u.Id == 91); board.ResolveStrike(target.Id, out int dealt, out _); check(dealt == 3 && target.Power == 1, "Opponent Heracles strike"); }
                    else
                    { var target = board.Units.Find(u => u.Id == 90); target.ClassTag = "God"; target.Silence(2); check(board.ApplySupport(target.Id) && board.FinishAbility() && target.Power == 3 && target.IsSilenced && target.Protection.Armor == 3, "Opponent grants Armor 3"); }
                }
                else if (card.Id == "GR08")
                {
                    UnitState target = board.Units.Find(u => u.Id == 90); target.Faction = "GREEK";
                    if (mode == PlayMode.Offense)
                    { int before = target.Power; board.ApplySupport(target.Id); board.FinishAbility(); check(target.Power == before + 1, "Opponent Greek rally"); }
                    else
                    { board.ApplySupport(target.Id); board.FinishAbility(); check(target.Ward && target.Anchor, "Opponent standard guard"); }
                    check(source.PassiveKind == CardPassiveKind.MusteredHost, "Opponent passive snapshot");
                }
                else if (card.Id == "GR07")
                {
                    UnitState target = board.Units.Find(u => u.Id == 90); target.ClassTag = "Hero";
                    check(source.EffectiveWaterResistance == 1 && source.ApplyDamage(1, DamageType.Water) == 0, "Opponent Sailor passive");
                    if (mode == PlayMode.Offense)
                    { int before = target.Power; board.ApplySupport(target.Id); board.FinishAbility(); check(target.Lane == 1 && target.Power == before + 1, "Opponent transports Hero"); }
                    else
                    { board.ApplySupport(source.Id); board.ApplySupport(target.Id); board.FinishAbility(); check(target.EffectiveWaterResistance == 1 && source.EffectiveWaterResistance == 1, "Opponent protects two allies without stacking"); }
                }
                else if (card.Id == "GR06")
                {
                    UnitState target = board.Units.Find(u => u.Id == (mode == PlayMode.Offense ? 91 : 90));
                    target.Protection.Add(1, true, 2); target.Ward = true;
                    check(board.CanTarget(target), "Priest owner targeting");
                    if (mode == PlayMode.Offense) board.ResolveStrike(target.Id, out _, out _);
                    else { board.ApplySupport(target.Id); if (board.SupportTargetsChosen >= board.TargetLimit || !board.Units.Exists(board.CanTarget)) board.FinishAbility(); }
                    check(mode == PlayMode.Offense ? !target.IsSilenced && target.Armor == 0 && !target.Ward && !target.Anchor : target.Ward && !target.IsSilenced, "Opponent Priest ability");
                }
                else if (card.Id == "GR04" || card.Id == "GR05")
                {
                    UnitState target = board.Units.Find(u => u.Id == 90);
                    int before = target.Power;
                    target.Silence(2);
                    check(board.CanTarget(target) && !board.CanTarget(board.Units.Find(u => u.Id == 91)), "Opponent Healer targets own mortal");
                    board.ApplySupport(target.Id); board.FinishAbility();
                    check(mode == PlayMode.Offense ? target.Power == before + 1 && target.MaximumPower == 5 && target.IsSilenced :
                        target.Power == 4 && target.MaximumPower == 4 && target.IsSilenced, "Opponent Boost, or heal that leaves Silence");
                }
                else if (card.Id == "GR03" && mode == PlayMode.Support)
                {
                    check(source.Lane == 0 && source.Power == 3 && board.Phase != BattlePhase.SelfMoveChoice, "Opponent Archer defense is only the body");
                }
                else if (mode == PlayMode.Offense)
                {
                    UnitState target = board.Units.Find(u => u.Id == 91); int before = target.Power;
                    check(board.CanTarget(target) && !board.CanTarget(board.Units.Find(u => u.Id == 90)), "Opponent damage targets player only");
                    board.ResolveStrike(target.Id, out int damage, out _);
                    check(damage == (card.Id == "GR03" && mode == PlayMode.Offense ? 2 : 1) && target.Power == before - damage, "Opponent damage executes");
                    if (board.Phase == BattlePhase.SecondaryTarget) board.FinishAbility();
                    if (board.Phase == BattlePhase.SelfMoveChoice) check(board.ChooseSelfMove(true, out bool moved) && moved && source.Lane == 1, "Opponent Archer retreats");
                }
                else if (card.Id == "GR01")
                {
                    check(board.CanTarget(source) && !board.CanTarget(board.Units.Find(u => u.Id == 91)), "Opponent protection ownership");
                    board.ApplySupport(source.Id); board.FinishAbility();
                    check(source.Protection.Armor == 1 && !source.Anchor, "Opponent Hoplite grants Armor without Anchor");
                }
                else
                {
                    UnitState target = board.Units.Find(u => u.Id == 90); int before = target.Power;
                    board.ApplySupport(target.Id); board.FinishAbility();
                    check(target.Lane == 1 && target.Power == before + 1 && source.Lane == 0, "Opponent Peltast moves own Human and Boosts");
                }
                check(board.ActingPlayer && !board.OpponentResponsePending && board.Hand.Count == cards.Count - 1 && board.OpponentHand.Count == cards.Count - 1, "One reply returns priority");
                check(!board.BeginOpponentTurn(), "No unsolicited repeated reply");
            }
            var coverage = new HashSet<string>();
            for (int seed = 0; seed < 40; seed++)
            {
                board = fresh(); var policy = new RandomOpponentPolicy(seed);
                for (int action = 0; action < cards.Count; action++)
                {
                    if (board.BothSidesHaveActed && board.CanAdvanceRound)
                    {
                        check(board.AdvanceRound(), "Round closes after both cards");
                        for (int step = 0; board.Phase == BattlePhase.DeathChoiceTargets && step < 64; step++)
                            NorsePracticeFlowChecks.ResolveStep(board, new System.Random(seed));
                        // A match ends after its last round. Later actions in this seed start a new one.
                        if (board.PracticeEnded) board.Reset();
                    }
                    var card = board.Hand.Find(c => c.Cost <= board.Energy);
                    if (card == null) { if(!board.CanAdvanceRound) break; check(board.AdvanceRound(), "Round recovers unaffordable hand"); if(board.PracticeEnded) { board.Reset(); card = board.Hand.Find(c => c.Cost <= board.Energy); } else card = board.Hand.Find(c => c.Cost <= board.Energy); }
                    board.SelectCard(card.CardId); board.SelectMode(PlayMode.Offense);
                    int lane = board.Units.FindAll(u => u.IsPlayer && u.Lane == 0).Count < board.LaneCapacity ? 0 : 1;
                    check(board.DeployInserted(lane, 0, out _), "Human legal deployment across both lanes");
                    if (board.Phase==BattlePhase.LaneChoice) board.ChooseLane(lane);
                    if (board.Phase==BattlePhase.BanishTarget) board.FinishBanish();
                    if (!board.OpponentResponsePending) board.FinishAbility();
                    while(board.Phase==BattlePhase.FloodMarkTargets) {var mark=board.Units.Find(board.CanTarget); board.ChooseFloodMark(mark.Id); }
                    check(board.BeginOpponentTurn(), "Random response starts");
                    var play = policy.ChoosePlay(board);
                    if (play == null) board.PassOpponentTurn();
                    else
                    {
                        coverage.Add(play.CardId + "/" + play.Mode);
                        board.SelectCard(play.CardId); board.SelectMode(play.Mode); board.DeployInserted(play.Lane, 0, out _);
                        for (int step = 0; !board.ActingPlayer && step < 16; step++)
                        {
                            if(board.Phase==BattlePhase.LaneChoice) board.ChooseLane(0);
                            else if(board.Phase==BattlePhase.ForecastChoice) board.ChooseForecast(0,policy.ChooseRetreat());
                            else if(board.Phase==BattlePhase.BanishTarget) {var f=policy.ChooseFallen(board,true);if(f==null)board.FinishBanish();else board.Banish(f.Id);}
                            else if(board.Phase==BattlePhase.ResurrectionTarget) {var f=policy.ChooseFallen(board,false);bool revived=false;if(f!=null)for(int l=0;l<2&&!revived;l++)for(int s=0;s<10&&!revived;s++)if(board.CanResurrect(f.Id,l,s))revived=board.Resurrect(f.Id,l,s);if(!revived)board.FinishAbility();}
                            else if (board.Phase == BattlePhase.FloodMarkTargets) board.ChooseFloodMark(board.Units.Find(board.CanTarget).Id);
                            else if (board.Phase == BattlePhase.SelfMoveChoice) board.ChooseSelfMove(policy.ChooseRetreat(), out _);
                            else
                            {
                                var target = policy.ChooseTarget(board);
                                if (target == null) board.FinishAbility();
                                else if (board.Phase == BattlePhase.SupportTarget) { board.ApplySupport(target.Id); board.FinishAbility(); }
                                else board.ResolveStrike(target.Id, out _, out _);
                            }
                        }
                    }
                    check(board.ActingPlayer && !board.OpponentResponsePending, "Bounded random reply completes");
                    foreach (UnitState unit in board.Units) check(board.At(unit.IsPlayer, unit.Lane, unit.Slot) == unit, "No collisions or wrong-owner slots");
                }
                board.Reset(); check(board.Units.Count == 0 && board.Hand.Count == cards.Count && board.OpponentHand.Count == cards.Count, "Reset clears both sides");
            }
            check(coverage.Count == cards.Count * 2, "Seeded coverage reaches every implemented opponent card and mode");
            Directory.CreateDirectory("QA"); File.WriteAllText("QA/mirrored-rules.txt", "PASS: " + count + " mirrored-practice assertions across 40 seeded sessions; " + DateTime.UtcNow.ToString("O"));
        }
    }
}
