using System;
using DariNol.Core;

namespace DariNol.Tests
{
    /// <summary>Alat bantu tes: jam yang bisa dimajukan, pengacak deterministik, dan pembuat Game.</summary>
    public static class TestKit
    {
        public static readonly DateTime T0 = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Local);

        public static DateTime At(int y, int m, int d)
        {
            return new DateTime(y, m, d, 12, 0, 0, DateTimeKind.Local);
        }

        public static Func<double> Seeded(int seed)
        {
            return new Random(seed).NextDouble;
        }

        public sealed class FakeClock
        {
            public DateTime Now;
            public FakeClock(DateTime start) { Now = start; }
            public Func<DateTime> Fn { get { return () => Now; } }
        }

        public sealed class Harness
        {
            public Game Game;
            public FakeClock Clock;
            public System.Collections.Generic.List<GameEvent> Events = new System.Collections.Generic.List<GameEvent>();
        }

        public static Harness Make(Season? season = null, DateTime? start = null, int seed = 7, GameState state = null)
        {
            var h = new Harness { Clock = new FakeClock(start ?? T0) };
            h.Game = new Game(state, h.Clock.Fn, Seeded(seed), season);
            h.Game.Emitted += e => h.Events.Add(e);
            return h;
        }

        /// <summary>Menjalankan game sampai ada pelanggan di antrean, lalu mengembalikannya.</summary>
        public static Customer SpawnOne(Game g)
        {
            for (int i = 0; i < 400 && g.Queue.Count == 0; i++) g.Tick(0.1);
            return g.Queue.Count > 0 ? g.Queue[0] : null;
        }

        /// <summary>
        /// Melayani pelanggan seperti pemain: menyiapkan bahan, mengangkat dari wajan pada kematangan tertentu
        /// (null = pas, termasuk lebih lama untuk garing), memberi tambahan yang diminta, lalu menyajikan.
        /// </summary>
        public static void Layani(Game g, Customer c, double? doneness = null, bool turutiPermintaan = true)
        {
            for (int i = 0; i < 10 && g.Queue.Contains(c) && !c.Finishing; i++)
            {
                if (c.Frying) c.Doneness = doneness ?? (c.Garing ? 1.1 : 0.7);
                g.Tap(c.Id);
            }
            if (!g.Queue.Contains(c)) return;
            var req = c.Request != null ? Cfg.FindRequest(c.Request) : null;
            if (turutiPermintaan && req != null && req.Extra != null) g.AddExtra(c.Id, req.Extra);
            g.Tap(c.Id); // sajikan
        }

        public static double Avg(Func<double> fn, int n)
        {
            double t = 0;
            for (int i = 0; i < n; i++) t += fn();
            return t / n;
        }
    }
}
