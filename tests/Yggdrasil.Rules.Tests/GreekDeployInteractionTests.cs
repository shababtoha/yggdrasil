#nullable disable
using NUnit.Framework;
using Yggdrasil.Rules;

namespace Yggdrasil.Rules.Tests
{
    [TestFixture]
    public class GreekDeployInteractionTests
    {
        static int Applied(BoardState board, UnitState target, int amount, DamageType type, int sourceId = -1)
        {
            Assert.That(board.ApplyDamage(target.Id, amount, type, out int applied, out _, sourceId: sourceId), Is.True, board.Message);
            return applied;
        }

        [Test]
        public void AchillesDefenseArmsOnEntryAndOffenseDoesNot()
        {
            BoardState board = CardAudit.Open(false, "Achilles.asset");
            UnitState defense = CardAudit.Play(board, "GR10", PlayMode.Support, 0);
            Assert.That(defense.InterceptArmed, Is.True);
            Assert.That(defense.Shield, Is.True);
            Assert.That(board.Phase, Is.AnyOf(BattlePhase.Ready, BattlePhase.Complete));

            board = CardAudit.Open(false, "Achilles.asset");
            UnitState foe = CardAudit.Unit(board, "FOE", false, 0, 4);
            UnitState offense = CardAudit.Play(board, "GR10", PlayMode.Offense, 0);
            Assert.That(offense.InterceptArmed, Is.False);
            Assert.That(offense.Shield, Is.True);
            Assert.That(board.Phase, Is.EqualTo(BattlePhase.PrimaryTarget));
            Assert.That(foe.Power, Is.EqualTo(4));
        }

        [Test]
        public void AchillesInterceptIgnoresWardShieldAndZeroDamage()
        {
            BoardState board = CardAudit.Open(false, "Achilles.asset");
            UnitState achilles = CardAudit.Play(board, "GR10", PlayMode.Support, 0);
            UnitState ally = CardAudit.Unit(board, "ALLY", true, 0, 6, slot: 2);
            ally.Ward = true;
            UnitState foe = CardAudit.Unit(board, "FOE", false, 0, 5, slot: 1);
            Assert.That(Applied(board, ally, 3, DamageType.Physical, foe.Id), Is.EqualTo(0));
            Assert.That(ally.Power, Is.EqualTo(6));
            Assert.That(ally.Ward, Is.False);
            Assert.That(achilles.InterceptArmed, Is.True);
            Assert.That(board.Duels, Is.Empty);

            Assert.That(Applied(board, achilles, 4, DamageType.Physical, foe.Id), Is.EqualTo(0));
            Assert.That(achilles.Shield, Is.False);
            Assert.That(achilles.Power, Is.EqualTo(4));
            Assert.That(achilles.InterceptArmed, Is.True);
            Assert.That(board.Duels, Is.Empty);
        }

        [Test]
        public void AchillesInterceptWaitsThroughHisOwnSilence()
        {
            BoardState board = CardAudit.Open(false, "Achilles.asset");
            UnitState achilles = CardAudit.Play(board, "GR10", PlayMode.Support, 0);
            achilles.Shield = false;
            UnitState ally = CardAudit.Unit(board, "ALLY", true, 0, 6, slot: 2);
            UnitState foe = CardAudit.Unit(board, "FOE", false, 0, 3, slot: 1);
            achilles.Silence(board.Round + 1);
            Assert.That(Applied(board, ally, 1, DamageType.Physical, foe.Id), Is.EqualTo(1));
            Assert.That(achilles.InterceptArmed, Is.True);
            Assert.That(board.Duels, Is.Empty);

            foe.Silence(board.Round + 1);
            achilles.Cleanse();
            Assert.That(Applied(board, ally, 1, DamageType.Physical, foe.Id), Is.EqualTo(1));
            Assert.That(achilles.InterceptArmed, Is.False);
            Assert.That(board.Duels.Count, Is.EqualTo(1));
        }

        [Test]
        public void AchillesInterceptIgnoresBurnAndFloodTicks()
        {
            BoardState board = CardAudit.Open(true, "Achilles.asset");
            UnitState achilles = CardAudit.Play(board, "GR10", PlayMode.Support, 0);
            Assert.That(Applied(board, achilles, 1, DamageType.Physical), Is.EqualTo(0));
            Assert.That(achilles.Shield, Is.False);
            board.CreateBurn(achilles.Lane, 1, false);
            board.CreateFlood(achilles.Lane, false, 1);
            CardAudit.NextRound(board);
            Assert.That(achilles.Power, Is.EqualTo(2));
            Assert.That(achilles.InterceptArmed, Is.True);
            Assert.That(board.Duels, Is.Empty);
        }

        [Test]
        public void HunterStrikesDoNotSpringIntercept()
        {
            BoardState board = CardAudit.Open(false, "Artemis.asset");
            UnitState bulky = CardAudit.Unit(board, "BULK", false, 0, 20, slot: 3);
            UnitState guard = CardAudit.Unit(board, "GUARD", false, 0, 8, classTag: "Hero", slot: 4);
            guard.InterceptArmed = true;
            UnitState artemis = CardAudit.Play(board, "GR20", PlayMode.Offense, 0);
            Assert.That(board.SpawnHunters(artemis).Count, Is.EqualTo(2));
            CardAudit.Hit(board, bulky, 3);
            Assert.That(bulky.Power, Is.EqualTo(11));
            Assert.That(board.Duels.Count, Is.EqualTo(1));
            Assert.That(guard.InterceptArmed, Is.False);

            board = CardAudit.Open(false, "Artemis.asset");
            bulky = CardAudit.Unit(board, "BULK", false, 0, 20, slot: 3);
            guard = CardAudit.Unit(board, "GUARD", false, 0, 8, classTag: "Hero", slot: 4);
            guard.InterceptArmed = true;
            artemis = CardAudit.Play(board, "GR20", PlayMode.Offense, 0);
            int hunters = board.SpawnHunters(artemis).Count;
            CardAudit.Finish(board);
            board.EchoHunters(artemis, bulky, 3, DamageType.Physical);
            Assert.That(bulky.Power, Is.EqualTo(20 - 3 * hunters));
            Assert.That(board.Duels, Is.Empty);
            Assert.That(guard.InterceptArmed, Is.True);

            board = CardAudit.Open(false, "Artemis.asset");
            bulky = CardAudit.Unit(board, "BULK", false, 0, 9, slot: 3);
            bulky.Shield = true;
            guard = CardAudit.Unit(board, "GUARD", false, 0, 8, classTag: "Hero", slot: 4);
            guard.InterceptArmed = true;
            CardAudit.Play(board, "GR20", PlayMode.Offense, 0);
            CardAudit.Hit(board, bulky, 0);
            Assert.That(bulky.Power, Is.EqualTo(9));
            Assert.That(bulky.Shield, Is.False);
            Assert.That(board.Duels, Is.Empty);
            Assert.That(guard.InterceptArmed, Is.True);
        }

        [Test]
        public void HunterDamageIsPhysicalAndHeraclesHalvesEachHit()
        {
            BoardState board = CardAudit.Open(false, "Artemis.asset");
            UnitState heracles = CardAudit.Unit(board, "HERACLES", false, 0, 20, classTag: "Hero", slot: 3);
            heracles.HalvePhysicalDamage = true;
            UnitState artemis = CardAudit.Play(board, "GR20", PlayMode.Offense, 0);
            Assert.That(board.SpawnHunters(artemis).Count, Is.EqualTo(2));
            CardAudit.Hit(board, heracles, 1);
            Assert.That(heracles.Power, Is.EqualTo(17));
        }

        [Test]
        public void AchillesAnswersDirectDamageToHimselfAndToLightning()
        {
            BoardState board = CardAudit.Open(false, "Achilles.asset");
            UnitState achilles = CardAudit.Play(board, "GR10", PlayMode.Support, 0);
            UnitState foe = CardAudit.Unit(board, "FOE", false, 0, 2, slot: 1);
            Assert.That(Applied(board, achilles, 1, DamageType.Physical, foe.Id), Is.EqualTo(0));
            Assert.That(board.Duels, Is.Empty);
            Assert.That(Applied(board, achilles, 1, DamageType.Physical, foe.Id), Is.EqualTo(1));
            Assert.That(achilles.Power, Is.EqualTo(1));
            Assert.That(board.Duels.Count, Is.EqualTo(1));
            Assert.That(achilles.InterceptArmed, Is.False);

            board = CardAudit.Open(false, "Achilles.asset");
            achilles = CardAudit.Play(board, "GR10", PlayMode.Support, 0);
            achilles.Shield = false;
            achilles.Power = 1;
            foe = CardAudit.Unit(board, "FOE", false, 0, 5, slot: 1);
            Assert.That(Applied(board, achilles, 5, DamageType.Physical, foe.Id), Is.EqualTo(1));
            Assert.That(board.Units.Contains(achilles), Is.False);
            Assert.That(board.Duels, Is.Empty);

            board = CardAudit.Open(false, "Achilles.asset");
            achilles = CardAudit.Play(board, "GR10", PlayMode.Support, 0);
            achilles.Shield = false;
            achilles.Power = 10;
            achilles.MaximumPower = 10;
            foe = CardAudit.Unit(board, "FOE", false, 0, 3, slot: 1);
            Assert.That(Applied(board, achilles, 5, DamageType.Lightning, foe.Id), Is.EqualTo(5));
            Assert.That(achilles.Power, Is.EqualTo(2));
            Assert.That(board.Duels.Count, Is.EqualTo(1));

            board.LaneAuras.Add(new LaneAura { Lane = achilles.Lane, Immunity = DamageType.Lightning, ExpiresAfterRound = board.Round + 1 });
            achilles.InterceptArmed = true;
            achilles.Power = 10;
            Assert.That(Applied(board, achilles, 5, DamageType.Lightning, foe.Id), Is.EqualTo(0));
            Assert.That(achilles.Power, Is.EqualTo(10));
            Assert.That(achilles.InterceptArmed, Is.True);
            Assert.That(board.Duels.Count, Is.EqualTo(1));
        }

        [Test]
        public void DuelDamageDoesNotChainAnotherIntercept()
        {
            BoardState board = CardAudit.Open(false, "Achilles.asset");
            UnitState dummy = CardAudit.Unit(board, "DUMMY", false, 0, 2, slot: 1);
            UnitState guard = CardAudit.Unit(board, "GUARD", false, 0, 10, classTag: "Hero", slot: 2);
            guard.InterceptArmed = true;
            UnitState achilles = CardAudit.Play(board, "GR10", PlayMode.Offense, 0);
            CardAudit.Hit(board, dummy, 2);
            Assert.That(board.Duels.Count, Is.EqualTo(1));
            Assert.That(guard.InterceptArmed, Is.True);
            Assert.That(guard.Power, Is.EqualTo(10));
            Assert.That(achilles.Power, Is.EqualTo(4));

            UnitState other = CardAudit.Unit(board, "OTHER", false, 1, 6, slot: 0);
            Assert.That(Applied(board, other, 1, DamageType.Physical, achilles.Id), Is.EqualTo(1));
            Assert.That(guard.InterceptArmed, Is.False);
            Assert.That(board.Duels.Count, Is.EqualTo(2));
        }

        [Test]
        public void ArtemisTriggersWhenSheChangesLanesNotWhenSheDeploys()
        {
            BoardState board = CardAudit.Open(false, "Artemis.asset", "Athena.asset", "Hoplite.asset");
            UnitState home = CardAudit.Unit(board, "HOME", false, 0, 6, slot: 2);
            UnitState away = CardAudit.Unit(board, "AWAY", false, 1, 8, slot: 2);
            UnitState wounded = CardAudit.Unit(board, "WOUNDED", false, 1, 2, maximum: 5, slot: 3);
            UnitState artemis = CardAudit.Play(board, "GR20", PlayMode.Offense, 0);
            Assert.That(home.Power, Is.EqualTo(6));
            Assert.That(board.Notices.FindAll(notice => notice.Kind == "ArtemisLane"), Is.Empty);
            Assert.That(board.Units.FindAll(unit => unit.CardId == "GR20H"), Is.Empty);
            CardAudit.Finish(board);

            CardAudit.Play(board, "GR01", PlayMode.Offense, 0);
            CardAudit.Finish(board);
            Assert.That(artemis.Lane, Is.EqualTo(0));
            Assert.That(home.Power, Is.EqualTo(6));
            Assert.That(board.Notices.FindAll(notice => notice.Kind == "ArtemisLane"), Is.Empty);

            CardAudit.Play(board, "GR17", PlayMode.Support, 0);
            CardAudit.Aim(board, artemis);
            Assert.That(artemis.Lane, Is.EqualTo(1));
            Assert.That(board.Units.Contains(wounded), Is.False);
            Assert.That(away.Power, Is.EqualTo(8));
            Assert.That(board.Duels, Is.Empty);
        }

        [Test]
        public void OdysseusSwapAndEnemyMoveTriggerTheDeployedMode()
        {
            BoardState board = CardAudit.Open(false, "Artemis.asset", "Odysseus.asset");
            UnitState artemis = CardAudit.Play(board, "GR20", PlayMode.Offense, 0);
            UnitState ally = CardAudit.Unit(board, "ALLY", true, 1, 3, slot: 1);
            UnitState foe = CardAudit.Unit(board, "FOE", false, 1, 6, slot: 2);
            CardAudit.Play(board, "GR13", PlayMode.Support, 0);
            Assert.That(board.CanTarget(artemis), Is.False);
            Assert.That(board.CanTarget(ally), Is.True);
            Assert.That(board.TrySwapUnits(artemis.Id, ally.Id), Is.True);
            Assert.That(artemis.Lane, Is.EqualTo(1));
            Assert.That(ally.Lane, Is.EqualTo(0));
            Assert.That(foe.Power, Is.EqualTo(3));

            board = CardAudit.Open(false, "Athena.asset");
            UnitState prey = CardAudit.Unit(board, "PREY", true, 1, 6, slot: 2);
            UnitState enemy = CardAudit.Unit(board, "ARTEMIS", false, 0, 4, classTag: "God", slot: 1);
            enemy.PassiveKind = CardPassiveKind.ArtemisStrategy;
            enemy.DeployedMode = PlayMode.Offense;
            CardAudit.Play(board, "GR17", PlayMode.Offense, 0);
            CardAudit.Hit(board, enemy, 0);
            Assert.That(enemy.Lane, Is.EqualTo(1));
            Assert.That(prey.Power, Is.EqualTo(3));
        }

        [Test]
        public void ArtemisDefenseSpawnsOnEntryAndAgainOnALaneChange()
        {
            BoardState board = CardAudit.Open(false, "Artemis.asset");
            UnitState watcher = CardAudit.Unit(board, "WATCH", false, 0, 6, slot: 3);
            UnitState ahead = CardAudit.Unit(board, "AHEAD", false, 1, 6, slot: 0);
            UnitState artemis = CardAudit.Play(board, "GR20", PlayMode.Support, 0);
            Assert.That(watcher.Power, Is.EqualTo(6));
            var first = board.Units.FindAll(unit => unit.HunterMasterId == artemis.Id);
            Assert.That(first.Count, Is.EqualTo(2));
            Assert.That(board.TryMoveUnit(artemis.Id, 1, false), Is.True);
            Assert.That(ahead.Power, Is.EqualTo(6));
            Assert.That(artemis.Slot, Is.EqualTo(3));
            foreach (UnitState hunter in first) Assert.That(hunter.Lane, Is.EqualTo(0));
            var spawned = board.Units.FindAll(unit => unit.HunterMasterId == artemis.Id && unit.Lane == 1);
            Assert.That(spawned.Count, Is.EqualTo(2));
        }

        [Test]
        public void SilenceAndAnchorStopArtemisLaneTrigger()
        {
            BoardState board = CardAudit.Open(false, "Artemis.asset");
            UnitState artemis = CardAudit.Play(board, "GR20", PlayMode.Offense, 0);
            UnitState foe = CardAudit.Unit(board, "FOE", false, 1, 6, slot: 1);
            artemis.Silence(board.Round + 1);
            Assert.That(board.TryMoveUnit(artemis.Id, 1, false), Is.True);
            Assert.That(foe.Power, Is.EqualTo(6));
            Assert.That(board.Notices.FindAll(notice => notice.Kind == "ArtemisLane"), Is.Empty);

            board = CardAudit.Open(false, "Artemis.asset");
            artemis = CardAudit.Play(board, "GR20", PlayMode.Offense, 0);
            foe = CardAudit.Unit(board, "FOE", false, 1, 6, slot: 1);
            artemis.Protection.Add(0, true, board.Round + 1);
            Assert.That(board.TryMoveUnit(artemis.Id, 1, true), Is.False);
            Assert.That(artemis.Lane, Is.EqualTo(0));
            Assert.That(foe.Power, Is.EqualTo(6));
            Assert.That(board.TryMoveUnit(artemis.Id, 1, false), Is.True);
            Assert.That(artemis.Lane, Is.EqualTo(1));
            Assert.That(foe.Power, Is.EqualTo(3));
        }

        [Test]
        public void TheseusHealsASurvivorAndNotAUnitKilledByTheLaneTrigger()
        {
            BoardState board = CardAudit.Open(false, "Artemis.asset", "Theseus.asset");
            UnitState artemis = CardAudit.Play(board, "GR20", PlayMode.Offense, 0);
            UnitState mortal = CardAudit.Unit(board, "MORTAL", true, 0, 4, classTag: "Hero", slot: 1);
            CardAudit.Play(board, "GR12", PlayMode.Support, 0);
            Assert.That(board.CanTarget(artemis), Is.False);
            Assert.That(board.CanTarget(mortal), Is.True);

            board = CardAudit.Open(false, "Theseus.asset");
            UnitState runner = CardAudit.Unit(board, "RUNNER", true, 0, 2, classTag: "Hero", maximum: 5, slot: 1);
            runner.PassiveKind = CardPassiveKind.ArtemisStrategy;
            runner.DeployedMode = PlayMode.Offense;
            UnitState foe = CardAudit.Unit(board, "FOE", false, 1, 6, slot: 1);
            CardAudit.Play(board, "GR12", PlayMode.Support, 0);
            CardAudit.Aim(board, runner);
            Assert.That(runner.Lane, Is.EqualTo(1));
            Assert.That(foe.Power, Is.EqualTo(3));
            Assert.That(runner.Power, Is.EqualTo(5));

            board = CardAudit.Open(false, "Theseus.asset");
            runner = CardAudit.Unit(board, "RUNNER", true, 0, 2, classTag: "Hero", maximum: 5, slot: 1);
            runner.PassiveKind = CardPassiveKind.ArtemisStrategy;
            runner.DeployedMode = PlayMode.Offense;
            foe = CardAudit.Unit(board, "FOE", false, 1, 20, classTag: "Hero", slot: 1);
            foe.InterceptArmed = true;
            CardAudit.Play(board, "GR12", PlayMode.Support, 0);
            CardAudit.Aim(board, runner);
            Assert.That(board.Units.Contains(runner), Is.False);
            Assert.That(runner.Power, Is.EqualTo(0));
            Assert.That(board.Fallen.Contains(runner), Is.True);
            Assert.That(foe.Power, Is.EqualTo(15));

            board = CardAudit.Open(false, "Artemis.asset", "Athena.asset");
            artemis = CardAudit.Play(board, "GR20", PlayMode.Offense, 0);
            foe = CardAudit.Unit(board, "FOE", false, 1, 20, classTag: "Hero", slot: 1);
            foe.InterceptArmed = true;
            CardAudit.Play(board, "GR17", PlayMode.Support, 0);
            CardAudit.Aim(board, artemis);
            Assert.That(board.Units.Contains(artemis), Is.False);
            Assert.That(artemis.Power, Is.EqualTo(0));
            Assert.That(foe.Power, Is.EqualTo(13));
        }

        [Test]
        public void HadesBanishesMortalsWhoDieWhileHeIsPresent()
        {
            BoardState board = CardAudit.Open(false, "Hades.asset");
            UnitState early = CardAudit.Unit(board, "EARLY", true, 0, 5, classTag: "Hero", slot: 1);
            UnitState killer = CardAudit.Unit(board, "KILLER", false, 0, 5, slot: 1);
            Assert.That(Applied(board, early, 5, DamageType.Physical, killer.Id), Is.EqualTo(5));
            Assert.That(board.Fallen.Contains(early), Is.True);
            Assert.That(board.Banished, Is.Empty);

            UnitState hades = CardAudit.Play(board, "GR18", PlayMode.Support, 0);
            Assert.That(board.Fallen.Contains(early), Is.True);
            Assert.That(board.Phase, Is.EqualTo(BattlePhase.ResurrectionTarget));
            CardAudit.Revive(board, early, 0, 1, false);
            Assert.That(early.MaximumPower, Is.EqualTo(5));

            UnitState mortal = CardAudit.Unit(board, "MORTAL", false, 1, 1, classTag: "Human", slot: 0);
            UnitState god = CardAudit.Unit(board, "GOD", false, 1, 1, classTag: "God", slot: 1);
            Assert.That(Applied(board, mortal, 1, DamageType.Physical, hades.Id), Is.EqualTo(1));
            Assert.That(board.Banished.Contains(mortal), Is.True);
            Assert.That(board.Fallen.Contains(mortal), Is.False);
            Assert.That(board.Resurrect(mortal.Id, 0, 2), Is.False);
            Assert.That(Applied(board, god, 1, DamageType.Physical, hades.Id), Is.EqualTo(1));
            Assert.That(board.Fallen.Contains(god), Is.True);
            Assert.That(board.Banished.Contains(god), Is.False);

            hades.Silence(board.Round + 1);
            UnitState later = CardAudit.Unit(board, "LATER", true, 0, 1, classTag: "Hero", slot: 3);
            Assert.That(Applied(board, later, 1, DamageType.Physical, killer.Id), Is.EqualTo(1));
            Assert.That(board.Fallen.Contains(later), Is.True);
            Assert.That(board.Banished.Contains(later), Is.False);
        }

        [Test]
        public void HadesBanishesMortalsWhoDieInTheSameWave()
        {
            BoardState board = CardAudit.Open(true, "Hades.asset");
            UnitState hades = CardAudit.Play(board, "GR18", PlayMode.Support, 0);
            UnitState mortal = CardAudit.Unit(board, "MORTAL", true, 0, 4, classTag: "Hero", slot: 2);
            board.Duel(hades, mortal);
            Assert.That(board.Banished.Contains(mortal), Is.True);
            Assert.That(board.Fallen.Contains(mortal), Is.False);
            Assert.That(board.Banished.Contains(hades), Is.False);
            Assert.That(board.Fallen.Contains(hades), Is.True);

            board = CardAudit.Open(true, "Hades.asset");
            hades = CardAudit.Play(board, "GR18", PlayMode.Support, 0);
            mortal = CardAudit.Unit(board, "MORTAL", true, 0, 1, classTag: "Human", slot: 2);
            UnitState bystander = CardAudit.Unit(board, "SAFE", true, 1, 1, classTag: "Human", slot: 0);
            hades.Power = 1;
            board.CreateBurn(0, hades.Id, true);
            CardAudit.NextRound(board);
            Assert.That(board.Banished.Contains(mortal), Is.True);
            Assert.That(board.Units.Contains(bystander), Is.True);
            Assert.That(board.Banished.Contains(hades), Is.False);
            Assert.That(board.Fallen.Contains(hades), Is.True);

            UnitState after = CardAudit.Unit(board, "AFTER", true, 0, 1, classTag: "Hero", slot: 1);
            Assert.That(Applied(board, after, 1, DamageType.Physical), Is.EqualTo(1));
            Assert.That(board.Fallen.Contains(after), Is.True);
            Assert.That(board.Banished.Contains(after), Is.False);

            board = CardAudit.Open(true, "Poseidon.asset");
            hades = CardAudit.Unit(board, "HADES", false, 0, 1, classTag: "God", slot: 0);
            hades.PassiveKind = CardPassiveKind.Underworld;
            mortal = CardAudit.Unit(board, "MORTAL", false, 0, 1, classTag: "Hero", slot: 1);
            Assert.That(board.CreateFlood(0, true, 1), Is.True);
            CardAudit.NextRound(board);
            Assert.That(board.Banished.Contains(mortal), Is.True);
            Assert.That(board.Fallen.Contains(hades), Is.True);
            Assert.That(board.Banished.Contains(hades), Is.False);
        }

        [Test]
        public void CloseTheGatesBanishesMortalsAndReducesGods()
        {
            BoardState board = CardAudit.Open(false, "Hades.asset");
            UnitState god = CardAudit.Unit(board, "GOD", false, 0, 8, classTag: "God", maximum: 8);
            CardAudit.Play(board, "GR18", PlayMode.Offense, 0);
            CardAudit.Hit(board, god, 0);
            Assert.That(god.Power, Is.EqualTo(1));
            Assert.That(god.MaximumPower, Is.EqualTo(8));
            Assert.That(board.Units.Contains(god), Is.True);
            Assert.That(board.Banished, Is.Empty);

            board = CardAudit.Open(false, "Hades.asset");
            UnitState mortal = CardAudit.Unit(board, "MORTAL", false, 0, 5, classTag: "Hero");
            UnitState hades = CardAudit.Play(board, "GR18", PlayMode.Offense, 0);
            hades.Silence(board.Round + 1);
            CardAudit.Hit(board, mortal, 0);
            Assert.That(board.Banished.Contains(mortal), Is.True);
            Assert.That(board.Fallen.Contains(mortal), Is.False);
        }

        [Test]
        public void PerseusStripsShieldBeforeTheHit()
        {
            BoardState board = CardAudit.Open(false, "Perseus.asset");
            UnitState achilles = CardAudit.Unit(board, "ACHILLES", false, 0, 10, classTag: "Hero", maximum: 10, slot: 1);
            achilles.Shield = true;
            achilles.Ward = true;
            achilles.InterceptArmed = true;
            CardAudit.Play(board, "GR11", PlayMode.Offense, 0);
            CardAudit.Hit(board, achilles, 0);
            Assert.That(achilles.Shield, Is.False);
            Assert.That(achilles.Ward, Is.False);
            Assert.That(achilles.Power, Is.EqualTo(10));
            Assert.That(achilles.InterceptArmed, Is.True);
            Assert.That(board.Duels, Is.Empty);

            board = CardAudit.Open(false, "Perseus.asset");
            achilles = CardAudit.Unit(board, "ACHILLES", false, 0, 10, classTag: "Hero", maximum: 10, slot: 1);
            achilles.Shield = true;
            achilles.InterceptArmed = true;
            UnitState perseus = CardAudit.Play(board, "GR11", PlayMode.Offense, 0);
            CardAudit.Hit(board, achilles, 4);
            Assert.That(achilles.Shield, Is.False);
            Assert.That(achilles.Power, Is.EqualTo(3));
            Assert.That(achilles.InterceptArmed, Is.False);
            Assert.That(board.Duels.Count, Is.EqualTo(1));
            Assert.That(perseus.Shield, Is.False);
            Assert.That(perseus.Power, Is.EqualTo(3));
        }

        [Test]
        public void TemplePriestRemovesShieldAndSilenceButNotIntercept()
        {
            BoardState board = CardAudit.Open(false, "TemplePriest.asset");
            UnitState hero = CardAudit.Unit(board, "HERO", false, 0, 6, classTag: "Hero", slot: 1);
            hero.Shield = true;
            hero.Ward = true;
            hero.FireImmune = true;
            hero.InterceptArmed = true;
            hero.Protection.Add(2, false, board.Round + 1);
            UnitState priest = CardAudit.Play(board, "GR06", PlayMode.Offense, 0);
            CardAudit.Hit(board, hero, 0);
            Assert.That(hero.Shield, Is.False);
            Assert.That(hero.Ward, Is.False);
            Assert.That(hero.Protection.Armor, Is.EqualTo(0));
            Assert.That(hero.FireImmune, Is.True);
            Assert.That(hero.InterceptArmed, Is.True);
            Assert.That(Applied(board, hero, 1, DamageType.Physical, priest.Id), Is.EqualTo(1));
            Assert.That(hero.InterceptArmed, Is.False);
            Assert.That(board.Duels.Count, Is.EqualTo(1));

            board = CardAudit.Open(false, "TemplePriest.asset");
            hero = CardAudit.Unit(board, "HERO", true, 0, 4, classTag: "Hero", slot: 1);
            hero.Silence(board.Round + 1);
            hero.InterceptArmed = true;
            CardAudit.Play(board, "GR06", PlayMode.Support, 0);
            CardAudit.Aim(board, hero);
            Assert.That(hero.IsSilenced, Is.False);
            Assert.That(hero.InterceptArmed, Is.True);
        }

        [Test]
        public void HeraclesHalvesPhysicalAndAthenaHalvesEveryType()
        {
            BoardState board = CardAudit.Open(false, "Heracles.asset");
            UnitState heracles = CardAudit.Play(board, "GR09", PlayMode.Offense, 0);
            Assert.That(heracles.HalvePhysicalDamage, Is.True);
            UnitState foe = CardAudit.Unit(board, "FOE", false, 0, 6, slot: 1);
            heracles.Shield = true;
            Assert.That(Applied(board, heracles, 1, DamageType.Physical, foe.Id), Is.EqualTo(0));
            Assert.That(heracles.Shield, Is.True);
            Assert.That(heracles.Power, Is.EqualTo(5));
            Assert.That(Applied(board, heracles, 3, DamageType.Physical, foe.Id), Is.EqualTo(0));
            Assert.That(heracles.Shield, Is.False);
            Assert.That(heracles.Power, Is.EqualTo(5));
            Assert.That(Applied(board, heracles, 2, DamageType.Fire, foe.Id), Is.EqualTo(2));
            Assert.That(heracles.Power, Is.EqualTo(3));

            board = CardAudit.Open(false, "Athena.asset");
            UnitState athena = CardAudit.Play(board, "GR17", PlayMode.Offense, 0);
            Assert.That(athena.HalveAllDamage, Is.True);
            foe = CardAudit.Unit(board, "FOE", false, 0, 6, slot: 1);
            athena.Shield = true;
            Assert.That(Applied(board, athena, 1, DamageType.Fire, foe.Id), Is.EqualTo(0));
            Assert.That(athena.Shield, Is.True);
            Assert.That(athena.Power, Is.EqualTo(3));
            Assert.That(Applied(board, athena, 5, DamageType.Lightning, foe.Id), Is.EqualTo(0));
            Assert.That(athena.Shield, Is.False);
            Assert.That(athena.Power, Is.EqualTo(3));
        }

        [Test]
        public void ZeusDefenseChoosesTheLaneAndOffenseHitsTheHighestEnemy()
        {
            BoardState board = CardAudit.Open(true, "Zeus.asset");
            UnitState low = CardAudit.Unit(board, "LOW", false, 0, 4, slot: 1);
            UnitState high = CardAudit.Unit(board, "HIGH", false, 1, 6, slot: 1);
            CardAudit.Play(board, "GR15", PlayMode.Offense, 0);
            Assert.That(board.Phase, Is.EqualTo(BattlePhase.PrimaryTarget));
            Assert.That(board.CanTarget(low), Is.False);
            Assert.That(board.CanTarget(high), Is.True);
            CardAudit.Hit(board, high, 5);

            board = CardAudit.Open(true, "Zeus.asset");
            UnitState zeus = CardAudit.Play(board, "GR15", PlayMode.Support, 0);
            Assert.That(board.Phase, Is.EqualTo(BattlePhase.LaneChoice));
            Assert.That(board.FinishAbility(), Is.False);
            Assert.That(board.ChooseLane(1), Is.True);
            UnitState covered = CardAudit.Unit(board, "COVERED", false, 1, 5, slot: 0);
            UnitState open = CardAudit.Unit(board, "OPEN", false, 0, 5, slot: 1);
            UnitState arrival = CardAudit.Unit(board, "ARRIVAL", true, 1, 5, slot: 2);
            board.BindUnits();
            arrival.Silence(board.Round + 5);
            Assert.That(Applied(board, covered, 5, DamageType.Lightning, zeus.Id), Is.EqualTo(0));
            Assert.That(Applied(board, arrival, 5, DamageType.Lightning, zeus.Id), Is.EqualTo(0));
            Assert.That(Applied(board, open, 5, DamageType.Lightning, zeus.Id), Is.EqualTo(5));
            Assert.That(Applied(board, zeus, 5, DamageType.Lightning, open.Id), Is.EqualTo(0));
            zeus.Silence(board.Round + 5);
            Assert.That(Applied(board, zeus, 5, DamageType.Lightning, open.Id), Is.EqualTo(5));

            board = CardAudit.Open(true, "Zeus.asset");
            CardAudit.Play(board, "GR15", PlayMode.Support, 0);
            board.ChooseLane(1);
            UnitState stayed = CardAudit.Unit(board, "STAYED", false, 1, 5, slot: 0);
            stayed.Board = board;
            CardAudit.NextRound(board);
            Assert.That(Applied(board, stayed, 5, DamageType.Lightning), Is.EqualTo(0));
            CardAudit.NextRound(board);
            Assert.That(Applied(board, stayed, 5, DamageType.Lightning), Is.EqualTo(5));
        }

        [Test]
        public void ApolloBurnHitsBothSidesUntilFireImmunityOrAegis()
        {
            BoardState board = CardAudit.Open(true, "Apollo.asset");
            UnitState apollo = CardAudit.Play(board, "GR19", PlayMode.Offense, 0);
            Assert.That(apollo.FireImmune, Is.True);
            Assert.That(board.Phase, Is.EqualTo(BattlePhase.LaneChoice));
            Assert.That(board.FinishAbility(), Is.False);
            UnitState ally = CardAudit.Unit(board, "ALLY", true, 0, 5, slot: 2);
            UnitState enemy = CardAudit.Unit(board, "ENEMY", false, 0, 5, slot: 1);
            UnitState immune = CardAudit.Unit(board, "IMMUNE", false, 0, 5, slot: 2);
            immune.FireImmune = true;
            UnitState aegis = CardAudit.Unit(board, "AEGIS", false, 0, 5, slot: 3);
            aegis.HalveAllDamage = true;
            aegis.Shield = true;
            UnitState hide = CardAudit.Unit(board, "HIDE", false, 0, 5, slot: 4);
            hide.HalvePhysicalDamage = true;
            UnitState shielded = CardAudit.Unit(board, "SHIELD", false, 0, 5, slot: 5);
            shielded.Shield = true;
            UnitState other = CardAudit.Unit(board, "OTHER", false, 1, 5, slot: 0);
            UnitState guard = CardAudit.Unit(board, "GUARD", true, 0, 6, classTag: "Hero", slot: 3);
            guard.InterceptArmed = true;
            Assert.That(board.ChooseLane(0), Is.True);
            CardAudit.NextRound(board);
            Assert.That(ally.Power, Is.EqualTo(4));
            Assert.That(enemy.Power, Is.EqualTo(4));
            Assert.That(immune.Power, Is.EqualTo(5));
            Assert.That(apollo.Power, Is.EqualTo(3));
            Assert.That(aegis.Power, Is.EqualTo(5));
            Assert.That(aegis.Shield, Is.True);
            Assert.That(hide.Power, Is.EqualTo(4));
            Assert.That(shielded.Power, Is.EqualTo(5));
            Assert.That(shielded.Shield, Is.False);
            Assert.That(other.Power, Is.EqualTo(5));
            Assert.That(guard.Power, Is.EqualTo(5));
            Assert.That(guard.InterceptArmed, Is.True);
            Assert.That(board.Duels, Is.Empty);
        }

        [Test]
        public void FloodHitsOnlyTheEnemyRowAndRespectsWaterProtection()
        {
            BoardState board = CardAudit.Open(true, "Poseidon.asset", "AegeanSailor.asset");
            UnitState poseidon = CardAudit.Play(board, "GR16", PlayMode.Offense, 0);
            Assert.That(poseidon.WaterImmune, Is.True);
            UnitState immune = CardAudit.Unit(board, "IMMUNE", false, 0, 5, slot: 1);
            immune.WaterImmune = true;
            UnitState resisted = CardAudit.Unit(board, "RESIST", false, 0, 5, slot: 2);
            resisted.WaterResistance = 1;
            UnitState wet = CardAudit.Unit(board, "WET", false, 0, 5, slot: 3);
            UnitState ally = CardAudit.Unit(board, "ALLY", true, 0, 5, slot: 2);
            UnitState aegis = CardAudit.Unit(board, "AEGIS", false, 0, 5, slot: 4);
            aegis.HalveAllDamage = true;
            CardAudit.NextRound(board);
            Assert.That(immune.Power, Is.EqualTo(5));
            Assert.That(resisted.Power, Is.EqualTo(5));
            Assert.That(wet.Power, Is.EqualTo(4));
            Assert.That(ally.Power, Is.EqualTo(5));
            Assert.That(poseidon.Power, Is.EqualTo(4));
            Assert.That(aegis.Power, Is.EqualTo(5));

            UnitState sailor = CardAudit.Play(board, "GR07", PlayMode.Support, 1);
            UnitState friend = CardAudit.Unit(board, "FRIEND", true, 1, 5, slot: 2);
            UnitState bare = CardAudit.Unit(board, "BARE", true, 1, 5, slot: 3);
            CardAudit.Aim(board, friend);
            CardAudit.Finish(board);
            Assert.That(board.CreateFlood(1, false, sailor.Id), Is.True);
            CardAudit.NextRound(board);
            Assert.That(friend.Power, Is.EqualTo(5));
            Assert.That(bare.Power, Is.EqualTo(4));
            Assert.That(sailor.Power, Is.EqualTo(3));
        }
    }
}
