using System;
using System.Collections.Generic;

namespace DariNol.Core
{
    public sealed class Daily
    {
        public string Date = "";   // yyyy-MM-dd (waktu lokal)
        public int Served;
        public int Upgrades;
        public int Tipped;
        public List<string> Claimed = new List<string>();
        public int Ads;

        public int Stat(string stat)
        {
            switch (stat)
            {
                case "served": return Served;
                case "upgrades": return Upgrades;
                case "tipped": return Tipped;
                default: return 0;
            }
        }
    }

    public sealed class PendingIdle
    {
        public long Money;
        public long Omzet;
        public double Seconds;
    }

    public sealed class EventProgress
    {
        public int Served;                         // sajian event yang terjual
        public List<int> Claimed = new List<int>(); // indeks milestone yang sudah diambil
        public bool Seen;                          // pengantar event sudah ditampilkan
    }

    public sealed class GameStats
    {
        public int Served;
        public int Left;
        public long Tips;
        public int Taps;
    }

    public sealed class GameState
    {
        public int Version = 1;
        public long Money;            // Rupiah (laba bersih yang bisa dibelanjakan)
        public long Omzet;            // total pendapatan kotor sepanjang waktu (menentukan tahap)
        public int Stars;
        public int Stage = 1;
        public int[] Upgrades = new int[4];   // diindeks dengan (int)UpgradeKind
        public List<string> Menu = new List<string> { "bakwan" };
        public Dictionary<string, int> Affinity = new Dictionary<string, int>();
        public List<string> DecorOwned = new List<string> { "biasa" };
        public string DecorActive = "biasa";
        public int IdleCapLevel;
        public GameStats Stats = new GameStats();
        public Daily Daily = new Daily();
        public PendingIdle PendingIdle;
        /// <summary>Progres event per tahun Hijriah, mis. "ramadan-1448".</summary>
        public Dictionary<string, EventProgress> Events = new Dictionary<string, EventProgress>();
        public long LastSeenMs;       // milidetik sejak epoch Unix (UTC)
        public long CreatedMs;
        public bool IntroSeen;
        public bool TutorialDone;     // tutorial memasak sudah selesai atau dilewati

        public int Level(UpgradeKind k) { return Upgrades[(int)k]; }
        public void SetLevel(UpgradeKind k, int v) { Upgrades[(int)k] = v; }

        public static GameState New(DateTime nowLocal)
        {
            var s = new GameState();
            long ms = Clock.ToMs(nowLocal);
            s.Daily = EmptyDaily(nowLocal);
            s.LastSeenMs = ms;
            s.CreatedMs = ms;
            return s;
        }

        public static Daily EmptyDaily(DateTime nowLocal)
        {
            return new Daily { Date = Clock.DateKey(nowLocal) };
        }

        /// <summary>
        /// Membersihkan state hasil muat dari penyimpanan: nilai negatif, tahap di luar rentang, dan data rusak
        /// dikembalikan ke nilai aman supaya save lama atau korup tidak membuat game crash.
        /// </summary>
        public void Sanitize(DateTime nowLocal)
        {
            Money = Math.Max(0, Money);
            Omzet = Math.Max(0, Omzet);
            Stars = Math.Max(0, Stars);
            Stage = Math.Min(Cfg.Stages.Length, Math.Max(1, Stage));
            if (Upgrades == null || Upgrades.Length != 4) Upgrades = new int[4];
            for (int i = 0; i < Upgrades.Length; i++)
            {
                int max = Cfg.FindUpgrade((UpgradeKind)i).MaxLevel;
                Upgrades[i] = Math.Min(max, Math.Max(0, Upgrades[i]));
            }
            if (Menu == null) Menu = new List<string>();
            Menu.RemoveAll(id => Cfg.FindMenu(id) == null || Cfg.IsEventMenu(id));
            if (Menu.Count == 0) Menu.Add("bakwan");
            if (Affinity == null) Affinity = new Dictionary<string, int>();
            if (DecorOwned == null || DecorOwned.Count == 0) DecorOwned = new List<string> { "biasa" };
            DecorOwned.RemoveAll(id => Cfg.FindDecor(id) == null);
            if (!DecorOwned.Contains("biasa")) DecorOwned.Insert(0, "biasa");
            if (DecorActive == null || !DecorOwned.Contains(DecorActive)) DecorActive = "biasa";
            IdleCapLevel = Math.Min(Cfg.IdleMaxLevel, Math.Max(0, IdleCapLevel));
            if (Stats == null) Stats = new GameStats();
            if (Daily == null || string.IsNullOrEmpty(Daily.Date)) Daily = EmptyDaily(nowLocal);
            if (Daily.Claimed == null) Daily.Claimed = new List<string>();
            if (PendingIdle != null && PendingIdle.Money <= 0) PendingIdle = null;
            if (Events == null) Events = new Dictionary<string, EventProgress>();
            foreach (var p in Events.Values)
            {
                if (p.Claimed == null) p.Claimed = new List<int>();
                p.Served = Math.Max(0, p.Served);
            }
            long now = Clock.ToMs(nowLocal);
            if (LastSeenMs <= 0 || LastSeenMs > now) LastSeenMs = now;
            if (CreatedMs <= 0) CreatedMs = now;
        }
    }

    /// <summary>Utilitas waktu. Semua waktu "lokal" memakai DateTime.Kind = Local.</summary>
    public static class Clock
    {
        static readonly DateTime Epoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        public static long ToMs(DateTime local)
        {
            return (long)(local.ToUniversalTime() - Epoch).TotalMilliseconds;
        }

        public static DateTime FromMs(long ms)
        {
            return Epoch.AddMilliseconds(ms).ToLocalTime();
        }

        public static string DateKey(DateTime local)
        {
            return local.Year.ToString("0000") + "-" + local.Month.ToString("00") + "-" + local.Day.ToString("00");
        }
    }
}
