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
    [TestFixture]
    public class BalanceStatsTests
    {
        [Test, Explicit]
        public void CardStats()
        {
            int perPair = int.Parse(Environment.GetEnvironmentVariable("GODWOVEN_SIMS") ?? "200");
            bool randomGods = Environment.GetEnvironmentVariable("GODWOVEN_RGODS") == "1";
            string[] f = MythicDecks.Factions;
            var played = new ConcurrentDictionary<string, int[]>(); // [plays, wins, offense, games]
            var godStats = new ConcurrentDictionary<string, int[]>(); // god in reserve: [games, wins]
            var sb = new StringBuilder();
            for (int i = 0; i < f.Length; i++) for (int j = i + 1; j < f.Length; j++)
            {
                int a = 0, b = 0, d = 0, early = 0;
                object lk = new object();
                Parallel.For(0, perPair, k =>
                {
                    bool swap = k % 2 == 1;
                    string s0 = swap ? f[j] : f[i], s1 = swap ? f[i] : f[j];
                    var rnd = new Random(k * 31 + i * 7 + j);
                    var setup = MythicDecks.Match(s0, s1, 7919 * k + 13 * i + j, firstSeat: (k / 2) % 2);
                    if (randomGods) setup.Seats = new[] { MythicDecks.RandomGods(s0, rnd, "P1"), MythicDecks.RandomGods(s1, rnd, "P2") };
                    var m = new MythicMatch(setup);
                    var ais = new[] { new MythicGreedyAI(k * 2 + 1), new MythicGreedyAI(k * 2 + 2) };
                    var plays = new List<(int seat, string card, bool off)>();
                    for (int n = 0; n < 2000 && !m.Over; n++)
                    {
                        int seat = m.SeatToAct;
                        var r = ais[seat].Act(m, seat);
                        foreach (var e in r.Events) if (e.Kind == MythicEventKind.CardPlayed) plays.Add((e.Seat, e.CardId, e.Stance == PlayStance.Offense));
                    }
                    int w = m.Winner;
                    foreach (var p in plays)
                    {
                        var arr = played.GetOrAdd(p.card, _ => new int[4]);
                        lock (arr) { arr[0]++; if (p.seat == w) arr[1]++; if (p.off) arr[2]++; }
                    }
                    for (int s = 0; s < 2; s++) foreach (var g in setup.Seats[s].Gods)
                    {
                        var arr = godStats.GetOrAdd(g, _ => new int[2]);
                        lock (arr) { arr[0]++; if (w == s) arr[1]++; }
                    }
                    int wf = w < 0 ? -1 : ((w == 0) != swap ? 0 : 1);
                    lock (lk) { if (wf == 0) a++; else if (wf == 1) b++; else d++; if (m.Round <= 6) early++; }
                });
                sb.AppendLine($"{f[i]} vs {f[j]}: {100.0 * a / Math.Max(1, a + b):F1}% (draws {d}, early {100.0 * early / perPair:F0}%)");
            }
            sb.AppendLine("card | plays | win% when played | offense%");
            foreach (var kv in played.OrderBy(k => k.Key))
                sb.AppendLine($"{kv.Key} {MythicCatalog.Get(kv.Key).Name} | {kv.Value[0]} | {100.0 * kv.Value[1] / kv.Value[0]:F0}% | {100.0 * kv.Value[2] / kv.Value[0]:F0}%");
            sb.AppendLine("god in reserve | games | win%");
            foreach (var kv in godStats.OrderBy(k => k.Key)) sb.AppendLine($"{kv.Key} {MythicCatalog.Get(kv.Key).Name} | {kv.Value[0]} | {100.0 * kv.Value[1] / kv.Value[0]:F0}%");
            System.IO.File.WriteAllText(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "godwoven-card-stats.txt"), sb.ToString());
        }
    }
}
