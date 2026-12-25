#nullable disable
using System;
using System.Collections.Generic;
using System.Linq;

namespace Yggdrasil.Rules.Mythic
{
    /// <summary>
    /// The "random" opponent: no strategy, but every input it makes is legal. On its turn it plays a
    /// uniformly random affordable card into a random lane with room, in a random mode, and passes
    /// only when nothing is playable. Choices pick a random legal count of random legal options.
    /// </summary>
    public sealed class MythicRandomAI
    {
        readonly Random random;
        public MythicRandomAI(int seed) { random = new Random(seed); }

        /// <summary>The next input for this seat, or null when the seat has nothing to do.</summary>
        public MythicAction NextAction(MythicMatch match, int seat)
        {
            if (match == null || match.Over || match.SeatToAct != seat) return null;
            ChoiceRequest pending = match.Pending;
            if (pending != null)
            {
                int count = pending.Min == pending.Max ? pending.Min : random.Next(Math.Max(pending.Min, 1), pending.Max + 1);
                var pool = new List<int>(pending.Options);
                var picks = new List<int>();
                while (picks.Count < count && pool.Count > 0)
                {
                    int i = random.Next(pool.Count);
                    picks.Add(pool[i]);
                    pool.RemoveAt(i);
                }
                return MythicAction.Choose(seat, picks.ToArray());
            }
            List<PlayOption> plays = match.LegalPlays(seat);
            if (plays.Count == 0) return match.Seats[seat].Done ? null : MythicAction.Pass(seat);
            // Pick a card first, so a card with more legal lanes is not more likely to be chosen.
            List<int> cards = plays.Select(p => p.CardInstanceId).Distinct().ToList();
            int card = cards[random.Next(cards.Count)];
            List<PlayOption> options = plays.FindAll(p => p.CardInstanceId == card);
            PlayOption play = options[random.Next(options.Count)];
            return MythicAction.Play(seat, play.CardInstanceId, play.Lane, play.Stance);
        }

        /// <summary>Makes this seat's next input. Returns null when it was not this seat's turn.</summary>
        public MythicResult Act(MythicMatch match, int seat)
        {
            MythicAction action = NextAction(match, seat);
            return action == null ? null : match.Apply(action);
        }

        /// <summary>Plays both seats until the match ends. For tests and balance runs.</summary>
        public static MythicMatch PlayOut(MythicMatch match, MythicRandomAI first, MythicRandomAI second, int maxActions = 2000)
        {
            for (int i = 0; i < maxActions && !match.Over; i++)
            {
                int seat = match.SeatToAct;
                MythicResult result = (seat == 0 ? first : second).Act(match, seat);
                if (result == null || !result.Ok) throw new InvalidOperationException("AI made no legal input: " + (result?.Error ?? "none"));
            }
            return match;
        }
    }

    /// <summary>Ready-made decks: Greek control, Norse aggression, Roman formation.</summary>
    public static class MythicDecks
    {
        public static readonly string[] Factions = { MythicCatalog.Greek, MythicCatalog.Norse, MythicCatalog.Roman };

        /// <summary>Suggested starter patrons, Offense lane first: Athena and Zeus, Tyr and Loki, Jupiter and Neptune.</summary>
        public static string[] StarterPatrons(string faction)
        {
            switch (faction)
            {
                case MythicCatalog.Greek: return new[] { MythicMatch.Athena, MythicMatch.Zeus };
                case MythicCatalog.Norse: return new[] { MythicMatch.Tyr, MythicMatch.Loki };
                case MythicCatalog.Roman: return new[] { MythicMatch.Jupiter, MythicMatch.Neptune };
                default: throw new ArgumentException("Unknown faction " + faction);
            }
        }

        /// <summary>Same as <see cref="StarterPatrons"/>.</summary>
        public static string[] DefaultGods(string faction) => StarterPatrons(faction);

        /// <summary>
        /// The starter draw pile: two each of the faction's first five Humans and its first three Heroes (13 cards).
        /// A legal placeholder until the balance team picks the starter decks.
        /// </summary>
        public static List<string> StarterDeck(string faction)
        {
            var deck = new List<string>();
            foreach (MythicCard card in MythicCatalog.Mortals(faction).Where(c => c.Class == CardClass.Human).Take(5)) { deck.Add(card.Id); deck.Add(card.Id); }
            deck.AddRange(MythicCatalog.Mortals(faction).Where(c => c.Class == CardClass.Hero).Take(3).Select(c => c.Id));
            return deck;
        }

        /// <summary>Every mortal of the faction, Humans twice (22 cards). Needs <see cref="MythicDeckRules.Unlimited"/>; for tests and simulations.</summary>
        public static List<string> FullDeck(string faction)
        {
            var deck = new List<string>();
            foreach (MythicCard card in MythicCatalog.Mortals(faction))
            {
                deck.Add(card.Id);
                if (card.Class == CardClass.Human) deck.Add(card.Id);
            }
            return deck;
        }

        /// <summary>The starter deck's Gods for Divine Favour: the faction's first two Gods that aren't the patrons. Fixed, never from the client.</summary>
        public static List<string> StarterDeckGods(string faction, IList<string> patrons) =>
            MythicCatalog.Gods(faction).Where(g => patrons == null || !patrons.Contains(g.Id)).Take(2).Select(g => g.Id).ToList();

        /// <summary>The full 15-card starter deck (draw pile and Gods) for these patrons.</summary>
        public static List<string> StarterCards(string faction, IList<string> patrons) =>
            StarterDeck(faction).Concat(StarterDeckGods(faction, patrons)).ToList();

        /// <summary>A seat with the starter deck and these patrons.</summary>
        public static MythicSeatSetup StarterSeat(IList<string> patrons, string name = null)
        {
            string faction = MythicCatalog.Get(patrons[0]).Faction;
            return new MythicSeatSetup { Name = name ?? faction, Deck = StarterDeck(faction), Gods = patrons.ToList(), DeckGods = StarterDeckGods(faction, patrons) };
        }

        /// <summary>
        /// Checks a player-built deck against <paramref name="rules"/> (defaults if null): exactly DeckSize cards of the patrons'
        /// faction, copy limits, no tokens, no patrons, enough mortals and at most MaxGods other Gods. Returns an error or null.
        /// Whether the player owns the cards is the server's check.
        /// </summary>
        public static string CheckDeck(IList<string> cards, IList<string> patrons, MythicDeckRules rules = null)
        {
            rules = rules ?? MythicDeckRules.Default;
            string patronError = MythicMatch.ValidatePatrons(patrons);
            if (patronError != null) return patronError;
            if (cards == null) return "The deck is empty.";
            if (rules.DeckSize.HasValue && cards.Count != rules.DeckSize.Value) return "A deck has exactly " + rules.DeckSize.Value + " cards (this one has " + cards.Count + ").";
            string faction = MythicCatalog.Get(patrons[0]).Faction;
            int gods = 0, heroes = 0, humans = 0;
            foreach (IGrouping<string, string> group in cards.GroupBy(id => id))
            {
                if (!MythicCatalog.TryGet(group.Key, out MythicCard card) || card.IsToken) return group.Key + " can't be in a deck.";
                if (card.Faction != faction) return card.Name + " is " + card.Faction + "; this deck is " + faction + ".";
                if (patrons.Contains(card.Id)) return card.Name + " is a patron, so it can't also be in the deck.";
                int limit = card.IsGod ? rules.GodCopies : card.Class == CardClass.Human ? rules.HumanCopies : rules.HeroCopies;
                if (group.Count() > limit) return "At most " + limit + " " + card.Name + ".";
                if (card.IsGod) gods += group.Count();
                else if (card.Class == CardClass.Hero) heroes += group.Count();
                else humans += group.Count();
            }
            if (rules.MaxGods.HasValue && gods > rules.MaxGods.Value) return "Too many Gods: at most " + rules.MaxGods.Value + " besides the patrons (this deck has " + gods + ").";
            if (rules.MaxHeroes.HasValue && heroes > rules.MaxHeroes.Value) return "Too many Heroes: at most " + rules.MaxHeroes.Value + " (this deck has " + heroes + ").";
            if (rules.MaxHumans.HasValue && humans > rules.MaxHumans.Value) return "Too many Humans: at most " + rules.MaxHumans.Value + " (this deck has " + humans + ").";
            int mortals = heroes + humans;
            int minMortals = Math.Max(rules.MinMortals, rules.OpeningHand);
            if (mortals < minMortals) return "Too few Humans and Heroes: at least " + minMortals + " (this deck has " + mortals + ").";
            return null;
        }

        /// <summary>How many Gods, Heroes and Humans a deck list holds, for a deck screen's counters. Unknown ids are skipped.</summary>
        public static (int Gods, int Heroes, int Humans) CountDeck(IEnumerable<string> cards)
        {
            int gods = 0, heroes = 0, humans = 0;
            foreach (string id in cards ?? Enumerable.Empty<string>())
            {
                if (!MythicCatalog.TryGet(id, out MythicCard card)) continue;
                if (card.IsGod) gods++;
                else if (card.Class == CardClass.Hero) heroes++;
                else if (card.Class == CardClass.Human) humans++;
            }
            return (gods, heroes, humans);
        }

        /// <summary>
        /// A seat from a checked player-built deck: mortals become the draw pile, the other Gods the Divine Favour pantheon.
        /// Throws ArgumentException when <see cref="CheckDeck"/> fails.
        /// </summary>
        public static MythicSeatSetup FromDeck(IList<string> cards, IList<string> patrons, string name = null, MythicDeckRules rules = null)
        {
            string error = CheckDeck(cards, patrons, rules);
            if (error != null) throw new ArgumentException(error, nameof(cards));
            return new MythicSeatSetup
            {
                Name = name ?? "",
                Deck = cards.Where(id => !MythicCatalog.Get(id).IsGod).ToList(),
                Gods = patrons.ToList(),
                DeckGods = cards.Where(id => MythicCatalog.Get(id).IsGod).ToList(),
            };
        }

        public static MythicSeatSetup Starter(string faction, string name = null) => StarterSeat(DefaultGods(faction), name ?? faction);

        /// <summary>A starter deck with two random patron Gods of the faction, in random lanes.</summary>
        public static MythicSeatSetup RandomGods(string faction, Random random, string name = null)
        {
            List<MythicCard> gods = MythicCatalog.Gods(faction);
            int a = random.Next(gods.Count);
            int b = random.Next(gods.Count - 1);
            if (b >= a) b++;
            return StarterSeat(new List<string> { gods[a].Id, gods[b].Id }, name ?? faction);
        }

        public static MythicSetup Match(string factionA, string factionB, int seed, int? firstSeat = null) =>
            new MythicSetup { Seats = new[] { Starter(factionA, "Player 1"), Starter(factionB, "Player 2") }, Seed = seed, FirstSeat = firstSeat };
    }
}
