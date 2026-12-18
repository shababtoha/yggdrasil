#nullable disable
using System;
using System.Collections.Generic;
using System.Linq;

namespace Yggdrasil.Rules.Mythic
{
    /// <summary>
    /// A one-ply greedy opponent for balance runs: it tries every legal play (and its own follow-up
    /// choices) on a fork of the match and keeps the one with the best immediate lane swing. It passes
    /// only when no play improves the board. It never looks at the opponent's reply.
    /// </summary>
    public sealed class MythicGreedyAI
    {
        /// <summary>How many pick sets it tries for a choice with several picks.</summary>
        public int ChoiceSamples = 6;

        readonly Random random;
        readonly MythicRandomAI chance;

        public MythicGreedyAI(int seed)
        {
            random = new Random(seed);
            chance = new MythicRandomAI(seed ^ 0x5bd1e995);
        }

        public MythicAction NextAction(MythicMatch match, int seat)
        {
            if (match == null || match.Over || match.SeatToAct != seat) return null;
            if (match.Pending != null) return BestChoice(match, seat, true);
            List<PlayOption> plays = match.LegalPlays(seat);
            if (plays.Count == 0) return match.Seats[seat].Done ? null : MythicAction.Pass(seat);

            MythicAction best = null;
            double bestScore = double.MinValue;
            foreach (PlayOption p in plays)
            {
                MythicAction action = MythicAction.Play(seat, p.CardInstanceId, p.Lane, p.Stance);
                double score = Evaluate(match, action, seat, true) + random.NextDouble() * 0.01;
                if (score > bestScore) { bestScore = score; best = action; }
            }
            // Passing keeps the board as it is: do it only when every play makes things worse.
            return bestScore < Score(match, seat) ? MythicAction.Pass(seat) : best;
        }

        public MythicResult Act(MythicMatch match, int seat)
        {
            MythicAction action = NextAction(match, seat);
            return action == null ? null : match.Apply(action);
        }

        double Evaluate(MythicMatch match, MythicAction action, int seat, bool lookIntoChoices)
        {
            MythicMatch fork = match.Fork();
            if (!fork.Apply(action).Ok) return double.MinValue;
            for (int guard = 0; guard < 50 && fork.Pending != null && !fork.Over; guard++)
            {
                int chooser = fork.Pending.Seat;
                MythicAction next = chooser == seat ? BestChoice(fork, seat, lookIntoChoices && guard == 0) : chance.NextAction(fork, chooser);
                if (next == null || !fork.Apply(next).Ok) break;
            }
            return Score(fork, seat);
        }

        MythicAction BestChoice(MythicMatch match, int seat, bool lookAhead)
        {
            ChoiceRequest pending = match.Pending;
            List<int[]> candidates = Candidates(pending);
            if (!lookAhead || candidates.Count == 1) return MythicAction.Choose(seat, candidates[random.Next(candidates.Count)]);
            MythicAction best = null;
            double bestScore = double.MinValue;
            foreach (int[] picks in candidates)
            {
                MythicAction action = MythicAction.Choose(seat, picks);
                double score = Evaluate(match, action, seat, false) + random.NextDouble() * 0.01;
                if (score > bestScore) { bestScore = score; best = action; }
            }
            return best;
        }

        List<int[]> Candidates(ChoiceRequest pending)
        {
            var list = new List<int[]>();
            List<int> options = pending.Options;
            if (pending.Max <= 1)
            {
                foreach (int o in options) list.Add(new[] { o });
                if (pending.Min == 0) list.Add(new int[0]);
                return list;
            }
            int count = pending.Max;
            var seen = new HashSet<string>();
            for (int i = 0; i < ChoiceSamples * 3 && list.Count < ChoiceSamples; i++)
            {
                int[] picks = options.OrderBy(_ => random.Next()).Take(count).OrderBy(x => x).ToArray();
                if (seen.Add(string.Join(",", picks))) list.Add(picks);
            }
            if (pending.Min == 0) list.Add(new int[0]);
            return list;
        }

        /// <summary>Lane swing for this seat: round wins first, then lanes led, then power margin.</summary>
        public static double Score(MythicMatch match, int seat)
        {
            int foe = 1 - seat;
            if (match.Over) return match.Winner == seat ? 100000 : match.Winner == foe ? -100000 : 0;
            double score = 100 * (match.Seats[seat].RoundWins - match.Seats[foe].RoundWins);
            for (int lane = 0; lane < MythicMatch.Lanes; lane++)
            {
                int d = match.LaneScore(seat, lane) - match.LaneScore(foe, lane);
                score += 10 * Math.Sign(d) + Math.Max(-8, Math.Min(8, d));
            }
            return score;
        }

        /// <summary>Plays both seats until the match ends.</summary>
        public static MythicMatch PlayOut(MythicMatch match, MythicGreedyAI first, MythicGreedyAI second, int maxActions = 2000)
        {
            for (int i = 0; i < maxActions && !match.Over; i++)
            {
                int seat = match.SeatToAct;
                MythicResult result = (seat == 0 ? first : second).Act(match, seat);
                if (result == null || !result.Ok) throw new InvalidOperationException("Greedy AI made no legal input: " + (result?.Error ?? "none"));
            }
            return match;
        }
    }
}
