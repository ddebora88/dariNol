using System;
using System.Collections.Generic;
using System.IO;
using DariNol.Core;
using UnityEngine;

namespace DariNol.App
{
    [Serializable] public sealed class KvInt { public string k; public int v; }
    [Serializable] public sealed class DailyDto { public string date; public int served, upgrades, tipped, ads; public List<string> claimed = new List<string>(); }
    [Serializable] public sealed class EventDto { public string key; public int served; public List<int> claimed = new List<int>(); public bool seen; }

    /// <summary>Bentuk data di disk. JsonUtility tidak mendukung Dictionary, jadi state diratakan jadi daftar.</summary>
    [Serializable]
    public sealed class SaveDto
    {
        public int version = 1;
        public long money, omzet;
        public int stars, stage;
        public int[] upgrades;
        public List<string> menu = new List<string>();
        public List<KvInt> affinity = new List<KvInt>();
        public List<string> decorOwned = new List<string>();
        public string decorActive;
        public int idleCapLevel;
        public int served, left, taps;
        public long tips;
        public DailyDto daily = new DailyDto();
        public bool hasPending;
        public long pendingMoney, pendingOmzet;
        public double pendingSeconds;
        public List<EventDto> events = new List<EventDto>();
        public long lastSeenMs, createdMs;
        public bool introSeen;
        public bool tutorialDone;
    }

    /// <summary>Menyimpan dan memuat progres sebagai JSON di persistentDataPath, dengan cadangan .bak.</summary>
    public sealed class SaveStore
    {
        readonly string path;
        readonly string backup;
        readonly string temp;

        public SaveStore(string directory = null)
        {
            string dir = directory ?? Application.persistentDataPath;
            path = Path.Combine(dir, "save.json");
            backup = path + ".bak";
            temp = path + ".tmp";
        }

        public static SaveDto ToDto(GameState s)
        {
            var d = new SaveDto
            {
                money = s.Money, omzet = s.Omzet, stars = s.Stars, stage = s.Stage,
                upgrades = (int[])s.Upgrades.Clone(),
                menu = new List<string>(s.Menu), decorOwned = new List<string>(s.DecorOwned), decorActive = s.DecorActive,
                idleCapLevel = s.IdleCapLevel, served = s.Stats.Served, left = s.Stats.Left, taps = s.Stats.Taps, tips = s.Stats.Tips,
                lastSeenMs = s.LastSeenMs, createdMs = s.CreatedMs, introSeen = s.IntroSeen,
                tutorialDone = s.TutorialDone,
            };
            foreach (var kv in s.Affinity) d.affinity.Add(new KvInt { k = kv.Key, v = kv.Value });
            d.daily = new DailyDto
            {
                date = s.Daily.Date, served = s.Daily.Served, upgrades = s.Daily.Upgrades, tipped = s.Daily.Tipped,
                ads = s.Daily.Ads, claimed = new List<string>(s.Daily.Claimed),
            };
            if (s.PendingIdle != null)
            {
                d.hasPending = true;
                d.pendingMoney = s.PendingIdle.Money; d.pendingOmzet = s.PendingIdle.Omzet; d.pendingSeconds = s.PendingIdle.Seconds;
            }
            foreach (var kv in s.Events)
                d.events.Add(new EventDto { key = kv.Key, served = kv.Value.Served, claimed = new List<int>(kv.Value.Claimed), seen = kv.Value.Seen });
            return d;
        }

        public static GameState FromDto(SaveDto d, DateTime nowLocal)
        {
            var s = GameState.New(nowLocal);
            s.Money = d.money; s.Omzet = d.omzet; s.Stars = d.stars; s.Stage = d.stage;
            if (d.upgrades != null && d.upgrades.Length == 4) s.Upgrades = (int[])d.upgrades.Clone();
            s.Menu = d.menu != null ? new List<string>(d.menu) : new List<string>();
            s.DecorOwned = d.decorOwned != null ? new List<string>(d.decorOwned) : new List<string>();
            s.DecorActive = d.decorActive;
            s.IdleCapLevel = d.idleCapLevel;
            s.Stats = new GameStats { Served = d.served, Left = d.left, Taps = d.taps, Tips = d.tips };
            s.Affinity = new Dictionary<string, int>();
            if (d.affinity != null) foreach (var kv in d.affinity) if (kv != null && kv.k != null) s.Affinity[kv.k] = kv.v;
            if (d.daily != null)
                s.Daily = new Daily
                {
                    Date = d.daily.date, Served = d.daily.served, Upgrades = d.daily.upgrades, Tipped = d.daily.tipped, Ads = d.daily.ads,
                    Claimed = d.daily.claimed != null ? new List<string>(d.daily.claimed) : new List<string>(),
                };
            s.PendingIdle = d.hasPending ? new PendingIdle { Money = d.pendingMoney, Omzet = d.pendingOmzet, Seconds = d.pendingSeconds } : null;
            s.Events = new Dictionary<string, EventProgress>();
            if (d.events != null)
                foreach (var e in d.events)
                    if (e != null && e.key != null)
                        s.Events[e.key] = new EventProgress { Served = e.served, Claimed = e.claimed != null ? new List<int>(e.claimed) : new List<int>(), Seen = e.seen };
            s.LastSeenMs = d.lastSeenMs; s.CreatedMs = d.createdMs; s.IntroSeen = d.introSeen; s.TutorialDone = d.tutorialDone;
            s.Sanitize(nowLocal);
            return s;
        }

        public GameState Load(DateTime nowLocal)
        {
            foreach (var file in new[] { path, backup })
            {
                try
                {
                    if (!File.Exists(file)) continue;
                    var dto = JsonUtility.FromJson<SaveDto>(File.ReadAllText(file));
                    if (dto != null) return FromDto(dto, nowLocal);
                }
                catch (Exception e)
                {
                    Debug.LogWarning("Save rusak (" + file + "): " + e.Message);
                }
            }
            return GameState.New(nowLocal);
        }

        public void Save(GameState state)
        {
            try
            {
                state.LastSeenMs = Clock.ToMs(DateTime.Now);
                File.WriteAllText(temp, JsonUtility.ToJson(ToDto(state)));
                if (File.Exists(path)) File.Copy(path, backup, true);
                File.Copy(temp, path, true);
                File.Delete(temp);
            }
            catch (Exception e)
            {
                Debug.LogWarning("Gagal menyimpan: " + e.Message); // penyimpanan penuh atau diblokir: game tetap jalan
            }
        }

        public void Delete()
        {
            foreach (var f in new[] { path, backup, temp })
            {
                try { if (File.Exists(f)) File.Delete(f); } catch (Exception) { /* abaikan */ }
            }
        }
    }
}
