using System.Linq;
using NUnit.Framework;
using Yggdrasil.Rules.Mythic;

namespace Yggdrasil.Rules.Tests.Mythic
{
    [TestFixture]
    public class MythicGreekTests
    {
        [Test]
        public void HoplitePassiveArmorSpearThrustAndShieldWallWithRally()
        {
            var a = new Arena();
            MythicUnit e = a.Enemy("NO02");
            MythicUnit hop = a.O("GR01");
            a.Pick(e);
            Assert.That(e.Power, Is.EqualTo(1));
            Assert.That(hop.Armor, Is.EqualTo(1));
            a.Enemy("NO06").Damage = 0;
            a.O("NO01", 0, seat: 1);
            a.Pick(hop);
            Assert.That(hop.Power, Is.EqualTo(3), "Armor 1 stops the Raider's 1.");

            MythicUnit farmer = a.Ally("GR05");
            a.D("GR01");
            a.Pick(farmer);
            Assert.That(farmer.Armor, Is.EqualTo(1));
            a.M.SetRallyForTest(0, true);
            MythicUnit f2 = a.Ally("GR05");
            a.D("GR01");
            a.Pick(f2);
            Assert.That(f2.Armor, Is.EqualTo(2), "Rally: Armor 2.");
            Assert.That(a.Has(MythicEventKind.Rally), Is.True);
            Assert.That(a.Offers(e), Is.False);
        }

        [Test]
        public void ShieldWallArmorLastsThroughNextRound()
        {
            var a = new Arena();
            MythicUnit f = a.Ally("GR05");
            a.D("GR01"); a.Pick(f);
            Assert.That(f.Armor, Is.EqualTo(1));
            a.NextRound();
            Assert.That(f.Armor, Is.EqualTo(1));
            a.NextRound();
            Assert.That(f.Armor, Is.EqualTo(0));
        }

        [Test]
        public void PeltastHitsTwoDifferentEnemiesAndSkirmishMovesAHuman()
        {
            var a = new Arena();
            MythicUnit e1 = a.Enemy("NO02"), e2 = a.Enemy("NO04"), far = a.Enemy("NO02", 1);
            a.O("GR02");
            Assert.That(a.Pending.Max, Is.EqualTo(2));
            Assert.That(a.Offers(far), Is.False);
            a.Pick(e1, e2);
            Assert.That(e1.Power, Is.EqualTo(1));
            Assert.That(e2.OnBoard, Is.False);

            MythicUnit hop = a.Ally("GR01"), hero = a.Ally("GR10");
            a.D("GR02");
            Assert.That(a.Offers(hero), Is.False, "Skirmish moves Humans.");
            a.Pick(hop);
            Assert.That(hop.Lane, Is.EqualTo(1));
            Assert.That(hop.Power, Is.EqualTo(4));
        }

        [Test]
        public void CretanArcherShootsEitherLaneAndCoveringVolleyGivesWard()
        {
            var a = new Arena();
            MythicUnit far = a.Enemy("NO01", 1);
            a.O("GR03");
            Assert.That(a.Offers(far), Is.True);
            a.Pick(far);
            Assert.That(far.OnBoard, Is.False, "2 damage defeats a 2-Power Raider.");
            MythicUnit ally = a.Ally("GR05");
            a.D("GR03"); a.Pick(ally);
            Assert.That(ally.Ward, Is.True);
        }

        [Test]
        public void AsclepiadHealerBoostsAnotherMortalAndCleansesWithHeal()
        {
            var a = new Arena();
            MythicUnit god = a.Ally("GR17"), hop = a.Ally("GR01");
            MythicUnit healer = a.O("GR04");
            Assert.That(a.Offers(god), Is.False);
            Assert.That(a.Offers(healer), Is.False);
            a.Pick(hop);
            Assert.That(hop.Power, Is.EqualTo(4));
            hop.Damage = 3; a.M.SilenceUnit(hop, null, "test");
            a.D("GR04"); a.Pick(hop);
            Assert.That(hop.IsSilenced, Is.False);
            Assert.That(hop.Power, Is.EqualTo(4));
        }

        [Test]
        public void DemetersFarmerHarvestAndBread()
        {
            var a = new Arena();
            MythicUnit hero = a.Ally("GR10"), hop = a.Ally("GR01");
            a.O("GR05");
            Assert.That(a.Offers(hero), Is.False);
            a.Pick(hop);
            Assert.That(hop.Power, Is.EqualTo(5), "Harvest Boosts 2.");
            hop.Damage = 3;
            a.D("GR05"); a.Pick(hop);
            Assert.That(hop.Power, Is.EqualTo(4));
        }

        [Test]
        public void TemplePriestStripsWardAndArmorAndPurifies()
        {
            var a = new Arena();
            MythicUnit hop = a.Enemy("GR01"); hop.Ward = true;
            a.M.GiveArmor(hop, null, 1, "test");
            MythicUnit god = a.Enemy("NO16");
            a.O("GR06");
            Assert.That(a.Offers(god), Is.False, "Mortals only.");
            a.Pick(hop);
            Assert.That(hop.Ward, Is.False);
            Assert.That(hop.Armor, Is.EqualTo(0));
            MythicUnit ally = a.Ally("GR05"); a.M.SilenceUnit(ally, null, "t");
            a.D("GR06"); a.Pick(ally);
            Assert.That(ally.IsSilenced, Is.False);
            MythicUnit e = a.Enemy("NO02");
            a.M.Cleanse(hop, null, "t");
            Assert.That(hop.Armor, Is.EqualTo(1), "Cleanse restores stripped printed Armor.");
            Assert.That(e.OnBoard, Is.True);
        }

        [Test]
        public void AegeanSailorIslandHopAndKnowTheSea()
        {
            var a = new Arena();
            MythicUnit hop = a.Ally("GR01");
            a.O("GR07"); a.Pick(hop);
            Assert.That(hop.Lane, Is.EqualTo(1));
            Assert.That(hop.Power, Is.EqualTo(4), "Island Hop Boosts 1.");
            MythicUnit f = a.Ally("GR05"); f.Damage = 1;
            MythicUnit sailor = a.D("GR07");
            a.Pick(f, sailor);
            Assert.That(f.WaterResistance, Is.EqualTo(2));
            Assert.That(f.Power, Is.EqualTo(2));
            a.M.DealDamage(null, 1, f, 2, DamageKind.Water, DamageFlags.None, "test");
            Assert.That(f.Power, Is.EqualTo(2), "Water Resistance 2 absorbs 2 Water.");
        }

        [Test]
        public void AgamemnonLeadsGreekHumansGuardsAndMustersAtRoundEnd()
        {
            var a = new Arena();
            MythicUnit h1 = a.Ally("GR01"), h2 = a.Ally("GR02"), roman = a.Ally("RO01");
            MythicUnit aga = a.O("GR08");
            Assert.That(a.Offers(roman), Is.False);
            a.Pick(h1, h2);
            Assert.That(h1.Power, Is.EqualTo(4));
            Assert.That(h2.Power, Is.EqualTo(3));
            a.NextRound();
            Assert.That(aga.Power, Is.EqualTo(5), "Mustered Host.");
            a.NextRound(); a.NextRound();
            Assert.That(aga.Power, Is.EqualTo(6), "Max 2.");
            a.D("GR08"); a.Pick(h1);
            Assert.That(h1.Ward && h1.IsAnchored, Is.True);
        }

        [Test]
        public void AchillesTakesOnlyRangedDamageAndWrathDealsFour()
        {
            var a = new Arena();
            MythicUnit e = a.Enemy("NO09");
            MythicUnit ach = a.O("GR10"); a.Pick(e);
            Assert.That(e.OnBoard, Is.False);
            a.O("NO01", 0, seat: 1);
            Assert.That(a.Offers(ach), Is.True);
            a.Pick(ach);
            Assert.That(ach.Power, Is.EqualTo(4), "Melee can't hurt Achilles.");
            a.O("NO03", 0, seat: 1); a.Pick(ach);
            Assert.That(ach.Power, Is.EqualTo(2), "Ranged 1 + Paris's Arrow 1.");
            Assert.That(a.All(MythicEventKind.MythMoment).Any(x => x.Ability == "Paris's Arrow"), Is.True);
            a.M.SilenceUnit(ach, null, "t");
            a.M.DealDamage(null, 1, ach, 1, DamageKind.Physical, DamageFlags.None, "t");
            Assert.That(ach.Power, Is.EqualTo(1), "Silence turns the heel passive off.");
        }

        [Test]
        public void AchillesPatroclusWardsAndBoostsAnotherHero()
        {
            var a = new Arena();
            MythicUnit hero = a.Ally("GR12"), human = a.Ally("GR01");
            a.D("GR10");
            Assert.That(a.Offers(human), Is.False);
            a.Pick(hero);
            Assert.That(hero.Ward, Is.True);
            Assert.That(hero.Power, Is.EqualTo(5));
        }

        [Test]
        public void HeraclesLabourDealsSixToGodsAndBigUnitsAndHalvesPhysical()
        {
            var a = new Arena();
            MythicUnit small = a.Enemy("NO02"), god = a.Enemy("NO19");
            MythicUnit her = a.O("GR09"); a.Pick(god);
            Assert.That(god.OnBoard, Is.False);
            Assert.That(god.OnBoard, Is.False, "6 to a God.");
            MythicUnit big = a.Enemy("GR09");
            a.O("GR09"); a.Pick(small);
            Assert.That(small.OnBoard, Is.False);
            a.O("NO07", 0, seat: 1); a.Pick(her);
            Assert.That(her.Power, Is.EqualTo(4), "Bloodied Berserker 4 halved to 2.");
            a.M.DealDamage(null, 1, her, 2, DamageKind.Lightning, DamageFlags.None, "t");
            Assert.That(her.Power, Is.EqualTo(2), "Lightning is not halved.");
            Assert.That(big.OnBoard, Is.True);
        }

        [Test]
        public void HeraclesHoldsUpTheSkyForEveryAllyHere()
        {
            var a = new Arena();
            MythicUnit x = a.Ally("GR05"), y = a.Ally("GR02"), far = a.Ally("GR02", 1);
            MythicUnit h = a.D("GR09");
            Assert.That(x.Armor, Is.EqualTo(1));
            Assert.That(y.Armor, Is.EqualTo(1));
            Assert.That(h.Armor, Is.EqualTo(1));
            Assert.That(far.Armor, Is.EqualTo(0));
        }

        [Test]
        public void PerseusPetrifiesThenHitsAndMirrorShieldWards()
        {
            var a = new Arena();
            MythicUnit god = a.Enemy("NO20"), e = a.Enemy("NO05");
            a.O("GR11");
            Assert.That(a.Offers(god), Is.False);
            a.Pick(e);
            Assert.That(e.IsPetrified && e.IsSilenced, Is.True);
            Assert.That(e.Power, Is.EqualTo(1), "Silence removes Water Resistance; 2 Physical lands.");
            a.M.Boost(e, null, 2, "t");
            a.M.Heal(e, null, 2, "t");
            Assert.That(e.Power, Is.EqualTo(1), "Petrified can't gain Power.");
            MythicUnit ally = a.Ally("GR05");
            a.D("GR11"); a.Pick(ally);
            Assert.That(ally.Ward, Is.True);
        }

        [Test]
        public void TheseusSlaysTheHighestAndArianeBringsAnAllyBack()
        {
            var a = new Arena();
            MythicUnit low = a.Enemy("NO02"), high = a.Enemy("NO16");
            high.Boost = 1; // Thor at 6 Power, so Slayer of the Minotaur applies
            MythicUnit th = a.O("GR12");
            Assert.That(a.Pending, Is.Null, "Single highest is automatic.");
            Assert.That(high.Power, Is.EqualTo(3), "Thor 6 takes 3 physical; Lightning Resistance does not apply.");
            Assert.That(th.Power, Is.EqualTo(5), "Slayer of the Minotaur.");
            Assert.That(low.Power, Is.EqualTo(2));
            MythicUnit far = a.Ally("GR01", 1); far.Damage = 2;
            a.D("GR12"); a.Pick(far);
            Assert.That(far.Lane, Is.EqualTo(0));
            Assert.That(far.Power, Is.EqualTo(3));
        }

        [Test]
        public void TheseusAsksWhenEnemiesTieForHighest()
        {
            var a = new Arena();
            MythicUnit x = a.Enemy("NO01"), y = a.Enemy("NO01");
            a.O("GR12");
            Assert.That(a.Options, Is.EquivalentTo(new[] { x.Id, y.Id }));
            a.Pick(y);
            Assert.That(y.OnBoard, Is.False);
            Assert.That(x.Power, Is.EqualTo(2));
        }

        [Test]
        public void OdysseusTrojanHorseAndNobody()
        {
            var a = new Arena();
            MythicUnit e = a.Enemy("NO09");
            MythicUnit od = a.O("GR13"); a.Pick(e);
            Assert.That(e.Lane, Is.EqualTo(1));
            Assert.That(e.Power, Is.EqualTo(1), "Trojan Horse deals 3.");
            MythicUnit anchored = a.Enemy("NO02"); a.M.GiveAnchor(anchored, null, false, "t");
            a.O("GR13"); a.Pick(anchored);
            Assert.That(anchored.Lane, Is.EqualTo(0), "Anchor stops the move; the hit still lands.");
            Assert.That(anchored.OnBoard, Is.False);

            MythicUnit x = a.Ally("GR01", 0), y = a.Ally("GR02", 1);
            MythicUnit od2 = a.D("GR13");
            a.Pick(x); a.Pick(y);
            Assert.That(x.Lane, Is.EqualTo(1));
            Assert.That(y.Lane, Is.EqualTo(0));
            Assert.That(od2.IsUntargetable, Is.True);
            a.O("NO01", 0, seat: 1);
            Assert.That(a.Offers(od2), Is.False);
            Assert.That(od.OnBoard, Is.True);
        }

        [Test]
        public void AtalantaIgnoresArmorEitherLaneAndRunsWithWard()
        {
            var a = new Arena();
            MythicUnit hop = a.Enemy("GR01", 1);
            a.O("GR14"); a.Pick(hop);
            Assert.That(hop.Power, Is.EqualTo(1));
            MythicUnit at = a.D("GR14");
            Assert.That(at.Lane, Is.EqualTo(1));
            Assert.That(at.Ward, Is.True);
        }

        [Test]
        public void ZeusThunderboltFindsTheHighestInEitherLaneAndOathKeeperWards()
        {
            var a = new Arena();
            MythicUnit small = a.Enemy("NO02", 0), big = a.Enemy("NO18", 1);
            a.O("GR15");
            Assert.That(big.OnBoard, Is.False);
            Assert.That(small.Power, Is.EqualTo(2));
            MythicUnit thor = a.Enemy("NO16", 1);
            a.O("GR15");
            Assert.That(thor.Power, Is.EqualTo(1), "Lightning Resistance 1: 5 becomes 4.");
            MythicUnit x = a.Ally("GR05"), y = a.Ally("GR01");
            MythicUnit z = a.D("GR15");
            Assert.That(a.Offers(z), Is.False);
            a.Pick(x, y);
            Assert.That(x.Ward && y.Ward, Is.True);
            a.M.DealDamage(null, 1, z, 3, DamageKind.Lightning, DamageFlags.None, "t");
            Assert.That(z.Power, Is.EqualTo(5), "Lightning Immunity.");
        }

        [Test]
        public void PoseidonFloodsTheEnemySideForTwoRoundsAndCalmSeasMovesWithWard()
        {
            var a = new Arena();
            MythicUnit e = a.Enemy("NO15"), mine = a.Ally("GR01");
            a.O("GR16");
            Assert.That(e.Power, Is.EqualTo(4), "Tidal Wave deals 1 Water to every enemy here now.");
            Assert.That(mine.Power, Is.EqualTo(3));
            a.NextRound();
            Assert.That(e.Power, Is.EqualTo(3));
            Assert.That(mine.Power, Is.EqualTo(3), "Only the enemy side floods.");
            a.NextRound();
            Assert.That(e.Power, Is.EqualTo(1), "Flood, and Poseidon's Earthshaker at the start of round 3.");
            a.NextRound();
            Assert.That(e.Power, Is.EqualTo(1), "Two rounds only.");

            var b = new Arena();
            MythicUnit x = b.Ally("GR01"), y = b.Ally("GR02");
            b.D("GR16");
            Assert.That(b.Pending.Min, Is.EqualTo(0));
            b.Pick(x, y);
            Assert.That(x.Lane == 1 && y.Lane == 1 && x.Ward && y.Ward, Is.True);
        }

        [Test]
        public void HadesClaimsMortalsBanishesTheDeadAndRevivesWithOrpheus()
        {
            var a = new Arena();
            MythicUnit god = a.Enemy("NO19"), hero = a.Enemy("NO09");
            MythicUnit hades = a.O("GR18");
            Assert.That(a.Offers(god), Is.False);
            a.Pick(hero);
            Assert.That(a.M.Seats[1].Banished, Contains.Item(hero));
            MythicUnit raider = a.Enemy("NO01");
            a.M.DealDamage(null, 0, raider, 5, DamageKind.Physical, DamageFlags.None, "t");
            Assert.That(a.M.Seats[1].Banished, Contains.Item(raider), "Lord of the Dead banishes everything that dies.");
            MythicUnit warded = a.Enemy("NO10"); warded.Ward = true;
            a.O("GR18"); a.Pick(warded);
            Assert.That(warded.OnBoard && !warded.Ward, Is.True, "Ward blocks the Destroy.");

            var b = new Arena();
            MythicUnit dead = b.Ally("GR10");
            b.M.Defeat(dead, 1, "t", false);
            b.D("GR18");
            Assert.That(b.Pending.Kind, Is.EqualTo(ChoiceKind.FallenUnit));
            b.PickIds(dead.Id);
            MythicUnit back = b.M.Units.First(u => u.CardId == "GR10");
            Assert.That(back.Power, Is.EqualTo(4));
            Assert.That(back.Ward, Is.True, "Orpheus Looks Back.");
            Assert.That(hades.OnBoard, Is.True);
        }

        [Test]
        public void AthenaMovesUpToTwoEnemiesAndOwlsCounselArmorsAndAnchors()
        {
            var a = new Arena();
            MythicUnit x = a.Enemy("NO01"), y = a.Enemy("NO02"), z = a.Enemy("NO04");
            MythicUnit at = a.O("GR17");
            Assert.That(a.Pending.Max, Is.EqualTo(2));
            a.Pick(x, y);
            Assert.That(x.Lane == 1 && y.Lane == 1 && z.Lane == 0, Is.True, "Only the two chosen move.");
            a.M.DealDamage(null, 1, at, 4, DamageKind.Arcane, DamageFlags.None, "t");
            Assert.That(at.Power, Is.EqualTo(3), "Aegis halves all damage.");
            MythicUnit p = a.Ally("GR05");
            a.D("GR17"); a.Pick(p, at);
            Assert.That(p.Armor == 1 && p.IsAnchored, Is.True);
        }

        [Test]
        public void ApolloPlagueHitsNowAndNextRoundAndPaeanCleansesTwoAnywhere()
        {
            var a = new Arena();
            MythicUnit x = a.Enemy("NO05"), y = a.Enemy("NO04"), hop = a.Enemy("GR01"), ach = a.Enemy("GR10");
            a.O("GR19");
            Assert.That(x.Power, Is.EqualTo(2));
            Assert.That(y.OnBoard, Is.False);
            Assert.That(hop.Power, Is.EqualTo(3), "Armor 1 cancels it.");
            Assert.That(ach.Power, Is.EqualTo(2), "Ranged arrows reach Achilles (+1 Paris).");
            a.NextRound();
            Assert.That(x.Power, Is.EqualTo(1));
            a.NextRound();
            Assert.That(x.Power, Is.EqualTo(1));
            MythicUnit p = a.Ally("GR05", 1); p.Damage = 1; a.M.SilenceUnit(p, null, "t");
            MythicUnit q = a.Ally("GR01", 0); q.Damage = 3;
            a.D("GR19"); a.Pick(p, q);
            Assert.That(p.IsSilenced, Is.False);
            Assert.That(p.Power + q.Power, Is.EqualTo(5));
        }

        [Test]
        public void ArtemisDestroysWoundedMortalsAndSummonsExactlyTwoHunters()
        {
            var a = new Arena();
            MythicUnit wounded = a.Enemy("NO09", 1); wounded.Damage = 1;
            MythicUnit fresh = a.Enemy("NO10", 0);
            MythicUnit woundedGod = a.Enemy("NO15", 0); woundedGod.Damage = 1; woundedGod.Boost = 2;
            a.O("GR20"); a.Pick(wounded);
            Assert.That(wounded.OnBoard, Is.False);
            Assert.That(a.All(MythicEventKind.Destroyed).Count(), Is.EqualTo(1));
            a.O("GR20"); a.Pick(fresh);
            Assert.That(fresh.Power, Is.EqualTo(1));
            a.O("GR20"); a.Pick(woundedGod);
            Assert.That(woundedGod.Power, Is.EqualTo(1), "Gods are not Destroyed; they take 3, +2 from the Huntress passive.");

            // Sanctuary bug fix: two Hunters whatever the neighbours.
            var b = new Arena();
            b.Ally("GR01"); b.Ally("GR01");
            MythicUnit art = b.D("GR20");
            var hunters = b.M.Units.Where(u => u.CardId == MythicCatalog.HunterTokenId).ToList();
            Assert.That(hunters.Count, Is.EqualTo(2));
            Assert.That(hunters.All(h => h.Lane == art.Lane && h.Power == 2 && h.Card.Ranged), Is.True);
            // Hunters don't copy damage: Artemis's next shot hits once.
            MythicUnit e = b.Enemy("NO08");
            b.O("GR20"); b.Pick(e);
            Assert.That(b.LastResult.Events.Count(x => x.Kind == MythicEventKind.Damaged), Is.EqualTo(1));
            // Full lane: as many Hunters as fit.
            var c = new Arena();
            for (int i = 0; i < 8; i++) c.Ally("GR05");
            c.D("GR20");
            Assert.That(c.M.Units.Count(u => u.CardId == MythicCatalog.HunterTokenId), Is.EqualTo(1));
            Assert.That(c.M.UnitsIn(0, 0).Count, Is.EqualTo(10));
        }
    }
}
