#nullable disable // Ported from the Unity client. Field layout matches the authored assets.
using UnityEditor;
using Yggdrasil.Rules;

namespace Godwoven.Editor
{
    public static partial class NorseRulesChecks
    {
        private static void ValidateRuneCarver()
        {
            var asset=AssetDatabase.LoadAssetAtPath<CardDefinition>("Assets/Godwoven/Cards/Norse/RuneCarver.asset");
            Check(asset.artwork!=null,"Rune Carver portrait");var rules=asset.CreateRules();
            Check(rules.Cost==2&&rules.Power==2&&rules.Offense.DamageType==DamageType.Arcane,"Rune Carver stats and damage type");
            foreach(bool player in new[]{true,false})foreach(int lane in new[]{0,1})
            {
                var board=Fresh(rules,player);var enemy=Fixture(board,!player,lane,"God",3,3);
                enemy.Ward=true;enemy.Armor=99;enemy.PhysicalImmune=true;enemy.Protection.Add(2,true,2);
                var source=Play(board,rules,PlayMode.Offense,lane);
                Check(board.CanTarget(enemy)&&!board.CanTarget(source),"Any local enemy class, no friendly attack");
                enemy.Lane=1-lane;Check(!board.CanTarget(enemy),"Enemy in other lane excluded");enemy.Lane=lane;
                Check(board.ResolveStrike(enemy.Id,out int damage,out bool dead)&&damage==1&&!dead&&enemy.Power==2&&!enemy.Ward&&enemy.Armor==99&&enemy.Anchor&&enemy.PhysicalImmune,"Remove Ward then Arcane, preserve other protections");
                Check(!board.ResolveStrike(enemy.Id,out _,out _),"No repeated arrival strike");

                board=Fresh(rules,player);enemy=Fixture(board,!player,lane,"Human",1,1);enemy.Ward=true;enemy.PassiveKind=CardPassiveKind.Skald;
                var hero=Hero(board,201,!player,lane,1);Play(board,rules,PlayMode.Offense,lane);
                Check(board.ResolveStrike(enemy.Id,out damage,out dead)&&damage==1&&dead&&board.Phase==BattlePhase.DeathChoiceTargets&&board.DeathChoosingPlayer==!player,"Arcane lethal queues enemy-owned Last Deed");
                Check(board.Defeats.Count==1&&board.Defeats[0].DamageType==DamageType.Arcane&&board.Defeats[0].ControllerIsPlayer==player,"Typed actual Arcane death attribution");
                Check(board.ChooseDeathTarget(hero.Id)&&hero.Power==4&&board.Phase!=BattlePhase.DeathChoiceTargets,"Last Deed settles before strike completion");

                board=Fresh(rules,player);var ally=Fixture(board,player,lane,"Hero",2,4);ally.Silence(2);ally.Protection.Add(2,true,2);
                source=Play(board,rules,PlayMode.Support,lane);
                Check(board.CanTarget(source)&&board.CanTarget(ally),"Self and allied Heroes can receive Ward");
                ally.ClassTag="God";Check(!board.CanTarget(ally),"Ward excludes Gods");ally.ClassTag="Summon";Check(!board.CanTarget(ally),"Ward excludes tokens");ally.ClassTag="Hero";
                Check(board.ApplySupport(ally.Id)&&ally.Ward&&ally.Power==2&&ally.IsSilenced&&board.FinishAbility(),"Ward alone does not heal or Cleanse");
                Check(ally.ApplyDamage(2,DamageType.Arcane)==0&&!ally.Ward&&ally.Power==2,"Ward blocks next positive hit while silenced");
                board=Fresh(rules,player);source=Play(board,rules,PlayMode.Support,lane);
                Check(board.ApplySupport(source.Id)&&source.Ward&&board.FinishAbility(),"Self protection needs no other ally");
                board=Fresh(rules,player);source=Play(board,rules,PlayMode.Support,lane);
                Check(board.FinishAbility()&&!source.Ward,"Optional protection can be skipped");
            }
            var theseus=AssetDatabase.LoadAssetAtPath<CardDefinition>("Assets/Godwoven/Cards/Theseus.asset").CreateRules();
            Check(theseus.Offense.DamageType==DamageType.Physical,"Theseus keeps Physical Ward-removal hit");
        }
    }
}
