#nullable disable // Ported from the Unity client. Field layout matches the authored assets.
using System;
using System.IO;
using UnityEditor;
using Yggdrasil.Rules;
namespace Godwoven.Editor
{
    public static class HeraclesRulesChecks
    {
        public static void Validate()
        {
            int n = 0; Action<bool,string> check = (v,s) => { if (!v) throw new Exception("Heracles: " + s); n++; };
            var asset = AssetDatabase.LoadAssetAtPath<CardDefinition>("Assets/Godwoven/Cards/Heracles.asset");
            check(asset != null && asset.artwork != null, "Asset and portrait"); var r = asset.CreateRules();
            check(r.Cost == 5 && r.Power == 5 && r.ClassTag == "Hero" && r.Armor == 0 && r.PassiveKind == CardPassiveKind.NemeanHide, "Exact stats");
            foreach(int lane in new[] {0,1})
            {
                var b = new BoardState(new[] {r},2,10,true);
                b.SelectCard(r.Id); b.SelectMode(PlayMode.Offense); check(b.DeployInserted(lane,0,out _), "Deploy");
                var h = b.Units.Find(u => u.CardId == r.Id);
                check(h.HalvePhysicalDamage && h.Armor == 0 && b.Energy == 0, "Physical damage is halved and Energy is paid");
                var enemy = b.Units.Find(u => !u.IsPlayer && u.Lane == lane); enemy.Armor = 1;
                check(b.ResolveStrike(enemy.Id,out int damage,out _) && damage == 2, "Three Physical reduced by Armor");
                h.Ward = true; check(h.ApplyDamage(1,DamageType.Physical) == 0 && h.Ward && h.Power == 5, "One Physical halves to zero and keeps Ward");
                check(h.ApplyDamage(2,DamageType.Physical) == 0 && !h.Ward && h.Power == 5, "Two Physical halves to one and Ward stops it");
                check(h.ApplyDamage(2,DamageType.Lightning) == 2, "Non-Physical damage is not halved");
                h.Silence(2); check(h.ApplyDamage(1,DamageType.Physical) == 1, "Silence suppresses the halving"); h.Cleanse();
                new ResurrectionCardAbility("Fixture",3).Resolve(b,h,0);
                check(h.Power == 3 && h.MaximumPower == 5 && h.HalvePhysicalDamage && h.HasBeenResurrected, "Revival keeps the passive without replaying the card");
                foreach(string kind in new[] {"Human","Hero","God","Summon"})
                {
                    b.Reset(); b.SelectCard(r.Id); b.SelectMode(PlayMode.Support); b.DeployInserted(lane,0,out _); h = b.Units.Find(u => u.CardId == r.Id);
                    var ally = b.Units.Find(u => u.IsPlayer && u.Id < 100 && u.Lane == lane); ally.ClassTag = kind; ally.Power = 1; ally.Silence(2); ally.MusteredPowerGained = 2;
                    check(b.CanTarget(ally) && !b.CanTarget(b.Units.Find(u => !u.IsPlayer && u.Lane == lane)), "Any ally only");
                    check(b.ApplySupport(ally.Id) && ally.Power == 1 && ally.IsSilenced && ally.Protection.Armor == 3 && ally.MusteredPowerGained == 2, "Armor 3 without healing or Cleanse"); b.FinishAbility();
                    check(b.AdvanceRound() && ally.Protection.Armor == 3 && b.AdvanceRound() && ally.Protection.Armor == 0 && h.Armor == 0, "Granted Armor expires; Heracles has no printed Armor");
                }
                b.Reset(); b.SelectCard(r.Id); b.SelectMode(PlayMode.Support); b.DeployInserted(lane,0,out _); h = b.Units.Find(u => u.CardId == r.Id);
                check(b.ApplySupport(h.Id) && h.Power == 5 && h.Armor == 3 && b.FinishAbility(), "Self can receive Armor 3");
            }
            Directory.CreateDirectory("QA"); File.WriteAllText("QA/heracles-rules.txt","PASS: " + n + " Heracles assertions; " + DateTime.UtcNow.ToString("O"));
        }
    }
}
