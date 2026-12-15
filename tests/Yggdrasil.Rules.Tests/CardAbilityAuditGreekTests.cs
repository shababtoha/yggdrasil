#nullable disable
using NUnit.Framework;
using Yggdrasil.Rules;

namespace Yggdrasil.Rules.Tests
{
    [TestFixture]
    [NonParallelizable]
    public class CardAbilityAuditGreekTests
    {
        [Test]
        public void GR01_Hoplite_ThrustOrHoldTheLine()
        {
            BoardState board = CardAudit.Open(false, "Hoplite.asset");
            UnitState enemy = CardAudit.Unit(board, "FOE", false, 0, 6, faction: "NORSE");
            UnitState hoplite = CardAudit.Play(board, "GR01", PlayMode.Offense, 0);
            CardAudit.Hit(board, enemy, 1);
            Assert.That(enemy.Power, Is.EqualTo(5));
            Assert.That(hoplite.Power, Is.EqualTo(3));

            board = CardAudit.Open(true, "Hoplite.asset");
            UnitState ally = CardAudit.Unit(board, "ALLY", true, 0, 4, faction: "GREEK", slot: 1);
            CardAudit.Play(board, "GR01", PlayMode.Support, 0);
            CardAudit.Aim(board, ally);
            Assert.That(ally.Armor, Is.EqualTo(1));
            Assert.That(ally.Anchor, Is.False);
            CardAudit.Finish(board);
            CardAudit.NextRound(board);
            Assert.That(ally.Armor, Is.EqualTo(1));
            CardAudit.NextRound(board);
            Assert.That(ally.Armor, Is.EqualTo(0));
        }

        [Test]
        public void GR02_Peltast_JavelinsOrRedeploy()
        {
            BoardState board = CardAudit.Open(false, "Peltast.asset");
            UnitState first = CardAudit.Unit(board, "A", false, 0, 4, faction: "NORSE");
            UnitState second = CardAudit.Unit(board, "B", false, 0, 4, faction: "NORSE", slot: 1);
            UnitState peltast = CardAudit.Play(board, "GR02", PlayMode.Offense, 0);
            Assert.That(peltast.Armor, Is.EqualTo(1));
            CardAudit.Hit(board, first, 1);
            CardAudit.Hit(board, second, 1);
            Assert.That(first.Power, Is.EqualTo(3));
            Assert.That(second.Power, Is.EqualTo(3));

            board = CardAudit.Open(false, "Peltast.asset");
            UnitState ally = CardAudit.Unit(board, "ALLY", true, 0, 3, faction: "GREEK", slot: 1);
            CardAudit.Play(board, "GR02", PlayMode.Support, 0);
            CardAudit.Aim(board, ally);
            Assert.That(ally.Lane, Is.EqualTo(1));
            Assert.That(ally.Power, Is.EqualTo(4));
            Assert.That(ally.MaximumPower, Is.EqualTo(4));
        }

        [Test]
        public void GR03_GreekArcher_AimedShotOrRetreat()
        {
            BoardState board = CardAudit.Open(false, "GreekArcher.asset");
            UnitState enemy = CardAudit.Unit(board, "FOE", false, 0, 5, faction: "NORSE");
            CardAudit.Play(board, "GR03", PlayMode.Offense, 0);
            CardAudit.Hit(board, enemy, 2);
            Assert.That(enemy.Power, Is.EqualTo(3));
            Assert.That(board.Phase, Is.Not.EqualTo(BattlePhase.SelfMoveChoice));

            board = CardAudit.Open(false, "GreekArcher.asset");
            enemy = CardAudit.Unit(board, "FOE", false, 0, 4, faction: "NORSE");
            UnitState archer = CardAudit.Play(board, "GR03", PlayMode.Support, 0);
            Assert.That(board.Phase, Is.Not.EqualTo(BattlePhase.SelfMoveChoice));
            Assert.That(board.Phase, Is.Not.EqualTo(BattlePhase.PrimaryTarget));
            Assert.That(archer.Lane, Is.EqualTo(0));
            Assert.That(enemy.Power, Is.EqualTo(4));
        }

        [Test]
        public void GR04_FieldHealer_BoostOrCleanseThenHeal()
        {
            BoardState board = CardAudit.Open(false, "FieldHealer.asset");
            UnitState ally = CardAudit.Unit(board, "ALLY", true, 0, 2, classTag: "Hero", faction: "GREEK", slot: 1);
            CardAudit.Play(board, "GR04", PlayMode.Offense, 0);
            CardAudit.Aim(board, ally);
            Assert.That(ally.Power, Is.EqualTo(3));
            Assert.That(ally.MaximumPower, Is.EqualTo(3));

            board = CardAudit.Open(false, "FieldHealer.asset");
            ally = CardAudit.Unit(board, "ALLY", true, 0, 1, classTag: "Hero", faction: "GREEK", maximum: 4, slot: 1);
            ally.Silence(1);
            CardAudit.Play(board, "GR04", PlayMode.Support, 0);
            CardAudit.Aim(board, ally);
            Assert.That(ally.IsSilenced, Is.True);
            Assert.That(ally.Power, Is.EqualTo(4));
        }

        [Test]
        public void GR05_GrainFarmer_SupplyOrHealWithoutCleanse()
        {
            BoardState board = CardAudit.Open(false, "GrainFarmer.asset");
            UnitState ally = CardAudit.Unit(board, "ALLY", true, 0, 2, faction: "GREEK", slot: 1);
            UnitState farmer = CardAudit.Play(board, "GR05", PlayMode.Offense, 0);
            CardAudit.Aim(board, ally);
            Assert.That(ally.Power, Is.EqualTo(3));
            Assert.That(ally.MaximumPower, Is.EqualTo(3));
            Assert.That(farmer.Power, Is.EqualTo(1));

            board = CardAudit.Open(false, "GrainFarmer.asset");
            ally = CardAudit.Unit(board, "ALLY", true, 0, 1, faction: "GREEK", maximum: 4, slot: 1);
            ally.Silence(3);
            CardAudit.Play(board, "GR05", PlayMode.Support, 0);
            CardAudit.Aim(board, ally);
            Assert.That(ally.Power, Is.EqualTo(3));
            Assert.That(ally.IsSilenced, Is.True);
        }

        [Test]
        public void GR06_TemplePriest_SilenceThisRoundOrWard()
        {
            BoardState board = CardAudit.Open(true, "TemplePriest.asset");
            UnitState enemy = CardAudit.Unit(board, "FOE", false, 0, 4, classTag: "Hero", faction: "NORSE");
            enemy.Protection.Add(2, true, 4);
            enemy.Ward = true;
            enemy.Shield = true;
            enemy.MaximumPower = enemy.PrintedPower + 2;
            enemy.Power = enemy.MaximumPower;
            CardAudit.Play(board, "GR06", PlayMode.Offense, 0);
            CardAudit.Hit(board, enemy, 0);
            Assert.That(enemy.IsSilenced, Is.False);
            Assert.That(enemy.Armor, Is.EqualTo(0));
            Assert.That(enemy.Ward, Is.False);
            Assert.That(enemy.Shield, Is.False);
            Assert.That(enemy.MaximumPower, Is.EqualTo(enemy.PrintedPower));

            board = CardAudit.Open(false, "TemplePriest.asset");
            UnitState ally = CardAudit.Unit(board, "ALLY", true, 0, 3, classTag: "Hero", faction: "GREEK", slot: 1);
            ally.Silence(2);
            CardAudit.Play(board, "GR06", PlayMode.Support, 0);
            CardAudit.Aim(board, ally);
            Assert.That(ally.IsSilenced, Is.False);
            Assert.That(ally.Ward, Is.False);
        }

        [Test]
        public void GR07_AegeanSailor_FlankOrWaterResistance()
        {
            BoardState board = CardAudit.Open(false, "AegeanSailor.asset");
            UnitState ally = CardAudit.Unit(board, "ALLY", true, 0, 2, classTag: "Hero", faction: "GREEK", slot: 1);
            UnitState sailor = CardAudit.Play(board, "GR07", PlayMode.Offense, 0);
            Assert.That(sailor.EffectiveWaterResistance, Is.EqualTo(1));
            CardAudit.Aim(board, ally);
            Assert.That(ally.Lane, Is.EqualTo(1));
            Assert.That(ally.Power, Is.EqualTo(3));
            sailor.Silence(1);
            Assert.That(sailor.EffectiveWaterResistance, Is.EqualTo(0));

            board = CardAudit.Open(true, "AegeanSailor.asset");
            UnitState first = CardAudit.Unit(board, "A", true, 0, 2, faction: "GREEK", slot: 1);
            UnitState second = CardAudit.Unit(board, "B", true, 0, 2, faction: "GREEK", slot: 2);
            first.WaterResistance = 1;
            CardAudit.Play(board, "GR07", PlayMode.Support, 0);
            CardAudit.Aim(board, first);
            CardAudit.Aim(board, second);
            Assert.That(first.EffectiveWaterResistance, Is.EqualTo(1));
            Assert.That(second.EffectiveWaterResistance, Is.EqualTo(1));
            CardAudit.Finish(board);
            CardAudit.NextRound(board);
            Assert.That(second.EffectiveWaterResistance, Is.EqualTo(1));
            CardAudit.NextRound(board);
            Assert.That(second.EffectiveWaterResistance, Is.EqualTo(0));
        }

        [Test]
        public void GR08_KingAgamemnon_MusterRallyAndGuard()
        {
            BoardState board = CardAudit.Open(true, "KingAgamemnon.asset");
            CardAudit.Unit(board, "A", true, 0, 2, faction: "GREEK", slot: 1);
            CardAudit.Unit(board, "B", true, 0, 2, faction: "GREEK", slot: 2);
            UnitState king = CardAudit.Play(board, "GR08", PlayMode.Offense, 0);
            UnitState left = CardAudit.Unit(board, "C", true, 0, 2, faction: "GREEK", slot: 3);
            UnitState right = CardAudit.Unit(board, "D", true, 0, 2, faction: "GREEK", slot: 4);
            CardAudit.Aim(board, left);
            CardAudit.Aim(board, right);
            Assert.That(left.Power, Is.EqualTo(3));
            Assert.That(right.Power, Is.EqualTo(3));
            CardAudit.Finish(board);
            CardAudit.NextRound(board);
            Assert.That(king.Power, Is.EqualTo(4));
            CardAudit.NextRound(board);
            Assert.That(king.Power, Is.EqualTo(5));
            CardAudit.NextRound(board);
            Assert.That(king.Power, Is.EqualTo(5));

            board = CardAudit.Open(true, "KingAgamemnon.asset");
            UnitState ally = CardAudit.Unit(board, "ALLY", true, 0, 3, faction: "GREEK", slot: 1);
            CardAudit.Play(board, "GR08", PlayMode.Support, 0);
            CardAudit.Aim(board, ally);
            Assert.That(ally.Ward, Is.True);
            Assert.That(ally.Anchor, Is.True);
            CardAudit.Finish(board);
            ally.ApplyDamage(1, DamageType.Physical);
            Assert.That(ally.Ward, Is.False);
            Assert.That(ally.Power, Is.EqualTo(3));
            CardAudit.NextRound(board);
            Assert.That(ally.Anchor, Is.True);
            CardAudit.NextRound(board);
            Assert.That(ally.Anchor, Is.False);
        }

        [Test]
        public void GR09_Heracles_ArmorStrikeAndRecovery()
        {
            BoardState board = CardAudit.Open(false, "Heracles.asset");
            UnitState enemy = CardAudit.Unit(board, "FOE", false, 0, 6, faction: "NORSE");
            UnitState heracles = CardAudit.Play(board, "GR09", PlayMode.Offense, 0);
            Assert.That(heracles.ApplyDamage(1, DamageType.Physical), Is.EqualTo(0));
            Assert.That(heracles.Power, Is.EqualTo(5));
            CardAudit.Hit(board, enemy, 3);
            Assert.That(enemy.Power, Is.EqualTo(3));

            board = CardAudit.Open(true, "Heracles.asset");
            UnitState ally = CardAudit.Unit(board, "ALLY", true, 0, 1, faction: "NORSE", maximum: 4, slot: 1);
            ally.Silence(4);
            CardAudit.Play(board, "GR09", PlayMode.Support, 0);
            CardAudit.Aim(board, ally);
            Assert.That(ally.IsSilenced, Is.True);
            Assert.That(ally.Power, Is.EqualTo(1));
            Assert.That(ally.Protection.Armor, Is.EqualTo(3));
            CardAudit.Finish(board);
            CardAudit.NextRound(board);
            CardAudit.NextRound(board);
            ally.Cleanse();
            Assert.That(ally.Armor, Is.EqualTo(0));
        }

        [Test]
        public void GR10_Achilles_FormationStrikeAndLentArmor()
        {
            BoardState board = CardAudit.Open(false, "Achilles.asset");
            UnitState enemy = CardAudit.Unit(board, "FOE", false, 0, 6, faction: "NORSE");
            UnitState achilles = CardAudit.Play(board, "GR10", PlayMode.Offense, 0);
            Assert.That(achilles.Shield, Is.True);
            Assert.That(achilles.ApplyDamage(1, DamageType.Physical), Is.EqualTo(0));
            Assert.That(achilles.Shield, Is.False);
            CardAudit.Hit(board, enemy, 4);
            Assert.That(enemy.Power, Is.EqualTo(2));

            board = CardAudit.Open(true, "Achilles.asset");
            UnitState ally = CardAudit.Unit(board, "ALLY", true, 0, 4, classTag: "Hero", faction: "GREEK", slot: 1);
            UnitState attacker = CardAudit.Unit(board, "FOE", false, 0, 3, faction: "NORSE");
            achilles = CardAudit.Play(board, "GR10", PlayMode.Support, 0);
            Assert.That(achilles.InterceptArmed, Is.True);
            Assert.That(board.ApplyDamage(ally.Id, 1, DamageType.Physical, out _, out _, sourceId: attacker.Id), Is.True);
            Assert.That(achilles.InterceptArmed, Is.False);
            Assert.That(board.Duels.Count, Is.EqualTo(1));
            Assert.That(attacker.Power, Is.EqualTo(0));
        }

        [Test]
        public void GR11_Perseus_SilenceThroughNextRoundThenWardTheMove()
        {
            BoardState board = CardAudit.Open(true, "Perseus.asset");
            UnitState enemy = CardAudit.Unit(board, "FOE", false, 0, 5, classTag: "Hero", faction: "NORSE");
            CardAudit.Play(board, "GR11", PlayMode.Offense, 0);
            enemy.Shield = true;
            CardAudit.Hit(board, enemy, 4);
            Assert.That(enemy.Power, Is.EqualTo(1));
            Assert.That(enemy.Shield, Is.False);
            Assert.That(enemy.IsSilenced, Is.False);

            board = CardAudit.Open(false, "Perseus.asset");
            UnitState ally = CardAudit.Unit(board, "ALLY", true, 0, 3, classTag: "Hero", faction: "GREEK", slot: 1);
            CardAudit.Play(board, "GR11", PlayMode.Support, 0);
            CardAudit.Aim(board, ally);
            Assert.That(ally.Lane, Is.EqualTo(1));
            Assert.That(ally.Ward, Is.True);
        }

        [Test]
        public void GR12_Theseus_PullAHumanOrMoveThenHeal()
        {
            BoardState board = CardAudit.Open(false, "Theseus.asset");
            UnitState ally = CardAudit.Unit(board, "ALLY", true, 1, 3, faction: "GREEK");
            CardAudit.Play(board, "GR12", PlayMode.Offense, 0);
            CardAudit.Aim(board, ally);
            Assert.That(ally.Lane, Is.EqualTo(0));
            Assert.That(ally.Power, Is.EqualTo(4));
            Assert.That(ally.MaximumPower, Is.EqualTo(4));

            board = CardAudit.Open(false, "Theseus.asset");
            ally = CardAudit.Unit(board, "ALLY", true, 0, 2, classTag: "Hero", faction: "GREEK", maximum: 5, slot: 1);
            CardAudit.Play(board, "GR12", PlayMode.Support, 0);
            CardAudit.Aim(board, ally);
            Assert.That(ally.Lane, Is.EqualTo(1));
            Assert.That(ally.Power, Is.EqualTo(5));
        }

        [Test]
        public void GR13_Odysseus_DisplaceASmallHumanOrSwapThenWard()
        {
            BoardState board = CardAudit.Open(false, "Odysseus.asset");
            UnitState enemy = CardAudit.Unit(board, "FOE", false, 0, 4, faction: "NORSE");
            CardAudit.Play(board, "GR13", PlayMode.Offense, 0);
            CardAudit.Hit(board, enemy, 2);
            Assert.That(enemy.Lane, Is.EqualTo(1));
            Assert.That(enemy.Power, Is.EqualTo(2));

            board = CardAudit.Open(false, "Odysseus.asset");
            UnitState left = CardAudit.Unit(board, "A", true, 0, 3, faction: "GREEK", slot: 1);
            UnitState right = CardAudit.Unit(board, "B", true, 1, 3, classTag: "Hero", faction: "GREEK");
            CardAudit.Play(board, "GR13", PlayMode.Support, 0);
            CardAudit.Aim(board, left);
            CardAudit.Aim(board, right);
            Assert.That(left.Lane, Is.EqualTo(1));
            Assert.That(right.Lane, Is.EqualTo(0));
            CardAudit.Aim(board, left);
            Assert.That(left.Ward, Is.True);
            Assert.That(right.Ward, Is.False);
        }

        [Test]
        public void GR14_Atalanta_PiercingShotThenWardAndMove()
        {
            BoardState board = CardAudit.Open(false, "Atalanta.asset");
            UnitState enemy = CardAudit.Unit(board, "FOE", false, 0, 6, faction: "NORSE");
            enemy.Armor = 4;
            CardAudit.Play(board, "GR14", PlayMode.Offense, 0);
            CardAudit.Hit(board, enemy, 2);
            Assert.That(enemy.Power, Is.EqualTo(4));

            board = CardAudit.Open(false, "Atalanta.asset");
            UnitState atalanta = CardAudit.Play(board, "GR14", PlayMode.Support, 0);
            Assert.That(atalanta.Ward, Is.True);
            CardAudit.Retreat(board, atalanta, 0);
        }

        [Test]
        public void GR15_Zeus_ChainLightningAndWards()
        {
            BoardState board = CardAudit.Open(false, "Zeus.asset");
            UnitState first = CardAudit.Unit(board, "A", false, 0, 4, faction: "NORSE");
            UnitState second = CardAudit.Unit(board, "B", false, 0, 5, faction: "NORSE", slot: 1);
            UnitState otherLane = CardAudit.Unit(board, "C", false, 1, 6, faction: "NORSE");
            UnitState zeus = CardAudit.Play(board, "GR15", PlayMode.Offense, 0);
            Assert.That(zeus.ApplyDamage(4, DamageType.Lightning), Is.EqualTo(0));
            Assert.That(board.ResolveStrike(first.Id, out _, out _), Is.False);
            CardAudit.Hit(board, otherLane, 5);
            Assert.That(otherLane.Power, Is.EqualTo(1));
            Assert.That(first.Power, Is.EqualTo(4));

            board = CardAudit.Open(false, "Zeus.asset");
            UnitState ally = CardAudit.Unit(board, "ALLY", true, 0, 3, faction: "GREEK", slot: 1);
            zeus = CardAudit.Play(board, "GR15", PlayMode.Support, 0);
            Assert.That(board.Phase, Is.EqualTo(BattlePhase.LaneChoice));
            Assert.That(board.ChooseLane(0), Is.True);
            ally.Board = board;
            Assert.That(ally.ApplyDamage(4, DamageType.Lightning), Is.EqualTo(0));
        }

        [Test]
        public void GR16_Poseidon_FloodTheEnemyRowThenWardMovers()
        {
            BoardState board = CardAudit.Open(true, "Poseidon.asset");
            UnitState enemy = CardAudit.Unit(board, "FOE", false, 0, 4, faction: "NORSE");
            UnitState ally = CardAudit.Unit(board, "ALLY", true, 0, 4, faction: "GREEK", slot: 1);
            UnitState poseidon = CardAudit.Play(board, "GR16", PlayMode.Offense, 0);
            Assert.That(poseidon.ApplyDamage(3, DamageType.Water), Is.EqualTo(0));
            Assert.That(board.Floods.Count, Is.EqualTo(1));
            CardAudit.NextRound(board);
            Assert.That(enemy.Power, Is.EqualTo(3));
            Assert.That(ally.Power, Is.EqualTo(4));
            CardAudit.NextRound(board);
            Assert.That(enemy.Power, Is.EqualTo(2));
            CardAudit.NextRound(board);
            Assert.That(board.Floods.Count, Is.EqualTo(0));
            int held = enemy.Power;
            CardAudit.NextRound(board);
            Assert.That(enemy.Power, Is.EqualTo(held));

            board = CardAudit.Open(false, "Poseidon.asset");
            ally = CardAudit.Unit(board, "ALLY", true, 0, 3, classTag: "Hero", faction: "GREEK", slot: 1);
            CardAudit.Play(board, "GR16", PlayMode.Support, 0);
            CardAudit.Aim(board, ally);
            Assert.That(ally.Lane, Is.EqualTo(1));
            Assert.That(ally.Ward, Is.True);
        }

        [Test]
        public void GR17_Athena_StripWardThenDamageOrWardAllies()
        {
            BoardState board = CardAudit.Open(false, "Athena.asset");
            UnitState enemy = CardAudit.Unit(board, "FOE", false, 0, 4, faction: "NORSE");
            CardAudit.Play(board, "GR17", PlayMode.Offense, 0);
            Assert.That(board.ResolveStrike(enemy.Id, out _, out _), Is.True);
            Assert.That(enemy.Lane, Is.EqualTo(1));
            Assert.That(enemy.Power, Is.EqualTo(4));

            board = CardAudit.Open(false, "Athena.asset");
            UnitState athena = CardAudit.Play(board, "GR17", PlayMode.Support, 0);
            Assert.That(athena.ApplyDamage(4, DamageType.Physical), Is.EqualTo(2));
            CardAudit.Aim(board, athena);
            Assert.That(athena.Lane, Is.EqualTo(1));
        }

        [Test]
        public void GR18_Hades_BanishThenArcaneOrLocalRevival()
        {
            BoardState board = CardAudit.Open(false, "Hades.asset");
            UnitState enemy = CardAudit.Unit(board, "LIVE", false, 0, 5, faction: "NORSE");
            UnitState god = CardAudit.Unit(board, "GOD", false, 0, 6, classTag: "God", faction: "NORSE", slot: 1);
            CardAudit.Play(board, "GR18", PlayMode.Offense, 0);
            Assert.That(board.ResolveStrike(enemy.Id, out _, out _), Is.True);
            Assert.That(board.Banished.Contains(enemy), Is.True);
            Assert.That(board.Fallen.Contains(enemy), Is.False);

            board = CardAudit.Open(false, "Hades.asset");
            god = CardAudit.Unit(board, "GOD", false, 0, 6, classTag: "God", faction: "NORSE");
            CardAudit.Play(board, "GR18", PlayMode.Offense, 0);
            Assert.That(board.ResolveStrike(god.Id, out _, out _), Is.True);
            Assert.That(god.Power, Is.EqualTo(1));
            Assert.That(board.Units.Contains(god), Is.True);

            board = CardAudit.Open(false, "Hades.asset");
            UnitState fallen = CardAudit.Grave(board, "ALLY", true, "Human", "GREEK", 4);
            UnitState hades = CardAudit.Play(board, "GR18", PlayMode.Support, 0);
            CardAudit.Revive(board, fallen, hades.Lane, 1, false);
        }

        [Test]
        public void GR19_Apollo_PiercingForecastAndHealingPaean()
        {
            BoardState board = CardAudit.Open(true, "Apollo.asset", "GrainFarmer.asset", "Hoplite.asset");
            CardAudit.Deck(board, "GrainFarmer.asset", "Hoplite.asset");
            UnitState enemy = CardAudit.Unit(board, "FOE", false, 0, 6, faction: "NORSE");
            CardAudit.Play(board, "GR19", PlayMode.Offense, 0);
            Assert.That(board.Phase, Is.EqualTo(BattlePhase.LaneChoice));
            Assert.That(board.ChooseLane(0), Is.True);
            CardAudit.NextRound(board);
            Assert.That(enemy.Power, Is.EqualTo(5));
            Assert.That(board.Burns.Count, Is.EqualTo(1));

            board = CardAudit.Open(false, "Apollo.asset");
            UnitState wounded = CardAudit.Unit(board, "A", true, 0, 1, faction: "GREEK", maximum: 4, slot: 1);
            wounded.Silence(2);
            UnitState second = CardAudit.Unit(board, "B", true, 0, 1, faction: "GREEK", maximum: 3, slot: 2);
            CardAudit.Play(board, "GR19", PlayMode.Support, 0);
            CardAudit.Aim(board, wounded);
            CardAudit.Aim(board, second);
            Assert.That(wounded.Power, Is.EqualTo(1));
            CardAudit.Finish(board);
            Assert.That(wounded.IsSilenced, Is.False);
            Assert.That(wounded.Power, Is.EqualTo(3));
            Assert.That(second.Power, Is.EqualTo(3));
        }

        [Test]
        public void GR20_Artemis_HuntTheWoundedAndSanctuary()
        {
            BoardState board = CardAudit.Open(false, "Artemis.asset");
            UnitState wounded = CardAudit.Unit(board, "FOE", false, 0, 6, faction: "NORSE", maximum: 8);
            CardAudit.Play(board, "GR20", PlayMode.Offense, 0);
            CardAudit.Hit(board, wounded, 0);
            Assert.That(wounded.Power, Is.EqualTo(0));
            Assert.That(board.Fallen.Contains(wounded), Is.True);

            board = CardAudit.Open(false, "Artemis.asset");
            UnitState healthy = CardAudit.Unit(board, "FOE", false, 0, 6, faction: "NORSE");
            CardAudit.Play(board, "GR20", PlayMode.Offense, 0);
            CardAudit.Hit(board, healthy, 3);

            board = CardAudit.Open(false, "Artemis.asset");
            UnitState artemis = CardAudit.Play(board, "GR20", PlayMode.Support, 0);
            Assert.That(board.Units.FindAll(unit => unit.CardId == "GR20H" && unit.HunterMasterId == artemis.Id).Count, Is.EqualTo(2));
            Assert.That(artemis.Ward, Is.False);
        }

        [Test]
        public void EG17_Isis_ReweaveTheLiving()
        {
            BoardState board = CardAudit.Open(false, "Isis.asset");
            UnitState same = CardAudit.Unit(board, "A", false, 0, 6, faction: "NORSE");
            UnitState other = CardAudit.Unit(board, "B", false, 1, 6, faction: "NORSE");
            UnitState isis = CardAudit.Play(board, "EG17", PlayMode.Offense, 0);
            Assert.That(board.ResolveStrike(other.Id, out _, out _), Is.False);
            CardAudit.Hit(board, same, 3);
            Assert.That(same.Power, Is.EqualTo(3));
            Assert.That(isis.Power, Is.EqualTo(8));

            board = CardAudit.Open(false, "Isis.asset");
            UnitState fallen = CardAudit.Grave(board, "ALLY", true, "Hero", "GREEK", 5);
            CardAudit.Play(board, "EG17", PlayMode.Support, 0);
            CardAudit.Revive(board, fallen, 1, 3, true);
            Assert.That(fallen.IsSilenced, Is.False);
        }

        [Test]
        public void NO16_RootThor_SkyboltAndArmor()
        {
            BoardState board = CardAudit.Open(false, "Thor.asset");
            UnitState tall = CardAudit.Unit(board, "A", false, 0, 8, faction: "NORSE");
            UnitState other = CardAudit.Unit(board, "B", false, 1, 8, faction: "NORSE");
            UnitState thor = CardAudit.Play(board, "NO16", PlayMode.Offense, 0);
            Assert.That(thor.ApplyDamage(3, DamageType.Lightning), Is.EqualTo(1));
            Assert.That(board.ResolveStrike(other.Id, out _, out _), Is.False);
            CardAudit.Hit(board, tall, 6);

            board = CardAudit.Open(false, "Thor.asset");
            UnitState ally = CardAudit.Unit(board, "ALLY", true, 0, 3, faction: "NORSE", slot: 1);
            thor = CardAudit.Play(board, "NO16", PlayMode.Support, 0);
            Assert.That(board.ApplySupport(thor.Id), Is.False);
            CardAudit.Aim(board, ally);
            Assert.That(ally.Armor, Is.EqualTo(1));
            ally.EndRound(1);
            Assert.That(ally.Armor, Is.EqualTo(1));
            ally.EndRound(2);
            Assert.That(ally.Armor, Is.EqualTo(0));
        }

        [Test]
        public void RO15_RootJupiter_SkyboltAndWard()
        {
            BoardState board = CardAudit.Open(false, "Jupiter.asset");
            UnitState same = CardAudit.Unit(board, "A", false, 0, 7, faction: "NORSE");
            UnitState other = CardAudit.Unit(board, "B", false, 1, 7, faction: "NORSE");
            UnitState jupiter = CardAudit.Play(board, "RO15", PlayMode.Offense, 0);
            Assert.That(jupiter.ApplyDamage(3, DamageType.Lightning), Is.EqualTo(1));
            Assert.That(board.ResolveStrike(other.Id, out _, out _), Is.False);
            CardAudit.Hit(board, same, 3);

            board = CardAudit.Open(false, "Jupiter.asset");
            UnitState ally = CardAudit.Unit(board, "ALLY", true, 0, 3, faction: "ROMAN", slot: 1);
            jupiter = CardAudit.Play(board, "RO15", PlayMode.Support, 0);
            Assert.That(board.ApplySupport(jupiter.Id), Is.False);
            CardAudit.Aim(board, ally);
            Assert.That(ally.Ward, Is.True);
        }
    }
}
