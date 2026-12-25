using System.Linq;
using NUnit.Framework;
using Yggdrasil.Rules.Mythic;

namespace Yggdrasil.Rules.Tests.Mythic
{
    [TestFixture]
    public class MythicNorseTests
    {
        [Test]
        public void RaiderRaidsOnAKillAndCarriesOffTheWounded()
        {
            var a = new Arena();
            MythicUnit skald = a.Enemy("NO04"), big = a.Enemy("NO09");
            MythicUnit r = a.O("NO01"); a.Pick(skald);
            Assert.That(skald.OnBoard, Is.False);
            Assert.That(r.Power, Is.EqualTo(4), "Raid: Boost 2.");
            MythicUnit r2 = a.O("NO01"); a.Pick(big);
            Assert.That(r2.Power, Is.EqualTo(2), "No kill, no Raid.");
            MythicUnit hop = a.Enemy("GR01");
            MythicUnit r3 = a.O("NO01"); a.Pick(hop);
            Assert.That(hop.Power, Is.EqualTo(3), "Armor 1 stops the 1.");
            MythicUnit hurt = a.Ally("NO09"); hurt.Damage = 3;
            MythicUnit whole = a.Ally("NO10");
            a.D("NO01");
            Assert.That(a.Offers(whole), Is.False);
            a.Pick(hurt);
            Assert.That(hurt.Lane, Is.EqualTo(1));
            Assert.That(hurt.Power, Is.EqualTo(3));
            Assert.That(r3.OnBoard, Is.True);
        }

        [Test]
        public void ShieldbearerStandsAgainstTheMightyAndShieldWalls()
        {
            var a = new Arena();
            MythicUnit s = a.O("NO02");
            Assert.That(s.Power, Is.EqualTo(2), "No Hero or God opposite.");
            a.Enemy("GR10", 1);
            MythicUnit s2 = a.O("NO02");
            Assert.That(s2.Power, Is.EqualTo(2), "The Hero must be in this lane.");
            a.Enemy("GR10", 0);
            MythicUnit s3 = a.O("NO02");
            Assert.That(s3.Power, Is.EqualTo(4));
            a.D("NO02");
            Assert.That(a.Offers(a.Last), Is.False);
            a.Pick(s);
            Assert.That(s.Ward && s.IsAnchored, Is.True);
        }

        [Test]
        public void HunterFinishesWoundedQuarryInEitherLaneAndSnares()
        {
            var a = new Arena();
            MythicUnit far = a.Enemy("GR12", 1), hurt = a.Enemy("GR10", 1);
            hurt.Damage = 1;
            a.O("NO03"); a.Pick(far);
            Assert.That(far.Power, Is.EqualTo(3));
            a.O("NO03"); a.Pick(far);
            Assert.That(far.Power, Is.EqualTo(0).Or.EqualTo(0));
            Assert.That(far.OnBoard, Is.False, "3 to a wounded unit.");
            MythicUnit e = a.Enemy("GR02");
            a.D("NO03"); a.Pick(e);
            Assert.That(e.IsAnchored, Is.True);
            Assert.That(e.Power, Is.EqualTo(1));
            a.D("GR02", 0, seat: 1);
            Assert.That(a.Pending == null || !a.Offers(e), Is.True, "An Anchored unit can't be moved.");
        }

        [Test]
        public void SkaldSagaLastDeedAndKenning()
        {
            var a = new Arena();
            MythicUnit hero = a.Ally("NO09"), human = a.Ally("NO01");
            MythicUnit skald = a.O("NO04");
            Assert.That(a.Offers(human), Is.False);
            a.Pick(hero);
            Assert.That(hero.Power, Is.EqualTo(6));
            Assert.That(skald.LastDeedArmed, Is.True);
            a.O("GR01", 0, seat: 1); a.Pick(skald);
            Assert.That(skald.OnBoard, Is.False);
            Assert.That(a.Pending, Is.Not.Null, "Last Deed asks its owner.");
            Assert.That(a.Pending.Seat, Is.EqualTo(0));
            a.Pick(hero);
            Assert.That(hero.Power, Is.EqualTo(7));
            MythicUnit d = a.D("NO04");
            Assert.That(d.LastDeedArmed, Is.False, "Defense doesn't arm Last Deed.");
            a.Pick(hero);
            Assert.That(hero.Ward, Is.True);
        }

        [Test]
        public void SilencedOrSelfInflictedDeathsDontTriggerLastDeed()
        {
            var a = new Arena();
            MythicUnit hero = a.Ally("NO09");
            MythicUnit skald = a.Ally("NO04", 0, PlayStance.Offense);
            a.M.SilenceUnit(skald, null, "t");
            a.O("GR01", 0, seat: 1); a.Pick(skald);
            Assert.That(a.Pending, Is.Null);
            MythicUnit b = a.Ally("NO07", 0, PlayStance.Offense);
            b.Damage = 3;
            a.M.PayPower(b, 1, "t");
            Assert.That(a.M.Pending, Is.Null);
            Assert.That(hero.Power, Is.EqualTo(4));
        }

        [Test]
        public void LongshipSailorComesAshoreAndRidesTheStorm()
        {
            var a = new Arena();
            MythicUnit far = a.Ally("NO09", 1), e = a.Enemy("GR02");
            MythicUnit ls = a.O("NO05");
            a.Pick(far);
            Assert.That(far.Lane, Is.EqualTo(0));
            Assert.That(far.Power, Is.EqualTo(5));
            a.Pick(e);
            Assert.That(e.Power, Is.EqualTo(1));
            Assert.That(a.LastResult.Events.First(x => x.Kind == MythicEventKind.Damaged).SourceUnitId, Is.EqualTo(far.Id), "The moved ally deals the 1.");
            Assert.That(ls.WaterResistance, Is.EqualTo(1));
            a.O("GR16", 0, seat: 1);
            Assert.That(a.M.Effect(LaneEffectKind.Flood, 0, 0), Is.Not.Null);
            a.D("NO05");
            Assert.That(a.M.Effect(LaneEffectKind.Flood, 0, 0), Is.Null);
            a.Pick(far, ls);
            Assert.That(far.WaterResistance, Is.EqualTo(1));
            Assert.That(ls.WaterResistance, Is.EqualTo(2));
        }

        [Test]
        public void RuneCarverBreaksTheRuneAndWardsAMortal()
        {
            var a = new Arena();
            MythicUnit hop = a.Enemy("GR01"); hop.Ward = true;
            a.O("NO06"); a.Pick(hop);
            Assert.That(hop.Ward, Is.False);
            Assert.That(hop.Armor, Is.EqualTo(0));
            Assert.That(hop.Power, Is.EqualTo(2), "1 Arcane lands after the strip.");
            MythicUnit god = a.Ally("NO19"), m = a.Ally("NO01");
            a.D("NO06");
            Assert.That(a.Offers(god), Is.False);
            a.Pick(m);
            Assert.That(m.Ward, Is.True);
        }

        [Test]
        public void BerserkerPaysPowerGoesBloodiedAndBitesTheShield()
        {
            var a = new Arena();
            MythicUnit e = a.Enemy("GR12");
            MythicUnit b = a.O("NO07"); a.Pick(e);
            Assert.That(b.Power, Is.EqualTo(2));
            Assert.That(b.Wounded, Is.True);
            Assert.That(e.Power, Is.EqualTo(1), "Berserkergang deals a flat 3.");
            Assert.That(b.LastDeedArmed, Is.True);
            MythicUnit f = a.Enemy("GR05");
            a.O("GR01", 0, seat: 1); a.Pick(b);
            a.O("GR03", 0, seat: 1); a.Pick(b);
            Assert.That(b.OnBoard, Is.False);
            Assert.That(a.Pending.Seat, Is.EqualTo(0), "Berserker's Last Deed.");
            a.Pick(f);
            Assert.That(f.Power, Is.EqualTo(1));
            MythicUnit ally = a.Ally("NO01");
            MythicUnit b2 = a.D("NO07");
            Assert.That(b2.Power, Is.EqualTo(2));
            Assert.That(b2.Ward, Is.True);
            a.Pick(ally);
            Assert.That(ally.Power, Is.EqualTo(3));
        }

        [Test]
        public void JarlCallsTheWarbandRalliesThreeFeastsAndRemembers()
        {
            var a = new Arena();
            MythicUnit x = a.Ally("NO01"), y = a.Ally("NO02"), z = a.Ally("NO06"), greek = a.Ally("GR01");
            MythicUnit e = a.Enemy("GR10"); // Achilles shrugs off melee, so it never dies here
            MythicUnit jarl = a.O("NO08");
            Assert.That(a.Pending.Max, Is.EqualTo(2));
            Assert.That(a.Offers(greek), Is.False);
            a.Pick(x, y);
            a.Pick(e); a.Pick(e);
            Assert.That(x.Power, Is.EqualTo(3));
            Assert.That(y.Power, Is.EqualTo(3));
            Assert.That(z.Power, Is.EqualTo(2));
            a.M.SetRallyForTest(0, true);
            a.O("NO08");
            Assert.That(a.Pending.Max, Is.EqualTo(3), "Rally: three instead.");
            a.Pick(x, y, z);
            a.Pick(e); a.Pick(e); a.Pick(e);
            Assert.That(z.Power, Is.EqualTo(3));
            a.M.DealDamage(null, 1, z, 9, DamageKind.Physical, DamageFlags.None, "t");
            Assert.That(jarl.Power, Is.EqualTo(4), "Remember the Fallen.");
            x.Damage = 2;
            a.D("NO08");
            Assert.That(a.Pending.Max, Is.EqualTo(2));
            a.Pick(x, y);
            Assert.That(x.Power, Is.EqualTo(4));
        }

        [Test]
        public void SigurdBanesBigUnitsAndTastesDragonsBlood()
        {
            var a = new Arena();
            MythicUnit hop = a.Enemy("GR01"), big = a.Enemy("GR09");
            a.O("NO09"); a.Pick(hop);
            Assert.That(hop.OnBoard, Is.False, "3 ignoring Armor.");
            a.O("NO09"); a.Pick(big);
            Assert.That(big.Power, Is.EqualTo(3), "5 to a 6+ unit, halved and rounded up by the Lion Hide to 3.");
            a.M.Seats[1].Hand.Clear();
            a.M.GiveCardForTest(1, "GR01"); a.M.GiveCardForTest(1, "GR02"); a.M.GiveCardForTest(1, "GR03");
            MythicUnit s = a.D("NO09");
            Assert.That(s.Ward, Is.True);
            Assert.That(s.Armor, Is.EqualTo(1));
            MythicEvent reveal = a.LastResult.Events.First(e => e.Kind == MythicEventKind.HandRevealed && e.VisibleTo == 0);
            Assert.That(reveal.CardIds.Count, Is.EqualTo(2));
            Assert.That(a.M.Seats[0].KnownOpponentCards.Count, Is.EqualTo(2));
        }

        [Test]
        public void SigmundIsUnbrokenOnceAndGramDealsThree()
        {
            var a = new Arena();
            MythicUnit e = a.Enemy("GR12");
            MythicUnit s = a.O("NO10"); a.Pick(e);
            Assert.That(e.Power, Is.EqualTo(1));
            a.M.DealDamage(null, 1, s, 10, DamageKind.Physical, DamageFlags.None, "t");
            Assert.That(s.OnBoard && s.Power == 1, Is.True, "Unbroken.");
            a.M.DealDamage(null, 1, s, 1, DamageKind.Physical, DamageFlags.None, "t");
            Assert.That(s.OnBoard, Is.False, "Only once.");
            MythicUnit hurt = a.Ally("NO10"); hurt.Damage = 1;
            MythicUnit e2 = a.Enemy("GR09");
            var ctx = new AbilityContext(a.M, hurt, "Gram");
            var steps = MythicAbilities.For("NO10", PlayStance.Offense)(ctx).GetEnumerator();
            Assert.That(steps.MoveNext(), Is.True);
            StringAssert.Contains("deal 3", steps.Current.Prompt);
            ctx.Answer = new[] { e2.Id };
            steps.MoveNext();
            Assert.That(e2.Power, Is.EqualTo(4), "Gram deals 3 even when wounded, halved (rounded up) to 2 by the Lion Hide.");
            MythicUnit hero = a.Ally("NO09");
            a.D("NO10"); a.Pick(hero);
            Assert.That(hero.Power, Is.EqualTo(5));
            Assert.That(hero.Armor, Is.EqualTo(1));
        }

        [Test]
        public void BrynhildrSpearAndChooserOfTheSlain()
        {
            var a = new Arena();
            MythicUnit e = a.Enemy("GR12"), hero = a.Ally("NO09");
            a.O("NO11"); a.Pick(e); a.Pick(hero);
            Assert.That(e.Power, Is.EqualTo(1));
            Assert.That(hero.Power, Is.EqualTo(5));
            a.D("NO11");
            a.M.DealDamage(null, 1, hero, 9, DamageKind.Physical, DamageFlags.None, "t");
            MythicUnit back = a.M.Units.Single(u => u.CardId == "NO09");
            Assert.That(back.Power, Is.EqualTo(2));
            Assert.That(back.Lane, Is.EqualTo(0));
            a.M.DealDamage(null, 1, back, 9, DamageKind.Physical, DamageFlags.None, "t");
            Assert.That(a.M.Units.Any(u => u.CardId == "NO09"), Is.False, "Only the next Hero.");
        }

        [Test]
        public void ChooserOfTheSlainExpiresAfterNextRoundAndHadesBanishBeatsIt()
        {
            var a = new Arena();
            MythicUnit hero = a.Ally("NO09");
            a.D("NO11");
            a.NextRound(); a.NextRound();
            a.M.DealDamage(null, 1, hero, 9, DamageKind.Physical, DamageFlags.None, "t");
            Assert.That(a.M.Units.Any(u => u.CardId == "NO09"), Is.False);

            var b = new Arena();
            MythicUnit h2 = b.Ally("NO10");
            b.D("NO11");
            b.Enemy("GR18");
            b.M.Defeat(h2, 1, "t", false);
            Assert.That(b.M.Units.Any(u => u.CardId == "NO10"), Is.False, "Banished heroes can't return.");
        }

        [Test]
        public void HervorPaysTwoAndTyrfingCursesHerIfTheTargetLives()
        {
            var a = new Arena();
            MythicUnit e = a.Enemy("GR09");
            MythicUnit h = a.O("NO12"); a.Pick(e);
            Assert.That(e.Power, Is.EqualTo(4), "4 ignoring Armor, halved by the Lion Hide.");
            Assert.That(h.Power, Is.EqualTo(1), "Pay 2, then the curse deals 2.");
            MythicUnit small = a.Enemy("GR05");
            MythicUnit h2 = a.O("NO12"); a.Pick(small);
            Assert.That(h2.Power, Is.EqualTo(3), "Target died: no curse.");
            MythicUnit dead = a.Ally("NO09");
            a.M.Defeat(dead, 1, "t", false);
            a.D("NO12");
            Assert.That(a.Pending.Kind, Is.EqualTo(ChoiceKind.FallenUnit));
            a.PickIds(dead.Id);
            Assert.That(a.M.Units.Single(u => u.CardId == "NO09").Power, Is.EqualTo(2));
        }

        [Test]
        public void EgilSilencesWithTheNithingPoleAndHeals()
        {
            var a = new Arena();
            MythicUnit god = a.Enemy("GR18"), e = a.Enemy("GR01");
            a.O("NO13");
            Assert.That(a.Offers(god), Is.False);
            a.Pick(e);
            Assert.That(e.IsSilenced, Is.True);
            Assert.That(e.Power, Is.EqualTo(2), "Arcane ignores Armor.");
            MythicUnit ally = a.Ally("NO01"); ally.Damage = 1; a.M.SilenceUnit(ally, null, "t");
            a.D("NO13"); a.Pick(ally);
            Assert.That(ally.IsSilenced, Is.False);
            Assert.That(ally.Power, Is.EqualTo(2));
        }

        [Test]
        public void VolundForgesABladeAndMail()
        {
            var a = new Arena();
            MythicUnit ally = a.Ally("NO01"), e = a.Enemy("GR02");
            a.O("NO14"); a.Pick(ally); a.Pick(e);
            Assert.That(ally.Power, Is.EqualTo(4));
            Assert.That(e.Power, Is.EqualTo(1));
            a.D("NO14"); a.Pick(ally);
            Assert.That(ally.Armor, Is.EqualTo(2));
        }

        [Test]
        public void OdinsGungnirIgnoresWardAndArmorInEitherLane()
        {
            var a = new Arena();
            MythicUnit hop = a.Enemy("GR01", 1); hop.Ward = true;
            a.O("NO15"); a.Pick(hop);
            Assert.That(hop.OnBoard, Is.False);
            Assert.That(a.Has(MythicEventKind.Blocked), Is.False);
        }

        [Test]
        public void OdinsRavensDrawTwoReturnOneAndRevealTheHand()
        {
            var a = new Arena();
            int hand = a.M.Seats[0].Hand.Count, deck = a.M.Seats[0].Deck.Count;
            a.D("NO15");
            Assert.That(a.Pending.Kind, Is.EqualTo(ChoiceKind.HandCard));
            int back = a.Pending.Options[0];
            a.PickIds(back);
            Assert.That(a.M.Seats[0].Hand.Count, Is.EqualTo(hand + 1));
            Assert.That(a.M.Seats[0].Deck.Last().InstanceId, Is.EqualTo(back));
            Assert.That(a.M.Seats[0].Deck.Count, Is.EqualTo(deck - 1));
            Assert.That(a.M.Seats[0].KnownOpponentCards.Count, Is.EqualTo(a.M.Seats[1].Hand.Count));
        }

        [Test]
        public void ThorsHammerHitsTwiceAndDefenderWards()
        {
            var a = new Arena();
            MythicUnit x = a.Enemy("GR12"), y = a.Enemy("GR05");
            a.O("NO16"); a.Pick(x);
            Assert.That(a.Offers(x), Is.False, "The return hits a different enemy.");
            a.Pick(y);
            Assert.That(x.OnBoard, Is.False);
            Assert.That(y.OnBoard, Is.False);
            var b = new Arena();
            MythicUnit big = b.Enemy("GR09");
            b.O("NO16"); b.Pick(big);
            Assert.That(big.Power, Is.EqualTo(2), "Mjolnir deals 4 Lightning.");
            MythicUnit zeus = a.Enemy("GR15");
            a.O("NO16"); a.Pick(zeus);
            Assert.That(zeus.Power, Is.EqualTo(5), "Lightning Immunity.");
            MythicUnit ally = a.Ally("NO01");
            MythicUnit t = a.D("NO16");
            Assert.That(t.Ward, Is.True);
            a.Pick(ally, t);
            Assert.That(ally.Armor, Is.EqualTo(1));
        }

        [Test]
        public void TyrBindsAnEnemyAndSwearsAnOath()
        {
            var a = new Arena();
            MythicUnit e = a.Enemy("GR10");
            MythicUnit tyr = a.O("NO19"); a.Pick(e);
            Assert.That(tyr.Power, Is.EqualTo(3));
            Assert.That(e.IsSilenced && e.IsAnchored && e.CannotDealDamage, Is.True);
            MythicUnit target = a.Ally("NO01");
            a.M.DealDamage(e, 1, target, 3, DamageKind.Physical, DamageFlags.None, "t");
            Assert.That(target.Power, Is.EqualTo(2), "Bound units can't deal damage.");
            a.NextRound(); a.NextRound();
            Assert.That(e.CannotDealDamage, Is.False);
            MythicUnit p = a.Ally("NO02");
            a.D("NO19"); a.Pick(p, target);
            Assert.That(p.Ward && p.IsAnchored && target.Ward, Is.True);
        }

        [Test]
        public void FreyjaFalconCloakAndHalfTheSlain()
        {
            var a = new Arena();
            MythicUnit hero = a.Ally("NO09", 1), e = a.Enemy("GR02");
            MythicUnit fr = a.O("NO18"); a.Pick(hero); a.Pick(e);
            Assert.That(hero.Lane, Is.EqualTo(0));
            Assert.That(hero.Power, Is.EqualTo(7), "Falcon Cloak Boosts 1; the Half the Slain passive adds 2 when the enemy falls here.");
            Assert.That(e.OnBoard, Is.False);
            MythicUnit r = a.Ally("NO01", 1);
            a.M.DealDamage(null, 1, r, 9, DamageKind.Physical, DamageFlags.None, "t");
            Assert.That(fr.Power, Is.EqualTo(4), "Folkvangr is gone; Half the Slain works only in Freyja's lane.");
            a.D("NO18");
            a.PickIds(r.Id);
            Assert.That(a.M.Units.Single(u => u.CardId == "NO01").Power, Is.EqualTo(4));
        }

        [Test]
        public void HelClaimsTheUnworthyAndRevivesTwoHumans()
        {
            var a = new Arena();
            MythicUnit low = a.Enemy("GR02"), high = a.Enemy("GR12");
            a.O("NO20");
            Assert.That(a.Offers(high), Is.False, "Power 4 is too strong.");
            a.Pick(low);
            Assert.That(a.M.Seats[1].Banished, Contains.Item(low));
            MythicUnit r1 = a.Ally("NO01"), r2 = a.Ally("GR01"), hero = a.Ally("NO09");
            a.M.Defeat(r1, 1, "t", false); a.M.Defeat(r2, 1, "t", false); a.M.Defeat(hero, 1, "t", false);
            a.D("NO20");
            Assert.That(a.Options, Does.Not.Contain(hero.Id));
            a.PickIds(r1.Id, r2.Id);
            Assert.That(a.M.UnitsIn(0, 0).Count(u => u.Revived && u.Power == 2), Is.EqualTo(2));
        }

        [Test]
        public void LokiArrivesWithIllusionsThatDieWithHim()
        {
            var a = new Arena();
            MythicUnit e = a.Enemy("GR02");
            MythicUnit loki = a.O("NO17"); a.Pick(e);
            Assert.That(a.M.UnitsIn(0, 0).Count(u => u.CardId == MythicCatalog.IllusionTokenId), Is.EqualTo(2));
            Assert.That(e.OnBoard, Is.False);
            a.M.DealDamage(null, 1, loki, 9, DamageKind.Physical, DamageFlags.None, "t");
            Assert.That(a.M.Units.Any(u => u.CardId == MythicCatalog.IllusionTokenId), Is.False);
            Assert.That(a.M.Seats[0].Fallen.Any(u => u.IsToken), Is.False, "Tokens don't go to the Fallen pile.");
        }

        [Test]
        public void MistletoeDestroysTheUntouchableAndLokiGainsForBaldr()
        {
            var a = new Arena();
            MythicUnit baldr = a.Enemy("NO21"), ach = a.Enemy("GR10");
            MythicUnit loki = a.O("NO17"); a.Pick(baldr);
            Assert.That(baldr.OnBoard, Is.False);
            Assert.That(loki.Power, Is.EqualTo(5), "The Mistletoe Myth Moment.");
            a.O("NO17"); a.Pick(ach);
            Assert.That(ach.OnBoard, Is.False);
            MythicUnit d = a.D("NO17");
            a.Pick(d);
            Assert.That(d.Ward, Is.True);
        }

        [Test]
        public void BaldrIsUnchangingAndHisOathPullsHitsThisRoundOnly()
        {
            var a = new Arena();
            MythicUnit ally = a.Enemy("NO16");
            a.M.Boost(ally, null, 1, "t"); // Thor 6, above Baldr's 5, so Zeus aims at Thor.
            MythicUnit baldr = a.O("NO21", 0, seat: 1);
            Assert.That(baldr.Ward, Is.True, "His Beloved passive Wards the first ally played here this round: himself.");
            a.M.DealDamage(null, 0, baldr, 5, DamageKind.Physical, DamageFlags.None, "t");
            a.M.Boost(baldr, null, 2, "t");
            Assert.That(baldr.Power, Is.EqualTo(5));
            a.O("GR01");
            Assert.That(a.Options, Is.EqualTo(new[] { baldr.Id }), "Must target Baldr.");
            Assert.That(a.Pending.ForcedBy, Is.EqualTo(baldr.Id));
            a.Pick(baldr);
            a.O("GR15");
            Assert.That(ally.Power, Is.EqualTo(6), "Zeus's bolt aimed at the highest (Thor) is pulled to Baldr.");
            Assert.That(a.All(MythicEventKind.LaneEffectTriggered).Any(e => e.Status == "Taunt"), Is.True);
            a.O("GR19");
            Assert.That(ally.Power, Is.EqualTo(5), "Area damage is not aimed, so the Oath doesn't pull it.");
            a.NextRound();
            a.O("GR01");
            Assert.That(a.Offers(ally), Is.True, "The Oath lasted this round only.");
            a.Pick(ally);
            a.M.SilenceUnit(baldr, null, "t");
            baldr.Ward = false;
            a.M.DealDamage(null, 0, baldr, 2, DamageKind.Physical, DamageFlags.None, "t");
            Assert.That(baldr.Power, Is.EqualTo(3), "Silence turns Unchanging off.");
        }

        [Test]
        public void BaldrsLightHealsEveryAllyHere()
        {
            var a = new Arena();
            MythicUnit x = a.Ally("NO01"), y = a.Ally("NO09"), far = a.Ally("NO02", 1);
            x.Damage = 1; y.Damage = 1; far.Damage = 1;
            a.D("NO21");
            Assert.That(x.Power, Is.EqualTo(2));
            Assert.That(y.Power, Is.EqualTo(4));
            Assert.That(far.Power, Is.EqualTo(1));
        }

        [Test]
        public void GodPassTwentyFifthDecember()
        {
            // Falcon Cloak with no Hero to move: Freyja deals 3 herself.
            var a = new Arena();
            MythicUnit e = a.Enemy("NO15");
            a.O("NO18");
            Assert.That(a.Pending, Is.Not.Null, "She aims at an enemy instead.");
            a.Pick(e);
            Assert.That(e.Power, Is.EqualTo(2));

            // Light of Asgard: heal every ally here 3, then Ward two other allies here.
            var b = new Arena();
            MythicUnit x = b.Ally("NO01"), y = b.Ally("NO02"), z = b.Ally("NO03");
            x.Damage = 3;
            MythicUnit baldr = b.D("NO21");
            Assert.That(x.Damage, Is.EqualTo(0));
            Assert.That(b.Pending.Max, Is.EqualTo(2));
            Assert.That(b.Offers(baldr), Is.False, "Other allies only.");
            b.Pick(y, z);
            Assert.That(y.Ward && z.Ward, Is.True);

            // Mistletoe deals 3 to a target that can be damaged.
            var c = new Arena();
            MythicUnit t = c.Enemy("NO15");
            c.O("NO17"); c.Pick(t);
            Assert.That(t.Power, Is.EqualTo(2));
        }
    }
}
