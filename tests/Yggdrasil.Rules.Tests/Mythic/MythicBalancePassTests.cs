using System.Linq;
using NUnit.Framework;
using Yggdrasil.Rules.Mythic;

namespace Yggdrasil.Rules.Tests.Mythic
{
    /// <summary>Card balance pass of 18 Dec 2026 (v0.3 design doc, section 3 "Rule calls").</summary>
    [TestFixture]
    public class MythicBalancePassTests
    {
        [Test]
        public void BloodiedHitsTheWeakestEnemyHereAtRoundEndOnlyWhenWounded()
        {
            var a = new Arena();
            MythicUnit hurt = a.Ally("NO07"); hurt.Damage = 1;
            MythicUnit whole = a.Ally("NO10", 1);
            MythicUnit skald = a.Enemy("NO04"), theseus = a.Enemy("GR12");
            MythicUnit far = a.Enemy("NO09", 1);
            a.NextRound();
            Assert.That(skald.OnBoard, Is.False, "Wounded Berserker finishes the weakest enemy here.");
            Assert.That(theseus.Power, Is.EqualTo(4));
            Assert.That(far.Power, Is.EqualTo(4), "Unwounded Sigmund stays quiet.");
            Assert.That(a.M.Events.Any(e => e.Kind == MythicEventKind.AbilityUsed && e.Ability == "Bloodied" && e.SourceUnitId == hurt.Id), Is.True);
            Assert.That(whole.Card.Passives.HasFlag(Passive.Bloodied), Is.False, "Balance pass 2: Sigmund lost Bloodied.");
        }

        [Test]
        public void BloodiedBeforeScoringAndSilenceStopsIt()
        {
            var a = new Arena();
            MythicUnit hurt = a.Ally("NO07"); hurt.Damage = 1;
            MythicUnit e = a.Enemy("NO04");
            a.M.SilenceUnit(hurt, null, "t");
            a.NextRound();
            Assert.That(e.OnBoard, Is.True);
        }

        [Test]
        public void RepeatingPassiveDamageIsAtMostOnePerUnitPerRound()
        {
            var a = new Arena();
            MythicUnit b1 = a.Ally("NO07"); b1.Damage = 1;
            MythicUnit b2 = a.Ally("NO07"); b2.Damage = 1;
            MythicUnit e = a.Enemy("GR12");
            a.NextRound();
            Assert.That(e.Power, Is.EqualTo(3), "Two Bloodied units, one hit.");

            var b = new Arena();
            MythicUnit target = b.Enemy("GR12");
            b.M.DealDamage(null, 0, target, 1, DamageKind.Water, DamageFlags.Repeating, "Tidal Wave");
            b.M.DealDamage(null, 0, target, 1, DamageKind.Water, DamageFlags.Repeating, "Tidal Wave");
            Assert.That(target.Power, Is.EqualTo(3));
            b.M.DealDamage(null, 0, target, 1, DamageKind.Physical, DamageFlags.None, "t");
            Assert.That(target.Power, Is.EqualTo(2), "Ordinary damage is not capped.");
        }

        [Test]
        public void HalvingRoundsUp()
        {
            var a = new Arena();
            MythicUnit athena = a.Ally("GR17"), heracles = a.Ally("GR09");
            a.M.DealDamage(null, 1, athena, 1, DamageKind.Lightning, DamageFlags.None, "t");
            Assert.That(athena.Power, Is.EqualTo(4), "Her Aegis passive takes 1 off the first hit here this round.");
            a.M.DealDamage(null, 1, athena, 1, DamageKind.Lightning, DamageFlags.None, "t");
            Assert.That(athena.Power, Is.EqualTo(3), "1 halved stays 1.");
            a.M.DealDamage(null, 1, heracles, 3, DamageKind.Physical, DamageFlags.None, "t");
            Assert.That(heracles.Power, Is.EqualTo(4), "3 halved rounds up to 2.");
        }

        [Test]
        public void LostEagleWeakensWithoutWoundingAndNeverBelowOne()
        {
            var a = new Arena();
            MythicUnit eagle = a.Ally("RO05");
            MythicUnit legionary = a.Ally("RO01"), augur = a.Ally("RO06"), far = a.Ally("RO02", 1);
            int legBefore = legionary.Power;
            a.M.DealDamage(null, 1, eagle, 5, DamageKind.Physical, DamageFlags.IgnoreArmor, "t");
            Assert.That(eagle.OnBoard, Is.False);
            Assert.That(legionary.Power, Is.EqualTo(legBefore - 1));
            Assert.That(legionary.Wounded, Is.False, "Weaken is not damage.");
            Assert.That(legionary.Weakened, Is.EqualTo(1));
            Assert.That(augur.Power, Is.EqualTo(1), "Never below 1.");
            Assert.That(augur.OnBoard, Is.True);
            Assert.That(far.Weakened, Is.EqualTo(0), "Only Romans here.");
            a.M.Heal(legionary, null, 5, "t");
            Assert.That(legionary.Power, Is.EqualTo(legBefore - 1), "Max Power is lower too.");
        }

        [Test]
        public void MarsCallsOneAndRaiderStrikesForOne()
        {
            var a = new Arena();
            a.Ally("RO01"); a.Ally("RO02"); a.Ally("RO06");
            a.O("RO17");
            Assert.That(a.M.Pending.Max, Is.EqualTo(1), "Balance 25 Dec 2026: Call to War Boosts one Roman.");
            Assert.That(a.M.Pending.Min, Is.EqualTo(1));

            var b = new Arena();
            MythicUnit e = b.Enemy("GR12");
            b.O("NO01", 0, seat: 0); b.Pick(e);
            Assert.That(e.Power, Is.EqualTo(3));
        }

        [Test]
        public void PaxNumaeStopsDamageToAndByUnitsInTheLaneIncludingRangedShots()
        {
            var a = new Arena();
            MythicUnit mine = a.Ally("RO01");
            MythicUnit archer = a.Enemy("GR03", 1);
            MythicUnit near = a.Enemy("NO04");
            a.D("RO08");
            a.M.DealDamage(archer, 1, mine, 2, DamageKind.Physical, DamageFlags.Ranged, "t");
            Assert.That(mine.Wounded, Is.False, "A Ranged shot from the other lane can't land.");
            a.M.DealDamage(null, 1, mine, 2, DamageKind.Lightning, DamageFlags.None, "t");
            Assert.That(mine.Wounded, Is.False);
            MythicUnit other = a.Enemy("NO09", 1);
            a.M.DealDamage(mine, 0, other, 1, DamageKind.Physical, DamageFlags.Ranged, "t");
            Assert.That(other.Wounded, Is.False, "Units in the lane can't deal damage either.");
            Assert.That(near.OnBoard, Is.True);
            a.NextRound();
            a.M.DealDamage(null, 1, mine, 1, DamageKind.Lightning, DamageFlags.None, "t");
            Assert.That(mine.Wounded, Is.True, "This round only.");
        }

        [Test]
        public void CatchUpEnergyGoesToTheLoserOfThePreviousRound()
        {
            var a = new Arena();
            a.Ally("GR01", 0); a.Ally("GR01", 1);
            a.NextRound();
            Assert.That(a.M.Seats[0].Energy, Is.EqualTo(7), "5 + 2 saved.");
            Assert.That(a.M.Seats[1].Energy, Is.EqualTo(8), "5 + 2 saved + 1 catch-up, past 7.");
            Assert.That(a.M.Events.Last(e => e.Kind == MythicEventKind.EnergyGained && e.Seat == 1).Text, Does.Contain("catch-up"));

            var b = new Arena();
            b.NextRound();
            Assert.That(b.M.Seats[0].Energy, Is.EqualTo(7), "A tie gives no catch-up.");
            Assert.That(b.M.Seats[1].Energy, Is.EqualTo(7));
        }

        [Test]
        public void TwoBloodiedUnitsSpreadTheirHitsAcrossTwoEnemies()
        {
            var a = new Arena();
            MythicUnit b1 = a.Ally("NO07"); b1.Damage = 1;
            MythicUnit b2 = a.Ally("NO07"); b2.Damage = 1;
            MythicUnit weak = a.Enemy("GR12"), strong = a.Enemy("GR09");
            a.NextRound();
            Assert.That(weak.Damage, Is.EqualTo(1), "First Bloodied hit takes the weakest.");
            Assert.That(strong.Damage, Is.EqualTo(1), "The second skips it (already hit) and takes the next; Lion Hide rounds 1 up to 1.");
        }

        [Test]
        public void BloodiedHitsNothingInAPaxLane()
        {
            var a = new Arena();
            MythicUnit b1 = a.Ally("NO07"); b1.Damage = 1;
            MythicUnit e = a.Enemy("GR12");
            a.D("RO08", 0, seat: 1);
            Assert.That(a.M.BloodiedTarget(b1), Is.Null);
            a.NextRound();
            Assert.That(e.Wounded, Is.False);
        }

        [Test]
        public void AutomaticTargetingSkipsUnitsUnderPax()
        {
            var a = new Arena();
            MythicUnit big = a.Enemy("NO09", 0), small = a.Enemy("NO04", 1);
            a.D("RO08", 0, seat: 1);
            a.O("GR15", 1);
            Assert.That(big.Wounded, Is.False, "Pax protects the biggest enemy.");
            Assert.That(small.OnBoard, Is.False, "Zeus hits the highest unprotected enemy instead.");

            var b = new Arena();
            MythicUnit only = b.Enemy("NO09", 0);
            b.D("RO08", 0, seat: 1);
            b.O("GR15", 1);
            Assert.That(only.Wounded, Is.False);
            Assert.That(b.Has(MythicEventKind.NoTarget), Is.True, "No valid target, no hit.");
        }

        [Test]
        public void RagnarokBonusSurvivesABlockedHit()
        {
            var a = new Arena();
            MythicUnit thor = a.Ally("NO16");
            thor.RagnarokPrimed = true;
            MythicUnit warded = a.Enemy("GR12"); warded.Ward = true;
            a.M.DealDamage(thor, 0, warded, 2, DamageKind.Physical, DamageFlags.None, "t");
            Assert.That(thor.RagnarokPrimed, Is.True, "Ward blocked it: the +1 is kept.");
            MythicUnit other = a.Enemy("GR09");
            a.M.DealDamage(thor, 0, other, 2, DamageKind.Lightning, DamageFlags.None, "t");
            Assert.That(thor.RagnarokPrimed, Is.False);
            Assert.That(other.Damage, Is.EqualTo(3), "2 + 1 Ragnarok; the Lion Hide halves only Physical.");
        }

        [Test]
        public void ABlockedRepeatingHitDoesNotUseUpTheRoundsHit()
        {
            var a = new Arena();
            MythicUnit t = a.Enemy("GR12"); t.Ward = true;
            a.M.DealDamage(null, 0, t, 1, DamageKind.Physical, DamageFlags.Repeating, "Bloodied");
            Assert.That(t.Ward, Is.False);
            Assert.That(t.Damage, Is.EqualTo(0));
            a.M.DealDamage(null, 0, t, 1, DamageKind.Physical, DamageFlags.Repeating, "Bloodied");
            Assert.That(t.Damage, Is.EqualTo(1), "Ward took the first; the round's one repeating hit is still there.");
            a.M.DealDamage(null, 0, t, 1, DamageKind.Physical, DamageFlags.Repeating, "Bloodied");
            Assert.That(t.Damage, Is.EqualTo(1));
        }

        [Test]
        public void DamagedEventKeepsTheUncappedHit()
        {
            var a = new Arena();
            MythicUnit skald = a.Enemy("NO04");
            MythicUnit sig = a.Enemy("NO10");
            a.M.DealDamage(null, 0, skald, 4, DamageKind.Physical, DamageFlags.None, "t");
            MythicEvent hit = a.All(MythicEventKind.Damaged).Last();
            Assert.That(hit.Incoming, Is.EqualTo(4));
            Assert.That(hit.Amount, Is.EqualTo(1), "Only 1 Power to lose.");
            StringAssert.Contains("took 4", hit.Text);
            a.M.DealDamage(null, 0, sig, 9, DamageKind.Physical, DamageFlags.None, "t");
            hit = a.All(MythicEventKind.Damaged).Last();
            Assert.That(hit.Incoming, Is.EqualTo(9));
            Assert.That(hit.Amount, Is.EqualTo(3), "Unbroken leaves him at 1.");
            MythicUnit hop = a.Enemy("GR01");
            a.M.DealDamage(null, 0, hop, 2, DamageKind.Physical, DamageFlags.None, "t");
            Assert.That(a.All(MythicEventKind.Damaged).Last().Incoming, Is.EqualTo(1), "After Armor 1.");
        }

        [Test]
        public void BalancePassTwoAbilities()
        {
            var a = new Arena();
            MythicUnit hop = a.Enemy("GR01"); hop.Ward = true;
            a.O("GR06"); a.Pick(hop);
            Assert.That(hop.Ward, Is.False);
            Assert.That(hop.Armor, Is.EqualTo(0));
            Assert.That(hop.Power, Is.EqualTo(2), "Rite of Unbinding strips, then deals 1.");

            var b = new Arena();
            MythicUnit x = b.Enemy("NO09"), y = b.Enemy("NO05"), stuck = b.Enemy("NO02");
            b.M.GiveAnchor(stuck, null, false, "t");
            b.O("GR17");
            Assert.That(b.Offers(stuck), Is.False);
            b.Pick(x, y);
            Assert.That(x.Lane == 1 && y.Lane == 1, Is.True);
            Assert.That(x.Damage, Is.EqualTo(1), "Outmaneuver deals 1 to each enemy moved.");
            Assert.That(y.Damage, Is.EqualTo(1));

            var c = new Arena();
            MythicUnit peltasted = c.Ally("GR01");
            c.D("GR02"); c.Pick(peltasted);
            Assert.That(peltasted.Power, Is.EqualTo(4), "Peltast still Boosts 1; only the Sailor changed.");
        }

        [Test]
        public void UnbrokenAbsorbingAWholeHitKeepsRagnarokAndTheRepeatingHit()
        {
            var a = new Arena();
            MythicUnit thor = a.Ally("NO16"); thor.RagnarokPrimed = true;
            MythicUnit sig = a.Enemy("NO10"); sig.Damage = 3;
            a.M.DealDamage(thor, 0, sig, 2, DamageKind.Physical, DamageFlags.Repeating, "t");
            Assert.That(sig.OnBoard && sig.Power == 1 && sig.UnbrokenSpent, Is.True);
            Assert.That(thor.RagnarokPrimed, Is.True);
            Assert.That(sig.RepeatingHitRound, Is.Not.EqualTo(a.M.Round));
            Assert.That(a.All(MythicEventKind.Damaged).Any(e => e.TargetUnitId == sig.Id), Is.False);
        }
    }
}
