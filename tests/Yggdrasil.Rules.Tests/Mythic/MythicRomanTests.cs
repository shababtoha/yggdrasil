using System.Linq;
using NUnit.Framework;
using Yggdrasil.Rules.Mythic;

namespace Yggdrasil.Rules.Tests.Mythic
{
    [TestFixture]
    public class MythicRomanTests
    {
        [Test]
        public void LegionaryFormationRallyAndPilumStrikeWithBoost()
        {
            var a = new Arena();
            a.Ally("RO02"); a.Ally("RO06");
            MythicUnit e = a.Enemy("GR12");
            MythicUnit leg = a.O("RO01");
            Assert.That(leg.Power, Is.EqualTo(3), "Formation 1 caps at 1.");
            a.Pick(e);
            Assert.That(e.Power, Is.EqualTo(2), "Strike 1 + Boost 1.");
            a.M.SetRallyForTest(0, true);
            MythicUnit leg2 = a.O("RO01");
            Assert.That(leg2.Power, Is.EqualTo(4), "Rally: Formation 2.");
            a.Pick(e);
            Assert.That(e.OnBoard, Is.False, "Strike 1 + 2.");
        }

        [Test]
        public void LegionaryStrikeNoLongerNeedsANamedPartner()
        {
            var a = new Arena();
            MythicUnit e = a.Enemy("GR12");
            a.O("RO01"); a.Pick(e);
            Assert.That(e.Power, Is.EqualTo(3), "A lone Legionary still Strikes 1.");
        }

        [Test]
        public void TestudoArmorsAndAnchorsARoman()
        {
            var a = new Arena();
            MythicUnit greek = a.Ally("GR01"), roman = a.Ally("RO02");
            a.D("RO01");
            Assert.That(a.Offers(greek), Is.False);
            a.Pick(roman);
            Assert.That(roman.Armor == 1 && roman.IsAnchored, Is.True);
        }

        [Test]
        public void VelitesStrikesThenMayFallBackAndScreens()
        {
            var a = new Arena();
            MythicUnit e = a.Enemy("GR02");
            MythicUnit v = a.O("RO02"); a.Pick(e);
            Assert.That(e.Power, Is.EqualTo(1));
            Assert.That(a.Pending.Kind, Is.EqualTo(ChoiceKind.YesNo));
            a.Yes();
            Assert.That(v.Lane, Is.EqualTo(1));
            MythicUnit v2 = a.O("RO02"); a.Pick(e); a.No();
            Assert.That(v2.Lane, Is.EqualTo(0));
            MythicUnit hero = a.Ally("RO10");
            a.D("RO02");
            Assert.That(a.Offers(hero), Is.False, "Screen protects a Roman Human.");
            a.Pick(v2);
            Assert.That(v2.Ward, Is.True);
        }

        [Test]
        public void ScorpioCrewBoltsEitherLaneWithFormationTwo()
        {
            var a = new Arena();
            a.Ally("RO02"); a.Ally("RO06"); a.Ally("RO07");
            MythicUnit far = a.Enemy("GR12", 1);
            MythicUnit s = a.O("RO03");
            Assert.That(s.Power, Is.EqualTo(4));
            Assert.That(a.Offers(far), Is.True);
            a.Pick(far);
            Assert.That(far.OnBoard, Is.False, "Strike 2 + 2.");
            MythicUnit r = a.Ally("RO01");
            a.D("RO03"); a.Pick(r);
            Assert.That(r.Armor == 1 && r.IsAnchored, Is.True);
        }

        [Test]
        public void CapsariusSendsAWoundedRomanBackAndDressesWounds()
        {
            var a = new Arena();
            MythicUnit fresh = a.Ally("RO01"), hurt = a.Ally("RO10");
            hurt.Damage = 1;
            MythicUnit e = a.Enemy("GR12");
            a.O("RO04");
            Assert.That(a.Offers(fresh), Is.False);
            a.Pick(hurt); a.Pick(e);
            Assert.That(e.Power, Is.EqualTo(3));
            a.M.SilenceUnit(hurt, null, "t");
            a.D("RO04"); a.Pick(hurt);
            Assert.That(hurt.IsSilenced, Is.False);
            Assert.That(hurt.Power, Is.EqualTo(4));
        }

        [Test]
        public void AquiliferCommandsRaisesTheEagleAndItsLossHurts()
        {
            var a = new Arena();
            MythicUnit r1 = a.Ally("RO01"), r2 = a.Ally("RO10"), far = a.Ally("RO02", 1);
            MythicUnit e = a.Enemy("GR12");
            MythicUnit aq = a.O("RO05");
            Assert.That(a.Offers(aq), Is.False);
            a.Pick(r2); a.Pick(e);
            Assert.That(e.Power, Is.EqualTo(3));
            Assert.That(a.LastResult.Events.First(x => x.Kind == MythicEventKind.Damaged).SourceUnitId, Is.EqualTo(r2.Id));
            a.D("RO05"); a.Pick(r1, r2);
            Assert.That(r1.Power, Is.EqualTo(3));
            a.M.DealDamage(null, 1, aq, 9, DamageKind.Physical, DamageFlags.None, "t");
            Assert.That(r1.Power, Is.EqualTo(2), "Lost Eagle.");
            Assert.That(far.Power, Is.EqualTo(2), "Only Romans in its lane.");
        }

        [Test]
        public void AugurReadsTheBirds()
        {
            var a = new Arena();
            MythicUnit r = a.Ally("RO01");
            a.O("RO06"); a.Pick(r);
            Assert.That(r.Power, Is.EqualTo(3));
            var top = a.M.Seats[0].Deck.Take(3).Select(c => c.InstanceId).ToList();
            a.D("RO06");
            Assert.That(a.Pending.Kind, Is.EqualTo(ChoiceKind.DeckCard));
            Assert.That(a.Options, Is.EquivalentTo(top));
            a.PickIds(top[2]);
            a.PickIds(top[0]);
            Assert.That(a.M.Seats[0].Deck.Take(3).Select(c => c.InstanceId), Is.EqualTo(new[] { top[2], top[0], top[1] }));
        }

        [Test]
        public void VestalAttendantCommandsArcaneAndPardons()
        {
            var a = new Arena();
            MythicUnit r = a.Ally("RO01"), hop = a.Enemy("GR01");
            a.O("RO07"); a.Pick(r); a.Pick(hop);
            Assert.That(hop.Power, Is.EqualTo(2), "Arcane goes through Armor.");
            a.M.SilenceUnit(r, null, "t");
            MythicUnit god = a.Ally("RO17");
            a.D("RO07");
            Assert.That(a.Offers(god), Is.False);
            a.Pick(r);
            Assert.That(!r.IsSilenced && r.Ward, Is.True);
        }

        [Test]
        public void NumaGivesTheAncileAndPaxNumaeStopsAllDamageThisRound()
        {
            var a = new Arena();
            MythicUnit r = a.Ally("RO01");
            a.O("RO08"); a.Pick(r);
            Assert.That(r.Ward && r.Power == 3, Is.True);
            MythicUnit e = a.Enemy("NO01"), mine = a.Ally("RO02");
            a.D("RO08");
            a.O("NO01", 0, seat: 1);
            Assert.That(a.Pending, Is.Null, "No damage from this lane.");
            Assert.That(a.Has(MythicEventKind.CannotDealDamage), Is.True);
            a.O("RO02");
            Assert.That(a.Pending == null || a.Pending.Kind == ChoiceKind.YesNo, Is.True);
            if (a.Pending != null) a.No();
            Assert.That(e.Power, Is.EqualTo(2));
            MythicUnit archer = a.Ally("GR03", 1);
            a.O("GR03", 1);
            Assert.That(a.Offers(e), Is.True, "Peace stops units in the lane, not shots from the other lane.");
            a.Pick(e);
            a.NextRound();
            a.O("NO01", 0, seat: 1);
            Assert.That(a.Pending, Is.Not.Null, "Peace lasted this round only.");
            Assert.That(mine.OnBoard && archer.OnBoard, Is.True);
        }

        [Test]
        public void AeneasCarriesAnchisesAndShieldOfVulcan()
        {
            var a = new Arena();
            MythicUnit r = a.Ally("RO01", 1);
            MythicUnit ae = a.O("RO09");
            a.Pick(r);
            Assert.That(r.Lane, Is.EqualTo(0));
            Assert.That(r.Power, Is.EqualTo(3));
            Assert.That(ae.Power, Is.EqualTo(4), "Formation counts Romans already there when Aeneas entered.");
            MythicUnit ae2 = a.D("RO09");
            Assert.That(ae2.Armor, Is.EqualTo(2));
            Assert.That(ae2.Power, Is.EqualTo(5));
            a.Pick(r);
            Assert.That(r.Ward, Is.True);
        }

        [Test]
        public void RomulusFoundsTheCityAndWallsOfRome()
        {
            var a = new Arena();
            a.Ally("RO01"); a.Ally("RO02"); a.Ally("RO06");
            MythicUnit e = a.Enemy("NO16"); e.Boost = 1;
            MythicUnit rom = a.O("RO10");
            Assert.That(rom.Power, Is.EqualTo(6));
            a.Pick(e);
            Assert.That(e.Power, Is.EqualTo(2), "Strike 2 + 2.");
            MythicUnit x = a.Ally("RO01"), y = a.Ally("RO02");
            a.D("RO10"); a.Pick(x, y);
            Assert.That(x.Armor == 1 && y.IsAnchored, Is.True);
        }

        [Test]
        public void RemusLeapsTheWallAndBoostsWithRomulus()
        {
            var a = new Arena();
            MythicUnit e = a.Enemy("NO09");
            MythicUnit rem = a.O("RO11"); a.Pick(e); a.Yes();
            Assert.That(e.Power, Is.EqualTo(2));
            Assert.That(rem.Lane, Is.EqualTo(1));
            MythicUnit solo = a.D("RO11", 1);
            Assert.That(solo.Power, Is.EqualTo(4));
            MythicUnit rom = a.Ally("RO10");
            MythicUnit twin = a.D("RO11");
            Assert.That(rom.Power, Is.EqualTo(5));
            Assert.That(twin.Power, Is.EqualTo(4));
        }

        [Test]
        public void HoratiusHoldsTheBridgeThroughNextRound()
        {
            var a = new Arena();
            MythicUnit e = a.Enemy("GR12");
            MythicUnit hor = a.O("RO12"); a.Pick(e);
            Assert.That(e.Power, Is.EqualTo(3));
            Assert.That(hor.IsAnchored, Is.True);
            Assert.That(hor.Armor, Is.EqualTo(1));
            MythicUnit friend = a.Ally("RO01");
            MythicUnit h2 = a.D("RO12");
            a.O("GR01", 0, seat: 1);
            Assert.That(a.Options, Has.Count.EqualTo(1));
            Assert.That(a.Options[0] == h2.Id, Is.True);
            a.Pick(h2);
            a.NextRound();
            a.O("GR01", 0, seat: 1);
            Assert.That(a.Options, Is.EqualTo(new[] { h2.Id }), "Still holding next round.");
            a.Pick(h2);
            a.NextRound();
            a.O("GR01", 0, seat: 1);
            Assert.That(a.Offers(friend), Is.True);
            a.Pick(friend);
        }

        [Test]
        public void MuciusBurnsHisHandAndDreadSilences()
        {
            var a = new Arena();
            MythicUnit hop = a.Enemy("GR01");
            MythicUnit mu = a.O("RO13"); a.Pick(hop);
            Assert.That(mu.Power, Is.EqualTo(2));
            Assert.That(hop.Power, Is.EqualTo(1), "Strike 2 Arcane ignores Armor.");
            MythicUnit god = a.Enemy("GR17");
            a.D("RO13");
            Assert.That(a.Offers(god), Is.False);
            a.Pick(hop);
            Assert.That(hop.IsSilenced, Is.True);
        }

        [Test]
        public void CamillaStrikesThroughArmorAndIsSwiftAsTheWind()
        {
            var a = new Arena();
            MythicUnit hop = a.Enemy("GR01");
            MythicUnit cam = a.O("RO14"); a.Pick(hop); a.Yes();
            Assert.That(hop.Power, Is.EqualTo(2));
            Assert.That(cam.Lane, Is.EqualTo(1));
            MythicUnit r = a.Ally("RO01");
            MythicUnit c2 = a.D("RO14");
            Assert.That(c2.Ward, Is.True);
            Assert.That(a.Pending.Min, Is.EqualTo(0));
            a.Pick(r);
            Assert.That(r.Lane, Is.EqualTo(1));
        }

        [Test]
        public void JupiterStrikesEitherLaneAndBoostsUpToTwoRomans()
        {
            var a = new Arena();
            MythicUnit x = a.Ally("RO01"), y = a.Ally("RO02"), z = a.Ally("RO06"), far = a.Enemy("NO09", 1);
            MythicUnit jup = a.O("RO15"); a.Pick(far);
            Assert.That(far.Power, Is.EqualTo(1), "Strike 3 Lightning.");
            Assert.That(a.Pending.Max, Is.EqualTo(2), "Up to two.");
            Assert.That(a.Pending.Min, Is.EqualTo(0));
            Assert.That(a.Offers(jup), Is.False, "Other Romans only.");
            int zBefore = z.Power;
            a.Pick(x, y);
            Assert.That(x.Power, Is.EqualTo(3));
            Assert.That(y.Power, Is.EqualTo(3));
            Assert.That(z.Power, Is.EqualTo(zBefore));
            Assert.That(jup.Power, Is.EqualTo(4));
            a.D("RO15"); a.Pick(x, y);
            Assert.That(x.Ward && y.Ward, Is.True);
        }

        [Test]
        public void MarsCallsToWarAndGradivusAddsOneToRomans()
        {
            var a = new Arena();
            MythicUnit r = a.Ally("RO01");
            r.Boost = 5;
            MythicUnit e = a.Enemy("NO16"); e.Boost = 1;
            Assert.That(a.M.StrikeBonus(r), Is.EqualTo(2));
            MythicCard card = MythicCatalog.Get("RO17");
            Assert.That((card.Cost, card.Power), Is.EqualTo((5, 5)));
            MythicUnit other = a.Ally("RO02");
            MythicUnit mars = a.O("RO17");
            Assert.That(a.Pending.Max, Is.EqualTo(2), "Call to War Boosts two other Romans.");
            a.Pick(r, other);
            Assert.That(r.Boost, Is.EqualTo(6));
            Assert.That(other.Boost, Is.EqualTo(1));
            Assert.That(a.M.StrikeBonus(r), Is.EqualTo(2), "Father of Rome is gone: the cap stays 2.");
            a.D("RO17");
            Assert.That(a.Pending.Max, Is.EqualTo(1), "Gradivus arms one Roman.");
            a.Pick(r);
            Assert.That(r.Armor, Is.EqualTo(1));
            Assert.That(mars.Armor + other.Armor, Is.EqualTo(0));
            a.Pick(e);
            Assert.That(e.Power, Is.EqualTo(2), "Strike 1 + 2, +1 from Mars's Gradivus passive.");
            Assert.That(a.Pending, Is.Null, "Only one Roman strikes.");
            Assert.That(a.All(MythicEventKind.PatronPassive).Any(x => x.CardId == "RO17" && x.Status == "Unit"), Is.True);
        }

        [Test]
        public void MinervaRevealsSilencesAndCrafts()
        {
            var a = new Arena();
            MythicUnit god = a.Enemy("GR15");
            a.O("RO18");
            Assert.That(a.M.Seats[0].KnownOpponentCards.Count, Is.EqualTo(a.M.Seats[1].Hand.Count));
            Assert.That(a.Offers(god), Is.True, "Strategy can Silence a God.");
            a.Pick(god);
            Assert.That(god.IsSilenced, Is.True);
            Assert.That(god.Power, Is.EqualTo(2), "Owl of Minerva deals 3 Arcane (25 Dec 2026).");
            MythicUnit r = a.Ally("RO01"); a.M.SilenceUnit(r, null, "t");
            int boost = r.Boost;
            a.D("RO18"); a.Pick(r, a.Last);
            Assert.That(!r.IsSilenced && r.Armor == 1 && r.Boost == boost + 1, Is.True, "Craftwork also Boosts 1.");
        }

        [Test]
        public void NeptuneStormsUpToThreeAndFairWindsMovesTwo()
        {
            var a = new Arena();
            MythicUnit x = a.Enemy("NO01"), y = a.Enemy("NO02"), z = a.Enemy("NO04"), w = a.Enemy("NO06");
            a.O("RO16");
            Assert.That(a.Pending.Max, Is.EqualTo(3));
            a.Pick(x, y, z);
            Assert.That(x.Power == 1 && y.Power == 1 && !z.OnBoard && w.Power == 2, Is.True);
            MythicUnit poseidon = a.Enemy("GR16");
            a.O("RO16"); a.Pick(poseidon);
            Assert.That(poseidon.Power, Is.EqualTo(4), "Water Immunity.");
            MythicUnit r1 = a.Ally("RO01"), r2 = a.Ally("RO02");
            a.D("RO16"); a.Pick(r1, r2); a.Pick(r2);
            Assert.That(r1.Lane == 1 && r2.Lane == 1 && r2.Ward && !r1.Ward, Is.True);
        }

        [Test]
        public void JanusOpensAndClosesTheGates()
        {
            var a = new Arena();
            a.Ally("RO19", 1);
            MythicUnit leg = a.O("RO01");
            Assert.That(leg.Power, Is.EqualTo(2), "Janus no longer counts for Formation in the other lane.");

            // 25 Dec 2026: Gates of War Open commands two other Romans here; Gates Closed Wards and Boosts two, no move.
            var b = new Arena();
            MythicUnit r1 = b.Ally("RO01"), r2 = b.Ally("RO02"), far = b.Ally("RO03", 1), e = b.Enemy("NO15");
            MythicUnit j = b.O("RO19");
            Assert.That(b.Pending.Max, Is.EqualTo(2));
            Assert.That(b.Offers(j) || b.Offers(far), Is.False, "Other Romans here only.");
            b.Pick(r1, r2);
            b.Pick(e);
            int first = e.Damage;
            Assert.That(first, Is.GreaterThan(0));
            b.Pick(e);
            Assert.That(e.Damage, Is.GreaterThan(first), "Both Romans strike.");
            int boost1 = r1.Boost, boost2 = r2.Boost;
            b.D("RO19");
            Assert.That(b.Pending.Max, Is.EqualTo(2));
            b.Pick(r1, r2);
            Assert.That(r1.Ward && r2.Ward && r1.Boost == boost1 + 1 && r2.Boost == boost2 + 1, Is.True);
            Assert.That(r1.Lane == 0 && r2.Lane == 0, Is.True, "Gates Closed no longer moves anyone.");
            Assert.That(j.OnBoard, Is.True);
        }

        [Test]
        public void VestaCommandsTwiceAndKeepsTheHearth()
        {
            var a = new Arena();
            MythicUnit x = a.Ally("RO01"), y = a.Ally("RO10"), e = a.Enemy("NO16");
            e.Boost = 1;
            MythicUnit v = a.O("RO20");
            Assert.That(a.Offers(v), Is.False);
            Assert.That(a.Pending.Max, Is.EqualTo(2));
            a.Pick(x, y); a.Pick(e); a.Pick(e);
            Assert.That(e.Power, Is.EqualTo(4));
            x.Damage = 2; y.Damage = 2;
            a.D("RO20"); a.Pick(x, y, v);
            Assert.That(x.Power, Is.EqualTo(2));
            Assert.That(y.Power, Is.EqualTo(4));
            a.Pick(y);
            Assert.That(y.Ward, Is.True);
        }
    }
}
