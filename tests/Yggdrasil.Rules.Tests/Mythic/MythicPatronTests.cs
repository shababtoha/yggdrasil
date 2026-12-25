#nullable disable
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Yggdrasil.Rules.Mythic;

namespace Yggdrasil.Rules.Tests.Mythic
{
    /// <summary>The God system: patron picks and placement, the 19 patron passives, Divine Favour, Offense reach and Janus.</summary>
    public class MythicPatronTests
    {
        static Arena WithPatron(int seat, int lane, string god)
        {
            var a = new Arena();
            a.M.SetPatronForTest(seat, lane, god);
            return a;
        }

        static void Hit(Arena a, int bySeat, MythicUnit target, int amount, DamageKind kind = DamageKind.Physical) =>
            a.M.DealDamage(null, bySeat, target, amount, kind, DamageFlags.None, "t");

        static void Settle(Arena a)
        {
            while (a.M.Pending != null) a.M.Choose(a.M.Pending.Seat, a.M.Pending.Options.Take(a.M.Pending.Min).ToArray());
        }

        static int Fired(Arena a, string god) => a.All(MythicEventKind.PatronPassive).Count(e => e.CardId == god);

        // ------------------------------------------------------------ setup

        [Test]
        public void EachSeatPlacesTwoPatronsAndKeepsTheRestAsAPantheon()
        {
            var m = new MythicMatch(MythicDecks.Match(MythicCatalog.Greek, MythicCatalog.Norse, 3, firstSeat: 0));
            Assert.That(m.Seats[0].Patrons, Is.EqualTo(new[] { MythicMatch.Athena, MythicMatch.Zeus }));
            Assert.That(m.Seats[1].Patrons, Is.EqualTo(new[] { MythicMatch.Hel, MythicMatch.Baldr }));
            Assert.That(m.Seats[0].PantheonCount, Is.EqualTo(2), "The starter deck's two other Gods.");
            Assert.That(m.Seats[1].PantheonCount, Is.EqualTo(2));
            Assert.That(m.Units, Is.Empty, "Patrons are not units: no Power, nothing can target them.");
            Assert.That(m.Seats.SelectMany(s => s.Hand.Concat(s.Deck)).Any(c => c.Card.IsGod), Is.False, "No Gods in decks or hands at the start.");
            Assert.That(MythicDecks.StarterPatrons(MythicCatalog.Roman), Is.EqualTo(new[] { MythicMatch.Jupiter, MythicMatch.Neptune }));
        }

        [Test]
        public void PatronPicksAreValidated()
        {
            Assert.That(MythicMatch.ValidatePatrons(new[] { "GR15", "GR17" }), Is.Null);
            Assert.That(MythicMatch.ValidatePatrons(new[] { "GR15", "GR15" }), Is.Not.Null);
            Assert.That(MythicMatch.ValidatePatrons(new[] { "GR15", "NO15" }), Does.Contain("one faction"));
            Assert.That(MythicMatch.ValidatePatrons(new[] { "GR15", "GR01" }), Does.Contain("not a God"));
            Assert.That(MythicMatch.ValidatePatrons(new[] { "GR15" }), Is.Not.Null);
            var setup = MythicDecks.Match(MythicCatalog.Greek, MythicCatalog.Norse, 1);
            setup.Seats[1].Gods = new List<string> { "NO15", "RO15" };
            Assert.That(MythicMatch.Validate(setup), Does.StartWith("Seat 1"));
            setup.Seats[1].Gods = new List<string> { "RO15", "RO16" };
            Assert.That(MythicMatch.Validate(setup), Does.Contain("this deck is ROMAN"), "Norse deck, Roman patrons.");
        }

        [Test]
        public void EveryGodHasAPatronPassiveAndTheFourReplacedOnesAreOffTheCards()
        {
            foreach (MythicCard god in MythicCatalog.All.Where(c => c.IsGod))
            {
                Assert.That(god.PatronName, Is.Not.Empty, god.Name);
                Assert.That(god.PatronText, Is.Not.Empty, god.Name);
            }
            foreach (string id in new[] { MythicMatch.Hades, MythicMatch.Freyja, MythicMatch.Mars, MythicMatch.Janus })
                Assert.That(MythicCatalog.Get(id).PassiveText, Is.Empty, id);
        }

        // ------------------------------------------------------------ Divine Favour

        static void LoseRoundAsSeatZero(MythicMatch m)
        {
            int round = m.Round;
            bool played = false;
            for (int guard = 0; guard < 200 && !m.Over && m.Round == round; guard++)
            {
                if (m.Pending != null)
                {
                    ChoiceRequest p = m.Pending;
                    Assert.That(m.Choose(p.Seat, p.Options.Take(p.Min).ToArray()).Ok, Is.True);
                }
                else if (m.ActiveSeat == 0) Assert.That(m.Pass(0).Ok, Is.True);
                else if (!played)
                {
                    PlayOption play = m.LegalPlays(1).First(o => o.Lane == 1);
                    Assert.That(m.Play(1, play.CardInstanceId, play.Lane, play.Stance).Ok, Is.True);
                    played = true;
                }
                else Assert.That(m.Pass(1).Ok, Is.True);
            }
        }

        [Test]
        public void TheRoundLoserTakesARandomGodFromItsPantheonAtMostTwice()
        {
            var m = new MythicMatch(MythicDecks.Match(MythicCatalog.Roman, MythicCatalog.Greek, 9, firstSeat: 0));
            for (int i = 0; i < 3; i++)
            {
                LoseRoundAsSeatZero(m);
                Assert.That(m.Rounds.Last().Winner, Is.EqualTo(1));
            }
            Assert.That(m.Seats[0].FavoursReceived, Is.EqualTo(2));
            Assert.That(m.Seats[0].PantheonCount, Is.EqualTo(0), "Both of the starter deck's Gods were given.");
            List<MythicHandCard> gods = m.Seats[0].Hand.Where(c => c.Card.IsGod).ToList();
            Assert.That(gods.Count, Is.EqualTo(2));
            Assert.That(gods.All(g => g.Card.Faction == MythicCatalog.Roman && !m.Seats[0].Patrons.Contains(g.CardId)), Is.True);
            Assert.That(m.Seats[1].FavoursReceived, Is.EqualTo(0), "Only the loser is favoured.");
            List<MythicEvent> favours = m.Events.Where(e => e.Kind == MythicEventKind.DivineFavour).ToList();
            Assert.That(favours.Count, Is.EqualTo(2));
            Assert.That(favours.All(e => e.CardOwner == 0 && e.IsVisibleTo(1) && !e.ShowsCardTo(1) && e.ShowsCardTo(0)), Is.True);
            Assert.That(favours.All(e => !e.PublicText.Contains(MythicCatalog.Get(e.CardId).Name)), Is.True);
            Assert.That(MythicSnapshot.For(m, 0).Seats[0].FavoursLeft, Is.EqualTo(0));

            var replay = MythicMatch.Replay(m.Setup, m.Actions);
            Assert.That(replay.Seats[0].Hand.Select(c => c.CardId), Is.EqualTo(m.Seats[0].Hand.Select(c => c.CardId)), "Favour is seeded and replays.");
        }

        [Test]
        public void DivineFavourGivesOnlyGodsFromTheDeck()
        {
            var setup = MythicDecks.Match(MythicCatalog.Roman, MythicCatalog.Greek, 9, firstSeat: 0);
            setup.DeckRules.DeckSize = null; // a deck with fewer Gods than the starter's
            setup.Seats[0].DeckGods = new List<string> { MythicMatch.Mars };
            var m = new MythicMatch(setup);
            Assert.That(m.Seats[0].PantheonCount, Is.EqualTo(1));
            for (int i = 0; i < 2; i++) LoseRoundAsSeatZero(m);
            Assert.That(m.Seats[0].Hand.Where(c => c.Card.IsGod).Select(c => c.CardId), Is.EqualTo(new[] { MythicMatch.Mars }));
            Assert.That(m.Seats[0].FavoursReceived, Is.EqualTo(1), "Nothing left to give after Mars: no Favour.");
            Assert.That(m.Events.Count(e => e.Kind == MythicEventKind.DivineFavour), Is.EqualTo(1));
            Assert.That(MythicSnapshot.For(m, 0).Seats[0].FavoursLeft, Is.EqualTo(0));
        }

        [Test]
        public void ADeckWithNoOtherGodsGetsNoFavour()
        {
            var setup = MythicDecks.Match(MythicCatalog.Roman, MythicCatalog.Greek, 9, firstSeat: 0);
            setup.DeckRules.DeckSize = null; // a deck with fewer Gods than the starter's
            setup.Seats[0].DeckGods = new List<string>();
            var m = new MythicMatch(setup);
            LoseRoundAsSeatZero(m);
            Assert.That(m.Seats[0].FavoursReceived, Is.EqualTo(0));
            Assert.That(m.Seats[0].Hand.Any(c => c.Card.IsGod), Is.False);
        }

        [Test]
        public void TheMatchChecksTheDeckGods()
        {
            MythicSetup Setup(params string[] gods)
            {
                var setup = MythicDecks.Match(MythicCatalog.Roman, MythicCatalog.Greek, 9);
                setup.Seats[0].DeckGods = gods.ToList();
                return setup;
            }
            Assert.That(MythicMatch.Validate(Setup(MythicMatch.Mars, MythicMatch.Vesta)), Is.Null);
            Assert.That(MythicMatch.Validate(Setup(MythicMatch.Zeus, MythicMatch.Vesta)), Does.Contain("GREEK"));
            Assert.That(MythicMatch.Validate(Setup(MythicMatch.Jupiter, MythicMatch.Vesta)), Does.Contain("patron"));
            Assert.That(MythicMatch.Validate(Setup(MythicMatch.Mars, MythicMatch.Mars)), Does.Contain("At most 1"));
            Assert.That(MythicMatch.Validate(Setup("RO01", MythicMatch.Vesta)), Does.Contain("not a God"));
        }

        [Test]
        public void DivineFavourCanBeTurnedOff()
        {
            var setup = MythicDecks.Match(MythicCatalog.Roman, MythicCatalog.Greek, 9, firstSeat: 0);
            setup.GodRules.DivineFavourMax = 0;
            var m = new MythicMatch(setup);
            LoseRoundAsSeatZero(m);
            Assert.That(m.Seats[0].FavoursReceived, Is.EqualTo(0));
        }

        // ------------------------------------------------------------ lanes

        [Test]
        public void OffenseReachLetsOffenseAbilitiesPickAnEnemyInEitherLane()
        {
            var a = new Arena();
            a.M.Setup.GodRules.OffenseReach = true;
            MythicUnit near = a.Enemy("GR02", 0), far = a.Enemy("GR05", 1);
            a.O("NO01", 0);
            Assert.That(a.Offers(near) && a.Offers(far), Is.True, "Strike Fast from the Offense lane reaches the Defense lane.");
            a.Pick(far);
            Assert.That(far.Damage, Is.EqualTo(1));

            var c = new Arena();
            c.M.Setup.GodRules.OffenseReach = true;
            MythicUnit p = c.Enemy("GR02", 0), q = c.Enemy("GR05", 1);
            c.O("GR19", 0);
            Assert.That(p.Damage == 1 && q.Damage == 0, Is.True, "Effects on every enemy here stay in their lane.");
        }

        [Test]
        public void OffenseReachIsOnlyForSingleEnemyPicksThatAreNotMoves()
        {
            // Javelin Volley picks two enemies: own lane only.
            var a = new Arena();
            a.M.Setup.GodRules.OffenseReach = true;
            MythicUnit near = a.Enemy("NO03", 0), near2 = a.Enemy("NO06", 0), far = a.Enemy("NO05", 1);
            a.O("GR02", 0);
            Assert.That(a.Offers(near) && !a.Offers(far), Is.True, "Two-enemy picks stay in their lane.");

            // Trojan Horse moves an enemy: own lane only, so nothing is pulled out of the Defense lane.
            var b = new Arena();
            b.M.Setup.GodRules.OffenseReach = true;
            MythicUnit x = b.Enemy("NO03", 0), y = b.Enemy("NO05", 1);
            b.O("GR13", 0);
            Assert.That(b.Offers(x) && !b.Offers(y), Is.True, "Moves stay in their lane.");

            // A Defense ability does not reach, wherever the card stands.
            var c = new Arena();
            c.M.Setup.GodRules.OffenseReach = true;
            MythicUnit p = c.Enemy("GR05", 0), q = c.Enemy("GR08", 1);
            c.D("NO03", 0);
            Assert.That(c.Offers(p) && !c.Offers(q), Is.True, "Reach belongs to the Offense ability.");

            // A reaching prompt says so.
            var d = new Arena();
            d.M.Setup.GodRules.OffenseReach = true;
            d.Enemy("GR02", 1);
            d.O("NO07", 0);
            Assert.That(d.M.Pending.Prompt, Does.Contain("either lane").And.Not.Contain(" here"));

            var e = new Arena();
            e.M.Setup.GodRules.OffenseReach = true;
            MythicUnit low = e.Enemy("GR05", 1);
            e.O("NO20", 0);
            Assert.That(e.Offers(low) && !e.M.Pending.Prompt.Contains(" here"), Is.True, "Hel's Claim the Unworthy reaches and says so.");

            var f = new Arena();
            f.M.Setup.GodRules.OffenseReach = true;
            MythicUnit farOne = f.Enemy("GR05", 1);
            f.O("RO01", 0);
            Assert.That(f.Offers(farOne), Is.True, "An Offense Strike reaches either lane.");
        }

        [Test]
        public void TheLaneDecidesTheModeEvenWithJanus()
        {
            var setup = MythicDecks.Match(MythicCatalog.Roman, MythicCatalog.Greek, 4, firstSeat: 0);
            setup.Seats[0].Gods = new List<string> { MythicMatch.Jupiter, MythicMatch.Janus };
            var m = new MythicMatch(setup);
            Assert.That(m.LegalPlays(0).All(p => p.Stance == MythicMatch.LaneStance(p.Lane)), Is.True);
        }

        // ------------------------------------------------------------ Greek

        [Test]
        public void ZeusStrikesTheProudAtRoundEnd()
        {
            var a = WithPatron(0, 0, MythicMatch.Zeus);
            MythicUnit hop = a.Enemy("GR01"), small = a.Enemy("GR05");
            a.NextRound();
            Assert.That(hop.Power, Is.EqualTo(2), "Highest enemy here with 3+ Power takes 1 Lightning.");
            Assert.That(small.Power, Is.EqualTo(2));
            hop.Boost = 1;
            a.NextRound();
            Assert.That(hop.Power, Is.EqualTo(1), "A Boosted target takes 2.");
            hop.Boost = 3;
            a.NextRound();
            Assert.That(hop.OnBoard, Is.False, "Boost 2 or more: 3 Lightning on a 3-Power target.");
            MythicUnit lone = a.Enemy("GR02", 1);
            a.NextRound();
            Assert.That(lone.Power, Is.EqualTo(2), "Zeus works only in his lane.");
        }

        [Test]
        public void PoseidonShakesTheEarthOnRoundsThreeSixAndNine()
        {
            var a = WithPatron(0, 1, MythicMatch.Poseidon);
            MythicUnit e = a.Enemy("NO03", 1), other = a.Enemy("NO06", 0);
            a.NextRound();
            Assert.That(e.Damage, Is.EqualTo(0), "Round 2.");
            a.NextRound();
            Assert.That(e.Damage, Is.EqualTo(1), "Round 3.");
            Assert.That(other.Damage, Is.EqualTo(0));
        }

        [Test]
        public void HadesBanishesEnemiesDefeatedHereAndFeedsTheWeakest()
        {
            var a = WithPatron(0, 0, MythicMatch.Hades);
            MythicUnit weak = a.Ally("GR05"), strong = a.Ally("GR01");
            MythicUnit e1 = a.Enemy("NO04"), e2 = a.Enemy("NO04");
            Hit(a, 0, e1, 5);
            Assert.That(a.M.Seats[1].Banished.Contains(e1), Is.True);
            Assert.That(weak.Power, Is.EqualTo(3), "Boost the weakest ally here 1.");
            Hit(a, 0, e2, 5);
            Assert.That(a.M.Seats[1].Banished.Contains(e2), Is.True);
            Assert.That(weak.Power + strong.Power, Is.EqualTo(6), "Once a round.");
            Hit(a, 1, weak, 5);
            Assert.That(a.M.Seats[0].Fallen.Contains(weak), Is.True, "His own dead are not Banished.");
        }

        [Test]
        public void AthenasAegisTakesOneOffTheFirstHitHereEachRound()
        {
            var a = WithPatron(0, 0, MythicMatch.Athena);
            MythicUnit x = a.Ally("GR05"), far = a.Ally("GR02", 1);
            Hit(a, 1, x, 2);
            Assert.That(x.Damage, Is.EqualTo(1));
            Hit(a, 1, x, 1);
            Assert.That(x.Damage, Is.EqualTo(2));
            Hit(a, 1, far, 1);
            Assert.That(far.Damage, Is.EqualTo(1));
            Assert.That(Fired(a, MythicMatch.Athena), Is.EqualTo(1));

            var b = WithPatron(0, 0, MythicMatch.Athena);
            MythicUnit warded = b.Ally("GR05");
            warded.Ward = true;
            Hit(b, 1, warded, 2);
            Assert.That(warded.Damage, Is.EqualTo(0));
            Assert.That(Fired(b, MythicMatch.Athena), Is.EqualTo(0), "Ward blocked the hit, so Aegis is not used up.");
            Hit(b, 1, warded, 2);
            Assert.That(warded.Damage, Is.EqualTo(1));
        }

        [Test]
        public void ApolloCleansesAndHealsTheMostWoundedAllyAtRoundEnd()
        {
            var a = WithPatron(0, 0, MythicMatch.Apollo);
            MythicUnit x = a.Ally("GR08"), y = a.Ally("GR05");
            x.Damage = 3; y.Damage = 1;
            a.M.SilenceUnit(x, null, "t");
            a.NextRound();
            Assert.That(x.Damage, Is.EqualTo(2), "Healer heals 1 (25 Dec 2026).");
            Assert.That(x.IsSilenced, Is.False);
            Assert.That(y.Damage, Is.EqualTo(1));
        }

        [Test]
        public void ArtemisAlliesHitTheWoundedHarder()
        {
            var a = WithPatron(0, 0, MythicMatch.Artemis);
            MythicUnit archer = a.Ally("GR02");
            MythicUnit wounded = a.Enemy("NO12"), fresh = a.Enemy("NO03", 1);
            wounded.Damage = 1;
            a.M.DealDamage(archer, 0, wounded, 1, DamageKind.Physical, DamageFlags.None, "t");
            Assert.That(wounded.Damage, Is.EqualTo(4), "1 + 2 more against the wounded.");
            a.M.DealDamage(archer, 0, fresh, 1, DamageKind.Physical, DamageFlags.None, "t");
            Assert.That(fresh.Damage, Is.EqualTo(1));
            int fired = Fired(a, MythicMatch.Artemis);
            MythicUnit unchanging = a.Enemy("NO21");
            unchanging.Damage = 1;
            a.M.DealDamage(archer, 0, unchanging, 1, DamageKind.Physical, DamageFlags.None, "t");
            Assert.That(Fired(a, MythicMatch.Artemis), Is.EqualTo(fired), "No +1 event against an immune target.");
        }

        // ------------------------------------------------------------ Norse

        [Test]
        public void OdinBoostsHeroesPlayedHereAndCarriesTheFirstFallenHeroToHand()
        {
            var a = WithPatron(0, 0, MythicMatch.Odin);
            a.O("NO10");
            Assert.That(a.All(MythicEventKind.Boosted).Any(e => e.Ability == "Valhalla" && e.Amount == 2), Is.True);
            a.M.ClearBoardForTest();
            MythicUnit h1 = a.Ally("NO12"), h2 = a.Ally("NO11"), human = a.Ally("NO03");
            int hand = a.M.Seats[0].Hand.Count;
            Hit(a, 1, h1, 9);
            Assert.That(a.M.Seats[0].Hand.Count, Is.EqualTo(hand + 1));
            Assert.That(a.M.Seats[0].Hand.Last().CardId, Is.EqualTo("NO12"));
            Assert.That(a.M.Seats[0].Fallen.Contains(h1), Is.False);
            Hit(a, 1, h2, 9);
            Assert.That(a.M.Seats[0].Fallen.Contains(h2), Is.True, "First Hero each round only.");
            Hit(a, 1, human, 9);
            Assert.That(a.M.Seats[0].Fallen.Contains(human), Is.True);
        }

        [Test]
        public void ThorsHammerReturnsWhileItKills()
        {
            var a = WithPatron(0, 0, MythicMatch.Thor);
            MythicUnit big = a.Enemy("NO12"), small = a.Enemy("NO04");
            a.NextRound();
            Assert.That(big.Damage, Is.EqualTo(1));
            Assert.That(small.OnBoard, Is.True, "The highest survived, so the hammer stops.");

            var b = WithPatron(0, 0, MythicMatch.Thor);
            List<MythicUnit> skalds = Enumerable.Range(0, 4).Select(_ => b.Enemy("NO04")).ToList();
            b.NextRound();
            Assert.That(skalds.Count(s => !s.OnBoard), Is.EqualTo(3), "Up to 3 hits.");
        }

        [Test]
        public void TyrAndArmorTogether()
        {
            var a = WithPatron(0, 1, MythicMatch.Tyr);
            MythicUnit x = a.Ally("NO12", 1);
            a.M.GiveArmor(x, null, 1, "t");
            Hit(a, 1, x, 2);
            Assert.That(x.Damage, Is.EqualTo(1), "Armor takes 2 to 1; Tyr never goes below 1.");
            Hit(a, 1, x, 1);
            Assert.That(x.Damage, Is.EqualTo(1), "Armor alone still blocks a 1-damage hit fully.");
        }

        [Test]
        public void TyrTakesOneOffEveryHitHere()
        {
            var a = WithPatron(0, 1, MythicMatch.Tyr);
            MythicUnit x = a.Ally("NO12", 1);
            Hit(a, 1, x, 3);
            Assert.That(x.Damage, Is.EqualTo(2));
            Hit(a, 1, x, 1);
            Assert.That(x.Damage, Is.EqualTo(3), "Never below 1: a 1-damage hit stays 1.");
            Assert.That(a.All(MythicEventKind.PatronPassive).Count(e => e.CardId == MythicMatch.Tyr), Is.EqualTo(1), "Tyr fires only when he takes something off.");
            x.Ward = true;
            Hit(a, 1, x, 1);
            Assert.That(x.Ward, Is.False, "Tyr no longer cancels a hit, so Ward takes it.");
            Assert.That(x.Damage, Is.EqualTo(3));
        }

        [Test]
        public void FreyjaTakesHalfTheSlainOnEitherSide()
        {
            var a = WithPatron(0, 0, MythicMatch.Freyja);
            MythicUnit mine = a.Ally("NO12"), small = a.Ally("NO04");
            MythicUnit e = a.Enemy("GR05");
            Hit(a, 0, e, 9);
            Assert.That(mine.Boost, Is.EqualTo(2), "An enemy mortal fell here: Boost the strongest ally 2.");
            Hit(a, 1, small, 9);
            Assert.That(mine.Boost, Is.EqualTo(4), "An allied mortal counts too.");
            Hit(a, 0, a.Enemy("GR05"), 9);
            Assert.That(mine.Boost, Is.EqualTo(4), "Each ally at most twice.");
        }

        [Test]
        public void HelGripsTheWoundedAtRoundEnd()
        {
            var a = WithPatron(0, 0, MythicMatch.Hel);
            MythicUnit wounded = a.Enemy("NO12"), fresh = a.Enemy("NO11");
            wounded.Damage = 1;
            a.NextRound();
            Assert.That(wounded.Damage, Is.EqualTo(3));
            Assert.That(fresh.Damage, Is.EqualTo(0));
        }

        [Test]
        public void LokiConjuresAnIllusionEachRoundUpToThree()
        {
            var a = WithPatron(0, 1, MythicMatch.Loki);
            for (int i = 0; i < 4; i++) a.NextRound();
            Assert.That(a.M.UnitsIn(0, 1).Count(u => u.CardId == MythicCatalog.IllusionTokenId), Is.EqualTo(3));
            Assert.That(a.M.UnitsIn(0, 0), Is.Empty);
        }

        [Test]
        public void BaldrWardsTheFirstAllyPlayedHereEachRound()
        {
            var a = WithPatron(0, 0, MythicMatch.Baldr);
            MythicUnit first = a.D("NO02");
            MythicUnit second = a.D("NO06");
            Assert.That(first.Ward, Is.True);
            Assert.That(second.Ward, Is.False);
        }

        // ------------------------------------------------------------ Roman

        [Test]
        public void JupiterBoostsTheFirstRomanPlayedHereEachRound()
        {
            var a = WithPatron(0, 0, MythicMatch.Jupiter);
            a.D("RO04"); Settle(a);
            a.D("RO07"); Settle(a);
            Assert.That(a.All(MythicEventKind.Boosted).Count(e => e.Ability == "Optimus Maximus"), Is.EqualTo(1));
        }

        [Test]
        public void MarsAddsOneToRomanDamageHere()
        {
            var a = WithPatron(0, 0, MythicMatch.Mars);
            MythicUnit roman = a.Ally("RO04"), greek = a.Ally("GR02");
            MythicUnit e = a.Enemy("NO12");
            a.M.DealDamage(roman, 0, e, 1, DamageKind.Physical, DamageFlags.None, "t");
            Assert.That(e.Damage, Is.EqualTo(2));
            a.M.DealDamage(greek, 0, e, 1, DamageKind.Physical, DamageFlags.None, "t");
            Assert.That(e.Damage, Is.EqualTo(3));
        }

        [Test]
        public void MarsUltorBoostsTheStrongestRomanWhenARomanFallsHere()
        {
            var a = WithPatron(0, 0, MythicMatch.Mars);
            MythicUnit low = a.Ally("RO06"), strong = a.Ally("RO09"), fallen = a.Ally("RO04");
            Hit(a, 1, fallen, 9);
            Assert.That(strong.Boost, Is.EqualTo(1));
            Assert.That(low.Boost, Is.EqualTo(0));
            Hit(a, 1, a.Ally("GR02"), 9);
            Assert.That(strong.Boost, Is.EqualTo(1), "Only a Roman's fall.");
        }

        [Test]
        public void MinervasOwlSilencesTheFirstEnemyCardPlayedIntoHerLane()
        {
            var a = WithPatron(1, 0, MythicMatch.Minerva);
            MythicUnit first = a.D("NO12");
            Assert.That(first.IsSilenced, Is.True);
            Assert.That(first.Damage, Is.EqualTo(1));
            MythicUnit second = a.D("NO11");
            Assert.That(second.IsSilenced, Is.False);
        }

        [Test]
        public void NeptuneBoostsTheLowestRomanAtMostTwicePerRoman()
        {
            var a = WithPatron(0, 0, MythicMatch.Neptune);
            MythicUnit low = a.Ally("RO06");
            for (int i = 0; i < 3; i++) a.NextRound();
            Assert.That(low.Boost, Is.EqualTo(2), "Each Roman at most twice.");
        }

        [Test]
        public void JanusBoostsTheWeakestAllyAtTheStartOfRoundsThreeSixAndNineOncePerAlly()
        {
            var a = WithPatron(0, 1, MythicMatch.Janus);
            MythicUnit low = a.Ally("RO06", 1), high = a.Ally("RO09", 1), other = a.Ally("RO02", 0);
            a.NextRound();
            Assert.That(low.Boost, Is.EqualTo(0), "Round 2.");
            a.NextRound();
            Assert.That(low.Boost, Is.EqualTo(1), "Round 3.");
            Assert.That(high.Boost + other.Boost, Is.EqualTo(0));
            a.M.Setup.GodRules.JanusEveryRounds = 1; // the arena's match ends at five round wins, so test the cap every round
            a.NextRound();
            Assert.That(low.Boost, Is.EqualTo(1), "Each ally once.");
            Assert.That(high.Boost, Is.EqualTo(1), "The next weakest ally gets it.");

            var b = WithPatron(0, 1, MythicMatch.Janus);
            MythicUnit stone = b.Ally("RO06", 1), next = b.Ally("RO09", 1);
            stone.PetrifiedThrough = 9;
            b.M.Setup.GodRules.JanusEveryRounds = 1;
            b.NextRound();
            Assert.That(stone.Boost + next.Boost, Is.EqualTo(1));
            Assert.That(next.Boost, Is.EqualTo(1), "Petrified allies are skipped.");
        }

        [Test]
        public void VestaHealsEveryWoundedAllyHereAtRoundEnd()
        {
            var a = WithPatron(0, 0, MythicMatch.Vesta);
            MythicUnit x = a.Ally("RO09"), y = a.Ally("RO10"), far = a.Ally("RO12", 1);
            x.Damage = 4; y.Damage = 1; far.Damage = 1;
            a.NextRound();
            Assert.That(x.Damage, Is.EqualTo(3), "Sacred Hearth heals 1 (25 Dec 2026).");
            Assert.That(y.Damage, Is.EqualTo(0));
            Assert.That(far.Damage, Is.EqualTo(1));
        }

        // ------------------------------------------------------------ Gods as units

        [Test]
        public void AGodPlayedAsAUnitBringsItsPassiveToItsLaneUntilSilenced()
        {
            var a = new Arena();
            MythicUnit tyr = a.Ally("NO19", 0), x = a.Ally("NO12", 0), far = a.Ally("NO11", 1);
            Hit(a, 1, x, 2);
            Hit(a, 1, far, 2);
            Assert.That(x.Damage, Is.EqualTo(1));
            Assert.That(far.Damage, Is.EqualTo(2));
            Assert.That(a.All(MythicEventKind.PatronPassive).Last().Status, Is.EqualTo("Unit"));
            a.M.SilenceUnit(tyr, null, "t");
            Hit(a, 1, x, 2);
            Assert.That(x.Damage, Is.EqualTo(3));
        }
    }
}
