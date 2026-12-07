#nullable disable // Ported from the Unity client. Field layout matches the authored assets.
using System;
using System.IO;
using UnityEditor;
using Yggdrasil.Rules;

namespace Godwoven.Editor
{
    public static class TemplePriestRulesChecks
    {
        public static void Validate()
        {
            int count = 0; Action<bool, string> check = (v, s) => { if (!v) throw new Exception("Priest: " + s); count++; };
            var asset = AssetDatabase.LoadAssetAtPath<CardDefinition>("Assets/Godwoven/Cards/TemplePriest.asset");
            check(asset != null && asset.artwork != null, "Asset and art"); var rules = asset.CreateRules();
            check(rules.Id == "GR06" && rules.Cost == 2 && rules.Power == 2, "Exact stats");
            foreach (int lane in new[] { 0, 1 })
            foreach (PlayMode mode in new[] { PlayMode.Offense, PlayMode.Support })
            {
                var b = new BoardState(new[] { rules }, 2, 10, true);
                b.SelectCard(rules.Id); b.SelectMode(mode); check(b.DeployInserted(lane, 0, out _), "Deployment");
                UnitState source = b.Units.Find(u => u.CardId == rules.Id);
                UnitState target = b.Units.Find(u => u.Id == (mode == PlayMode.Offense ? (lane == 0 ? 1 : 3) : (lane == 0 ? 90 : 92)));
                check(b.CanTarget(source) == (mode == PlayMode.Support), "Self targeting");
                foreach (string tag in new[] { "God", "Summon" }) { target.ClassTag = tag; check(!b.CanTarget(target), "Reject " + tag); }
                target.ClassTag = "Hero"; check(b.CanTarget(target), "Heroes allowed");
                target.Protection.Add(1, true, 2); int power = target.Power;
                if (mode == PlayMode.Offense)
                {
                    target.Ward = true; check(b.ResolveStrike(target.Id, out int damage, out _) && damage == 0, "Silence has no damage");
                    check(target.IsSilenced && target.Armor == 0 && !target.Anchor && target.Ward && target.Power == power, "Suppress protection, preserve Ward/Power");
                    check(b.AdvanceRound() && !target.IsSilenced && target.Armor == 1 && target.Anchor, "This-round Silence expires; next-round grant survives");
                }
                else
                {
                    check(b.ApplySupport(target.Id) && target.Ward && target.Power == power, "Ward without Boost"); b.FinishAbility();
                    check(target.ApplyDamage(1, DamageType.Physical) == 0 && target.Ward, "Armor zero preserves Ward");
                    check(target.ApplyDamage(2, DamageType.Physical) == 0 && !target.Ward, "Ward blocks positive hit");
                }
            }
            var empty = new BoardState(new[] { rules }, 2, 10, true); empty.Units.Clear(); empty.SelectCard(rules.Id); empty.SelectMode(PlayMode.Offense); empty.DeployInserted(0, 0, out _);
            check(empty.Phase == BattlePhase.Complete && empty.Energy == 3, "No enemy: body-only completion");
            Directory.CreateDirectory("QA"); File.WriteAllText("QA/priest-rules.txt", "PASS: " + count + " Temple Priest assertions; " + DateTime.UtcNow.ToString("O"));
        }
    }
}
