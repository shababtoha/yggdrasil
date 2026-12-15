#nullable disable // Ported from the Unity client. Field layout matches the authored assets.
using System;
using System.IO;
using UnityEditor;
using Yggdrasil.Rules;
namespace Godwoven.Editor
{
    public static class TheseusRulesChecks
    {
        public static void Validate()
        {
            int n = 0; Action<bool,string> check = (v,s) => { if(!v) throw new Exception("Theseus: " + s); n++; };
            var asset = AssetDatabase.LoadAssetAtPath<CardDefinition>("Assets/Godwoven/Cards/Theseus.asset"); check(asset != null && asset.artwork != null,"Asset art"); var r = asset.CreateRules(); check(r.Cost == 3 && r.Power == 4 && r.ClassTag == "Hero","Stats");
            foreach(int lane in new[] {0,1}) foreach(PlayMode mode in new[] {PlayMode.Offense,PlayMode.Support})
            {
                var b = new BoardState(new[] {r},2,10,true); var target = b.Units.Find(u => u.IsPlayer && u.Lane == (mode == PlayMode.Offense ? 1-lane : lane)); target.Faction = "NORSE"; target.Power = 2; target.MaximumPower = 5; target.Protection.Add(1,true,3); target.Silence(2);
                b.SelectCard(r.Id); b.SelectMode(mode); check(b.DeployInserted(lane,0,out _),"Deploy");
                check(!b.CanTarget(b.AbilitySource) && b.CanTarget(target),"Directed range self exclusion; mixed factions legal"); target.ClassTag = "Hero";
                check(b.CanTarget(target) == (mode == PlayMode.Support),"Hero only in defense"); target.ClassTag = "Human";
                check(b.ApplySupport(target.Id) && target.Lane == (mode == PlayMode.Offense ? lane : 1-lane) && target.Power == (mode == PlayMode.Offense ? 3 : 5) && target.MaximumPower == (mode == PlayMode.Offense ? 6 : 5) && target.IsSilenced && b.FinishAbility(),"Friendly move ignores Anchor; offense boosts and defense heals 5 without Cleanse");
                b.Reset(); target = b.Units.Find(u => u.IsPlayer && u.Lane == (mode == PlayMode.Offense ? 1-lane : lane));
                // Nine units in entry lane: source takes tenth, so pull cannot fit.
                int destination = mode == PlayMode.Offense ? lane : 1-lane;
                for(int slot=0;slot<10;slot++) if(b.At(true,destination,slot)==null && (mode == PlayMode.Support || slot != 9)) b.Units.Add(new UnitState {Id=300+slot,IsPlayer=true,Lane=destination,Slot=slot,Power=1});
                b.SelectCard(r.Id); b.SelectMode(mode); check(b.DeployInserted(lane,0,out _),"Deploy while reward destination fills"); int before = target.Power;
                check(b.ApplySupport(target.Id) && target.Lane == (mode == PlayMode.Offense ? 1-lane : lane) && target.Power == before && b.FinishAbility(),"Full destination has no reward");
            }
            Directory.CreateDirectory("QA"); File.WriteAllText("QA/theseus-rules.txt","PASS: " + n + " Theseus assertions; " + DateTime.UtcNow.ToString("O"));
        }
    }
}
