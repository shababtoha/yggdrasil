using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using NUnit.Framework;
using Yggdrasil.Rules.Mythic;

namespace Yggdrasil.Rules.Tests.Mythic
{
    /// <summary>
    /// God system balance run (greedy AI both seats). GODWOVEN_SIMS matches per faction pair (default 600).
    /// GODWOVEN_STARTER=1 uses the starter patrons instead of random picks and placement.
    /// Writes the report to godwoven-patron-sims.txt in the temp folder.
    /// </summary>
    [TestFixture]
    public class PatronSimTests
    {
        [Test, Explicit]
        public void PatronSim()
        {
            int n = int.Parse(Environment.GetEnvironmentVariable("GODWOVEN_SIMS") ?? "600");
            bool starter = Environment.GetEnvironmentVariable("GODWOVEN_STARTER") == "1";
            string outFile = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "godwoven-patron-sims.txt");
            string[] f = MythicDecks.Factions;
            var god = new ConcurrentDictionary<string, int[]>();   // [slot*2]: games, wins
            var pair = new ConcurrentDictionary<string, int[]>();
            var sb = new StringBuilder();
            int allTotal = 0, allEarly = 0; long rounds = 0; object lk = new object();
            for (int i = 0; i < f.Length; i++) for (int j = i + 1; j < f.Length; j++)
            {
                int wins = 0, total = 0, early = 0, draws = 0;
                Parallel.For(0, n, k =>
                {
                    bool swap = k % 2 == 1;
                    string s0 = swap ? f[j] : f[i], s1 = swap ? f[i] : f[j];
                    var rnd = new Random(k * 31 + i * 7 + j);
                    var setup = MythicDecks.Match(s0, s1, 7919 * k + 13 * i + j, firstSeat: (k / 2) % 2);
                    if (!starter) setup.Seats = new[] { MythicDecks.RandomGods(s0, rnd, "P1"), MythicDecks.RandomGods(s1, rnd, "P2") };
                    var m = new MythicMatch(setup);
                    MythicGreedyAI.PlayOut(m, new MythicGreedyAI(k * 2 + 1), new MythicGreedyAI(k * 2 + 2));
                    int iSeat = swap ? 1 : 0;
                    lock (lk)
                    {
                        total++; allTotal++; rounds += m.Round;
                        if (m.Round <= 6) { early++; allEarly++; }
                        if (m.Winner == iSeat) wins++; else if (m.Winner < 0) draws++;
                    }
                    for (int s = 0; s < 2; s++)
                    {
                        var gs = setup.Seats[s].Gods;
                        string key = string.Join(" / ", gs.Select(g => MythicCatalog.Get(g).Name));
                        var pa = pair.GetOrAdd(key, _ => new int[2]);
                        lock (pa) { pa[0]++; if (m.Winner == s) pa[1]++; }
                        for (int slot = 0; slot < 2; slot++)
                        {
                            var a = god.GetOrAdd(gs[slot], _ => new int[4]);
                            lock (a) { a[slot * 2]++; if (m.Winner == s) a[slot * 2 + 1]++; }
                        }
                    }
                });
                sb.AppendLine($"{f[i]} vs {f[j]}: {f[i]} wins {100.0 * wins / total:F1}% (draws {draws}; of decided {100.0 * wins / Math.Max(1, total - draws):F1}%), early {100.0 * early / total:F1}%");
            }
            sb.AppendLine($"ALL early {100.0 * allEarly / allTotal:F1}%, avg rounds {(double)rounds / allTotal:F2}");
            sb.AppendLine("god | win% | as slot0 (upper/Offense) | as slot1 (lower/Defense) | games");
            foreach (var kv in god.OrderByDescending(x => (double)(x.Value[1] + x.Value[3]) / (x.Value[0] + x.Value[2])))
            {
                var v = kv.Value;
                sb.AppendLine($"{MythicCatalog.Get(kv.Key).Name} | {100.0 * (v[1] + v[3]) / (v[0] + v[2]):F1} | {100.0 * v[1] / Math.Max(1, v[0]):F0} | {100.0 * v[3] / Math.Max(1, v[2]):F0} | {v[0] + v[2]}");
            }
            var ps = pair.Where(x => x.Value[0] >= 30).OrderByDescending(x => (double)x.Value[1] / x.Value[0]).ToList();
            sb.AppendLine("all ordered pairs (upper / lower):"); foreach (var kv in ps) sb.AppendLine($"  {MythicCatalog.Get(MythicCatalog.All.First(c => c.Name == kv.Key.Split(" / ")[0]).Id).Faction} {kv.Key} {100.0 * kv.Value[1] / kv.Value[0]:F0}% ({kv.Value[0]})");
            sb.AppendLine("top pairs:"); foreach (var kv in ps.Take(5)) sb.AppendLine($"  {kv.Key} {100.0 * kv.Value[1] / kv.Value[0]:F0}% ({kv.Value[0]})");
            sb.AppendLine("bottom pairs:"); foreach (var kv in ps.Skip(Math.Max(0, ps.Count - 5))) sb.AppendLine($"  {kv.Key} {100.0 * kv.Value[1] / kv.Value[0]:F0}% ({kv.Value[0]})");
            System.IO.File.WriteAllText(outFile, sb.ToString());
        }
    }
}
