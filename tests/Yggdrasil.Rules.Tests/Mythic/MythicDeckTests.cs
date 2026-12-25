#nullable disable
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Yggdrasil.Rules.Mythic;

namespace Yggdrasil.Rules.Tests.Mythic
{
    /// <summary>Player-built decks: 15 cards of one faction, mortals in the draw pile, other Gods only through Divine Favour.</summary>
    public class MythicDeckTests
    {
        static readonly string[] RomanPatrons = { MythicMatch.Jupiter, MythicMatch.Neptune };

        /// <summary>10 Roman Humans (five twice), 3 Heroes, Mars and Vesta.</summary>
        static List<string> RomanDeck()
        {
            var deck = new List<string>();
            foreach (MythicCard card in MythicCatalog.Mortals(MythicCatalog.Roman).Where(c => c.Class == CardClass.Human).Take(5)) { deck.Add(card.Id); deck.Add(card.Id); }
            deck.AddRange(MythicCatalog.Mortals(MythicCatalog.Roman).Where(c => c.Class == CardClass.Hero).Take(3).Select(c => c.Id));
            deck.Add(MythicMatch.Mars);
            deck.Add(MythicMatch.Vesta);
            return deck;
        }

        [Test]
        public void AFifteenCardDeckOfOneFactionIsAccepted()
        {
            List<string> deck = RomanDeck();
            Assert.That(deck.Count, Is.EqualTo(15));
            Assert.That(MythicDecks.CheckDeck(deck, RomanPatrons), Is.Null);
        }

        [Test]
        public void DeckChecksRefuseWhatBreaksTheRules()
        {
            List<string> deck = RomanDeck();
            Assert.That(MythicDecks.CheckDeck(deck.Take(14).ToList(), RomanPatrons), Does.Contain("exactly 15"));
            Assert.That(MythicDecks.CheckDeck(deck.Take(14).Append("GR01").ToList(), RomanPatrons), Does.Contain("GREEK"));
            Assert.That(MythicDecks.CheckDeck(deck.Take(14).Append(MythicMatch.Jupiter).ToList(), RomanPatrons), Does.Contain("patron"));
            Assert.That(MythicDecks.CheckDeck(deck.Take(13).Append(MythicMatch.Vesta).Append(MythicMatch.Vesta).ToList(), RomanPatrons), Does.Contain("At most 1 Vesta"));
            string human = deck.First(id => MythicCatalog.Get(id).Class == CardClass.Human);
            List<string> threeCopies = deck.Where(id => id != MythicMatch.Vesta).Append(human).ToList();
            Assert.That(MythicDecks.CheckDeck(threeCopies, RomanPatrons), Does.Contain("At most 2"));
            List<string> elevenHumans = deck.Where(id => id != MythicMatch.Vesta).Append("RO07").ToList();
            Assert.That(MythicDecks.CheckDeck(elevenHumans, RomanPatrons), Does.StartWith("Too many Mortals: at most 10"));
            List<string> sixHeroes = deck.Where(id => MythicCatalog.Get(id).Class != CardClass.Human).Concat(new[] { "RO12", "RO13", "RO14" })
                .Concat(deck.Where(id => MythicCatalog.Get(id).Class == CardClass.Human).Take(7)).ToList();
            Assert.That(MythicDecks.CheckDeck(sixHeroes, RomanPatrons), Does.StartWith("Too many Heroes: at most 5"));
            List<string> threeGods = deck.Skip(1).Append(MythicMatch.Minerva).ToList();
            Assert.That(MythicDecks.CheckDeck(threeGods, RomanPatrons), Does.StartWith("Too many Gods: at most 2"));
            Assert.That(MythicDecks.CountDeck(deck), Is.EqualTo((2, 3, 10)));
            Assert.That(MythicDecks.CheckDeck(deck.Take(14).Append(MythicCatalog.IllusionTokenId).ToList(), RomanPatrons), Does.Contain("can't be in a deck"));
            Assert.That(MythicDecks.CheckDeck(deck, new[] { "GR15", "GR17" }), Does.Contain("ROMAN"));
        }

        [Test]
        public void DeckNumbersAreSettings()
        {
            List<string> deck = RomanDeck();
            var rules = new MythicDeckRules { MaxGods = 1 };
            Assert.That(MythicDecks.CheckDeck(deck, RomanPatrons, rules), Does.StartWith("Too many Gods: at most 1"));
            rules = new MythicDeckRules { MinGods = 3, MaxGods = 3 };
            Assert.That(MythicDecks.CheckDeck(deck, RomanPatrons, rules), Does.StartWith("Too few Gods: at least 3"));
            Assert.That(new MythicDeckRules().MinGods, Is.EqualTo(0));
            rules = new MythicDeckRules { MaxHumans = 12, MaxHeroes = null };
            Assert.That(MythicDecks.CheckDeck(deck, RomanPatrons, rules), Is.Null);
            rules = new MythicDeckRules { DeckSize = 14 };
            Assert.That(MythicDecks.CheckDeck(deck.Take(14).ToList(), RomanPatrons, rules), Is.Null);
            var gods = Enumerable.Repeat(MythicMatch.Mars, 1).Concat(new[] { MythicMatch.Vesta, MythicMatch.Minerva, MythicMatch.Janus }).ToList();
            rules = new MythicDeckRules { DeckSize = 8, MaxGods = null };
            Assert.That(MythicDecks.CheckDeck(deck.Take(4).Concat(gods).ToList(), RomanPatrons, rules), Does.Contain("at least 5"));
        }

        [Test]
        public void TheOpeningHandIsDrawnFromTheMortalsAndGodsWaitForFavour()
        {
            var setup = new MythicSetup
            {
                Seats = new[] { MythicDecks.FromDeck(RomanDeck(), RomanPatrons, "P1"), MythicDecks.Starter(MythicCatalog.Greek, "P2") },
                Seed = 5, FirstSeat = 0,
            };
            Assert.That(MythicMatch.Validate(setup), Is.Null);
            var m = new MythicMatch(setup);
            MythicSeat seat = m.Seats[0];
            Assert.That(seat.Hand.Count, Is.EqualTo(5));
            Assert.That(seat.Hand.Concat(seat.Deck).Any(c => c.Card.IsGod), Is.False, "Gods stay out of the draw pile.");
            Assert.That(seat.Hand.Count + seat.Deck.Count, Is.EqualTo(13), "10 Humans and 3 Heroes.");
            Assert.That(seat.PantheonCount, Is.EqualTo(2));

            Assert.That(seat.Hand.All(c => RomanDeck().Contains(c.CardId)), Is.True);
            var hands = new HashSet<string>(Enumerable.Range(0, 10).Select(seed =>
                string.Join(",", new MythicMatch(new MythicSetup { Seats = setup.Seats, Seed = seed, FirstSeat = 0 }).Seats[0].Hand.Select(c => c.CardId).OrderBy(id => id))));
            Assert.That(hands.Count, Is.GreaterThan(1), "The opening hand is a random draw from the player's own deck.");
        }

        [Test]
        public void TheOpeningHandSizeIsASetting()
        {
            MythicSetup setup = MythicDecks.Match(MythicCatalog.Roman, MythicCatalog.Greek, 3, firstSeat: 0);
            setup.DeckRules.OpeningHand = 4;
            var m = new MythicMatch(setup);
            Assert.That(m.Seats[0].Hand.Count, Is.EqualTo(4));
        }

        [Test]
        public void FromDeckRefusesABadDeck()
        {
            Assert.Throws<System.ArgumentException>(() => MythicDecks.FromDeck(RomanDeck().Take(10).ToList(), RomanPatrons));
        }

        [Test]
        public void HuginAndMuninNeverPutAGodIntoTheDrawPile()
        {
            var a = new Arena();
            MythicSeat seat = a.M.Seats[0];
            seat.Hand.Clear();
            a.M.GiveCardForTest(0, MythicMatch.Thor);
            a.D(MythicMatch.Odin);
            if (a.M.Pending != null)
                Assert.That(a.M.Pending.Options.All(id => !seat.Hand.Find(h => h.InstanceId == id).Card.IsGod), Is.True, "Only Humans and Heroes are offered.");
            while (a.M.Pending != null) a.M.Choose(a.M.Pending.Seat, a.M.Pending.Options.Take(a.M.Pending.Min).ToArray());
            Assert.That(seat.Deck.Any(c => c.Card.IsGod), Is.False);
            Assert.That(seat.Hand.Any(c => c.CardId == MythicMatch.Thor), Is.True);
        }

        [Test]
        public void TheEngineRefusesADeckThatBreaksTheDeckRules()
        {
            MythicSetup setup = MythicDecks.Match(MythicCatalog.Roman, MythicCatalog.Greek, 1);
            setup.Seats[0].Deck = MythicDecks.FullDeck(MythicCatalog.Roman);
            Assert.That(MythicMatch.Validate(setup), Does.Contain("exactly 15"));
            setup.Seats[0] = MythicDecks.Starter(MythicCatalog.Roman);
            setup.Seats[0].Deck.Add(MythicMatch.Mars);
            Assert.That(MythicMatch.Validate(setup), Does.Contain("draw pile"));
            setup.Seats[0] = MythicDecks.Starter(MythicCatalog.Roman);
            Assert.That(MythicMatch.Validate(setup), Is.Null);
        }

        [Test]
        public void TheOpponentDoesNotSeeHowManyGodsAreLeftForFavour()
        {
            var m = new MythicMatch(MythicDecks.Match(MythicCatalog.Roman, MythicCatalog.Greek, 1));
            Assert.That(MythicSnapshot.For(m, 1).Seats[0].PantheonCount, Is.EqualTo(-1));
            Assert.That(MythicSnapshot.For(m, 1).Seats[0].FavoursLeft, Is.EqualTo(-1));
            Assert.That(MythicSnapshot.For(m, 0).Seats[0].PantheonCount, Is.EqualTo(2));
        }

        [Test]
        public void TheStarterDecksAreTheBalanceTeamsListsAndLegal()
        {
            foreach (string faction in MythicDecks.Factions)
            {
                string[] patrons = MythicDecks.StarterPatrons(faction);
                List<string> list = MythicDecks.StarterList(faction);
                Assert.That(list.Count, Is.EqualTo(15), faction);
                Assert.That(MythicDecks.CheckDeck(list, patrons), Is.Null, faction);
                Assert.That(MythicDecks.StarterCards(faction, patrons), Is.EquivalentTo(list), faction);
                foreach (MythicCard p1 in MythicCatalog.Gods(faction))
                    foreach (MythicCard p2 in MythicCatalog.Gods(faction).Where(g => g != p1))
                    {
                        var picks = new[] { p1.Id, p2.Id };
                        Assert.That(MythicDecks.CheckDeck(MythicDecks.StarterCards(faction, picks), picks), Is.Null, faction + " " + p1.Id + "/" + p2.Id);
                    }
            }
            Assert.That(MythicDecks.StarterList(MythicCatalog.Greek), Does.Contain("GR19").And.Contain("GR20"));
        }

        [Test]
        public void APatronFromTheStarterDeckIsSwappedForTheNextGodInOrder()
        {
            // Roman starter Gods are Minerva and Vesta; with Vesta as a patron the next free Roman God fills in.
            var picks = new[] { MythicMatch.Jupiter, MythicMatch.Vesta };
            List<string> gods = MythicDecks.StarterDeckGods(MythicCatalog.Roman, picks);
            string next = MythicCatalog.Gods(MythicCatalog.Roman).Select(g => g.Id)
                .First(id => !picks.Contains(id) && id != MythicMatch.Minerva && id != MythicMatch.Vesta);
            Assert.That(gods, Is.EqualTo(new[] { MythicMatch.Minerva, next }));
            Assert.That(MythicDecks.StarterDeckGods(MythicCatalog.Roman, picks), Is.EqualTo(gods), "Fixed: the same every time.");
        }
    }
}
