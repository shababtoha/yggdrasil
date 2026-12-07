#nullable disable // Ported from the Unity client. Field layout matches the authored assets.
using NUnit.Framework;
using Yggdrasil.Rules;

namespace Yggdrasil.Rules.Tests
{
    [TestFixture]
    public class CardInspectTests
    {
        [Test]
        public void ScaleUpTakesBetweenAQuarterAndAThirdOfASecond()
        {
            Assert.That(CardInspect.OpenSeconds, Is.InRange(0.25f, 0.35f));
            Assert.That(CardInspect.CloseSeconds, Is.InRange(0.25f, 0.35f));
            Assert.That(CardInspect.EaseOutCubic(0f), Is.EqualTo(0f));
            Assert.That(CardInspect.EaseOutCubic(1f), Is.EqualTo(1f));
            Assert.That(CardInspect.EaseOutCubic(0.5f), Is.GreaterThan(0.7f));
        }

        [Test]
        public void WideLayoutPutsThePanelBesideTheCard()
        {
            CardInspectLayout layout = CardInspect.Place(1920f, 1080f);
            Assert.That(layout.Stacked, Is.False);
            Assert.That(layout.PanelCenterX, Is.GreaterThan(layout.CardCenterX));
            Assert.That(layout.CardCenterY, Is.EqualTo(0f).Within(0.01f));
            float cardRight = layout.CardCenterX + layout.CardWidth * 0.5f;
            float panelLeft = layout.PanelCenterX - layout.PanelWidth * 0.5f;
            Assert.That(panelLeft, Is.GreaterThan(cardRight));
            Assert.That(layout.CardCenterX - layout.CardWidth * 0.5f, Is.GreaterThan(-960f));
            Assert.That(layout.PanelCenterX + layout.PanelWidth * 0.5f, Is.LessThan(960f));
            Assert.That(layout.CardHeight, Is.LessThan(1080f));
        }

        [Test]
        public void NarrowLayoutPutsThePanelBelowTheCard()
        {
            CardInspectLayout layout = CardInspect.Place(800f, 1200f);
            Assert.That(layout.Stacked, Is.True);
            Assert.That(layout.PanelCenterY, Is.LessThan(layout.CardCenterY));
            Assert.That(layout.CardCenterY - layout.CardHeight * 0.5f, Is.GreaterThan(layout.PanelCenterY + layout.PanelHeight * 0.5f));
            Assert.That(layout.CardWidth, Is.LessThan(800f));
            Assert.That(layout.PanelWidth, Is.LessThan(800f));
            Assert.That(layout.CardCenterY + layout.CardHeight * 0.5f, Is.LessThan(600f));
            Assert.That(layout.PanelCenterY - layout.PanelHeight * 0.5f, Is.GreaterThan(-600f));
        }

        [Test]
        public void FlightEasesTowardTheRestPoseThenBobs()
        {
            CardInspectPose start = CardInspect.PoseAt(0f, 0f, false, 10f, -40f, 0.4f, 8f, 0f, 0f, 200f, 30f, 1f, 0f, 1f, 1f);
            Assert.That(start.X, Is.EqualTo(10f).Within(0.01f));
            Assert.That(start.Y, Is.EqualTo(-40f).Within(0.01f));
            Assert.That(start.Scale, Is.EqualTo(0.4f).Within(0.01f));
            Assert.That(start.Dim, Is.EqualTo(0f).Within(0.01f));
            Assert.That(start.Settled, Is.False);

            CardInspectPose mid = CardInspect.PoseAt(0.5f, 0f, false, 10f, -40f, 0.4f, 8f, 0f, 0f, 200f, 30f, 1f, 0f, 1f, 1f);
            Assert.That(mid.Scale, Is.GreaterThan(0.8f));
            Assert.That(mid.X, Is.GreaterThan(150f));
            float eased = CardInspect.EaseOutCubic(0.5f);
            float baseY = -40f + (30f - -40f) * eased;
            Assert.That(mid.Y, Is.GreaterThan(baseY));

            CardInspectPose rest = CardInspect.PoseAt(1f, 0f, true, 10f, -40f, 0.4f, 8f, 0f, 0f, 200f, 30f, 1f, 0f, 1f, 1f);
            Assert.That(rest.Settled, Is.True);
            Assert.That(rest.X, Is.EqualTo(200f).Within(0.01f));
            Assert.That(rest.Scale, Is.EqualTo(1f).Within(0.01f));
            Assert.That(rest.Dim, Is.EqualTo(1f).Within(0.01f));
            Assert.That(rest.Panel, Is.EqualTo(1f).Within(0.01f));
            Assert.That(rest.Y, Is.EqualTo(30f).Within(0.01f));

            CardInspectPose bob = CardInspect.PoseAt(1f, 0.45f, true, 10f, -40f, 0.4f, 8f, 0f, 0f, 200f, 30f, 1f, 0f, 1f, 1f);
            Assert.That(System.Math.Abs(bob.Y - rest.Y), Is.GreaterThan(0.5f));
            Assert.That(System.Math.Abs(bob.Rotation), Is.GreaterThan(0.05f));
            Assert.That(System.Math.Abs(bob.Rotation), Is.LessThan(CardInspect.IdleTilt + 0.01f));
        }

        [Test]
        public void ClosingReturnsTheCardToItsOrigin()
        {
            CardInspectPose back = CardInspect.PoseAt(1f, 0f, false, 180f, 20f, 1f, 1.2f, 1f, 1f, 12f, -80f, 0.35f, -6f, 0f, 0f);
            Assert.That(back.X, Is.EqualTo(12f).Within(0.01f));
            Assert.That(back.Scale, Is.EqualTo(0.35f).Within(0.01f));
            Assert.That(back.Rotation, Is.EqualTo(-6f).Within(0.01f));
            Assert.That(back.Dim, Is.EqualTo(0f).Within(0.01f));
            Assert.That(back.Panel, Is.EqualTo(0f).Within(0.01f));
        }

        [Test]
        public void DragNeverOpensInspectAndHoldReleaseClosesIt()
        {
            var gesture = new CardInspectGesture();
            gesture.Press("h:ZEUS", 0f, 0f);
            gesture.Move(CardInspect.DragSlop + 4f, 0f);
            Assert.That(gesture.DragIntent, Is.True);
            Assert.That(gesture.HoldElapsed(), Is.EqualTo(CardInspectGestureResult.None));
            Assert.That(gesture.IsOpen, Is.False);
            gesture.BeginDrag();
            Assert.That(gesture.Release(true), Is.EqualTo(CardInspectGestureResult.None));
            Assert.That(gesture.IsOpen, Is.False);

            gesture.Press("h:ZEUS", 0f, 0f);
            Assert.That(gesture.HoldElapsed(), Is.EqualTo(CardInspectGestureResult.Opened));
            Assert.That(gesture.FromHold, Is.True);
            Assert.That(gesture.BlocksDrag, Is.True);
            Assert.That(gesture.Release(true), Is.EqualTo(CardInspectGestureResult.Closed));
            Assert.That(gesture.IsOpen, Is.False);
            Assert.That(gesture.BlocksDrag, Is.False);
        }

        [Test]
        public void ClickTogglesAndEscapeOrOutsideClosesWithoutDragging()
        {
            var gesture = new CardInspectGesture();
            gesture.Press("u:4", 3f, 3f);
            Assert.That(gesture.Release(true), Is.EqualTo(CardInspectGestureResult.Opened));
            Assert.That(gesture.Key, Is.EqualTo("u:4"));
            Assert.That(gesture.BlocksDrag, Is.False);

            gesture.Press("u:4", 3f, 3f);
            Assert.That(gesture.Release(true), Is.EqualTo(CardInspectGestureResult.Closed));

            gesture.Press("g:9", 0f, 0f);
            gesture.Release(true);
            Assert.That(gesture.IsOpen, Is.True);
            Assert.That(gesture.Key, Is.EqualTo("g:9"));
            Assert.That(gesture.RequestClose(), Is.EqualTo(CardInspectGestureResult.Closed));
            Assert.That(gesture.Release(true), Is.EqualTo(CardInspectGestureResult.None));
            Assert.That(gesture.IsOpen, Is.False);

            gesture.Press("h:A", 0f, 0f);
            gesture.Release(true);
            gesture.BeginDrag();
            Assert.That(gesture.IsOpen, Is.False);
        }

        [Test]
        public void FactsLabelStatsRarityAndGraveyardWithoutDismissingTheList()
        {
            CardInspectFacts board = CardInspect.Describe(
                "Hervor", "Norse", "Hero", "epic", 4, 3, 5,
                "Last deed.", "Strike", "Deal 2.", "Ward", "Grant Ward.",
                true, false);
            Assert.That(board.Name, Is.EqualTo("Hervor"));
            Assert.That(board.MetaLine, Is.EqualTo("NORSE   ·   HERO"));
            Assert.That(board.Rarity, Is.EqualTo("EPIC"));
            Assert.That(board.Cost, Is.EqualTo(4));
            Assert.That(board.PowerText, Is.EqualTo("3 / 5"));
            Assert.That(board.Banner, Is.EqualTo("READ ONLY"));
            Assert.That(board.Passive, Is.EqualTo("Last deed."));
            Assert.That(board.OffenseName, Is.EqualTo("Strike"));
            Assert.That(board.DefenseText, Is.EqualTo("Grant Ward."));

            CardInspectFacts fallen = CardInspect.Describe(
                "  ", "Greek", "Human", "common", -1, 2, 2,
                "", "", "", "Brace", "",
                false, true);
            Assert.That(fallen.Name, Is.EqualTo("Card"));
            Assert.That(fallen.ClassLabel, Is.EqualTo("MORTAL"));
            Assert.That(fallen.Rarity, Is.EqualTo("COMMON"));
            Assert.That(fallen.Cost, Is.EqualTo(0));
            Assert.That(fallen.PowerText, Is.EqualTo("2"));
            Assert.That(fallen.Banner, Is.EqualTo("GRAVEYARD"));
            Assert.That(fallen.Passive, Is.EqualTo("None."));
            Assert.That(fallen.OffenseName, Is.EqualTo("Offense"));
            Assert.That(fallen.OffenseText, Is.EqualTo("None."));
            Assert.That(fallen.DefenseText, Is.EqualTo("None."));

            CardInspectFacts enemyGrave = CardInspect.Describe(
                "Raider", "Norse", "God", "legendary", 6, 4, 4,
                "Oath.", "Raid", "Hit.", "Shield", "Block.",
                true, true);
            Assert.That(enemyGrave.Banner, Is.EqualTo("GRAVEYARD · READ ONLY"));
            Assert.That(enemyGrave.Rarity, Is.EqualTo("LEGENDARY"));
            Assert.That(CardInspect.CanInspect(false, false, true), Is.True);
            Assert.That(CardInspect.DismissesGraveyard(CardInspectCloseReason.Outside), Is.False);
            Assert.That(CardInspect.DismissesGraveyard(CardInspectCloseReason.Escape), Is.False);
            Assert.That(CardInspect.DismissesGraveyard(CardInspectCloseReason.HoldRelease), Is.False);
            Assert.That(CardInspect.DismissesGraveyard(CardInspectCloseReason.Toggle), Is.False);
            Assert.That(CardInspect.DismissesGraveyard(CardInspectCloseReason.Drag), Is.False);
            Assert.That(board.Tone, Is.EqualTo(PowerTone.Normal));
            board.BasePower = 5;
            Assert.That(board.Tone, Is.EqualTo(PowerTone.Damaged));
            board.BasePower = 2;
            Assert.That(board.Tone, Is.EqualTo(PowerTone.Buffed));
            board.BasePower = 3;
            Assert.That(board.Tone, Is.EqualTo(PowerTone.Normal));
        }

        [Test]
        public void WideAndTenBySixteenLayoutsKeepTheCardAndPanelOnScreen()
        {
            Fits(1920f, 1080f);
            Fits(1728f, 1080f);
            Fits(1920f, 1200f);
        }

        [Test]
        public void StretchAnchorsWouldCoverTheScreenButCenterAnchorsDoNot()
        {
            CardInspectLayout layout = CardInspect.Place(1920f, 1080f);
            float stretched = CardInspect.AnchoredSpan(1920f, 0f, 1f, layout.PanelWidth);
            float centered = CardInspect.AnchoredSpan(1920f, 0.5f, 0.5f, layout.PanelWidth);
            Assert.That(stretched, Is.GreaterThan(1920f));
            Assert.That(centered, Is.EqualTo(layout.PanelWidth).Within(0.01f));
            Assert.That(centered, Is.LessThan(960f));
            Assert.That(CardInspect.AnchoredSpan(1080f, 0.5f, 0.5f, layout.CardHeight), Is.EqualTo(layout.CardHeight).Within(0.01f));
        }

        static void Fits(float width, float height)
        {
            CardInspectLayout layout = CardInspect.Place(width, height);
            Assert.That(layout.CardWidth, Is.GreaterThan(120f));
            Assert.That(layout.CardHeight, Is.GreaterThan(160f));
            Assert.That(layout.PanelWidth, Is.GreaterThan(160f));
            Assert.That(layout.PanelHeight, Is.GreaterThan(200f));
            float halfW = width * 0.5f;
            float halfH = height * 0.5f;
            float cardLeft = layout.CardCenterX - layout.CardWidth * 0.5f;
            float cardRight = layout.CardCenterX + layout.CardWidth * 0.5f;
            float cardTop = layout.CardCenterY + layout.CardHeight * 0.5f;
            float cardBottom = layout.CardCenterY - layout.CardHeight * 0.5f;
            float panelLeft = layout.PanelCenterX - layout.PanelWidth * 0.5f;
            float panelRight = layout.PanelCenterX + layout.PanelWidth * 0.5f;
            float panelTop = layout.PanelCenterY + layout.PanelHeight * 0.5f;
            float panelBottom = layout.PanelCenterY - layout.PanelHeight * 0.5f;
            Assert.That(cardLeft, Is.GreaterThan(-halfW + 12f));
            Assert.That(cardRight, Is.LessThan(halfW - 12f));
            Assert.That(cardTop, Is.LessThan(halfH - 12f));
            Assert.That(cardBottom, Is.GreaterThan(-halfH + 12f));
            Assert.That(panelLeft, Is.GreaterThan(-halfW + 12f));
            Assert.That(panelRight, Is.LessThan(halfW - 12f));
            Assert.That(panelTop, Is.LessThan(halfH - 12f));
            Assert.That(panelBottom, Is.GreaterThan(-halfH + 12f));
            bool apart = cardRight < panelLeft - 8f || panelRight < cardLeft - 8f
                || cardBottom > panelTop + 8f || panelBottom > cardTop + 8f;
            Assert.That(apart, Is.True);
        }
    }
}
