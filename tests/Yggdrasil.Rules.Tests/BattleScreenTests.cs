#nullable disable // Ported from the Unity client. Field layout matches the authored assets.
using System;
using NUnit.Framework;
using Yggdrasil.Rules;

namespace Yggdrasil.Rules.Tests
{
    [TestFixture]
    public class BattleScreenTests
    {
        [Test]
        public void LayoutMatchesTheWireframe()
        {
            Assert.That(BattleLayout.ReferenceWidth, Is.EqualTo(1920));
            Assert.That(BattleLayout.ReferenceHeight, Is.EqualTo(1080));
            Assert.That(BattleLayout.LaneWidth, Is.EqualTo(1816f));
            Assert.That(BattleLayout.LaneTops, Is.EqualTo(new[] { 92f, 252f, 468f, 628f }));
            Assert.That(BattleLayout.ClashY, Is.EqualTo(438f));
            Assert.That(BattleLayout.LaneCenterX, Is.EqualTo(948f));
            Assert.That(BattleLayout.HandCardWidth, Is.EqualTo(140f));
            Assert.That(BattleLayout.HandCardHeight, Is.EqualTo(196f));
            Assert.That(BattleLayout.BoardCardWidth, Is.EqualTo(100f));
            Assert.That(BattleLayout.BoardCardHeight, Is.EqualTo(140f));
            Assert.That(BattlePalette.Gold.Hex, Is.EqualTo("E7C372"));
            Assert.That(BattlePalette.Norse.Hex, Is.EqualTo("9FC4DD"));
            Assert.That(BattlePalette.Energy.Hex, Is.EqualTo("4FD2FF"));
            Assert.That(BattlePalette.Ink.Hex, Is.EqualTo("070B16"));

            float x, y, rotation;
            BattleLayout.HandCard(0, 5, out x, out y, out rotation);
            Assert.That(x, Is.EqualTo(960f - 70f + -2f * 158f));
            Assert.That(y, Is.EqualTo(826f + 16f));
            Assert.That(rotation, Is.EqualTo(-6f));
            BattleLayout.OpponentBack(3, 6, true, out x, out y, out rotation);
            Assert.That(y, Is.EqualTo(-15f));
            Assert.That(BattleLayout.BoardCardLeft(0, 3), Is.EqualTo(948f - 40f - (344f / 2f)));
            Assert.That(BattleLayout.EngineLane(BattleRow.OpponentDefense), Is.EqualTo(0));
            Assert.That(BattleLayout.EngineLane(BattleRow.OpponentOffense), Is.EqualTo(1));
            Assert.That(BattleLayout.EngineLane(BattleRow.PlayerOffense), Is.EqualTo(1));
            Assert.That(BattleLayout.EngineLane(BattleRow.PlayerDefense), Is.EqualTo(0));
        }

        [Test]
        public void WireframeFramesKeepTheApprovedLaneOrderAndScores()
        {
            BattleSnapshot idle = BattleProjection.Wireframe(BattleFrame.Idle);
            Assert.That(idle.Lanes[0].Row, Is.EqualTo(BattleRow.OpponentDefense));
            Assert.That(idle.Lanes[1].Row, Is.EqualTo(BattleRow.OpponentOffense));
            Assert.That(idle.Lanes[2].Row, Is.EqualTo(BattleRow.PlayerOffense));
            Assert.That(idle.Lanes[3].Row, Is.EqualTo(BattleRow.PlayerDefense));
            Assert.That(idle.Lanes[0].Score, Is.EqualTo(6));
            Assert.That(idle.Lanes[1].Score, Is.EqualTo(8));
            Assert.That(idle.Lanes[2].Score, Is.EqualTo(6));
            Assert.That(idle.Lanes[3].Score, Is.EqualTo(7));
            Assert.That(idle.Lanes[0].Leading, Is.False);
            Assert.That(idle.Lanes[1].Leading, Is.True);
            Assert.That(idle.Lanes[2].Leading, Is.False);
            Assert.That(idle.Lanes[3].Leading, Is.True);
            Assert.That(idle.Lanes[0].Cards[0].Ward, Is.True);
            Assert.That(idle.Lanes[2].Cards[0].God, Is.True);
            Assert.That(idle.PlayerGlory, Is.EqualTo(1));
            Assert.That(idle.OpponentGlory, Is.EqualTo(1));
            Assert.That(idle.Round, Is.EqualTo(5));
            Assert.That(idle.TurnLabel, Is.EqualTo("YOUR TURN"));
            Assert.That(idle.PlayerEnergy.Orb, Is.EqualTo("4/5"));
            Assert.That(idle.PlayerEnergy.BankFilled, Is.EqualTo(1));
            Assert.That(idle.OpponentEnergy.RoundFilled, Is.EqualTo(3));
            Assert.That(idle.Hand.Count, Is.EqualTo(5));
            Assert.That(idle.ShowTurnPill, Is.True);
            Assert.That(idle.LogOpen, Is.False);

            BattleSnapshot play = BattleProjection.Wireframe(BattleFrame.Play);
            Assert.That(play.ShowTurnPill, Is.False);
            Assert.That(play.Lanes[2].Highlight, Is.True);
            Assert.That(play.Lanes[2].Ghost, Is.True);
            Assert.That(play.Lanes[2].PreviewScore, Is.EqualTo(10));
            Assert.That(play.Lanes[1].Dim, Is.EqualTo(BattleDim.Soft));
            Assert.That(play.Lanes[0].Dim, Is.EqualTo(BattleDim.Dim));
            Assert.That(play.Lanes[1].PreviewScore, Is.EqualTo(5));
            Assert.That(play.Lanes[1].Cards[1].StrikeAmount, Is.EqualTo(3));
            Assert.That(play.PreviewEnergy, Is.True);
            Assert.That(play.PlayerEnergyPreview.RoundFilled, Is.EqualTo(0));
            Assert.That(play.PlayerEnergyPreview.BankFilled, Is.EqualTo(1));
            Assert.That(play.Dragged.ArtKey, Is.EqualTo("achilles-portrait-v1"));
            Assert.That(play.Hand.Count, Is.EqualTo(4));

            BattleSnapshot log = BattleProjection.Wireframe(BattleFrame.Log);
            Assert.That(log.LogOpen, Is.True);
            Assert.That(log.TurnLabel, Is.EqualTo("INGRID'S TURN"));
            Assert.That(log.RaisedOpponentCard, Is.EqualTo(3));
            Assert.That(log.OpponentEnergy.Orb, Is.EqualTo("1/5"));
            Assert.That(log.Log.Count, Is.EqualTo(5));
            Assert.That(log.Log[4].Checkpoint, Is.True);
            Assert.That(log.Lanes[2].Dim, Is.EqualTo(BattleDim.Soft));
        }

        [Test]
        public void RoundEnergyPipsFollowTheSingleEnginePool()
        {
            EnergyView four = EnergyView.FromEngine(4, true);
            Assert.That(four.Orb, Is.EqualTo("4/5"));
            Assert.That(four.RoundFilled, Is.EqualTo(4));
            Assert.That(four.BankFilled, Is.EqualTo(0));
            EnergyView banked = EnergyView.FromEngine(6, true);
            Assert.That(banked.RoundFilled, Is.EqualTo(5));
            Assert.That(banked.BankFilled, Is.EqualTo(1));
            Assert.That(banked.Orb, Is.EqualTo("5+1"));
            EnergyView full = EnergyView.FromEngine(7, true);
            Assert.That(full.BankFilled, Is.EqualTo(2));
            Assert.That(full.RoundFilled, Is.EqualTo(5));
            Assert.That(full.Orb, Is.EqualTo("5+2"));
            EnergyView legacy = EnergyView.FromEngine(10, false);
            Assert.That(legacy.Orb, Is.EqualTo("10"));
            Assert.That(legacy.BankFilled, Is.EqualTo(0));
        }

        [Test]
        public void DefenseLaneSubmitsTheDefenseAbility()
        {
            var rules = new CardRules("T", "SCOUT", "GREEK", "Human", 1, 2,
                new DamageCardAbility("Strike", CardTargetScope.SourceLaneEnemies, DamageType.Physical, 1),
                new ProtectionCardAbility("Guard", CardTargetScope.SourceLaneAllies, true, 0));
            Assert.That(BattlePlayRouter.ModeFor(BattleRow.PlayerOffense), Is.EqualTo(PlayMode.Offense));
            Assert.That(BattlePlayRouter.ModeFor(BattleRow.PlayerDefense), Is.EqualTo(PlayMode.Support));
            Assert.That(rules.Ability(BattlePlayRouter.ModeFor(BattleRow.PlayerOffense)), Is.SameAs(rules.Offense));
            Assert.That(rules.Ability(BattlePlayRouter.ModeFor(BattleRow.PlayerDefense)), Is.SameAs(rules.Defense));
            Assert.That(BattlePlayRouter.ActionText("Athena", PlayMode.Support), Is.EqualTo("Athena → Defense"));
        }

        [Test]
        public void PreviewDamageUsesTheEngineAndDoesNotMutateTheUnit()
        {
            var warded = new UnitState { Power = 5, Ward = true };
            Assert.That(BattlePlayRouter.PreviewDamage(warded, 3, DamageType.Physical), Is.EqualTo(0));
            Assert.That(warded.Power, Is.EqualTo(5));
            Assert.That(warded.Ward, Is.True);
            var armored = new UnitState { Power = 5, Armor = 2 };
            Assert.That(BattlePlayRouter.PreviewDamage(armored, 3, DamageType.Physical), Is.EqualTo(1));
            Assert.That(armored.Power, Is.EqualTo(5));
            var immune = new UnitState { Power = 5, LightningImmune = true };
            Assert.That(BattlePlayRouter.PreviewDamage(immune, 4, DamageType.Lightning), Is.EqualTo(0));
            var open = new UnitState { Power = 4 };
            Assert.That(BattlePlayRouter.PreviewDamage(open, 3, DamageType.Physical), Is.EqualTo(3));
        }

        [Test]
        public void CheckpointGloryIsPresentationOnlyAndCountsEachRoundOnce()
        {
            var glory = new CheckpointGlory();
            glory.Observe(3, 9, 0, 9, 0);
            Assert.That(glory.Player, Is.EqualTo(0));
            glory.Observe(4, 5, 3, 2, 2);
            glory.Observe(4, 9, 0, 0, 9);
            Assert.That(glory.Player, Is.EqualTo(1));
            Assert.That(glory.Opponent, Is.EqualTo(0));
            glory.Observe(7, 1, 4, 2, 8);
            Assert.That(glory.Player, Is.EqualTo(1));
            Assert.That(glory.Opponent, Is.EqualTo(2));
        }

        [Test]
        public void EngineAllowsAnotherPlayInTheSameRound()
        {
            CardRules first = Strike("T1");
            CardRules second = Strike("T2");
            var state = new BoardState(new[] { first, second }, 2, 4, true);
            Assert.That(state.Energy, Is.EqualTo(5));
            Assert.That(state.Round, Is.EqualTo(1));
            Assert.That(BattlePlayRouter.TryPlay(state, "T1", BattleRow.PlayerOffense, 0, out string error), Is.True, error);
            UnitState target = state.Units.Find(unit => !unit.IsPlayer && unit.Lane == 1 && state.CanTarget(unit));
            Assert.That(target, Is.Not.Null);
            Assert.That(BattlePlayRouter.TryTarget(state, target.Id), Is.True);
            Assert.That(state.Phase, Is.EqualTo(BattlePhase.Ready).Or.EqualTo(BattlePhase.Complete).Or.EqualTo(BattlePhase.SecondaryTarget));
            if (state.Phase == BattlePhase.SecondaryTarget)
                BattlePlayRouter.TryFinish(state);
            Assert.That(BattlePlayRouter.TryPlay(state, "T2", BattleRow.PlayerDefense, 0, out error), Is.True, error);
            Assert.That(state.Round, Is.EqualTo(1));
            Assert.That(state.CompletedPlays, Is.GreaterThanOrEqualTo(1));
            Assert.That(state.Energy, Is.LessThan(5));
        }

        [Test]
        public void IllegalLaneDoesNotSpendEnergy()
        {
            var needy = new CardRules("NEED", "AEGIS", "GREEK", "Human", 1, 2,
                new DamageCardAbility("Strike", CardTargetScope.SourceLaneEnemies, DamageType.Physical, 1),
                new ProtectionCardAbility("Guard", CardTargetScope.SourceLaneAllies, true, 0, 1, 1));
            var state = new BoardState(new[] { needy }, 2, 4, true);
            state.Units.RemoveAll(unit => unit.IsPlayer && unit.Lane == 0);
            int energy = state.Energy;
            Assert.That(BattlePlayRouter.TryPlay(state, "NEED", BattleRow.PlayerDefense, 0, out _), Is.False);
            Assert.That(state.Energy, Is.EqualTo(energy));
            Assert.That(state.Hand.Exists(card => card.CardId == "NEED"), Is.True);
            Assert.That(state.Phase, Is.EqualTo(BattlePhase.Ready));
        }

        [Test]
        public void LegacySandboxCannotPassBecauseTheEngineHasNoRoundClock()
        {
            var legacy = new BoardState();
            Assert.That(legacy.UsesRoundEnergy, Is.False);
            Assert.That(legacy.Energy, Is.EqualTo(10));
            Assert.That(BattlePlayRouter.CanPass(legacy), Is.False);
            Assert.That(BattlePlayRouter.Pass(legacy), Is.False);
            Assert.That(legacy.Round, Is.EqualTo(1));
        }

        [Test]
        public void PassAdvancesTheEngineRoundAndBanksLeftoverEnergy()
        {
            var state = new BoardState(new[] { Strike("T1") }, 2, 4, true);
            Assert.That(BattlePlayRouter.CanPass(state), Is.True);
            Assert.That(BattlePlayRouter.Pass(state), Is.True);
            Assert.That(state.Round, Is.EqualTo(2));
            Assert.That(state.Energy, Is.EqualTo(7));
        }

        [Test]
        public void LiveProjectionReadsEngineScoresAndLaneOrder()
        {
            var state = new BoardState(new[] { Strike("T1") }, 2, 4, true);
            var snap = BattleProjection.From(state, new CheckpointGlory(), new BattleLog(), "Wanderer", "Ingrid", null, null);
            Assert.That(snap.Lanes[0].Row, Is.EqualTo(BattleRow.OpponentDefense));
            Assert.That(snap.Lanes[1].Row, Is.EqualTo(BattleRow.OpponentOffense));
            Assert.That(snap.Lanes[2].Score, Is.EqualTo(state.Score(true, 1)));
            Assert.That(snap.Lanes[3].Score, Is.EqualTo(state.Score(true, 0)));
            Assert.That(snap.Lanes[0].Score, Is.EqualTo(state.Score(false, 0)));
            Assert.That(snap.PlayerEnergy.Spendable, Is.EqualTo(5));
            Assert.That(snap.Hand.Count, Is.EqualTo(1));
            Assert.That(snap.Hand[0].Playable, Is.True);
            Assert.That(snap.PassEnabled, Is.True);
        }

        [Test]
        public void MirroredTurnsSpendOneCardThenRestoreEnergyWhenTheRoundCloses()
        {
            CardRules first = Ready("A", 2);
            CardRules second = Ready("B", 2);
            var state = new BoardState(new[] { first, second }, 2, 4, true, true);
            Assert.That(state.Energy, Is.EqualTo(5));
            Assert.That(state.OpponentEnergy, Is.EqualTo(5));
            Assert.That(Play(state, "A", BattleRow.PlayerOffense), Is.True);
            Assert.That(state.Energy, Is.EqualTo(3));
            Assert.That(state.Round, Is.EqualTo(1));
            Assert.That(state.PlayerHasActedThisRound, Is.True);
            Assert.That(state.OpponentResponsePending, Is.True);
            Assert.That(Play(state, "B", BattleRow.PlayerOffense), Is.False);
            Assert.That(state.BeginOpponentTurn(), Is.True);
            Assert.That(state.OpponentEnergy, Is.EqualTo(5));
            Assert.That(state.PassOpponentTurn(), Is.True);
            Assert.That(state.Energy, Is.EqualTo(3));
            Assert.That(state.Round, Is.EqualTo(1));
            Assert.That(state.BothSidesHaveActed, Is.True);
            Assert.That(state.AdvanceRound(), Is.True);
            Assert.That(state.Round, Is.EqualTo(2));
            Assert.That(state.Energy, Is.EqualTo(7));
            Assert.That(state.OpponentEnergy, Is.EqualTo(7));
            Assert.That(state.PlayerHasActedThisRound, Is.False);

            var restored = BattleProjection.From(state, new CheckpointGlory(), new BattleLog(), "Wanderer", "Ingrid", null, null);
            Assert.That(restored.PlayerEnergy.Spendable, Is.EqualTo(7));
            Assert.That(restored.PlayerEnergy.BankFilled, Is.EqualTo(2));
            Assert.That(restored.PlayerEnergy.Orb, Is.EqualTo("5+2"));
            Assert.That(restored.PlayerTurn, Is.True);
            Assert.That(restored.Hand.Find(card => card.CardId == "B").Playable, Is.True);

            Assert.That(Play(state, "B", BattleRow.PlayerOffense), Is.True);
            Assert.That(state.Energy, Is.EqualTo(5));
            Assert.That(state.Round, Is.EqualTo(2));
            Assert.That(Play(state, "A", BattleRow.PlayerDefense), Is.False);
            Assert.That(state.BeginOpponentTurn(), Is.True);
            Assert.That(state.OpponentEnergy, Is.EqualTo(7));
            Assert.That(state.SelectCard("A"), Is.True);
            Assert.That(state.SelectMode(PlayMode.Support), Is.True);
            Assert.That(state.DeployInserted(0, 0, out _), Is.True);
            Assert.That(state.ActingPlayer, Is.True);
            Assert.That(state.Energy, Is.EqualTo(5));
            Assert.That(state.OpponentEnergy, Is.EqualTo(5));
            Assert.That(state.AdvanceRound(), Is.True);
            Assert.That(state.Round, Is.EqualTo(3));
            Assert.That(state.Energy, Is.EqualTo(7));
            Assert.That(state.OpponentEnergy, Is.EqualTo(7));
        }

        [Test]
        public void SpendingTheWholeGrantOpensTheNextRoundAtFive()
        {
            CardRules costly = Ready("SPEND", 5);
            var state = new BoardState(new[] { costly, Ready("LEFT", 1) }, 2, 4, true, true);
            Assert.That(Play(state, "SPEND", BattleRow.PlayerOffense), Is.True);
            Assert.That(state.Energy, Is.EqualTo(0));
            Assert.That(state.BeginOpponentTurn(), Is.True);
            Assert.That(state.PassOpponentTurn(), Is.True);
            Assert.That(state.Energy, Is.EqualTo(0));
            Assert.That(Play(state, "LEFT", BattleRow.PlayerOffense), Is.False);
            Assert.That(state.AdvanceRound(), Is.True);
            Assert.That(state.Round, Is.EqualTo(2));
            Assert.That(state.Energy, Is.EqualTo(5));
            var snap = BattleProjection.From(state, new CheckpointGlory(), new BattleLog(), "Wanderer", "Ingrid", null, null);
            Assert.That(snap.Hand.Find(card => card.CardId == "LEFT").Playable, Is.True);
            Assert.That(snap.PlayerEnergy.Orb, Is.EqualTo("5/5"));
            Assert.That(snap.PlayerEnergy.BankFilled, Is.EqualTo(0));
        }

        [Test]
        public void PassingGivesTheOpponentTheirCardBeforeTheRoundCloses()
        {
            var state = new BoardState(new[] { Ready("A", 2), Ready("B", 1) }, 2, 4, true, true);
            Assert.That(BattlePlayRouter.Pass(state), Is.True);
            Assert.That(state.Round, Is.EqualTo(1));
            Assert.That(state.Energy, Is.EqualTo(5));
            Assert.That(state.OpponentResponsePending, Is.True);
            Assert.That(state.BeginOpponentTurn(), Is.True);
            Assert.That(state.SelectCard("A"), Is.True);
            Assert.That(state.SelectMode(PlayMode.Support), Is.True);
            Assert.That(state.DeployInserted(0, 0, out _), Is.True);
            Assert.That(state.OpponentEnergy, Is.EqualTo(3));
            Assert.That(state.AdvanceRound(), Is.True);
            Assert.That(state.Round, Is.EqualTo(2));
            Assert.That(state.Energy, Is.EqualTo(7));
            Assert.That(state.OpponentEnergy, Is.EqualTo(7));
            Assert.That(state.ActingPlayer, Is.True);
        }

        [Test]
        public void UnaffordableCardsAreNotPlayableUntilEnergyReturns()
        {
            var state = new BoardState(new[] { Ready("CHEAP", 4), Ready("DEAR", 2) }, 2, 4, true);
            Assert.That(Play(state, "CHEAP", BattleRow.PlayerOffense), Is.True);
            if (state.Phase == BattlePhase.PrimaryTarget)
            {
                UnitState target = state.Units.Find(unit => state.CanTarget(unit));
                Assert.That(target, Is.Not.Null);
                Assert.That(BattlePlayRouter.TryTarget(state, target.Id), Is.True);
            }
            Assert.That(state.Energy, Is.EqualTo(1));
            var spent = BattleProjection.From(state, new CheckpointGlory(), new BattleLog(), "Wanderer", "Ingrid", null, null);
            Assert.That(spent.Hand.Find(card => card.CardId == "DEAR").Playable, Is.False);
            Assert.That(spent.Hand.Find(card => card.CardId == "DEAR").Cost, Is.GreaterThan(spent.PlayerEnergy.Spendable));
            Assert.That(state.AdvanceRound(), Is.True);
            var next = BattleProjection.From(state, new CheckpointGlory(), new BattleLog(), "Wanderer", "Ingrid", null, null);
            Assert.That(state.Energy, Is.EqualTo(6));
            Assert.That(next.Hand.Find(card => card.CardId == "DEAR").Playable, Is.True);
        }

        [Test]
        public void DraggingHighlightsLegalLanesAndEveryValidTarget()
        {
            CardRules strike = new CardRules("HIT", "ARCHER", "GREEK", "Human", 1, 2,
                new DamageCardAbility("Javelin", CardTargetScope.SourceLaneEnemies, DamageType.Physical, 3),
                new ProtectionCardAbility("Guard", CardTargetScope.SourceLaneAllies, true, 0));
            var state = new BoardState(new[] { strike }, 2, 4, true, true);
            state.Units.Add(new UnitState { Id = 50, IsPlayer = false, Lane = 1, Slot = 2, Power = 4, MaximumPower = 4, CardId = "EN", Name = "RAIDER", ClassTag = "Human" });
            state.Units.Add(new UnitState { Id = 51, IsPlayer = false, Lane = 0, Slot = 2, Power = 4, MaximumPower = 4, CardId = "EN2", Name = "GUARD", ClassTag = "Human" });
            var open = BattleProjection.From(state, new CheckpointGlory(), new BattleLog(), "Wanderer", "Ingrid", null, null);
            BattlePlayRouter.ApplyDrag(open, state, "HIT", null, 0);
            Assert.That(Lane(open, BattleRow.PlayerOffense).Highlight, Is.True);
            Assert.That(Lane(open, BattleRow.PlayerDefense).Highlight, Is.True);
            Assert.That(Lane(open, BattleRow.OpponentOffense).Cards.Find(card => card.UnitId == 50).Targeted, Is.True);
            Assert.That(Lane(open, BattleRow.OpponentOffense).Cards.Find(card => card.UnitId == 50).StrikeAmount, Is.Null);
            Assert.That(Lane(open, BattleRow.OpponentDefense).Cards[0].Targeted, Is.False);

            var snap = BattleProjection.From(state, new CheckpointGlory(), new BattleLog(), "Wanderer", "Ingrid", null, null);
            BattlePlayRouter.ApplyDrag(snap, state, "HIT", BattleRow.PlayerOffense, 0);
            Assert.That(Lane(snap, BattleRow.PlayerOffense).Highlight, Is.True);
            Assert.That(Lane(snap, BattleRow.PlayerDefense).Highlight, Is.True);
            Assert.That(Lane(snap, BattleRow.PlayerOffense).Ghost, Is.True);
            Assert.That(Lane(snap, BattleRow.OpponentOffense).Highlight, Is.False);
            BattleCardView struck = Lane(snap, BattleRow.OpponentOffense).Cards.Find(card => card.UnitId == 50);
            Assert.That(struck.Targeted, Is.True);
            Assert.That(struck.StrikeAmount, Is.EqualTo(3));
            Assert.That(Lane(snap, BattleRow.OpponentDefense).Cards[0].Targeted, Is.False);

            CardRules costly = Ready("RICH", 9);
            var poor = new BoardState(new[] { costly }, 2, 4, true, true);
            poor.Units.Add(new UnitState { Id = 50, IsPlayer = false, Lane = 1, Slot = 2, Power = 4, MaximumPower = 4, CardId = "EN", Name = "RAIDER" });
            var quiet = BattleProjection.From(poor, new CheckpointGlory(), new BattleLog(), "Wanderer", "Ingrid", null, null);
            BattlePlayRouter.ApplyDrag(quiet, poor, "RICH", BattleRow.PlayerOffense, 0);
            Assert.That(Lane(quiet, BattleRow.PlayerOffense).Highlight, Is.False);
            Assert.That(Lane(quiet, BattleRow.OpponentOffense).Cards[0].Targeted, Is.False);
        }

        [Test]
        public void InspectionTextCoversStatsPassiveOffenseAndDefense()
        {
            Assert.That(CardInspect.CanInspect(false, false), Is.False);
            Assert.That(CardInspect.CanInspect(true, false), Is.True);
            Assert.That(CardInspect.CanInspect(false, true), Is.True);
            string text = CardInspect.Format("ACHILLES", "Hero", 4, 3, 4, "Glory when he strikes.", "Spear", "Deal 4.", "Shield", "Grant Ward.");
            Assert.That(text, Does.Contain("ACHILLES"));
            Assert.That(text, Does.Contain("Energy cost 4"));
            Assert.That(text, Does.Contain("Power 3 / 4"));
            Assert.That(text, Does.Contain("PASSIVE"));
            Assert.That(text, Does.Contain("Glory when he strikes."));
            Assert.That(text, Does.Contain("OFFENSE"));
            Assert.That(text, Does.Contain("Spear"));
            Assert.That(text, Does.Contain("Deal 4."));
            Assert.That(text, Does.Contain("DEFENSE"));
            Assert.That(text, Does.Contain("Grant Ward."));
            Assert.That(CardInspect.Format("FARMER", "Human", 1, 2, 2, "", "Swing", "", "Brace", ""), Does.Contain("None."));
        }

        static bool Play(BoardState state, string id, BattleRow row)
        {
            return BattlePlayRouter.TryPlay(state, id, row, 0, out _);
        }

        static BattleLaneView Lane(BattleSnapshot snap, BattleRow row)
        {
            return snap.Lanes.Find(lane => lane.Row == row);
        }

        static CardRules Ready(string id, int cost)
        {
            return new CardRules(id, id, "GREEK", "Human", cost, 2,
                new DamageCardAbility("Strike", CardTargetScope.SourceLaneEnemies, DamageType.Physical, 1, 0, 1, false, 0, 0, 0),
                new ProtectionCardAbility("Guard", CardTargetScope.SourceLaneAllies, true, 0));
        }

        static CardRules Strike(string id)
        {
            return new CardRules(id, id, "GREEK", "Human", 1, 2,
                new DamageCardAbility("Strike", CardTargetScope.SourceLaneEnemies, DamageType.Physical, 1),
                new ProtectionCardAbility("Guard", CardTargetScope.SourceLaneAllies, true, 0));
        }
    }
}
