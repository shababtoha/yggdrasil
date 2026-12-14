#nullable disable // Ported from the Unity client. Field layout matches the authored assets.
using UnityEditor;
using Yggdrasil.Rules;
namespace Godwoven.Editor
{
    public static partial class NorseRulesChecks
    {
        private static void ValidateAdvancedNorse()
        {
            var asset=AssetDatabase.LoadAssetAtPath<CardDefinition>("Assets/Godwoven/Cards/Norse/Berserker.asset");
            if(asset!=null)ValidateBerserker(asset.CreateRules());
            if(AssetDatabase.LoadAssetAtPath<CardDefinition>("Assets/Godwoven/Cards/Norse/Hel.asset")!=null)ValidateNorseIntegration();
            asset=AssetDatabase.LoadAssetAtPath<CardDefinition>("Assets/Godwoven/Cards/Norse/Hel.asset");if(asset!=null)ValidateHel(asset.CreateRules());
            asset=AssetDatabase.LoadAssetAtPath<CardDefinition>("Assets/Godwoven/Cards/Norse/Tyr.asset");if(asset!=null)ValidateTyr(asset.CreateRules());
            asset=AssetDatabase.LoadAssetAtPath<CardDefinition>("Assets/Godwoven/Cards/Norse/Freyja.asset");if(asset!=null)ValidateFreyja(asset.CreateRules());
            asset=AssetDatabase.LoadAssetAtPath<CardDefinition>("Assets/Godwoven/Cards/Norse/Loki.asset");if(asset!=null)ValidateLoki(asset.CreateRules());
            asset=AssetDatabase.LoadAssetAtPath<CardDefinition>("Assets/Godwoven/Cards/Norse/Thor.asset");if(asset!=null)ValidateThor(asset.CreateRules());
            asset=AssetDatabase.LoadAssetAtPath<CardDefinition>("Assets/Godwoven/Cards/Norse/Odin.asset");if(asset!=null)ValidateOdin(asset.CreateRules());
            asset=AssetDatabase.LoadAssetAtPath<CardDefinition>("Assets/Godwoven/Cards/Norse/Volund.asset");if(asset!=null)ValidateVolund(asset.CreateRules());
            asset=AssetDatabase.LoadAssetAtPath<CardDefinition>("Assets/Godwoven/Cards/Norse/EgilSkallagrimsson.asset");if(asset!=null)ValidateEgil(asset.CreateRules());
            asset=AssetDatabase.LoadAssetAtPath<CardDefinition>("Assets/Godwoven/Cards/Norse/Hervor.asset");if(asset!=null)ValidateHervor(asset.CreateRules());
            asset=AssetDatabase.LoadAssetAtPath<CardDefinition>("Assets/Godwoven/Cards/Norse/Brynhildr.asset");if(asset!=null)ValidateBrynhildr(asset.CreateRules());
            asset=AssetDatabase.LoadAssetAtPath<CardDefinition>("Assets/Godwoven/Cards/Norse/Sigmund.asset");if(asset!=null)ValidateSigmund(asset.CreateRules());
            asset=AssetDatabase.LoadAssetAtPath<CardDefinition>("Assets/Godwoven/Cards/Norse/Sigurd.asset");if(asset!=null)ValidateSigurd(asset.CreateRules());
            asset=AssetDatabase.LoadAssetAtPath<CardDefinition>("Assets/Godwoven/Cards/Norse/Jarl.asset");if(asset!=null)ValidateJarl(asset.CreateRules());
        }
        private static void ValidateHel(CardRules rules)
        {
            foreach(bool player in new[]{true,false})foreach(int lane in new[]{0,1})
            {
                var b=Fresh(rules,player);
                var first=new UnitState {Id=200,CardId="NO01",IsPlayer=player,ClassTag="Human",Faction="GREEK",PrintedPower=3,MaximumPower=3,SigmundSurvivalSpent=true};
                var second=new UnitState {Id=201,CardId="NO01",IsPlayer=player,ClassTag="Human",Faction="NORSE",PrintedPower=3,MaximumPower=3};b.Fallen.Add(first);b.Fallen.Add(second);
                var source=Play(b,rules,PlayMode.Support,lane);
                Check(b.Resurrect(first.Id,1-lane,0)&&first.Power==2&&!first.Ward&&first.SigmundSurvivalSpent&&b.Phase==BattlePhase.ResurrectionTarget,"Hel first Human revival preserves physical flags, any faction/lane");
                Check(b.Resurrect(second.Id,lane,9)&&second.Power==2&&b.Phase!=BattlePhase.ResurrectionTarget&&first.HasBeenResurrected&&second.HasBeenResurrected,"Hel second same-name physical Human revival");
                source.Ward=true;Check(source.ApplyDamage(1,DamageType.Arcane)==0&&source.Ward,"Hel Arcane resistance before Ward");source.Silence(2);source.ApplyDamage(1,DamageType.Arcane);Check(!source.Ward&&source.Power==4,"Silence suppresses Hel resistance");
                b=Fresh(rules,player);var enemy=Fixture(b,!player,lane,"God",3,3);enemy.Id=202;
                first.IsPlayer=!player;first.HasBeenResurrected=false;first.Power=0;second.IsPlayer=!player;second.HasBeenResurrected=false;second.Power=0;second.ClassTag="Hero";b.Fallen.Add(first);b.Fallen.Add(second);
                Play(b,rules,PlayMode.Offense,lane);
                Check(b.Banish(first.Id)&&b.Banish(second.Id)&&b.Banished.Count==2&&b.Phase==BattlePhase.PrimaryTarget,"Hel banishes two different enemy mortals");
                Check(b.ResolveStrike(enemy.Id,out int hit,out _)&&hit==1&&enemy.Power==2,"Hel independent one Arcane hit");
                b=Fresh(rules,player);enemy=Fixture(b,!player,lane,"Human",3,3);Play(b,rules,PlayMode.Offense,lane);Check(b.ResolveStrike(enemy.Id,out hit,out _)&&hit==1,"No fallen still permits independent Arcane hit");
            }
        }
        private static void ValidateTyr(CardRules rules)
        {
            foreach(bool player in new[]{true,false})foreach(int lane in new[]{0,1})
            {
                var b=Fresh(rules,player);var enemy=Fixture(b,!player,lane,"God",4,4);enemy.Ward=true;enemy.Armor=99;var source=Play(b,rules,PlayMode.Offense,lane);
                Check(source.Power==3&&source.MaximumPower==5&&b.ResolveStrike(enemy.Id,out int hit,out _)&&hit==2&&!enemy.Ward&&enemy.Armor==99,"Tyr pays, strips Ward, then one piercing hit");
                b=Fresh(rules,player);var ally=Fixture(b,player,lane,"Summon",1,1);source=Play(b,rules,PlayMode.Support,lane);
                Check(!b.CanTarget(source)&&b.ApplySupport(ally.Id)&&ally.Power==2&&ally.MaximumPower==2&&ally.Ward&&ally.Anchor&&b.FinishAbility(),"Tyr oath package can protect a token, not self");
                ally.EndRound(1);Check(ally.Anchor&&ally.Ward,"Oath Anchor lasts next round and Ward persists");ally.EndRound(2);Check(!ally.Anchor&&ally.Ward,"Anchor expires without deleting Ward");
                b=Fresh(rules,player);source=Play(b,rules,PlayMode.Support,lane);Check(source.Power==3&&b.Defeats.Count==0,"Skipping oath targets never refunds payment");
            }
        }
        private static void ValidateFreyja(CardRules rules)
        {
            foreach(bool player in new[]{true,false})foreach(int lane in new[]{0,1})
            {
                var b=Fresh(rules,player);var hero=Hero(b,200,player,1-lane);var source=Play(b,rules,PlayMode.Offense,lane);
                Check(b.ApplySupport(hero.Id)&&hero.Lane==lane&&hero.Power==4&&b.FinishAbility(),"Freyja pulls Hero of either faction and Boosts on success");
                b=Fresh(rules,player);var fallen=new UnitState {Id=200,IsPlayer=player,Name="Fallen Hero",ClassTag="Hero",Faction="NORSE",PrintedPower=4,MaximumPower=4,BloodOathArmed=true};b.Fallen.Add(fallen);
                source=Play(b,rules,PlayMode.Support,lane);
                Check(b.IsEligibleFallen(fallen)&&!b.CanResurrect(fallen.Id,1-lane,0),"Freyja only local destination");fallen.Faction="GREEK";Check(!b.IsEligibleFallen(fallen),"Freyja excludes non-Norse fallen");fallen.Faction="NORSE";
                Check(b.Resurrect(fallen.Id,lane,9)&&fallen.Power==2&&!fallen.Ward&&fallen.HasBeenResurrected&&fallen.BloodOathArmed,"Freyja revive at two without arrival or flag resets");
                b.ApplyDamage(fallen.Id,99,DamageType.Arcane,out _,out _);Check(source.Power==4&&source.NorseDeathPowerGained==1,"Freyja sees other Norse mortal actual defeat");
                var token=new UnitState {Id=201,IsPlayer=player,Lane=lane,ClassTag="Summon",Faction="NORSE",Power=1,MaximumPower=1};b.Units.Add(token);b.ApplyDamage(token.Id,1,DamageType.Arcane,out _,out _);Check(source.Power==4,"Illusion cannot feed Freyja");
            }
        }
        private static void ValidateLoki(CardRules rules)
        {
            foreach(bool player in new[]{true,false})foreach(int lane in new[]{0,1})
            {
                var b=Fresh(rules,player);var source=Play(b,rules,PlayMode.Offense,lane);var tokens=b.Units.FindAll(u=>u.LinkedSourceId==source.Id);
                Check(tokens.Count==2&&tokens[0].ClassTag=="Summon"&&tokens[0].Power==1,"Loki automatically summons two linked one-Power Illusions");
                Check(b.ApplySupport(tokens[0].Id)&&tokens[0].Lane==1-lane&&tokens[0].Power==2&&b.FinishAbility(),"Loki new Illusion advances and Boosts");
                source.Silence(2);Check(b.Units.Contains(tokens[0])&&b.Units.Contains(tokens[1]),"Silence does not sever links");tokens[0].Ward=true;tokens[0].Protection.Add(1,true,2);
                b.ApplyDamage(source.Id,99,DamageType.Arcane,out _,out _);Check(!b.Units.Contains(tokens[0])&&!b.Units.Contains(tokens[1])&&b.Defeats.Count==1&&b.Fallen.Count==1,"Loki death removes remote linked Illusions without extra defeats or fallen tokens");
                b=Fresh(rules,player);for(int i=0;i<8;i++)b.Units.Add(new UnitState {Id=200+i,IsPlayer=player,Lane=lane,Slot=i,ClassTag="Human",Power=1,MaximumPower=1});source=Play(b,rules,PlayMode.Support,lane);
                Check(b.Units.FindAll(u=>u.LinkedSourceId==source.Id).Count==1&&b.Units.FindAll(u=>u.IsPlayer==player&&u.Lane==lane).Count==10,"Each summon checks fresh capacity");
                Check(b.CanTarget(source)&&b.ApplySupport(source.Id)&&source.Ward&&b.FinishAbility(),"Loki can Ward self");Check(b.RemoveWithoutDefeat(source.Id)&&b.Units.FindAll(u=>u.LinkedSourceId==source.Id).Count==0&&b.Defeats.Count==0,"Non-defeat departure also clears links without death payoff");
            }
        }
        private static void ValidateThor(CardRules rules)
        {
            foreach(bool player in new[]{true,false})foreach(int lane in new[]{0,1})foreach(int power in new[]{5,6})
            {
                var b=Fresh(rules,player);var enemy=Fixture(b,!player,lane,"God",power,power);enemy.LightningResistance=1;var source=Play(b,rules,PlayMode.Offense,lane);
                Check(b.ResolveStrike(enemy.Id,out int hit,out _)&&hit==(power==6?4:2),"Thor current-six threshold with Lightning resistance");
                source.Ward=true;Check(source.ApplyDamage(1,DamageType.Lightning)==0&&source.Ward,"Thor resistance precedes Ward");
                b=Fresh(rules,player);enemy=Fixture(b,!player,lane,"God",power,power);enemy.LightningImmune=true;enemy.Ward=true;Play(b,rules,PlayMode.Offense,lane);b.ResolveStrike(enemy.Id,out hit,out _);Check(hit==0&&enemy.Ward,"Thor into immune Zeus keeps Ward intact");
                b=Fresh(rules,player);source=Play(b,rules,PlayMode.Support,lane);Check(source.Ward,"Thor optional armor can be skipped, self Ward independent");
            }
        }
        private static void ValidateOdin(CardRules rules)
        {
            var mortal=AssetDatabase.LoadAssetAtPath<CardDefinition>("Assets/Godwoven/Cards/Norse/Raider.asset").CreateRules();
            foreach(bool player in new[]{true,false})foreach(int lane in new[]{0,1})
            {
                var b=PoolBoard(new[]{rules,mortal},player);var hero=Hero(b,200,player,lane);var source=Play(b,rules,PlayMode.Support,lane);
                Check(source.Power==3&&b.Phase==BattlePhase.MortalHandChoice&&!b.FinishAbility(),"Empty-deck Odin still requires existing mortal return");
                Check(b.ChooseMortalHand(0)&&b.Phase==BattlePhase.SupportTarget&&b.ApplySupport(hero.Id)&&hero.Power==4&&b.FinishAbility(),"Mandatory return then independent Hero Boost");
                b=Fresh(rules,player);b.HandLimit=1;var deck=player?b.PlayerDeck:b.OpponentDeck;deck.Add(mortal);deck.Add(mortal);
                var hand=player?b.Hand:b.OpponentHand;hand.Add(new BoardState(new[]{mortal},2,10,true).Hand[0]);Play(b,rules,PlayMode.Support,lane);
                Check(b.Phase==BattlePhase.MortalHandChoice&&hand.Count==2&&b.Discarded.Count==0,"First successful draw pauses at overflow");
                Check(b.ChooseMortalHand(0)&&hand.Count==2&&b.Discarded.Count==1&&deck.Count==0,"Second draw occurs only after first overflow choice");
                Check(b.ChooseMortalHand(0)&&hand.Count==1&&b.Discarded.Count==2,"Second overflow resolved independently");
                Check(b.ChooseMortalHand(0)&&hand.Count==0&&deck.Count==1,"Separate final mandatory return after overflow");
                b=Fresh(rules,player);deck=player?b.PlayerDeck:b.OpponentDeck;deck.Add(mortal);deck.Add(mortal);source=Play(b,rules,PlayMode.Offense,lane);
                Check(source.Power==3&&b.Phase==BattlePhase.ForecastChoice&&b.ForecastOptions.Count==2,"Odin skipped hit still pays and Forecasts two");
                Check(b.ChooseForecast(0,false)&&b.ChooseForecast(0,true)&&deck.Count==2,"Odin Forecast does not draw");
            }
        }
        private static void ValidateVolund(CardRules rules)
        {
            foreach(bool player in new[]{true,false})foreach(int lane in new[]{0,1})
            {
                var b=Fresh(rules,player);var ally=Fixture(b,player,lane,"God",2,4);var source=Play(b,rules,PlayMode.Offense,lane);
                Check(!b.CanTarget(source)&&b.ApplySupport(ally.Id)&&ally.Power==4&&ally.MaximumPower==6&&b.FinishAbility(),"Volund other any ally weapon Boost");
                b=Fresh(rules,player);ally=Fixture(b,player,lane,"Hero",2,4);ally.Silence(2);source=Play(b,rules,PlayMode.Support,lane);
                Check(b.CanTarget(source)&&b.ApplySupport(ally.Id)&&ally.Power==4&&ally.MaximumPower==4&&ally.IsSilenced&&ally.Armor==0&&b.FinishAbility(),"Volund heals mortal without Cleanse");
                ally.Cleanse();Check(ally.Armor==1,"Silence suppresses rather than deletes timed Armor");ally.EndRound(1);Check(ally.Armor==1,"Armor lasts next round");ally.EndRound(2);Check(ally.Armor==0,"Armor expires after next round");
            }
        }
        private static void ValidateEgil(CardRules rules)
        {
            foreach(bool player in new[]{true,false})foreach(int lane in new[]{0,1})
            {
                var b=Fresh(rules,player);var enemy=Fixture(b,!player,lane,"Human",3,3);Play(b,rules,PlayMode.Offense,lane);enemy.ClassTag="God";Check(!b.CanTarget(enemy),"Egil excludes Gods");
                enemy.ClassTag="Hero";enemy.PassiveKind=CardPassiveKind.Sigmund;enemy.Power=1;
                Check(b.ResolveStrike(enemy.Id,out int hit,out bool dead)&&hit==1&&dead&&!enemy.SigmundSurvivalSpent,"Egil Silences before Arcane lethal survival check");
                b=Fresh(rules,player);var ally=Fixture(b,player,lane,"God",1,5);ally.Silence(2);var deck=player?b.PlayerDeck:b.OpponentDeck;deck.Add(rules);deck.Add(rules);Play(b,rules,PlayMode.Support,lane);
                Check(b.ApplySupport(ally.Id)&&ally.Power==3&&!ally.IsSilenced&&b.FinishAbility()&&b.Phase==BattlePhase.ForecastChoice&&b.ForecastOptions.Count==1,"Egil any-ally Cleanse heal then Forecast one");
                Check(b.ChooseForecast(0,true)&&deck.Count==2,"Forecast reorders without drawing");
            }
        }
        private static void ValidateHervor(CardRules rules)
        {
            foreach(bool player in new[]{true,false})foreach(int lane in new[]{0,1})foreach(var mode in new[]{PlayMode.Offense,PlayMode.Support})
            {
                var b=Fresh(rules,player);var source=Play(b,rules,mode,lane);
                Check(source.Power==(mode==PlayMode.Offense?3:4)&&source.MaximumPower==5&&source.BloodOathArmed==(mode==PlayMode.Offense)&&source.Ward==(mode==PlayMode.Support),"Hervor payment, arming and Ward ordering even without targets");
                var enemy=new UnitState {Id=200,IsPlayer=!player,Lane=lane,Slot=0,ClassTag="God",Power=3,MaximumPower=3,Armor=1};b.Units.Add(enemy);source.Ward=false;
                b.ApplyDamage(source.Id,99,DamageType.Arcane,out _,out _,!player,enemy.Id);
                if(mode==PlayMode.Offense)Check(b.Phase==BattlePhase.DeathChoiceTargets&&b.ChooseDeathTarget(enemy.Id)&&enemy.Power==2&&source.HervorLastDeedSpent,"Armed final blow uses ordinary Physical mitigation");
                else Check(b.Phase!=BattlePhase.DeathChoiceTargets&&!source.HervorLastDeedSpent,"Defense does not arm Blood Oath");
                b.Fallen.Remove(source);new ResurrectionCardAbility("Fixture",5,false).Resolve(b,source,0);source.Slot=9;b.Units.Add(source);
                Check(source.BloodOathArmed==(mode==PlayMode.Offense),"Revival keeps armed history");
                b.ApplyDamage(source.Id,99,DamageType.Arcane,out _,out _,!player,enemy.Id);Check(b.Phase!=BattlePhase.DeathChoiceTargets,"Hervor death reward cannot repeat");
            }
        }
        private static void ValidateBrynhildr(CardRules rules)
        {
            foreach(bool player in new[]{true,false})foreach(int lane in new[]{0,1})
            {
                var b=Fresh(rules,player);var hero=Hero(b,200,player,lane);var enemy=Fixture(b,!player,lane);enemy.Id=201;enemy.Ward=true;Play(b,rules,PlayMode.Offense,lane);
                Check(b.ResolveStrike(enemy.Id,out int hit,out _)&&hit==0&&b.Phase==BattlePhase.SupportTarget,"Brynhildr independent Hero clause after blocked hit");
                Check(b.ApplySupport(hero.Id)&&hero.Power==4&&b.FinishAbility(),"Brynhildr other Hero Boost");
                b=Fresh(rules,player);hero=Hero(b,200,player,lane);hero.Silence(2);var source=Play(b,rules,PlayMode.Support,lane);source.Silence(2);
                Check(b.ApplySupport(hero.Id)&&b.ApplySupport(source.Id)&&b.FinishAbility()&&!hero.IsSilenced&&!source.IsSilenced,"Cleanse two selected allies");
                var outside=Hero(b,201,player,lane,9);Check(b.CanTarget(hero)&&b.CanTarget(source)&&!b.CanTarget(outside),"Ward stays inside the cleansed set");
                Check(b.ApplySupport(hero.Id)&&hero.Ward&&!source.Ward&&b.FinishAbility(),"Exactly one selected ally Warded");
                b=Fresh(rules,player);hero=Hero(b,202,player,lane);hero.Silence(2);source=Play(b,rules,PlayMode.Support,lane);
                Check(b.ApplySupport(hero.Id)&&b.FinishAbility()&&b.FinishAbility()&&!hero.IsSilenced&&!hero.Ward,"Up to one Ward after Cleanse can be skipped");
            }
        }
        private static void ValidateSigmund(CardRules rules)
        {
            foreach(bool player in new[]{true,false})foreach(int lane in new[]{0,1})
            {
                var b=Fresh(rules,player);var hero=Hero(b,200,player,lane);var source=Play(b,rules,PlayMode.Support,lane);
                Check(b.ApplySupport(hero.Id)&&hero.Power==4&&hero.Armor==1&&b.FinishAbility(),"Sigmund other Hero Boost and timed Armor");
                source.Ward=true;Check(source.ApplyDamage(99,DamageType.Arcane)==0&&!source.SigmundSurvivalSpent,"Ward precedes survival");
                Check(b.ApplyDamage(source.Id,99,DamageType.Arcane,out int hit,out bool dead)&&hit==3&&!dead&&source.Power==1&&source.SigmundSurvivalSpent,"First lethal damage survives at one");
                Check(b.ApplyDamage(source.Id,1,DamageType.Arcane,out hit,out dead)&&dead,"Second lethal damage defeats Sigmund");
                b.Fallen.Remove(source);new ResurrectionCardAbility("Fixture",4,false).Resolve(b,source,0);source.Slot=9;b.Units.Add(source);
                Check(b.ApplyDamage(source.Id,99,DamageType.Water,out _,out dead)&&dead,"Revival preserves spent survival");
                b=Fresh(rules,player);source=Play(b,rules,PlayMode.Offense,lane);source.Power=1;Check(source.ApplyDamage(1,DamageType.Physical)==0&&source.Power==1&&source.SigmundSurvivalSpent,"At one Power lethal survival can lose zero");
                source.SigmundSurvivalSpent=false;source.Silence(2);Check(source.ApplyDamage(1,DamageType.Physical)==1&&!source.SigmundSurvivalSpent,"Silence denies survival without spending it");
            }
        }
        private static void ValidateSigurd(CardRules rules)
        {
            foreach(bool player in new[]{true,false})foreach(int lane in new[]{0,1})foreach(int power in new[]{5,6})
            {
                var b=Fresh(rules,player);var enemy=Fixture(b,!player,lane,"God",power,power);enemy.Armor=2;Play(b,rules,PlayMode.Offense,lane);
                Check(b.ResolveStrike(enemy.Id,out int hit,out _)&&hit==(power==6?4:0),"Sigurd current-six boundary, one conditional piercing hit");
                b=Fresh(rules,player);enemy=Fixture(b,!player,lane,"God",power,power);enemy.Ward=true;Play(b,rules,PlayMode.Offense,lane);b.ResolveStrike(enemy.Id,out hit,out _);Check(hit==0&&!enemy.Ward,"Sigurd whole hit blocked by one Ward");
                b=Fresh(rules,player);var hero=Hero(b,200,player,lane);var source=Play(b,rules,PlayMode.Support,lane);Check(source.Ward&&b.ApplySupport(hero.Id)&&hero.Ward&&b.FinishAbility(),"Sigurd self and optional other Hero Ward");
            }
        }
        private static void ValidateJarl(CardRules rules)
        {
            foreach(bool player in new[]{true,false})foreach(int lane in new[]{0,1})
            {
                var b=Fresh(rules,player);var ally=Fixture(b,player,lane,"Human",2,4);ally.Faction="NORSE";
                var source=Play(b,rules,PlayMode.Offense,lane);
                Check(b.ApplySupport(ally.Id)&&ally.Power==3&&ally.MaximumPower==5&&!b.CanTarget(ally),"Jarl distinct Norse Human rally");b.FinishAbility();
                b.ApplyDamage(ally.Id,9,DamageType.Arcane,out _,out _);Check(source.Power==4&&source.NorseDeathPowerGained==1&&source.NorseDeathLastRound==b.Round,"Jarl surviving local listener");
                var other=new UnitState {Id=201,IsPlayer=player,Lane=lane,ClassTag="Human",Faction="NORSE",Power=1,MaximumPower=1};b.Units.Add(other);b.ApplyDamage(other.Id,1,DamageType.Arcane,out _,out _);Check(source.Power==4,"Jarl once per round cap");
                if(!player){b.SelectCard(rules.Id);b.SelectMode(PlayMode.Support);b.DeployInserted(1-lane,0,out _);}
                Check(b.AdvanceRound(),"Jarl new round");other=new UnitState {Id=202,IsPlayer=player,Lane=lane,ClassTag="Human",Faction="NORSE",Power=1,MaximumPower=1};b.Units.Add(other);b.ApplyDamage(other.Id,1,DamageType.Arcane,out _,out _);Check(source.Power==5&&source.NorseDeathPowerGained==2,"Jarl lifetime cap reaches two");
                b=Fresh(rules,player);ally=Fixture(b,player,lane,"Human",1,3);ally.Faction="GREEK";source=Play(b,rules,PlayMode.Support,lane);Check(!b.CanTarget(ally),"Jarl excludes Greek Humans");b.ApplyDamage(ally.Id,1,DamageType.Arcane,out _,out _);Check(source.Power==3,"Other faction death gives no payoff");
            }
        }
        private static void ValidateBerserker(CardRules rules)
        {
            foreach(bool player in new[]{true,false})foreach(int lane in new[]{0,1})foreach(var mode in new[]{PlayMode.Offense,PlayMode.Support})
            {
                var board=Fresh(rules,player);var ally=Fixture(board,player,lane);var source=Play(board,rules,mode,lane);
                Check(source.Power==2&&source.MaximumPower==3&&source.PassiveKind==CardPassiveKind.Berserker,"Berserker pays current Power on either arrival");
                if(mode==PlayMode.Support)Check(board.ApplySupport(ally.Id)&&ally.Power==4&&board.FinishAbility()&&source.Ward,"Boost then independent self Ward");
                Check(board.Defeats.Count==0,"Power payment creates no damage or defeat event");source.Ward=false;
                var enemy=new UnitState {Id=201,IsPlayer=!player,Lane=lane,Slot=1,ClassTag="Human",Power=2,MaximumPower=2};board.Units.Add(enemy);
                Check(board.ApplyDamage(source.Id,2,DamageType.Arcane,out _,out _,!player,enemy.Id)&&board.Phase==BattlePhase.DeathChoiceTargets&&board.DeathChoosingPlayer==player,"Enemy lethal queues owner-controlled final blow");
                Check(board.ChooseDeathTarget(enemy.Id)&&enemy.Power==1&&source.BerserkerLastDeedSpent,"One point Physical final blow");
                board.Fallen.Remove(source);new ResurrectionCardAbility("Fixture",3,false).Resolve(board,source,0);source.Slot=9;board.Units.Add(source);
                board.ApplyDamage(source.Id,3,DamageType.Arcane,out _,out _,!player,enemy.Id);Check(board.Phase!=BattlePhase.DeathChoiceTargets&&enemy.Power==1,"Revival cannot refresh final blow");
                board=Fresh(rules,player);source=Play(board,rules,PlayMode.Support,lane);Check(source.Power==2&&source.Ward,"No ally still pays and self-Wards");
                source.Ward=false;board.ApplyDamage(source.Id,2,DamageType.Arcane,out _,out _,player);Check(!source.BerserkerLastDeedSpent,"Friendly damage does not qualify");
            }
            var chain=Fresh(rules,true);var a=Play(chain,rules,PlayMode.Support,0);a.Ward=false;
            var b=new UnitState {Id=200,IsPlayer=false,Lane=0,Slot=1,ClassTag="Human",Power=1,MaximumPower=3,PassiveKind=CardPassiveKind.Berserker};chain.Units.Add(b);
            var c=new UnitState {Id=201,IsPlayer=true,Lane=0,Slot=2,ClassTag="Human",Power=3,MaximumPower=3};chain.Units.Add(c);
            chain.ApplyDamage(a.Id,2,DamageType.Arcane,out _,out _,false,b.Id);
            Check(chain.ChooseDeathTarget(b.Id)&&chain.Phase==BattlePhase.DeathChoiceTargets&&!chain.DeathChoosingPlayer,"Counterdeath drains new batch before original continuation");
            Check(chain.ChooseDeathTarget(c.Id)&&c.Power==2&&chain.Defeats.Count==2,"Bounded two-owner chain completes");
        }
    }
}
