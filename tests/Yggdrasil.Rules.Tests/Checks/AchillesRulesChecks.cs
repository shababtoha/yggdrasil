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
            check(r.Cost == 4 && r.Power == 4 && r.Armor == 0 && r.Shield && r.ClassTag == "Hero", "Stats and Shield");
            foreach(int lane in new[] {0,1})
            {
                var b = new BoardState(new[] {r},2,10,true);
                b.SelectCard(r.Id); b.SelectMode(PlayMode.Offense); check(b.DeployInserted(lane,0,out _), "Deploy");
                var hero = b.Units.Find(u => u.CardId == r.Id);
                var enemy = b.Units.Find(u => !u.IsPlayer && u.Lane == lane);
                check(hero.Shield && hero.ApplyDamage(1, DamageType.Physical) == 0 && !hero.Shield && hero.Power == 4, "Shield negates the next hit");
                int enemyPower = enemy.Power;
                check(b.ResolveStrike(enemy.Id, out int dealt, out _) && dealt == 4 && enemy.Power == enemyPower - 4 && hero.Power == 0, "Duel deals current Power both ways");
                check(b.Duels.Count == 1, "One duel record");

                b = new BoardState(new[] {r},2,10,true);
                b.SelectCard(r.Id); b.SelectMode(PlayMode.Support); check(b.DeployInserted(lane,0,out _), "Defense deploy");
                hero = b.Units.Find(u => u.CardId == r.Id);
                var ally = b.Units.Find(u => u.IsPlayer && u.Id < 100 && u.Lane == lane);
                enemy = b.Units.Find(u => !u.IsPlayer && u.Lane == lane);
                check(hero.InterceptArmed && b.Phase == BattlePhase.Complete, "Over My Dead Body arms on entry");
                int before = ally.Power;
                int attackerPower = enemy.Power;
                int achillesPower = hero.Power;
                check(b.ApplyDamage(ally.Id, 1, DamageType.Physical, out int applied, out _, sourceId: enemy.Id) && applied == 1 && ally.Power == before - 1, "The ally still takes the hit");
                check(!hero.InterceptArmed && b.Duels.Count == 1 && enemy.Power == Math.Max(0, attackerPower - achillesPower), "Achilles duels that attacker once");
                b = new BoardState(new[] {r},2,10,true);
                b.SelectCard(r.Id); b.SelectMode(PlayMode.Support); b.DeployInserted(lane,0,out _);
                hero = b.Units.Find(u => u.CardId == r.Id);
                ally = b.Units.Find(u => u.IsPlayer && u.Id < 100 && u.Lane == lane);
                enemy = b.Units.Find(u => !u.IsPlayer && u.Lane == lane);
                ally.Ward = true;
                check(b.ApplyDamage(ally.Id, 1, DamageType.Physical, out int blocked, out _, sourceId: enemy.Id) && blocked == 0 && hero.InterceptArmed && b.Duels.Count == 0, "A hit stopped by Ward does not spring the intercept");
                check(hero.ApplyDamage(1, DamageType.Physical) == 0 && !hero.Shield, "Shield is spent before the burn");
                b.CreateBurn(lane, enemy.Id, !hero.IsPlayer);
                check(b.AdvanceRound() && hero.InterceptArmed && b.Duels.Count == 0 && hero.Power == 3, "Burn is not a direct hit and does not spring the intercept");
            }
            Directory.CreateDirectory("QA"); File.WriteAllText("QA/achilles-rules.txt","PASS: " + n + " Achilles assertions; " + DateTime.UtcNow.ToString("O"));
        }
    }
}
