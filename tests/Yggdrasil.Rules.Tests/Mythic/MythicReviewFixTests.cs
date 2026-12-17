using System.Linq;
using NUnit.Framework;
using Yggdrasil.Rules.Mythic;

namespace Yggdrasil.Rules.Tests.Mythic
{
    [TestFixture]
    public class MythicReviewFixTests
    {
        [Test]
        public void ParisArrowIsLoggedOnlyWhenTheHitLands()
        {
            var a = new Arena();
            MythicUnit ach = a.Ally("GR10"); ach.Ward = true;
            a.M.DealDamage(null, 1, ach, 1, DamageKind.Physical, DamageFlags.Ranged, "t");
            Assert.That(ach.Ward, Is.False);
            Assert.That(a.All(MythicEventKind.MythMoment).Any(x => x.Ability == "Paris's Arrow"), Is.False, "Ward blocked it.");
            a.M.DealDamage(null, 1, ach, 1, DamageKind.Physical, DamageFlags.Ranged, "t");
            Assert.That(a.All(MythicEventKind.MythMoment).Count(x => x.Ability == "Paris's Arrow"), Is.EqualTo(1));
        }

        [Test]
        public void OdysseusNobodyAsksNothingWhenNoPairCanSwap()
        {
            var a = new Arena();
            a.Ally("GR01", 0);
            MythicUnit od = a.D("GR13");
            Assert.That(a.M.Pending, Is.Null, "No ally in Lane II, so no swap prompt.");
            Assert.That(od.IsUntargetable, Is.True);

            var b = new Arena();
            MythicUnit far = b.Ally("GR02", 1); b.M.GiveAnchor(far, null, false, "t");
            b.D("GR13");
            Assert.That(b.M.Pending, Is.Null, "The only Lane II ally is Anchored.");
            Assert.That(far.Lane, Is.EqualTo(1));
        }

        [Test]
        public void HunterTokensAreTokensNotGreekHumans()
        {
            MythicCard hunter = MythicCatalog.Get(MythicCatalog.HunterTokenId);
            Assert.That(hunter.Class, Is.EqualTo(CardClass.Token));
            Assert.That(hunter.IsMortal, Is.False);
            Assert.That(hunter.IsToken, Is.True);
            Assert.That(hunter.Ranged, Is.True);
            var a = new Arena();
            MythicUnit u = a.Ally(MythicCatalog.HunterTokenId);
            Assert.That(u.IsHuman, Is.False);
        }

        [TestCase("RO16")]
        [TestCase("RO19")]
        public void DefenseMovesTwoRomansWhenTwoCan(string id)
        {
            var a = new Arena();
            MythicUnit r1 = a.Ally("RO01"), r2 = a.Ally("RO02");
            a.D(id);
            Assert.That(a.M.Pending.Min, Is.EqualTo(2));
            Assert.That(a.M.Pending.Max, Is.EqualTo(2));
            Assert.That(a.M.Choose(0, new[] { r1.Id }).Ok, Is.False, "Must move two.");

            var b = new Arena();
            b.D(id);
            Assert.That(b.M.Pending.Min, Is.EqualTo(1), "Only the God himself can move.");
        }
    }
}
