#nullable disable
using NUnit.Framework;
using Yggdrasil.Rules;

namespace Yggdrasil.Rules.Tests
{
    [TestFixture]
    [NonParallelizable]
    public class CardAbilityAuditNorseTests
    {
        [Test]
        public void NO01_Raider_SacrificeOrRescue()
        {
            BoardState board = CardAudit.Open(false, "Norse/Raider.asset");
            UnitState ally = CardAudit.Unit(board, "ALLY", true, 0, 2, faction: "NORSE", slot: 1);
            UnitState raider = CardAudit.Play(board, "NO01", PlayMode.Offense, 0);
            CardAudit.Aim(board, ally);
            Assert.That(board.Units.Contains(ally), Is.False);
            Assert.That(raider.Power, Is.EqualTo(5));
            Assert.That(raider.MaximumPower, Is.EqualTo(5));

            board = CardAudit.Open(false, "Norse/Raider.asset");
            ally = CardAudit.Unit(board, "ALLY", true, 0, 2, classTag: "Hero", faction: "NORSE", maximum: 4, slot: 1);
            CardAudit.Play(board, "NO01", PlayMode.Support, 0);
            CardAudit.Aim(board, ally);
            Assert.That(ally.Lane, Is.EqualTo(1));
            Assert.That(ally.Power, Is.EqualTo(3));
        }

        [Test]
        public void NO02_Shieldbearer_ChallengeAndWardUntilConsumed()
        {
            BoardState board = CardAudit.Open(false, "Norse/Shieldbearer.asset");
            CardAudit.Unit(board, "GOD", false, 0, 5, classTag: "God", faction: "GREEK");
            UnitState bearer = CardAudit.Play(board, "NO02", PlayMode.Offense, 0);
            Assert.That(bearer.Power, Is.EqualTo(4));
            Assert.That(bearer.MaximumPower, Is.EqualTo(4));

            board = CardAudit.Open(false, "Norse/Shieldbearer.asset");
            bearer = CardAudit.Play(board, "NO02", PlayMode.Offense, 0);
            Assert.That(bearer.Power, Is.EqualTo(2));

            board = CardAudit.Open(true, "Norse/Shieldbearer.asset");
            UnitState ally = CardAudit.Unit(board, "ALLY", true, 0, 3, classTag: "Hero", faction: "NORSE", slot: 1);
            CardAudit.Play(board, "NO02", PlayMode.Support, 0);
            CardAudit.Aim(board, ally);
            CardAudit.Finish(board);
            Assert.That(ally.Ward, Is.True);
            Assert.That(ally.Anchor, Is.True);
            CardAudit.NextRound(board);
            CardAudit.NextRound(board);
            Assert.That(ally.Anchor, Is.False);
            Assert.That(ally.Ward, Is.True);
            ally.ApplyDamage(1, DamageType.Physical);
            Assert.That(ally.Ward, Is.False);
            Assert.That(ally.Power, Is.EqualTo(3));
        }

        [Test]
        public void NO03_Hunter_WoundedQuarryThenShotAndHeal()
        {
            BoardState board = CardAudit.Open(false, "Norse/Hunter.asset");
            UnitState wounded = CardAudit.Unit(board, "WOUNDED", false, 0, 3, faction: "GREEK", maximum: 5);
            UnitState healthy = CardAudit.Unit(board, "HEALTHY", false, 0, 5, faction: "GREEK", slot: 1);
            CardAudit.Play(board, "NO03", PlayMode.Offense, 0);
            Assert.That(board.ResolveStrike(healthy.Id, out _, out _), Is.False);
            CardAudit.Hit(board, wounded, 3);
            Assert.That(wounded.Power, Is.EqualTo(0));

            board = CardAudit.Open(false, "Norse/Hunter.asset");
            UnitState enemy = CardAudit.Unit(board, "FOE", false, 0, 4, faction: "GREEK");
            UnitState ally = CardAudit.Unit(board, "ALLY", true, 0, 1, faction: "NORSE", maximum: 4, slot: 1);
            ally.Silence(2);
            CardAudit.Play(board, "NO03", PlayMode.Support, 0);
            CardAudit.Hit(board, enemy, 1);
            CardAudit.Aim(board, ally);
            Assert.That(ally.Power, Is.EqualTo(3));
            Assert.That(ally.IsSilenced, Is.True);
        }

        [Test]
        public void NO04_Skald_SongEntryAndLastDeed()
        {
            BoardState board = CardAudit.Open(false, "Norse/Skald.asset", "Norse/Sigurd.asset");
            UnitState hero = CardAudit.Unit(board, "HERO", true, 0, 4, classTag: "Hero", faction: "NORSE", slot: 1);
            UnitState skald = CardAudit.Play(board, "NO04", PlayMode.Offense, 0);
            CardAudit.Aim(board, hero);
            Assert.That(hero.Power, Is.EqualTo(5));
            CardAudit.Finish(board);
            CardAudit.Unit(board, "FOE", false, 0, 4, faction: "GREEK");
            UnitState sigurd = CardAudit.Play(board, "NO09", PlayMode.Offense, 0);
            Assert.That(skald.Power, Is.EqualTo(2));
            CardAudit.Finish(board);
            Assert.That(board.ApplyDamage(skald.Id, 5, DamageType.Physical, out _, out bool dead, controller: false), Is.True);
            Assert.That(dead, Is.True);
            Assert.That(board.ChooseDeathTarget(sigurd.Id), Is.True);
            Assert.That(sigurd.Power, Is.EqualTo(5));

            board = CardAudit.Open(false, "Norse/Skald.asset");
            hero = CardAudit.Unit(board, "HERO", true, 0, 3, classTag: "Hero", faction: "NORSE", slot: 1);
            hero.Silence(2);
            CardAudit.Play(board, "NO04", PlayMode.Support, 0);
            CardAudit.Aim(board, hero);
            Assert.That(hero.IsSilenced, Is.False);
            Assert.That(hero.Ward, Is.True);
        }

        [Test]
        public void NO05_LongshipSailor_PullWarbandOrClearFlood()
        {
            BoardState board = CardAudit.Open(false, "Norse/LongshipSailor.asset");
            UnitState ally = CardAudit.Unit(board, "ALLY", true, 1, 3, classTag: "Hero", faction: "NORSE");
            UnitState sailor = CardAudit.Play(board, "NO05", PlayMode.Offense, 0);
            Assert.That(sailor.ApplyDamage(2, DamageType.Water), Is.EqualTo(1));
            sailor.Power += 1;
            sailor.Silence(1);
            Assert.That(sailor.EffectiveWaterResistance, Is.EqualTo(0));
            sailor.Cleanse();
            CardAudit.Aim(board, ally);
            Assert.That(ally.Lane, Is.EqualTo(0));
            Assert.That(ally.Power, Is.EqualTo(4));

            board = CardAudit.Open(false, "Norse/LongshipSailor.asset");
            board.CreateFlood(0, false, 1);
            ally = CardAudit.Unit(board, "ALLY", true, 0, 2, classTag: "Hero", faction: "NORSE", maximum: 4, slot: 1);
            sailor = CardAudit.Play(board, "NO05", PlayMode.Support, 0);
            Assert.That(board.Floods.Count, Is.EqualTo(0));
            Assert.That(sailor.Power, Is.EqualTo(4));
            CardAudit.Aim(board, ally);
            Assert.That(ally.Power, Is.EqualTo(3));
        }

        [Test]
        public void NO06_RuneCarver_UnravelWardOrWardSelf()
        {
            BoardState board = CardAudit.Open(false, "Norse/RuneCarver.asset");
            UnitState enemy = CardAudit.Unit(board, "FOE", false, 0, 4, faction: "GREEK");
            enemy.Ward = true;
            CardAudit.Play(board, "NO06", PlayMode.Offense, 0);
            CardAudit.Hit(board, enemy, 1);
            Assert.That(enemy.Ward, Is.False);
            Assert.That(enemy.Power, Is.EqualTo(3));

            board = CardAudit.Open(false, "Norse/RuneCarver.asset");
            enemy = CardAudit.Unit(board, "FOE", false, 0, 4, faction: "GREEK");
            CardAudit.Play(board, "NO06", PlayMode.Offense, 0);
            CardAudit.Hit(board, enemy, 1);

            board = CardAudit.Open(false, "Norse/RuneCarver.asset");
            UnitState carver = CardAudit.Play(board, "NO06", PlayMode.Support, 0);
            CardAudit.Aim(board, carver);
            Assert.That(carver.Ward, Is.True);
        }

        [Test]
        public void NO07_Berserker_FrenzyAndLastDeed()
        {
            BoardState board = CardAudit.Open(false, "Norse/Berserker.asset");
            UnitState enemy = CardAudit.Unit(board, "FOE", false, 0, 6, faction: "GREEK");
            UnitState berserker = CardAudit.Play(board, "NO07", PlayMode.Offense, 0);
            Assert.That(berserker.Power, Is.EqualTo(2));
            CardAudit.Hit(board, enemy, 3);
            Assert.That(board.ApplyDamage(berserker.Id, 5, DamageType.Physical, out _, out bool dead, controller: false), Is.True);
            Assert.That(dead, Is.True);
            Assert.That(board.ChooseDeathTarget(enemy.Id), Is.True);
            Assert.That(enemy.Power, Is.EqualTo(2));

            board = CardAudit.Open(false, "Norse/Berserker.asset");
            UnitState ally = CardAudit.Unit(board, "ALLY", true, 0, 2, classTag: "Hero", faction: "NORSE", slot: 1);
            berserker = CardAudit.Play(board, "NO07", PlayMode.Support, 0);
            Assert.That(berserker.Power, Is.EqualTo(2));
            CardAudit.Aim(board, ally);
            CardAudit.Finish(board);
            Assert.That(ally.Power, Is.EqualTo(3));
            Assert.That(berserker.Ward, Is.True);
        }

        [Test]
        public void NO08_Jarl_RememberTheFallenAndTheWarband()
        {
            BoardState board = CardAudit.Open(false, "Norse/Jarl.asset");
            UnitState first = CardAudit.Unit(board, "A", true, 0, 1, faction: "NORSE", slot: 1);
            UnitState second = CardAudit.Unit(board, "B", true, 0, 1, faction: "NORSE", slot: 2);
            UnitState jarl = CardAudit.Play(board, "NO08", PlayMode.Offense, 0);
            CardAudit.Finish(board);
            Assert.That(board.ApplyDamage(first.Id, 1, DamageType.Physical, out _, out _), Is.True);
            Assert.That(jarl.Power, Is.EqualTo(4));
            Assert.That(board.ApplyDamage(second.Id, 1, DamageType.Physical, out _, out _), Is.True);
            Assert.That(jarl.Power, Is.EqualTo(4));

            board = CardAudit.Open(false, "Norse/Jarl.asset");
            UnitState left = CardAudit.Unit(board, "A", true, 0, 2, faction: "NORSE", slot: 1);
            UnitState right = CardAudit.Unit(board, "B", true, 0, 2, faction: "NORSE", slot: 2);
            CardAudit.Play(board, "NO08", PlayMode.Offense, 0);
            CardAudit.Aim(board, left);
            CardAudit.Aim(board, right);
            Assert.That(left.Power, Is.EqualTo(3));
            Assert.That(right.Power, Is.EqualTo(3));

            board = CardAudit.Open(false, "Norse/Jarl.asset");
            left = CardAudit.Unit(board, "A", true, 0, 1, faction: "NORSE", maximum: 4, slot: 1);
            right = CardAudit.Unit(board, "B", true, 0, 1, faction: "NORSE", maximum: 4, slot: 2);
            CardAudit.Play(board, "NO08", PlayMode.Support, 0);
            CardAudit.Aim(board, left);
            CardAudit.Aim(board, right);
            Assert.That(left.Power, Is.EqualTo(3));
            Assert.That(left.MaximumPower, Is.EqualTo(4));
            Assert.That(right.Power, Is.EqualTo(3));
        }

        [Test]
        public void NO09_Sigurd_FafnirsBaneAndWards()
        {
            BoardState board = CardAudit.Open(false, "Norse/Sigurd.asset");
            UnitState tall = CardAudit.Unit(board, "TALL", false, 0, 6, faction: "GREEK");
            tall.Armor = 3;
            CardAudit.Play(board, "NO09", PlayMode.Offense, 0);
            CardAudit.Hit(board, tall, 4);
            Assert.That(tall.Power, Is.EqualTo(2));

            board = CardAudit.Open(false, "Norse/Sigurd.asset");
            UnitState small = CardAudit.Unit(board, "SMALL", false, 0, 5, faction: "GREEK");
            small.Armor = 1;
            CardAudit.Play(board, "NO09", PlayMode.Offense, 0);
            CardAudit.Hit(board, small, 1);

            board = CardAudit.Open(false, "Norse/Sigurd.asset");
            UnitState hero = CardAudit.Unit(board, "HERO", true, 0, 4, classTag: "Hero", faction: "NORSE", slot: 1);
            UnitState sigurd = CardAudit.Play(board, "NO09", PlayMode.Support, 0);
            Assert.That(sigurd.Ward, Is.True);
            CardAudit.Aim(board, hero);
            Assert.That(hero.Ward, Is.True);
        }

        [Test]
        public void NO10_Sigmund_UnbrokenCourage()
        {
            BoardState board = CardAudit.Open(true, "Norse/Sigmund.asset");
            UnitState enemy = CardAudit.Unit(board, "FOE", false, 0, 4, faction: "GREEK");
            UnitState sigmund = CardAudit.Play(board, "NO10", PlayMode.Offense, 0);
            Assert.That(board.ApplyDamage(sigmund.Id, 9, DamageType.Physical, out int applied, out bool dead), Is.True);
            Assert.That(applied, Is.EqualTo(3));
            Assert.That(dead, Is.False);
            Assert.That(sigmund.Power, Is.EqualTo(1));
            CardAudit.Hit(board, enemy, 2);

            board = CardAudit.Open(true, "Norse/Sigmund.asset");
            UnitState hero = CardAudit.Unit(board, "HERO", true, 0, 3, classTag: "Hero", faction: "NORSE", slot: 1);
            CardAudit.Play(board, "NO10", PlayMode.Support, 0);
            CardAudit.Aim(board, hero);
            CardAudit.Finish(board);
            Assert.That(hero.Power, Is.EqualTo(4));
            Assert.That(hero.Armor, Is.EqualTo(1));
            CardAudit.NextRound(board);
            CardAudit.NextRound(board);
            Assert.That(hero.Armor, Is.EqualTo(0));
        }

        [Test]
        public void NO11_Brynhildr_StrikeThenTeach()
        {
            BoardState board = CardAudit.Open(false, "Norse/Brynhildr.asset");
            UnitState enemy = CardAudit.Unit(board, "FOE", false, 0, 5, faction: "GREEK");
            UnitState hero = CardAudit.Unit(board, "HERO", true, 0, 3, classTag: "Hero", faction: "NORSE", slot: 1);
            CardAudit.Play(board, "NO11", PlayMode.Offense, 0);
            CardAudit.Hit(board, enemy, 2);
            CardAudit.Aim(board, hero);
            Assert.That(hero.Power, Is.EqualTo(4));

            board = CardAudit.Open(false, "Norse/Brynhildr.asset");
            UnitState ally = CardAudit.Unit(board, "ALLY", true, 0, 3, faction: "NORSE", slot: 1);
            ally.Silence(2);
            CardAudit.Play(board, "NO11", PlayMode.Support, 0);
            CardAudit.Aim(board, ally);
            CardAudit.Finish(board);
            Assert.That(ally.IsSilenced, Is.False);
            CardAudit.Aim(board, ally);
            Assert.That(ally.Ward, Is.True);

            board = CardAudit.Open(false, "Norse/Brynhildr.asset");
            ally = CardAudit.Unit(board, "ALLY", true, 0, 3, faction: "NORSE", slot: 1);
            ally.Silence(2);
            CardAudit.Play(board, "NO11", PlayMode.Support, 0);
            CardAudit.Aim(board, ally);
            CardAudit.Finish(board);
            CardAudit.Finish(board);
            Assert.That(ally.IsSilenced, Is.False);
            Assert.That(ally.Ward, Is.False);
        }

        [Test]
        public void NO12_Hervor_TyrfingsPriceAndBloodOath()
        {
            BoardState board = CardAudit.Open(false, "Norse/Hervor.asset");
            UnitState enemy = CardAudit.Unit(board, "FOE", false, 0, 8, faction: "GREEK");
            enemy.Armor = 3;
            UnitState hervor = CardAudit.Play(board, "NO12", PlayMode.Offense, 0);
            Assert.That(hervor.Power, Is.EqualTo(3));
            Assert.That(hervor.BloodOathArmed, Is.True);
            CardAudit.Hit(board, enemy, 4);
            enemy.Armor = 0;
            Assert.That(board.ApplyDamage(hervor.Id, 5, DamageType.Physical, out _, out bool dead, controller: false), Is.True);
            Assert.That(dead, Is.True);
            Assert.That(board.ChooseDeathTarget(enemy.Id), Is.True);
            Assert.That(enemy.Power, Is.EqualTo(2));

            board = CardAudit.Open(false, "Norse/Hervor.asset");
            enemy = CardAudit.Unit(board, "FOE", false, 0, 4, faction: "GREEK");
            hervor = CardAudit.Play(board, "NO12", PlayMode.Support, 0);
            Assert.That(hervor.Power, Is.EqualTo(4));
            Assert.That(hervor.Ward, Is.True);
            CardAudit.Hit(board, enemy, 1);
        }

        [Test]
        public void NO13_Egil_TurnTheRunesThenForecast()
        {
            BoardState board = CardAudit.Open(true, "Norse/EgilSkallagrimsson.asset");
            UnitState enemy = CardAudit.Unit(board, "FOE", false, 0, 4, classTag: "Hero", faction: "GREEK");
            CardAudit.Play(board, "NO13", PlayMode.Offense, 0);
            CardAudit.Hit(board, enemy, 1);
            Assert.That(enemy.IsSilenced, Is.True);
            Assert.That(enemy.Power, Is.EqualTo(3));
            CardAudit.NextRound(board);
            Assert.That(enemy.IsSilenced, Is.True);
            CardAudit.NextRound(board);
            Assert.That(enemy.IsSilenced, Is.False);

            board = CardAudit.Open(false, "Norse/EgilSkallagrimsson.asset", "GrainFarmer.asset");
            CardAudit.Deck(board, "GrainFarmer.asset");
            UnitState ally = CardAudit.Unit(board, "ALLY", true, 0, 1, faction: "NORSE", maximum: 4, slot: 1);
            ally.Silence(2);
            CardAudit.Play(board, "NO13", PlayMode.Support, 0);
            CardAudit.Aim(board, ally);
            CardAudit.Finish(board);
            Assert.That(ally.IsSilenced, Is.False);
            Assert.That(ally.Power, Is.EqualTo(3));
            Assert.That(board.Phase, Is.EqualTo(BattlePhase.ForecastChoice));
            Assert.That(board.ChooseForecast(0, false), Is.True);
            Assert.That(board.PlayerDeck[0].Id, Is.EqualTo("GR05"));
        }

        [Test]
        public void NO14_Volund_Masterwork()
        {
            BoardState board = CardAudit.Open(true, "Norse/Volund.asset");
            UnitState ally = CardAudit.Unit(board, "ALLY", true, 0, 2, classTag: "Hero", faction: "NORSE", slot: 1);
            CardAudit.Play(board, "NO14", PlayMode.Offense, 0);
            CardAudit.Aim(board, ally);
            Assert.That(ally.Power, Is.EqualTo(4));
            Assert.That(ally.MaximumPower, Is.EqualTo(4));

            board = CardAudit.Open(true, "Norse/Volund.asset");
            ally = CardAudit.Unit(board, "ALLY", true, 0, 1, classTag: "Hero", faction: "NORSE", maximum: 4, slot: 1);
            CardAudit.Play(board, "NO14", PlayMode.Support, 0);
            CardAudit.Aim(board, ally);
            CardAudit.Finish(board);
            Assert.That(ally.Power, Is.EqualTo(3));
            Assert.That(ally.Armor, Is.EqualTo(1));
            CardAudit.NextRound(board);
            CardAudit.NextRound(board);
            Assert.That(ally.Armor, Is.EqualTo(0));
        }

        [Test]
        public void NO15_Odin_GungnirAndWisdom()
        {
            BoardState board = CardAudit.Open(false, "Norse/Odin.asset", "GrainFarmer.asset", "Hoplite.asset");
            CardAudit.Deck(board, "GrainFarmer.asset", "Hoplite.asset");
            UnitState enemy = CardAudit.Unit(board, "FOE", false, 0, 6, faction: "GREEK");
            enemy.Armor = 4;
            UnitState odin = CardAudit.Play(board, "NO15", PlayMode.Offense, 0);
            Assert.That(odin.Power, Is.EqualTo(3));
            CardAudit.Hit(board, enemy, 3);
            Assert.That(board.Phase, Is.EqualTo(BattlePhase.ForecastChoice));
            Assert.That(board.ChooseForecast(0, false), Is.True);
            Assert.That(board.ChooseForecast(0, true), Is.True);
            Assert.That(board.PlayerDeck[0].Id, Is.EqualTo("GR05"));
            Assert.That(board.PlayerDeck[board.PlayerDeck.Count - 1].Id, Is.EqualTo("GR01"));

            board = CardAudit.Open(false, "Norse/Odin.asset");
            CardAudit.Deck(board, "GrainFarmer.asset", "Hoplite.asset");
            UnitState hero = CardAudit.Unit(board, "HERO", true, 0, 4, classTag: "Hero", faction: "NORSE", slot: 1);
            odin = CardAudit.Play(board, "NO15", PlayMode.Support, 0);
            Assert.That(odin.Power, Is.EqualTo(3));
            Assert.That(board.Phase, Is.EqualTo(BattlePhase.MortalHandChoice));
            Assert.That(board.Hand.Count, Is.EqualTo(2));
            Assert.That(board.ChooseMortalHand(0), Is.True);
            CardAudit.Aim(board, hero);
            Assert.That(hero.Power, Is.EqualTo(5));
            Assert.That(board.PlayerDeck[board.PlayerDeck.Count - 1].Id, Is.EqualTo("GR05"));
        }

        [Test]
        public void NO16_NorseThor_Mjolnir()
        {
            BoardState board = CardAudit.Open(true, "Norse/Thor.asset");
            UnitState tall = CardAudit.Unit(board, "TALL", false, 0, 6, faction: "GREEK");
            UnitState thor = CardAudit.Play(board, "NO16", PlayMode.Offense, 0);
            Assert.That(thor.ApplyDamage(2, DamageType.Lightning), Is.EqualTo(1));
            thor.Power += 1;
            CardAudit.Hit(board, tall, 5);
            Assert.That(tall.Power, Is.EqualTo(1));

            board = CardAudit.Open(true, "Norse/Thor.asset");
            UnitState small = CardAudit.Unit(board, "SMALL", false, 0, 5, faction: "GREEK");
            CardAudit.Play(board, "NO16", PlayMode.Offense, 0);
            CardAudit.Hit(board, small, 3);

            board = CardAudit.Open(true, "Norse/Thor.asset");
            UnitState ally = CardAudit.Unit(board, "ALLY", true, 0, 2, faction: "NORSE", slot: 1);
            thor = CardAudit.Play(board, "NO16", PlayMode.Support, 0);
            CardAudit.Aim(board, ally);
            CardAudit.Finish(board);
            Assert.That(ally.Armor, Is.EqualTo(1));
            Assert.That(thor.Ward, Is.True);
            CardAudit.NextRound(board);
            CardAudit.NextRound(board);
            Assert.That(ally.Armor, Is.EqualTo(0));
            Assert.That(thor.Ward, Is.True);
        }

        [Test]
        public void NO17_Loki_FalseAdvanceAndWard()
        {
            BoardState board = CardAudit.Open(false, "Norse/Loki.asset");
            UnitState loki = CardAudit.Play(board, "NO17", PlayMode.Offense, 0);
            UnitState illusion = board.Units.Find(unit => unit.ClassTag == "Summon" && unit.LinkedSourceId == loki.Id);
            Assert.That(illusion, Is.Not.Null);
            Assert.That(board.Units.FindAll(unit => unit.LinkedSourceId == loki.Id).Count, Is.EqualTo(2));
            CardAudit.Aim(board, illusion);
            Assert.That(illusion.Lane, Is.EqualTo(1));
            Assert.That(illusion.Power, Is.EqualTo(2));

            board = CardAudit.Open(false, "Norse/Loki.asset");
            loki = CardAudit.Play(board, "NO17", PlayMode.Support, 0);
            CardAudit.Aim(board, loki);
            Assert.That(loki.Ward, Is.True);
        }

        [Test]
        public void NO18_Freyja_FalconCloakAndRevival()
        {
            BoardState board = CardAudit.Open(false, "Norse/Freyja.asset");
            UnitState mortal = CardAudit.Unit(board, "MORTAL", true, 0, 1, faction: "NORSE", slot: 1);
            UnitState hero = CardAudit.Unit(board, "HERO", true, 1, 3, classTag: "Hero", faction: "NORSE");
            UnitState freyja = CardAudit.Play(board, "NO18", PlayMode.Offense, 0);
            Assert.That(board.ApplyDamage(mortal.Id, 1, DamageType.Physical, out _, out _), Is.True);
            Assert.That(freyja.Power, Is.EqualTo(4));
            CardAudit.Aim(board, hero);
            Assert.That(hero.Lane, Is.EqualTo(0));
            Assert.That(hero.Power, Is.EqualTo(4));

            board = CardAudit.Open(false, "Norse/Freyja.asset");
            UnitState fallen = CardAudit.Grave(board, "HERO", true, "Hero", "NORSE", 5);
            freyja = CardAudit.Play(board, "NO18", PlayMode.Support, 0);
            CardAudit.Revive(board, fallen, freyja.Lane, 2, false);
        }

        [Test]
        public void NO19_Tyr_PriceOfBinding()
        {
            BoardState board = CardAudit.Open(true, "Norse/Tyr.asset");
            UnitState enemy = CardAudit.Unit(board, "FOE", false, 0, 6, faction: "GREEK");
            enemy.Ward = true;
            enemy.Armor = 4;
            UnitState tyr = CardAudit.Play(board, "NO19", PlayMode.Offense, 0);
            Assert.That(tyr.Power, Is.EqualTo(3));
            CardAudit.Hit(board, enemy, 2);
            Assert.That(enemy.Ward, Is.False);
            Assert.That(enemy.Power, Is.EqualTo(4));

            board = CardAudit.Open(true, "Norse/Tyr.asset");
            UnitState ally = CardAudit.Unit(board, "ALLY", true, 0, 2, classTag: "Hero", faction: "NORSE", slot: 1);
            tyr = CardAudit.Play(board, "NO19", PlayMode.Support, 0);
            Assert.That(tyr.Power, Is.EqualTo(3));
            CardAudit.Aim(board, ally);
            CardAudit.Finish(board);
            Assert.That(ally.Power, Is.EqualTo(3));
            Assert.That(ally.Ward, Is.True);
            Assert.That(ally.Anchor, Is.True);
            CardAudit.NextRound(board);
            CardAudit.NextRound(board);
            Assert.That(ally.Anchor, Is.False);
            Assert.That(ally.Ward, Is.True);
        }

        [Test]
        public void NO20_Hel_CloseTheHall()
        {
            BoardState board = CardAudit.Open(false, "Norse/Hel.asset");
            UnitState buried = CardAudit.Grave(board, "FOE", false, "Hero", "GREEK", 4);
            UnitState enemy = CardAudit.Unit(board, "LIVE", false, 0, 4, faction: "GREEK");
            UnitState hel = CardAudit.Play(board, "NO20", PlayMode.Offense, 0);
            Assert.That(hel.ApplyDamage(2, DamageType.Arcane), Is.EqualTo(1));
            Assert.That(board.Banish(buried.Id), Is.True);
            CardAudit.Hit(board, enemy, 1);

            board = CardAudit.Open(false, "Norse/Hel.asset");
            UnitState first = CardAudit.Grave(board, "A", true, "Human", "NORSE", 5);
            UnitState second = CardAudit.Grave(board, "B", true, "Human", "GREEK", 2);
            CardAudit.Play(board, "NO20", PlayMode.Support, 0);
            CardAudit.Revive(board, first, 0, 2, false);
            CardAudit.Revive(board, second, 1, 2, false);
        }

        [Test]
        public void NorseCardsAreNotLightningImmuneUnlessThePassiveSaysSo()
        {
            string[] paths =
            {
                "Norse/Berserker.asset", "Norse/Brynhildr.asset", "Norse/EgilSkallagrimsson.asset",
                "Norse/Freyja.asset", "Norse/Hel.asset", "Norse/Hervor.asset", "Norse/Jarl.asset",
                "Norse/Loki.asset", "Norse/Odin.asset", "Norse/Sigmund.asset", "Norse/Sigurd.asset",
                "Norse/Thor.asset", "Norse/Tyr.asset", "Norse/Volund.asset"
            };
            foreach (string path in paths)
            {
                CardDefinition card = CardAudit.Load(path);
                Assert.That(card.passiveText.Contains("Lightning Immunity"), Is.False, card.cardId);
                Assert.That(card.CreateRules().LightningImmune, Is.False, card.cardId);
            }
            Assert.That(CardAudit.Load("Norse/Thor.asset").CreateRules().LightningResistance, Is.EqualTo(1));
            Assert.That(CardAudit.Load("Zeus.asset").CreateRules().LightningImmune, Is.True);
        }
    }
}
