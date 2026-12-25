using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Yggdrasil.Rules.Mythic;

namespace Yggdrasil.Rules.Tests.Mythic
{
    [TestFixture]
    public class MythicKeywordTests
    {
        // Cost / Power from the v0.3 card table.
        static readonly Dictionary<string, (string name, int cost, int power)> Spec = new Dictionary<string, (string, int, int)>
        {
            ["GR01"] = ("Hoplite", 2, 3), ["GR02"] = ("Peltast", 2, 2), ["GR03"] = ("Cretan Archer", 3, 3), ["GR04"] = ("Asclepiad Healer", 2, 2),
            ["GR05"] = ("Demeter's Farmer", 1, 2), ["GR06"] = ("Temple Priest", 2, 2), ["GR07"] = ("Aegean Sailor", 3, 3), ["GR08"] = ("King Agamemnon", 4, 4),
            ["GR10"] = ("Achilles", 5, 4), ["GR09"] = ("Heracles", 6, 6), ["GR11"] = ("Perseus", 4, 4), ["GR12"] = ("Theseus", 4, 4),
            ["GR13"] = ("Odysseus", 4, 3), ["GR14"] = ("Atalanta", 3, 3), ["GR15"] = ("Zeus", 6, 5), ["GR16"] = ("Poseidon", 6, 4),
            ["GR18"] = ("Hades", 7, 6), ["GR17"] = ("Athena", 4, 5), ["GR19"] = ("Apollo", 5, 4), ["GR20"] = ("Artemis", 5, 4),
            ["NO01"] = ("Raider", 2, 2), ["NO02"] = ("Shieldbearer", 2, 2), ["NO03"] = ("Hunter", 3, 3), ["NO04"] = ("Skald", 1, 1),
            ["NO05"] = ("Longship Sailor", 3, 3), ["NO06"] = ("Rune Carver", 2, 2), ["NO07"] = ("Berserker", 3, 3), ["NO08"] = ("Jarl", 4, 3),
            ["NO09"] = ("Sigurd", 5, 4), ["NO10"] = ("Sigmund", 4, 4), ["NO11"] = ("Brynhildr", 4, 4), ["NO12"] = ("Hervor", 4, 5),
            ["NO13"] = ("Egil Skallagrimsson", 3, 3), ["NO14"] = ("Volund", 4, 3), ["NO15"] = ("Odin", 6, 5), ["NO16"] = ("Thor", 7, 5),
            ["NO19"] = ("Tyr", 4, 5), ["NO18"] = ("Freyja", 5, 4), ["NO20"] = ("Hel", 6, 5), ["NO17"] = ("Loki", 4, 4), ["NO21"] = ("Baldr", 5, 5),
            ["RO01"] = ("Legionary", 2, 2), ["RO02"] = ("Velites", 1, 2), ["RO03"] = ("Scorpio Crew", 3, 2), ["RO04"] = ("Capsarius", 2, 2),
            ["RO05"] = ("Aquilifer", 2, 2), ["RO06"] = ("Augur", 1, 1), ["RO07"] = ("Vestal Attendant", 2, 2), ["RO08"] = ("Numa Pompilius", 3, 3),
            ["RO09"] = ("Aeneas", 4, 4), ["RO10"] = ("Romulus", 4, 4), ["RO11"] = ("Remus", 3, 3), ["RO12"] = ("Horatius Cocles", 4, 4),
            ["RO13"] = ("Mucius Scaevola", 3, 3), ["RO14"] = ("Camilla", 3, 3), ["RO15"] = ("Jupiter", 6, 4), ["RO17"] = ("Mars", 5, 5),
            ["RO18"] = ("Minerva", 4, 5), ["RO16"] = ("Neptune", 5, 5), ["RO19"] = ("Janus", 4, 4), ["RO20"] = ("Vesta", 5, 4),
        };

        [Test]
        public void CatalogMatchesTheV03Table()
        {
            Assert.That(MythicCatalog.All.Count, Is.EqualTo(61));
            Assert.That(MythicCatalog.Faction(MythicCatalog.Greek).Count, Is.EqualTo(20));
            Assert.That(MythicCatalog.Faction(MythicCatalog.Norse).Count, Is.EqualTo(21));
            Assert.That(MythicCatalog.Faction(MythicCatalog.Roman).Count, Is.EqualTo(20));
            foreach (MythicCard card in MythicCatalog.All)
            {
                Assert.That(Spec.ContainsKey(card.Id), Is.True, card.Id);
                Assert.That(card.Name, Is.EqualTo(Spec[card.Id].name));
                Assert.That(card.Cost, Is.EqualTo(Spec[card.Id].cost), card.Name);
                Assert.That(card.Power, Is.EqualTo(Spec[card.Id].power), card.Name);
                Assert.That(MythicAbilities.Has(card.Id), Is.True, card.Name + " needs a script.");
                Assert.That(card.OffenseText, Is.Not.Empty);
                Assert.That(card.DefenseText, Is.Not.Empty);
                Assert.That(card.OffenseName, Is.Not.Empty);
                Assert.That(card.DefenseName, Is.Not.Empty);
            }
            var ranged = MythicCatalog.All.Where(c => c.Ranged).Select(c => c.Id).OrderBy(x => x);
            Assert.That(ranged, Is.EqualTo(new[] { "GR03", "GR14", "GR19", "GR20", "NO03", "RO03" }));
            Assert.That(MythicCatalog.Gods(MythicCatalog.Norse).Count, Is.EqualTo(7));
            Assert.That(MythicCatalog.Mortals(MythicCatalog.Greek).Count, Is.EqualTo(14));
        }

        [Test]
        public void WardBlocksTheNextDamageOrDestroyThenGoes()
        {
            var a = new Arena();
            MythicUnit u = a.Ally("GR10"); u.Ward = true;
            a.M.DealDamage(null, 1, u, 3, DamageKind.Arcane, DamageFlags.Ranged, "t");
            Assert.That(u.Power, Is.EqualTo(4));
            Assert.That(u.Ward, Is.False);
            u.Ward = true;
            Assert.That(a.M.Destroy(null, 1, u, true, "t"), Is.False);
            Assert.That(u.OnBoard && !u.Ward, Is.True);
            Assert.That(a.M.Destroy(null, 1, u, true, "t"), Is.True);
        }

        [Test]
        public void ArmorReducesOnlyPhysicalAndTheHighestSourceApplies()
        {
            var a = new Arena();
            MythicUnit hop = a.Ally("GR01");
            a.M.DealDamage(null, 1, hop, 2, DamageKind.Physical, DamageFlags.None, "t");
            Assert.That(hop.Power, Is.EqualTo(2));
            a.M.DealDamage(null, 1, hop, 1, DamageKind.Lightning, DamageFlags.None, "t");
            Assert.That(hop.Power, Is.EqualTo(1));
            a.M.GiveArmor(hop, null, 2, "t"); a.M.GiveArmor(hop, null, 2, "t");
            Assert.That(hop.Armor, Is.EqualTo(2), "Armor doesn't stack: printed 1 and two grants of 2 give 2.");
            a.M.GiveArmor(hop, null, 5, "t");
            Assert.That(hop.Armor, Is.EqualTo(3), "Still capped at 3.");
        }

        [Test]
        public void ArmorThatOnlyReducesDoesNotSpendWard()
        {
            var a = new Arena();
            MythicUnit hop = a.Ally("GR01"); hop.Ward = true;
            a.M.DealDamage(null, 1, hop, 1, DamageKind.Physical, DamageFlags.None, "t");
            Assert.That(hop.Ward, Is.True);
        }

        [Test]
        public void HereMeansThisLaneUnlessRangedOrEitherLane()
        {
            var a = new Arena();
            MythicUnit near = a.Enemy("NO01", 0), far = a.Enemy("NO01", 1);
            a.O("GR10");
            Assert.That(a.Options, Is.EqualTo(new[] { near.Id }));
            a.Pick(near);
            a.O("NO15", 0); // Odin: either lane
            Assert.That(a.Offers(far), Is.True);
            a.Pick(far);
            a.O("RO03"); // Scorpio Crew is Ranged
            Assert.That(a.Pending, Is.Null, "No enemies left anywhere.");
        }

        [Test]
        public void AnchorStopsEveryMoveAndFullLanesRefuseMoves()
        {
            var a = new Arena();
            MythicUnit hop = a.Ally("GR01");
            a.M.GiveAnchor(hop, null, false, "t");
            a.D("GR02");
            Assert.That(a.Pending == null || !a.Offers(hop), Is.True, "Anchored allies can't be picked to move.");
            if (a.Pending != null) a.PickIds(a.Options[0]);
            var b = new Arena();
            for (int i = 0; i < 10; i++) b.Ally("GR05", 1);
            MythicUnit x = b.Ally("GR01");
            b.D("GR02");
            Assert.That(b.Pending, Is.Null, "The other lane is full.");
            Assert.That(x.Lane, Is.EqualTo(0));
        }

        [Test]
        public void StrikeBonusComesFromBoostAndCapsAtTwo()
        {
            var a = new Arena();
            MythicUnit r = a.Ally("RO10");
            MythicUnit e = a.Enemy("NO16");
            r.Boost = 1;
            Assert.That(a.M.StrikeBonus(r), Is.EqualTo(1));
            r.Boost = 4;
            Assert.That(a.M.StrikeBonus(r), Is.EqualTo(2));
            a.M.Strike(r, e, 2, DamageKind.Physical, DamageFlags.None, "t");
            Assert.That(e.Power, Is.EqualTo(1));
            MythicUnit enemyMars = a.Enemy("RO17");
            Assert.That(a.M.StrikeBonus(r), Is.EqualTo(2), "Only your own Mars lifts the cap.");
            Assert.That(enemyMars.OnBoard, Is.True);
        }

        [Test]
        public void CommandUsesTheCommandedUnitsBoostAndRanged()
        {
            var a = new Arena();
            MythicUnit crew = a.Ally("RO03"); crew.Boost = 2;
            MythicUnit far = a.Enemy("NO16", 1);
            a.O("RO05");
            a.Pick(crew);
            Assert.That(a.Offers(far), Is.True, "A Ranged Roman's commanded Strike reaches either lane.");
            a.Pick(far);
            Assert.That(far.Power, Is.EqualTo(2), "Strike 1 + 2.");
        }

        [Test]
        public void SilenceTurnsPassivesOffAndCleanseRestoresThem()
        {
            var a = new Arena();
            MythicUnit hop = a.Ally("GR01");
            a.M.SilenceUnit(hop, null, "t");
            Assert.That(hop.Armor, Is.EqualTo(0));
            a.M.Cleanse(hop, null, "t");
            Assert.That(hop.Armor, Is.EqualTo(1));
            a.M.SilenceUnit(hop, null, "t");
            a.NextRound();
            Assert.That(hop.IsSilenced, Is.True, "Through next round.");
            a.NextRound();
            Assert.That(hop.IsSilenced, Is.False);
        }

        [Test]
        public void UntargetableUnitsAreSkippedByAimedEffectsButNotByArea()
        {
            var a = new Arena();
            MythicUnit od = a.Enemy("GR13"); a.M.MakeUntargetable(od, null, "t");
            a.O("GR15");
            Assert.That(od.Power, Is.EqualTo(3), "Zeus can't aim at him.");
            a.O("GR19");
            Assert.That(od.Power, Is.EqualTo(2), "Apollo's area arrows still land.");
        }

        [Test]
        public void HoratiusBridgeAppliesToRangedShotsFromTheOtherLaneToo()
        {
            var a = new Arena();
            MythicUnit hor = a.Enemy("RO12", 0), friend = a.Enemy("RO01", 0), far = a.Enemy("RO02", 1);
            a.D("RO12", 0, seat: 1);
            MythicUnit bridge = a.Last;
            a.O("GR03", 1);
            Assert.That(a.Offers(far), Is.True, "The other lane is unaffected.");
            Assert.That(a.Offers(friend), Is.False);
            Assert.That(a.Offers(bridge), Is.True);
            Assert.That(a.Offers(hor), Is.False, "The newest Horatius holds the bridge.");
            a.Pick(bridge);
        }

        [Test]
        public void FloodHitsTheWholeEnemySideIncludingUnitsThatArriveLater()
        {
            var a = new Arena();
            a.O("GR16");
            MythicUnit late = a.Enemy("NO01");
            MythicUnit immune = a.Enemy("RO16");
            MythicUnit resist = a.Enemy("NO05");
            a.NextRound();
            Assert.That(late.Power, Is.EqualTo(1));
            Assert.That(immune.Power, Is.EqualTo(5));
            Assert.That(resist.Power, Is.EqualTo(3));
            Assert.That(a.All(MythicEventKind.LaneEffectTriggered).Any(e => e.Status == "Flood"), Is.True);
        }

        [Test]
        public void StartOfRoundDeathsCanTriggerLastDeedBeforeTheOpenerActs()
        {
            var a = new Arena();
            a.O("GR16");
            // Placed after Tidal Wave's instant hit, so only the flood at the start of the round touches them.
            MythicUnit hero = a.Enemy("NO09");
            MythicUnit skald = a.Enemy("NO04", 0, PlayStance.Offense);
            a.NextRound();
            Assert.That(skald.OnBoard, Is.False);
            Assert.That(a.M.Pending, Is.Not.Null);
            Assert.That(a.M.SeatToAct, Is.EqualTo(1));
            Assert.That(a.M.Pass(a.M.ActiveSeat).Ok, Is.False, "The Last Deed choice comes first.");
            a.Pick(hero);
            Assert.That(hero.Power, Is.EqualTo(4), "4 - 1 Flood + 1 Last Deed.");
            Assert.That(a.M.Pending, Is.Null);
        }

        [Test]
        public void BanishedUnitsCanNeverBeRevived()
        {
            var a = new Arena();
            MythicUnit e = a.Enemy("NO01");
            a.O("NO20", 0); a.Pick(e);
            Assert.That(a.M.Seats[1].Fallen, Is.Empty);
            a.D("NO18", 0, seat: 1);
            Assert.That(a.M.Pending, Is.Null);
            Assert.That(a.All(MythicEventKind.NoTarget).Any(), Is.True);
        }

        [Test]
        public void HuntersFromArtemisAreRangedAndCanHurtAchilles()
        {
            var a = new Arena();
            a.D("GR20");
            MythicUnit hunter = a.M.Units.First(u => u.CardId == MythicCatalog.HunterTokenId);
            MythicUnit ach = a.Enemy("GR10");
            a.M.DealDamage(hunter, 0, ach, 1, DamageKind.Physical, DamageFlags.None, "t");
            Assert.That(ach.Power, Is.EqualTo(2));
        }

        [Test]
        public void SonsOfMarsAndRagnarokMythMoments()
        {
            var a = new Arena();
            MythicUnit rom = a.Ally("RO10");
            a.D("RO17");
            Assert.That(rom.Power, Is.EqualTo(5));
            Assert.That(a.All(MythicEventKind.MythMoment).Any(e => e.Ability == "Sons of Mars"), Is.True);

            var b = new Arena();
            b.Enemy("NO17");
            MythicUnit target = b.Enemy("GR12", 0);
            MythicUnit thor = b.O("NO16");
            Assert.That(b.All(MythicEventKind.MythMoment).Any(e => e.Ability == "Ragnarok Foretold"), Is.True);
            b.Pick(target);
            Assert.That(target.OnBoard, Is.False, "5 + 1 Lightning.");
            Assert.That(thor.RagnarokPrimed, Is.False);
        }

        [Test]
        public void EventsTellTheScreenWhatHappenedInOrder()
        {
            var a = new Arena();
            MythicUnit e = a.Enemy("NO09"); e.Ward = true;
            a.O("GR03"); a.Pick(e);
            Assert.That(a.LastResult.Events[0].Kind, Is.EqualTo(MythicEventKind.Blocked));
            Assert.That(a.LastResult.Events[0].Status, Is.EqualTo("Ward"));
            Assert.That(a.LastResult.Events.Any(x => x.Kind == MythicEventKind.Damaged), Is.False);
            a.O("GR03"); a.Pick(e);
            MythicEvent hit = a.LastResult.Events.First(x => x.Kind == MythicEventKind.Damaged);
            Assert.That(hit.Before, Is.EqualTo(4));
            Assert.That(hit.After, Is.EqualTo(2));
            Assert.That(hit.DamageKind, Is.EqualTo(DamageKind.Physical));
            Assert.That(hit.TargetUnitId, Is.EqualTo(e.Id));
            StringAssert.Contains("Sigurd took 2", hit.Text);
            var kinds = a.M.Events.Where(x => x.ActionIndex == a.M.Actions.Count - 2).Select(x => x.Kind).ToList();
            Assert.That(kinds.IndexOf(MythicEventKind.CardPlayed), Is.LessThan(kinds.IndexOf(MythicEventKind.AbilityUsed)));
        }
    }
}
