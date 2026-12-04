#nullable disable // Ported from the Unity client. Field layout matches the authored assets.
using System;
using System.IO;
using UnityEditor;
using Yggdrasil.Rules;
namespace Godwoven.Editor
{
    public static partial class GreekSetChecks
    {
        private static int count;
        private static void Check(bool value,string message) { if(!value) throw new Exception("Greek set: " + message); count++; }
        private static BoardState Fresh(CardRules rules,bool player)
        {
            var farmer = AssetDatabase.LoadAssetAtPath<CardDefinition>("Assets/Godwoven/Cards/GrainFarmer.asset").CreateRules();
            var b = new BoardState(new[]{farmer,rules},2,10,true,!player);
            b.Units.Clear(); b.Fallen.Clear();
            if(!player) { b.SelectCard(farmer.Id); b.SelectMode(PlayMode.Offense); b.DeployInserted(1,0,out _); Check(b.BeginOpponentTurn(),"Opponent priority"); b.Units.Clear(); }
            return b;
        }
        private static UnitState Unit(BoardState b,int id,bool player,int lane,int power=6,string kind="Human",int slot=0)
        {
            var u = new UnitState {Id=id,IsPlayer=player,Lane=lane,Slot=slot,Power=power,MaximumPower=power,PrintedPower=power,ClassTag=kind,Faction="GREEK",Name="Fixture"}; b.Units.Add(u); return u;
        }
        private static UnitState Deploy(BoardState b,CardRules r,PlayMode mode,int lane)
        { bool player=b.ActingPlayer;Check(b.SelectCard(r.Id) && b.SelectMode(mode) && b.DeployInserted(lane,0,out _),r.Name + " deploy"); return b.Units.Find(u=>u.IsPlayer==player&&u.CardId==r.Id); }
        public static void Validate()
        {
            foreach(string name in new[]{"Odysseus","Atalanta","Zeus","Poseidon","Athena","Hades","Apollo","Artemis"})
            {
                var asset=AssetDatabase.LoadAssetAtPath<CardDefinition>("Assets/Godwoven/Cards/"+name+".asset"); if(asset==null)continue;
                count=0; Check(asset.artwork!=null,"Portrait"); var r=asset.CreateRules();
                foreach(bool player in new[]{true,false}) foreach(int lane in new[]{0,1}) { if(name=="Odysseus") Odysseus(r,player,lane); else if(name=="Atalanta") Atalanta(r,player,lane); else if(name=="Zeus") Zeus(r,player,lane); else if(name=="Poseidon") Poseidon(r,player,lane); else if(name=="Athena") Athena(r,player,lane); else if(name=="Hades") Hades(r,player,lane); else if(name=="Apollo") Apollo(r,player,lane); else Artemis(r,player,lane); }
                Directory.CreateDirectory("QA"); File.WriteAllText("QA/"+name.ToLowerInvariant()+"-rules.txt","PASS: "+count+" "+name+" assertions; "+DateTime.UtcNow.ToString("O"));
            }
        }
        private static void Odysseus(CardRules r,bool p,int lane)
        {
            var b=Fresh(r,p); var enemy=Unit(b,200,!p,lane,4); Deploy(b,r,PlayMode.Offense,lane);
            enemy.Power=5; Check(!b.CanTarget(enemy),"Current power cap"); enemy.Power=4; enemy.Protection.Add(1,true,2);
            Check(b.ResolveStrike(enemy.Id,out int hit,out _) && hit==0 && enemy.Lane==lane,"Anchor prevents move and hit");
            b=Fresh(r,p); enemy=Unit(b,200,!p,lane,4); Deploy(b,r,PlayMode.Offense,lane); Check(b.ResolveStrike(enemy.Id,out hit,out _) && hit==1 && enemy.Lane==1-lane && enemy.Power==3,"Displace then damage in new lane");
            b=Fresh(r,p); var a=Unit(b,200,p,lane); var c=Unit(b,201,p,1-lane,4,"Hero"); var source=Deploy(b,r,PlayMode.Support,lane);
            Check(b.ApplySupport(a.Id) && a.Lane==lane,"First selection has no partial swap"); Check(b.FinishAbility(),"Single selection can skip whole swap");
            b=Fresh(r,p); a=Unit(b,200,p,lane); c=Unit(b,201,p,1-lane,4,"Hero"); source=Deploy(b,r,PlayMode.Support,lane);
            Check(b.ApplySupport(a.Id) && !b.CanTarget(source) && b.ApplySupport(c.Id),"Opposite lane pair");
            Check(a.Lane==1-lane && c.Lane==lane && !b.CanFinishAbility,"Atomic swap then mandatory Ward choice");
            Check(b.ApplySupport(a.Id) && a.Ward && !c.Ward && b.FinishAbility(),"Ward exactly chosen swapped unit");
            b=Fresh(r,p); a=Unit(b,200,p,lane); c=Unit(b,201,p,1-lane); source=Deploy(b,r,PlayMode.Support,lane);
            for(int l=0;l<2;l++) for(int slot=0;slot<10;slot++) if(b.At(p,l,slot)==null)Unit(b,300+l*10+slot,p,l,1,"Human",slot);
            Check(b.ApplySupport(a.Id)&&b.ApplySupport(c.Id)&&a.Lane==1-lane&&c.Lane==lane,"Swap across full lanes");
        }
    }
}
