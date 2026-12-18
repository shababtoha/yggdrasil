using System;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using NUnit.Framework;
using Yggdrasil.Rules.Mythic;

namespace Yggdrasil.Rules.Tests.Mythic
{
    [TestFixture]
    public class AblationTests
    {
        static double Rate(string fa, string fb, int n, Func<string, MythicSeatSetup, MythicSeatSetup> edit)
        {
            int a = 0, b = 0; object lk = new object();
            Parallel.For(0, n, k =>
            {
                bool swap = k % 2 == 1;
                string s0 = swap ? fb : fa, s1 = swap ? fa : fb;
                var setup = MythicDecks.Match(s0, s1, 7919 * k + 5, firstSeat: (k / 2) % 2);
                setup.Seats[0] = edit(s0, setup.Seats[0]); setup.Seats[1] = edit(s1, setup.Seats[1]);
                var m = new MythicMatch(setup);
                MythicGreedyAI.PlayOut(m, new MythicGreedyAI(k * 2 + 1), new MythicGreedyAI(k * 2 + 2));
                int w = m.Winner < 0 ? -1 : ((m.Winner == 0) != swap ? 0 : 1);
                lock (lk) { if (w == 0) a++; else if (w == 1) b++; }
            });
            return 100.0 * a / Math.Max(1, a + b);
        }

        [Test, Explicit]
        public void Ablate()
        {
            string fa = Environment.GetEnvironmentVariable("FA"), fb = Environment.GetEnvironmentVariable("FB"), target = Environment.GetEnvironmentVariable("FT");
            int n = int.Parse(Environment.GetEnvironmentVariable("GODWOVEN_SIMS") ?? "200");
            var sb = new StringBuilder();
            sb.AppendLine($"base {fa} vs {fb}: {Rate(fa, fb, n, (f, s) => s):F1}");
            foreach (var card in MythicCatalog.Mortals(target))
            {
                double r = Rate(fa, fb, n, (f, s) => { if (f == target) s.Deck = s.Deck.Where(id => id != card.Id).ToList(); return s; });
                sb.AppendLine($"without {card.Id} {card.Name}: {r:F1}");
            }
            System.IO.File.WriteAllText(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "godwoven-ablate.txt"), sb.ToString());
        }
    }
}
