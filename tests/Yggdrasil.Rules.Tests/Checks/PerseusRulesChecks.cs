#nullable disable // Ported from the Unity client. Field layout matches the authored assets.
using System;
using System.IO;
using UnityEditor;
using Yggdrasil.Rules;
namespace Godwoven.Editor
{
    public static class PerseusRulesChecks
    {
        public static void Validate()
        {
            int n = 0; Action<bool,string> check = (v,s) => { if (!v) throw new Exception("Perseus: " + s); n++; };
            var asset = AssetDatabase.LoadAssetAtPath<CardDefinition>("Assets/Godwoven/Cards/Perseus.asset");
            check(asset != null && asset.artwork != null, "Asset and art"); var r = asset.CreateRules(); check(r.Cost == 4 && r.Power == 3 && r.ClassTag == "Hero", "Stats");
            foreach(int lane in new[] {0,1})
            {
                var b = new BoardState(new[] {r},2,10,true); var enemy = b.Units.Find(u => !u.IsPlayer && u.Lane == lane); enemy.Shield = true; enemy.Ward = true;
                b.SelectCard(r.Id); b.SelectMode(PlayMode.Offense); b.DeployInserted(lane,0,out _);
                var perseus = b.Units.Find(u => u.CardId == r.Id);
                check(perseus.Shield, "Printed Shield");
                int power = enemy.Power;
                check(b.ResolveStrike(enemy.Id,out int damage,out _) && damage == 0 && !enemy.Shield && !enemy.Ward && !enemy.IsSilenced && enemy.Power == power, "Shield is removed, then Ward stops the Physical hit");
                b.Reset(); enemy = b.Units.Find(u => !u.IsPlayer && u.Lane == lane); enemy.Power = 2; enemy.Armor = 0;
                b.SelectCard(r.Id); b.SelectMode(PlayMode.Offense); b.DeployInserted(lane,0,out _);
                check(b.ResolveStrike(enemy.Id,out damage,out bool defeated) && damage == 2 && defeated && b.Fallen.Contains(enemy), "Four Physical damage defeats a wounded target");
                foreach(string kind in new[] {"Human","Hero","God","Summon"})
                {
                    b.Reset(); var ally = b.Units.Find(u => u.IsPlayer && u.Lane == lane); ally.ClassTag = kind; ally.MusteredPowerGained = 2;
                    b.SelectCard(r.Id); b.SelectMode(PlayMode.Support); b.DeployInserted(lane,0,out _);
                    check(!b.CanTarget(b.AbilitySource) && b.CanTarget(ally) == (kind == "Human" || kind == "Hero"), "Rescue class and self filtering");
                    if (b.CanTarget(ally)) { power = ally.Power; check(b.ApplySupport(ally.Id) && ally.Lane == 1-lane && ally.Ward && ally.Power == power && ally.MusteredPowerGained == 2 && b.FinishAbility(), "Successful move then Ward, no heal or cap refresh"); }
                }
                b.Reset(); var target = b.Units.Find(u => u.IsPlayer && u.Lane == lane);
                b.SelectCard(r.Id); b.SelectMode(PlayMode.Support); b.DeployInserted(lane,0,out _);
                for(int slot=0;slot<10;slot++) if(b.At(true,1-lane,slot)==null) b.Units.Add(new UnitState {Id=300+slot,IsPlayer=true,Lane=1-lane,Slot=slot,Power=1});
                check(b.ApplySupport(target.Id) && target.Lane == lane && !target.Ward && b.Energy == 1 && b.FinishAbility(), "Full destination no move no Ward no refund");
                b.Reset(); b.Units.Clear(); b.SelectCard(r.Id); b.SelectMode(PlayMode.Offense);
                check(b.DeployInserted(lane,0,out _) && b.Phase == BattlePhase.Complete, "Empty lane deployment legal");
            }
            Directory.CreateDirectory("QA"); File.WriteAllText("QA/perseus-rules.txt","PASS: " + n + " Perseus assertions; " + DateTime.UtcNow.ToString("O"));
        }
    }
}
