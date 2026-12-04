#nullable disable // Ported from the Unity client. Field layout matches the authored assets.
using System;
using System.IO;
using UnityEditor;
using Yggdrasil.Rules;
namespace Godwoven.Editor
{
    public static class AchillesRulesChecks
    {
        public static void Validate()
        {
            int n = 0; Action<bool,string> check = (v,s) => { if (!v) throw new Exception("Achilles: " + s); n++; };
            var asset = AssetDatabase.LoadAssetAtPath<CardDefinition>("Assets/Godwoven/Cards/Achilles.asset");
            check(asset != null && asset.artwork != null, "Asset and art"); var r = asset.CreateRules();
            check(r.Cost == 4 && r.Power == 4 && r.Armor == 1 && r.ClassTag == "Hero", "Stats");
            foreach(int lane in new[] {0,1})
            {
                foreach(string kind in new[] {"GREEK/Human","NORSE/Human","GREEK/Hero","GREEK/Summon"})
                {
                    var b = new BoardState(new[] {r},2,10,true); var ally = b.Units.Find(u => u.IsPlayer && u.Lane == lane);
                    ally.Faction = kind.Split('/')[0]; ally.ClassTag = kind.Split('/')[1];
                    b.SelectCard(r.Id); b.SelectMode(PlayMode.Offense); check(b.DeployInserted(lane,0,out _), "Deploy");
                    var enemy = b.Units.Find(u => !u.IsPlayer && u.Lane == lane);
                    check(b.ResolveStrike(enemy.Id,out int damage,out _) && damage == (kind == "GREEK/Human" ? 3 : 2), "Exact single formation hit");
                }
                var board = new BoardState(new[] {r},2,10,true); board.SelectCard(r.Id); board.SelectMode(PlayMode.Support); board.DeployInserted(lane,0,out _);
                var hero = board.AbilitySource; var target = board.Units.Find(u => u.IsPlayer && u.Id < 100 && u.Lane == lane);
                check(!board.CanTarget(hero), "Cannot lend to self"); target.ClassTag = "God"; check(!board.CanTarget(target), "Cannot lend to God"); target.ClassTag = "Hero";
                check(board.ApplySupport(target.Id) && hero.Armor == 0 && target.Armor == 2 && board.FinishAbility(), "Transfer to Hero exposes source");
                hero.Cleanse(); check(hero.Armor == 0 && hero.PrintedArmorSuspendedThroughRound == 2, "Cleanse cannot remove suspension");
                hero.Protection.Add(1,false,3); check(hero.Armor == 1, "Independent grant still functions");
                hero.Silence(1); check(hero.Armor == 0, "Silence suppresses grant"); hero.Cleanse();
                check(hero.ApplyDamage(2,DamageType.Physical) == 1 && target.ApplyDamage(2,DamageType.Physical) == 0, "Independent effective Armor values");
                check(board.AdvanceRound() && hero.PrintedArmorSuspendedThroughRound == 2 && board.AdvanceRound() && hero.PrintedArmorSuspendedThroughRound == 0 && target.Armor == 0, "Suspension and loan expire together");
                hero.SuspendPrintedArmor(9); new ResurrectionCardAbility("Fixture",3).Resolve(board,hero,0);
                check(hero.Armor == 1 && hero.PrintedArmorSuspendedThroughRound == 0 && hero.Power == 3, "Revival resets suspension and grants without replay");
                board.Reset(); board.SelectCard(r.Id); board.SelectMode(PlayMode.Support); board.DeployInserted(lane,0,out _); hero = board.AbilitySource;
                check(board.FinishAbility() && hero.Armor == 1 && hero.PrintedArmorSuspendedThroughRound == 0, "Skipping target does not suspend Armor");
            }
            Directory.CreateDirectory("QA"); File.WriteAllText("QA/achilles-rules.txt","PASS: " + n + " Achilles assertions; " + DateTime.UtcNow.ToString("O"));
        }
    }
}
