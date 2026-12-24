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

        /// <summary>Two of each Human and one of each Hero: 22 cards.</summary>
        public static List<string> StarterDeck(string faction)
        {
            var deck = new List<string>();
            foreach (MythicCard card in MythicCatalog.Mortals(faction))
            {
                deck.Add(card.Id);
                if (card.Class == CardClass.Human) deck.Add(card.Id);
            }
            return deck;
        }

        public static MythicSeatSetup Starter(string faction, string name = null) =>
            new MythicSeatSetup { Name = name ?? faction, Deck = StarterDeck(faction), Gods = DefaultGods(faction).ToList() };

        /// <summary>A starter deck with two random patron Gods of the faction, in random lanes.</summary>
        public static MythicSeatSetup RandomGods(string faction, Random random, string name = null)
        {
            List<MythicCard> gods = MythicCatalog.Gods(faction);
            int a = random.Next(gods.Count);
            int b = random.Next(gods.Count - 1);
            if (b >= a) b++;
            return new MythicSeatSetup { Name = name ?? faction, Deck = StarterDeck(faction), Gods = new List<string> { gods[a].Id, gods[b].Id } };
        }

        public static MythicSetup Match(string factionA, string factionB, int seed, int? firstSeat = null) =>
            new MythicSetup { Seats = new[] { Starter(factionA, "Player 1"), Starter(factionB, "Player 2") }, Seed = seed, FirstSeat = firstSeat };
    }
}
