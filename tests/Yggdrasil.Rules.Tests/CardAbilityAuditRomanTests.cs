#nullable disable
using NUnit.Framework;
using Yggdrasil.Rules;

namespace Yggdrasil.Rules.Tests
{
    [TestFixture]
    [NonParallelizable]
    public class CardAbilityAuditRomanTests
    {
        static UnitState Roman(BoardState board, string cardId, int lane, int power, string classTag = "Human", int maximum = -1, int printed = -1, int slot = 1)
        {
            return CardAudit.Unit(board, cardId, true, lane, power, classTag, "ROMAN", maximum, printed, slot);
        }

        static void Order(BoardState board, UnitState striker, UnitState enemy, int damage)
        {
            CardAudit.Aim(board, striker);
            CardAudit.Finish(board);
            CardAudit.Hit(board, enemy, damage);
        }

        [Test]
        public void RO01_Legionary_ShieldDrillAndTestudo()
        {
            BoardState board = CardAudit.Open(false, "Roman/Legionary.asset");
            CardAudit.Unit(board, "GR01", true, 0, 3, faction: "GREEK", slot: 1);
            UnitState enemy = CardAudit.Unit(board, "FOE", false, 0, 5, faction: "GREEK");
            UnitState legionary = CardAudit.Play(board, "RO01", PlayMode.Offense, 0);
            Assert.That(legionary.Power, Is.EqualTo(4));
            CardAudit.Hit(board, enemy, 2);

            board = CardAudit.Open(true, "Roman/Legionary.asset");
            UnitState greek = CardAudit.Unit(board, "GR01", true, 0, 3, faction: "GREEK", slot: 1);
            UnitState roman = Roman(board, "RO04", 0, 3, slot: 2);
            CardAudit.Play(board, "RO01", PlayMode.Support, 0);
            Assert.That(board.ApplySupport(greek.Id), Is.False);
            CardAudit.Aim(board, roman);
            CardAudit.Finish(board);
            Assert.That(roman.Armor, Is.EqualTo(1));
            Assert.That(roman.Anchor, Is.True);
            CardAudit.NextRound(board);
            Assert.That(roman.Anchor, Is.True);
            CardAudit.NextRound(board);
            Assert.That(roman.Armor, Is.EqualTo(0));
            Assert.That(roman.Anchor, Is.False);
        }

        [Test]
        public void RO02_Velites_ShieldAndJavelin()
        {
            BoardState board = CardAudit.Open(false, "Roman/Velites.asset");
            Roman(board, "RO01", 0, 3);
            UnitState enemy = CardAudit.Unit(board, "FOE", false, 0, 4, faction: "GREEK");
            UnitState velites = CardAudit.Play(board, "RO02", PlayMode.Offense, 0);
            Assert.That(velites.Power, Is.EqualTo(3));
            CardAudit.Hit(board, enemy, 2);
            CardAudit.Retreat(board, velites, 0);

            board = CardAudit.Open(false, "Roman/Velites.asset");
            UnitState legionary = Roman(board, "RO01", 0, 3);
            UnitState silenced = Roman(board, "RO01", 0, 3, slot: 2);
            silenced.Silence(2);
            CardAudit.Play(board, "RO02", PlayMode.Support, 0);
            Assert.That(board.ApplySupport(silenced.Id), Is.False);
            CardAudit.Aim(board, legionary);
            Assert.That(legionary.Power, Is.EqualTo(4));
        }

        [Test]
        public void RO03_ScorpioCrew_SightedBolt()
        {
            BoardState board = CardAudit.Open(true, "Roman/ScorpioCrew.asset");
            UnitState legionary = Roman(board, "RO01", 0, 3);
            Roman(board, "RO02", 0, 2, slot: 2);
            UnitState enemy = CardAudit.Unit(board, "FOE", false, 0, 6, faction: "GREEK");
            UnitState crew = CardAudit.Play(board, "RO03", PlayMode.Offense, 0);
            Assert.That(crew.Power, Is.EqualTo(3));
            CardAudit.Hit(board, enemy, 3);

            board = CardAudit.Open(true, "Roman/ScorpioCrew.asset");
            legionary = Roman(board, "RO01", 0, 3);
            crew = CardAudit.Play(board, "RO03", PlayMode.Support, 0);
            CardAudit.Aim(board, legionary);
            CardAudit.Finish(board);
            Assert.That(legionary.Armor, Is.EqualTo(1));
            Assert.That(legionary.Anchor, Is.True);
            Assert.That(legionary.Ward, Is.True);
            CardAudit.NextRound(board);
            CardAudit.NextRound(board);
            Assert.That(legionary.Anchor, Is.False);
            Assert.That(legionary.Ward, Is.True);
        }

        [Test]
        public void RO04_FieldMedic_BackToTheFight()
        {
            BoardState board = CardAudit.Open(false, "Roman/FieldMedic.asset");
            UnitState legionary = Roman(board, "RO01", 0, 5, maximum: 7, printed: 6);
            UnitState enemy = CardAudit.Unit(board, "FOE", false, 0, 4, faction: "GREEK");
            CardAudit.Play(board, "RO04", PlayMode.Offense, 0);
            Order(board, legionary, enemy, 2);

            board = CardAudit.Open(false, "Roman/FieldMedic.asset");
            UnitState patient = Roman(board, "RO02", 0, 1, maximum: 4);
            Roman(board, "RO08", 0, 3, slot: 2);
            CardAudit.Play(board, "RO04", PlayMode.Support, 0);
            CardAudit.Aim(board, patient);
            Assert.That(patient.Power, Is.EqualTo(4));
            Assert.That(patient.MaximumPower, Is.EqualTo(5));
        }

        [Test]
        public void RO05_StandardBearer_SignalTheLine()
        {
            BoardState board = CardAudit.Open(false, "Roman/StandardBearer.asset");
            UnitState legionary = Roman(board, "RO01", 0, 3, printed: 3);
            Roman(board, "RO02", 0, 2, slot: 2);
            UnitState enemy = CardAudit.Unit(board, "FOE", false, 0, 4, faction: "GREEK");
            CardAudit.Play(board, "RO05", PlayMode.Offense, 0);
            Order(board, legionary, enemy, 2);
            Assert.That(legionary.Power, Is.EqualTo(4));

            board = CardAudit.Open(false, "Roman/StandardBearer.asset");
            legionary = Roman(board, "RO01", 0, 3);
            Roman(board, "RO02", 0, 2, slot: 2);
            CardAudit.Play(board, "RO05", PlayMode.Support, 0);
            CardAudit.Aim(board, legionary);
            Assert.That(legionary.Ward, Is.True);
            Assert.That(legionary.Power, Is.EqualTo(4));
        }

        [Test]
        public void RO06_Augur_ExploitTheOmen()
        {
            BoardState board = CardAudit.Open(false, "Roman/Augur.asset");
            Roman(board, "RO08", 0, 3);
            UnitState enemy = CardAudit.Unit(board, "FOE", false, 0, 4, faction: "GREEK");
            UnitState god = CardAudit.Unit(board, "GOD", false, 0, 4, classTag: "God", faction: "GREEK", slot: 1);
            UnitState augur = CardAudit.Play(board, "RO06", PlayMode.Offense, 0);
            Assert.That(augur.Power, Is.EqualTo(2));
            Assert.That(board.ResolveStrike(god.Id, out _, out _), Is.False);
            CardAudit.Hit(board, enemy, 2);

            board = CardAudit.Open(false, "Roman/Augur.asset", "GrainFarmer.asset", "Hoplite.asset");
            CardAudit.Deck(board, "GrainFarmer.asset", "Hoplite.asset");
            UnitState numa = Roman(board, "RO08", 0, 3);
            CardAudit.Play(board, "RO06", PlayMode.Support, 0);
            Assert.That(board.Phase, Is.EqualTo(BattlePhase.ForecastChoice));
            Assert.That(board.ChooseForecast(0, false), Is.True);
            Assert.That(board.ChooseForecast(0, true), Is.True);
            Assert.That(board.PlayerDeck[0].Id, Is.EqualTo("GR05"));
            CardAudit.Aim(board, numa);
            Assert.That(numa.Ward, Is.True);
        }

        [Test]
        public void RO07_VestalAttendant_TendTheFlame()
        {
            BoardState board = CardAudit.Open(false, "Roman/VestalAttendant.asset");
            UnitState numa = Roman(board, "RO08", 0, 3, printed: 3);
            UnitState enemy = CardAudit.Unit(board, "FOE", false, 0, 4, faction: "GREEK");
            CardAudit.Play(board, "RO07", PlayMode.Offense, 0);
            Order(board, numa, enemy, 2);

            board = CardAudit.Open(false, "Roman/VestalAttendant.asset");
            UnitState patient = Roman(board, "RO02", 0, 2, maximum: 4);
            patient.Silence(2);
            Roman(board, "RO20", 0, 4, classTag: "God", slot: 2);
            CardAudit.Play(board, "RO07", PlayMode.Support, 0);
            CardAudit.Aim(board, patient);
            Assert.That(patient.IsSilenced, Is.False);
            Assert.That(patient.Power, Is.EqualTo(4));
            Assert.That(patient.MaximumPower, Is.EqualTo(5));
        }

        [Test]
        public void RO08_KingNuma_CivicResolve()
        {
            BoardState board = CardAudit.Open(false, "Roman/KingNumaPompilius.asset");
            UnitState augur = Roman(board, "RO06", 0, 1, printed: 1);
            UnitState enemy = CardAudit.Unit(board, "FOE", false, 0, 4, faction: "GREEK");
            CardAudit.Play(board, "RO08", PlayMode.Offense, 0);
            Order(board, augur, enemy, 2);

            board = CardAudit.Open(false, "Roman/KingNumaPompilius.asset");
            UnitState patient = Roman(board, "RO02", 0, 1, maximum: 4);
            Roman(board, "RO07", 0, 2, slot: 2);
            CardAudit.Play(board, "RO08", PlayMode.Support, 0);
            CardAudit.Aim(board, patient);
            Assert.That(patient.Power, Is.EqualTo(3));
            Assert.That(patient.Ward, Is.True);
        }

        [Test]
        public void RO09_Aeneas_CarryTheHousehold()
        {
            BoardState board = CardAudit.Open(false, "Roman/Aeneas.asset");
            UnitState romulus = Roman(board, "RO10", 0, 3, classTag: "Hero");
            CardAudit.Play(board, "RO09", PlayMode.Offense, 0);
            CardAudit.Aim(board, romulus);
            Assert.That(romulus.Lane, Is.EqualTo(1));
            Assert.That(romulus.Power, Is.EqualTo(4));

            board = CardAudit.Open(false, "Roman/Aeneas.asset");
            UnitState first = Roman(board, "RO01", 0, 3);
            UnitState second = Roman(board, "RO02", 0, 2, slot: 2);
            Roman(board, "RO20", 0, 4, classTag: "God", slot: 3);
            CardAudit.Play(board, "RO09", PlayMode.Support, 0);
            CardAudit.Aim(board, first);
            CardAudit.Aim(board, second);
            Assert.That(first.Ward, Is.True);
            Assert.That(second.Ward, Is.True);
        }

        [Test]
        public void RO10_Romulus_BrothersAtTheWall()
        {
            BoardState board = CardAudit.Open(false, "Roman/Romulus.asset");
            Roman(board, "RO11", 0, 3, classTag: "Hero");
            UnitState enemy = CardAudit.Unit(board, "FOE", false, 0, 6, faction: "GREEK");
            UnitState romulus = CardAudit.Play(board, "RO10", PlayMode.Offense, 0);
            Assert.That(romulus.Power, Is.EqualTo(4));
            CardAudit.Hit(board, enemy, 3);

            board = CardAudit.Open(false, "Roman/Romulus.asset");
            UnitState remus = Roman(board, "RO11", 0, 3, classTag: "Hero");
            romulus = CardAudit.Play(board, "RO10", PlayMode.Support, 0);
            Assert.That(romulus.Power, Is.EqualTo(4));
            Assert.That(remus.Power, Is.EqualTo(4));
            CardAudit.Aim(board, remus);
            Assert.That(remus.Ward, Is.True);
        }

        [Test]
        public void RO11_Remus_AcrossTheBoundary()
        {
            BoardState board = CardAudit.Open(false, "Roman/Remus.asset");
            Roman(board, "RO10", 0, 3, classTag: "Hero");
            UnitState enemy = CardAudit.Unit(board, "FOE", false, 0, 6, faction: "GREEK");
            UnitState remus = CardAudit.Play(board, "RO11", PlayMode.Offense, 0);
            Assert.That(remus.Power, Is.EqualTo(4));
            CardAudit.Hit(board, enemy, 3);

            board = CardAudit.Open(false, "Roman/Remus.asset");
            UnitState romulus = Roman(board, "RO10", 0, 3, classTag: "Hero");
            UnitState soldier = Roman(board, "RO01", 1, 3, slot: 0);
            CardAudit.Play(board, "RO11", PlayMode.Support, 0);
            CardAudit.Aim(board, romulus);
            Assert.That(romulus.Power, Is.EqualTo(4));
            CardAudit.Finish(board);
            CardAudit.Aim(board, soldier);
            Assert.That(soldier.Lane, Is.EqualTo(0));
        }

        [Test]
        public void RO12_Horatius_HoldTheCrossing()
        {
            BoardState board = CardAudit.Open(true, "Roman/HoratiusCocles.asset");
            Roman(board, "RO13", 0, 3, classTag: "Hero");
            UnitState enemy = CardAudit.Unit(board, "FOE", false, 0, 5, faction: "GREEK");
            UnitState horatius = CardAudit.Play(board, "RO12", PlayMode.Offense, 0);
            Assert.That(horatius.ApplyDamage(1, DamageType.Physical), Is.EqualTo(0));
            horatius.Silence(2);
            Assert.That(horatius.Armor, Is.EqualTo(0));
            horatius.Cleanse();
            Assert.That(horatius.Armor, Is.EqualTo(1));
            Assert.That(horatius.Power, Is.EqualTo(5));
            CardAudit.Hit(board, enemy, 2);
            Assert.That(horatius.Anchor, Is.True);
            CardAudit.NextRound(board);
            CardAudit.NextRound(board);
            Assert.That(horatius.Anchor, Is.False);

            board = CardAudit.Open(true, "Roman/HoratiusCocles.asset");
            UnitState mucius = Roman(board, "RO13", 0, 2, classTag: "Hero", maximum: 4);
            CardAudit.Play(board, "RO12", PlayMode.Support, 0);
            CardAudit.Aim(board, mucius);
            Assert.That(mucius.Armor, Is.EqualTo(1));
            Assert.That(mucius.Anchor, Is.True);
            Assert.That(mucius.Ward, Is.True);
        }

        [Test]
        public void RO13_Mucius_UnflinchingResolve()
        {
            BoardState board = CardAudit.Open(false, "Roman/GaiusMuciusScaevola.asset");
            Roman(board, "RO12", 0, 4, classTag: "Hero");
            UnitState god = CardAudit.Unit(board, "GOD", false, 0, 5, classTag: "God", faction: "GREEK");
            UnitState enemy = CardAudit.Unit(board, "FOE", false, 0, 6, faction: "GREEK", slot: 1);
            UnitState mucius = CardAudit.Play(board, "RO13", PlayMode.Offense, 0);
            CardAudit.Aim(board, mucius);
            Assert.That(mucius.Power, Is.EqualTo(3));
            Assert.That(mucius.MaximumPower, Is.EqualTo(4));
            CardAudit.Finish(board);
            Assert.That(board.ResolveStrike(god.Id, out _, out _), Is.False);
            CardAudit.Hit(board, enemy, 3);

            board = CardAudit.Open(false, "Roman/GaiusMuciusScaevola.asset");
            mucius = CardAudit.Play(board, "RO13", PlayMode.Support, 0);
            mucius.Silence(1);
            CardAudit.Aim(board, mucius);
            Assert.That(mucius.IsSilenced, Is.False);
            Assert.That(mucius.Ward, Is.True);
        }

        [Test]
        public void RO14_Camilla_VolscianSpear()
        {
            BoardState board = CardAudit.Open(false, "Roman/Camilla.asset");
            Roman(board, "RO02", 0, 2);
            UnitState enemy = CardAudit.Unit(board, "FOE", false, 0, 5, faction: "GREEK");
            enemy.Armor = 4;
            UnitState camilla = CardAudit.Play(board, "RO14", PlayMode.Offense, 0);
            Assert.That(camilla.Power, Is.EqualTo(4));
            CardAudit.Hit(board, enemy, 2);
            CardAudit.Retreat(board, camilla, 0);

            board = CardAudit.Open(false, "Roman/Camilla.asset");
            UnitState velites = Roman(board, "RO02", 0, 2);
            CardAudit.Play(board, "RO14", PlayMode.Support, 0);
            CardAudit.Aim(board, velites);
            Assert.That(velites.Lane, Is.EqualTo(1));
            Assert.That(velites.Power, Is.EqualTo(3));
        }

        [Test]
        public void RO15_RomanJupiter_ThunderOfTheOath()
        {
            BoardState board = CardAudit.Open(false, "Roman/Jupiter.asset");
            CardAudit.Unit(board, "GR09", true, 0, 5, classTag: "Hero", faction: "GREEK", slot: 1);
            UnitState enemy = CardAudit.Unit(board, "FOE", false, 0, 6, faction: "NORSE");
            UnitState jupiter = CardAudit.Play(board, "RO15", PlayMode.Offense, 0);
            Assert.That(jupiter.ApplyDamage(2, DamageType.Lightning), Is.EqualTo(1));
            jupiter.Silence(1);
            Assert.That(jupiter.ApplyDamage(1, DamageType.Lightning), Is.EqualTo(1));
            jupiter.Cleanse();
            jupiter.Power += 2;
            Assert.That(jupiter.Power, Is.EqualTo(6));
            CardAudit.Hit(board, enemy, 3);

            board = CardAudit.Open(false, "Roman/Jupiter.asset");
            UnitState heracles = CardAudit.Unit(board, "GR09", true, 0, 5, classTag: "Hero", faction: "GREEK", slot: 1);
            CardAudit.Play(board, "RO15", PlayMode.Support, 0);
            CardAudit.Aim(board, heracles);
            Assert.That(heracles.Ward, Is.True);
            Assert.That(heracles.Power, Is.EqualTo(6));
        }

        [Test]
        public void RO16_Neptune_CoordinatedBroadside()
        {
            BoardState board = CardAudit.Open(false, "Roman/Neptune.asset");
            CardAudit.Unit(board, "GR07", true, 0, 3, faction: "GREEK", slot: 1);
            UnitState first = CardAudit.Unit(board, "A", false, 0, 4, faction: "NORSE");
            UnitState second = CardAudit.Unit(board, "B", false, 0, 4, faction: "NORSE", slot: 1);
            UnitState neptune = CardAudit.Play(board, "RO16", PlayMode.Offense, 0);
            Assert.That(neptune.ApplyDamage(3, DamageType.Water), Is.EqualTo(0));
            neptune.Silence(1);
            Assert.That(neptune.ApplyDamage(1, DamageType.Water), Is.EqualTo(1));
            neptune.Cleanse();
            neptune.Power += 1;
            Assert.That(neptune.Power, Is.EqualTo(5));
            CardAudit.Hit(board, first, 2);
            CardAudit.Hit(board, second, 2);

            board = CardAudit.Open(false, "Roman/Neptune.asset");
            board.CreateFlood(0, false, 9);
            UnitState sailor = CardAudit.Unit(board, "GR07", true, 0, 3, faction: "GREEK", slot: 1);
            CardAudit.Play(board, "RO16", PlayMode.Support, 0);
            Assert.That(board.Floods.Count, Is.EqualTo(0));
            CardAudit.Aim(board, sailor);
            Assert.That(sailor.Lane, Is.EqualTo(1));
            Assert.That(sailor.Power, Is.EqualTo(4));
        }

        [Test]
        public void RO17_Mars_FoundersPatron()
        {
            BoardState board = CardAudit.Open(true, "Roman/Mars.asset");
            Roman(board, "RO10", 0, 3, classTag: "Hero");
            UnitState enemy = CardAudit.Unit(board, "FOE", false, 0, 6, faction: "GREEK");
            UnitState mars = CardAudit.Play(board, "RO17", PlayMode.Offense, 0);
            Assert.That(mars.Power, Is.EqualTo(5));
            CardAudit.Hit(board, enemy, 3);

            board = CardAudit.Open(true, "Roman/Mars.asset");
            UnitState romulus = Roman(board, "RO10", 0, 3, classTag: "Hero");
            CardAudit.Play(board, "RO17", PlayMode.Support, 0);
            CardAudit.Aim(board, romulus);
            CardAudit.Finish(board);
            Assert.That(romulus.Power, Is.EqualTo(4));
            Assert.That(romulus.Armor, Is.EqualTo(1));
            Assert.That(romulus.Anchor, Is.True);
            CardAudit.NextRound(board);
            CardAudit.NextRound(board);
            Assert.That(romulus.Armor, Is.EqualTo(0));
            Assert.That(romulus.Anchor, Is.False);
        }

        [Test]
        public void RO18_Minerva_DismantleTheStratagem()
        {
            BoardState board = CardAudit.Open(true, "Roman/Minerva.asset");
            Roman(board, "RO03", 0, 2);
            UnitState enemy = CardAudit.Unit(board, "FOE", false, 0, 5, faction: "GREEK");
            UnitState minerva = CardAudit.Play(board, "RO18", PlayMode.Offense, 0);
            Assert.That(minerva.Power, Is.EqualTo(4));
            CardAudit.Hit(board, enemy, 2);
            Assert.That(enemy.IsSilenced, Is.True);
            Assert.That(enemy.Power, Is.EqualTo(3));
            CardAudit.NextRound(board);
            Assert.That(enemy.IsSilenced, Is.True);
            CardAudit.NextRound(board);
            Assert.That(enemy.IsSilenced, Is.False);

            board = CardAudit.Open(false, "Roman/Minerva.asset");
            UnitState scorpio = Roman(board, "RO03", 0, 2);
            scorpio.Silence(2);
            CardAudit.Play(board, "RO18", PlayMode.Support, 0);
            CardAudit.Aim(board, scorpio);
            Assert.That(scorpio.IsSilenced, Is.False);
            Assert.That(scorpio.Armor, Is.EqualTo(1));
            Assert.That(scorpio.Power, Is.EqualTo(3));
        }

        [Test]
        public void RO19_Janus_OpenTheForwardGate()
        {
            BoardState board = CardAudit.Open(false, "Roman/Janus.asset");
            UnitState aeneas = Roman(board, "RO09", 1, 4, classTag: "Hero", slot: 0);
            UnitState enemy = CardAudit.Unit(board, "FOE", false, 0, 4, faction: "GREEK");
            CardAudit.Play(board, "RO19", PlayMode.Offense, 0);
            CardAudit.Aim(board, aeneas);
            Assert.That(aeneas.Lane, Is.EqualTo(0));
            Assert.That(aeneas.Power, Is.EqualTo(5));
            CardAudit.Finish(board);
            CardAudit.Hit(board, enemy, 2);

            board = CardAudit.Open(false, "Roman/Janus.asset");
            aeneas = Roman(board, "RO09", 1, 4, classTag: "Hero", slot: 0);
            aeneas.Silence(2);
            enemy = CardAudit.Unit(board, "FOE", false, 0, 4, faction: "GREEK");
            CardAudit.Play(board, "RO19", PlayMode.Offense, 0);
            CardAudit.Aim(board, aeneas);
            Assert.That(aeneas.Lane, Is.EqualTo(0));
            Assert.That(aeneas.Power, Is.EqualTo(4));
            Assert.That(aeneas.IsSilenced, Is.True);
            CardAudit.Finish(board);
            CardAudit.Hit(board, enemy, 1);

            board = CardAudit.Open(false, "Roman/Janus.asset");
            UnitState soldier = Roman(board, "RO01", 0, 3);
            Roman(board, "RO20", 1, 4, classTag: "God", slot: 0);
            CardAudit.Play(board, "RO19", PlayMode.Support, 0);
            CardAudit.Aim(board, soldier);
            CardAudit.Finish(board);
            CardAudit.Aim(board, soldier);
            Assert.That(soldier.Lane, Is.EqualTo(1));
            Assert.That(soldier.Ward, Is.True);
            Assert.That(soldier.Power, Is.EqualTo(4));
        }

        [Test]
        public void RO20_Vesta_StrengthOfTheHearth()
        {
            BoardState board = CardAudit.Open(false, "Roman/Vesta.asset");
            UnitState vestal = Roman(board, "RO07", 0, 2, printed: 2);
            UnitState enemy = CardAudit.Unit(board, "FOE", false, 0, 4, faction: "GREEK");
            CardAudit.Play(board, "RO20", PlayMode.Offense, 0);
            Order(board, vestal, enemy, 2);

            board = CardAudit.Open(false, "Roman/Vesta.asset");
            vestal = Roman(board, "RO07", 0, 1, maximum: 4);
            UnitState other = Roman(board, "RO01", 0, 1, maximum: 3, slot: 2);
            CardAudit.Play(board, "RO20", PlayMode.Support, 0);
            CardAudit.Aim(board, vestal);
            CardAudit.Aim(board, other);
            CardAudit.Finish(board);
            Assert.That(vestal.Power, Is.EqualTo(3));
            Assert.That(other.Power, Is.EqualTo(3));
            CardAudit.Aim(board, vestal);
            Assert.That(vestal.Ward, Is.True);
            Assert.That(other.Ward, Is.False);
        }

        [Test]
        public void RomanHereCountsASilencedAllyUnlessTheTextSaysUnsilenced()
        {
            BoardState board = CardAudit.Open(false, "Roman/ScorpioCrew.asset");
            UnitState legionary = Roman(board, "RO01", 0, 3);
            UnitState velites = Roman(board, "RO02", 0, 2, slot: 2);
            legionary.Silence(2);
            velites.Silence(2);
            UnitState enemy = CardAudit.Unit(board, "FOE", false, 0, 6, faction: "GREEK");
            UnitState crew = CardAudit.Play(board, "RO03", PlayMode.Offense, 0);
            Assert.That(crew.Power, Is.EqualTo(3));
            CardAudit.Hit(board, enemy, 3);

            board = CardAudit.Open(false, "Roman/ScorpioCrew.asset");
            legionary = Roman(board, "RO01", 0, 3);
            legionary.Silence(2);
            CardAudit.Play(board, "RO03", PlayMode.Support, 0);
            CardAudit.Aim(board, legionary);
            Assert.That(legionary.Ward, Is.True);
            Assert.That(legionary.IsSilenced, Is.True);

            board = CardAudit.Open(false, "Roman/Romulus.asset");
            UnitState remus = Roman(board, "RO11", 0, 3, classTag: "Hero");
            remus.Silence(2);
            enemy = CardAudit.Unit(board, "FOE", false, 0, 6, faction: "GREEK");
            UnitState romulus = CardAudit.Play(board, "RO10", PlayMode.Offense, 0);
            Assert.That(romulus.Power, Is.EqualTo(4));
            CardAudit.Hit(board, enemy, 3);

            board = CardAudit.Open(false, "Roman/HoratiusCocles.asset");
            UnitState mucius = Roman(board, "RO13", 0, 2, classTag: "Hero", maximum: 4);
            mucius.Silence(2);
            CardAudit.Play(board, "RO12", PlayMode.Support, 0);
            CardAudit.Aim(board, mucius);
            Assert.That(mucius.Ward, Is.True);
            Assert.That(mucius.IsSilenced, Is.True);

            board = CardAudit.Open(false, "Roman/Jupiter.asset");
            UnitState heracles = CardAudit.Unit(board, "GR09", true, 0, 5, classTag: "Hero", faction: "GREEK", slot: 1);
            heracles.Silence(2);
            CardAudit.Play(board, "RO15", PlayMode.Support, 0);
            CardAudit.Aim(board, heracles);
            Assert.That(heracles.Ward, Is.True);
            Assert.That(heracles.Power, Is.EqualTo(6));
            Assert.That(heracles.IsSilenced, Is.True);

            board = CardAudit.Open(false, "Roman/Aeneas.asset");
            UnitState first = Roman(board, "RO01", 0, 3);
            UnitState second = Roman(board, "RO02", 0, 2, slot: 2);
            UnitState vesta = Roman(board, "RO20", 0, 4, classTag: "God", slot: 3);
            vesta.Silence(2);
            CardAudit.Play(board, "RO09", PlayMode.Support, 0);
            CardAudit.Aim(board, first);
            CardAudit.Aim(board, second);
            Assert.That(first.Ward, Is.True);
            Assert.That(second.Ward, Is.True);

            board = CardAudit.Open(false, "Roman/Augur.asset");
            UnitState numa = Roman(board, "RO08", 0, 3);
            numa.Silence(2);
            enemy = CardAudit.Unit(board, "FOE", false, 0, 4, faction: "GREEK");
            UnitState augur = CardAudit.Play(board, "RO06", PlayMode.Offense, 0);
            Assert.That(augur.Power, Is.EqualTo(2));
            CardAudit.Hit(board, enemy, 2);

            board = CardAudit.Open(false, "Roman/Velites.asset");
            UnitState silencedLegionary = Roman(board, "RO01", 0, 3);
            silencedLegionary.Silence(2);
            enemy = CardAudit.Unit(board, "FOE", false, 0, 4, faction: "GREEK");
            UnitState velitesStriker = CardAudit.Play(board, "RO02", PlayMode.Offense, 0);
            Assert.That(velitesStriker.Power, Is.EqualTo(2));
            CardAudit.Hit(board, enemy, 1);
        }
    }
}
