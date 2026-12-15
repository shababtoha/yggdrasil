#nullable disable // Ported from the Unity client. Field layout matches the authored assets.
using System;
using System.IO;
using UnityEditor;
using Yggdrasil.Rules;

namespace Godwoven.Editor
{
    public static class GreekArcherRulesChecks
    {
        public static void Validate()
        {
            int count = 0;
            Action<bool, string> check = (v, s) => { if (!v) throw new Exception("Archer: " + s); count++; };
            var asset = AssetDatabase.LoadAssetAtPath<CardDefinition>("Assets/Godwoven/Cards/GreekArcher.asset");
            check(asset != null && asset.artwork != null, "Asset and art"); CardRules rules = asset.CreateRules();
            check(rules.Id == "GR03" && rules.Cost == 3 && rules.Power == 3 && rules.ClassTag == "Human", "v0 stats");
            Func<BoardState> fresh = () => new BoardState(new[] { rules }, 2, 10, true);
            Action<BoardState, PlayMode, int> play = (b, m, lane) => check(b.SelectCard("GR03") && b.SelectMode(m) && b.DeployInserted(lane, 0, out _), "Deploy");
            foreach (int lane in new[] { 0, 1 })
            {
                var b = fresh(); play(b, PlayMode.Offense, lane); int other = lane == 0 ? 3 : 1;
                check(b.ResolveStrike(other, out int damage, out _) && damage == 2 && b.Energy == 2, "Aimed shot reaches either lane");
                check(!b.ChooseSelfMove(true, out _) && !b.ResolveStrike(other, out _, out _), "No retreat or repeated hit");
                b = fresh(); play(b, PlayMode.Support, lane); var source = b.Units.Find(u => u.CardId == "GR03");
                check(b.Phase == BattlePhase.Complete && source.Lane == lane && source.Power == 3 && b.Energy == 2, "Defense deploys the body and does nothing");
                check(!b.ChooseSelfMove(true, out _) && !b.ResolveStrike(other, out _, out _), "Defense has no shot or retreat");
            }
            var board = fresh(); play(board, PlayMode.Support, 0); board.Reset();
            check(board.Phase == BattlePhase.Ready && board.Energy == 5 && board.PendingSelfMoveUnit == null, "Reset clears the played body");
            Directory.CreateDirectory("QA"); File.WriteAllText("QA/archer-rules.txt", "PASS: " + count + " Greek Archer assertions; " + DateTime.UtcNow.ToString("O"));
        }
    }
}
