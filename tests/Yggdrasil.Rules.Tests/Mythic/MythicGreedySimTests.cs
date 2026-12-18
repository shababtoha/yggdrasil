using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using NUnit.Framework;
using Yggdrasil.Rules.Mythic;

namespace Yggdrasil.Rules.Tests.Mythic
{
    [TestFixture]
    public class MythicGreedySimTests
    {
        [Test]
        public void GreedyAIPlaysLegalMatchesToTheEnd()
        {
            for (int seed = 0; seed < 3; seed++)
            {
                var m = new MythicMatch(MythicDecks.Match(MythicCatalog.Norse, MythicCatalog.Roman, seed));
                MythicGreedyAI.PlayOut(m, new MythicGreedyAI(seed), new MythicGreedyAI(seed + 100));
                Assert.That(m.Over, Is.True);
                Assert.That(m.Round, Is.InRange(5, 9));
            }
        }

        /// <summary>Balance run. Set GODWOVEN_SIMS=matches-per-pair to run; writes the table to the test output.</summary>
        [Test, Explicit("Long balance simulation")]
        public void GreedyBalanceReport()
        {
            int perPair = int.TryParse(Environment.GetEnvironmentVariable("GODWOVEN_SIMS"), out int n) ? n : 200;
            string[] f = MythicDecks.Factions;
            var report = new StringBuilder();
            report.AppendLine("pair | matches | A wins | B wins | draws | A win% (of decided) | ended by round 6 | avg rounds");
            var watch = Stopwatch.StartNew();
            int totalEarly = 0, total = 0;
            var rounds = new int[10];
            for (int i = 0; i < f.Length; i++)
                for (int j = i + 1; j < f.Length; j++)
                {
                    string only = Environment.GetEnvironmentVariable("GODWOVEN_PAIR");
                    if (!string.IsNullOrEmpty(only) && only != f[i] + "-" + f[j]) continue;
                    var results = new (int winnerFaction, int rounds)[perPair];
                    Parallel.For(0, perPair, k =>
                    {
                        bool swap = k % 2 == 1;
                        string s0 = swap ? f[j] : f[i], s1 = swap ? f[i] : f[j];
                        var m = new MythicMatch(MythicDecks.Match(s0, s1, 7919 * k + 13 * i + j, firstSeat: (k / 2) % 2));
                        MythicGreedyAI.PlayOut(m, new MythicGreedyAI(k * 2 + 1), new MythicGreedyAI(k * 2 + 2));
                        int w = m.Winner < 0 ? -1 : ((m.Winner == 0) != swap ? 0 : 1);
                        results[k] = (w, m.Round);
                    });
                    int a = results.Count(r => r.winnerFaction == 0), b = results.Count(r => r.winnerFaction == 1), d = perPair - a - b;
                    int early = results.Count(r => r.rounds <= 6);
                    foreach (var r in results) rounds[r.rounds]++;
                    totalEarly += early; total += perPair;
                    report.AppendLine($"{f[i]} vs {f[j]} | {perPair} | {a} | {b} | {d} | {100.0 * a / Math.Max(1, a + b):F1}% | {100.0 * early / perPair:F1}% | {results.Average(r => r.rounds):F2}");
                }
            report.AppendLine($"All | {total} | ended by round 6: {100.0 * totalEarly / Math.Max(1, total):F1}% | rounds: " + string.Join(", ", Enumerable.Range(5, 5).Select(r => r + ":" + rounds[r])));
            report.AppendLine($"Time {watch.Elapsed.TotalSeconds:F0}s");
            TestContext.Out.WriteLine(report.ToString());
            System.IO.File.WriteAllText(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "godwoven-greedy-sims.md"), report.ToString());
        }
    }
}
