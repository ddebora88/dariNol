using System;
using System.Collections.Generic;

namespace DariNol.Core
{
    public sealed class Customer
    {
        public int Id;
        public string CharId;       // null untuk pelanggan biasa
        public int AvatarSeed;      // menentukan tampilan pelanggan biasa
        public string MenuId;
        public double Patience;
        public double MaxPatience;
        public int Progress;
        public string Request;      // permintaan khusus (id Cfg.Requests), null jika tidak ada
        public string RequestText;  // kalimat permintaan yang diucapkan pelanggan
        public bool Frying;         // bahan sudah disiapkan dan sedang dimasak di wajan
        public double Doneness;     // kematangan: 0 mentah, 1 matang biasa; lihat Cfg.CookOf
        public bool Finishing;      // langkah akhir: tambah sambal/gula/bungkus lalu sajikan
        public Cook Cooked;         // hasil angkat dari wajan (None untuk menu tanpa wajan)
        public List<string> Added = new List<string>(); // tambahan yang sudah diberikan (id Cfg.Extras)

        public bool Garing { get { return Request == "garing"; } }
    }

    public enum GameEventType { Spawn, Tap, Serve, Leave, Stage, Story, Season, Rush, Buka, Settled, Changed, Fry, Finish, Extra, ShopReady, Redo }

    public struct GameEvent
    {
        public GameEventType Type;
        public int CustomerId;
        public long Gross, Net, Tip;
        public bool Auto;
        public int Stage;
        public string CharId;
        public int Index;
        public Season Season;
        public bool Active;
        public long Bonus;
        public int Stars;
        public Reaction Reaction;   // Serve/Leave: reaksi pelanggan
        public string Comment;      // Serve/Leave: komentar pelanggan
        public bool Ok;             // Extra: tambahan ini memang diminta pelanggan
        public string ExtraId;      // Extra: tambahan yang diberikan
        public Cook Cook;           // Serve: hasil masakan
    }

    public struct Result
    {
        public bool Ok;
        public string Reason;
        public static Result Yes { get { return new Result { Ok = true }; } }
        public static Result No(string reason) { return new Result { Ok = false, Reason = reason }; }
    }

    public sealed class MilestoneStatus
    {
        public int Index;
        public Milestone Milestone;
        public bool Reached;
        public bool Claimed;
    }

    public sealed class EventStatus
    {
        public Season Season;
        public int Served;
        public List<MilestoneStatus> Milestones = new List<MilestoneStatus>();
        public MilestoneStatus Next;   // milestone berikutnya yang belum tercapai, atau null
        public bool Seen;
    }

    public struct RushState
    {
        public bool Active;
        public double Seconds;
    }

    public struct MissionProgress
    {
        public int Value, Target;
        public bool Done, Claimed;
    }

    /// <summary>
    /// Logika game murni: ekonomi, pelanggan, idle, misi, dan event musiman.
    /// Tidak bergantung pada Unity, sehingga bisa dites di luar editor.
    /// </summary>
    public sealed class Game
    {
        public GameState State;
        public List<Customer> Queue = new List<Customer>();
        /// <summary>Musim aktif saat ini (None di luar Ramadan dan Lebaran).</summary>
        public Season CurrentSeason { get; private set; }
        /// <summary>Bintang dari hadiah event yang diambil otomatis saat game dibuka (untuk ditampilkan UI).</summary>
        public int PendingSettled;
        public event Action<GameEvent> Emitted;

        readonly Func<DateTime> now;
        readonly Func<double> rng;
        readonly Season? seasonOverride;   // null = otomatis mengikuti kalender Hijriah
        string seasonKeyNow;
        int nextId = 1;
        double spawnTimer = 1.5;
        double empTimer;
        double sec;
        bool rushActive;
        double rushT = Cfg.RushFirstDelay;
        double rushEarned;

        /// <param name="state">State awal; null untuk permainan baru.</param>
        /// <param name="clock">Jam lokal; null memakai DateTime.Now.</param>
        /// <param name="random">Pengacak 0..1; null memakai System.Random.</param>
        /// <param name="forcedSeason">Memaksa musim (pratinjau/tes). Null = otomatis.</param>
        public Game(GameState state = null, Func<DateTime> clock = null, Func<double> random = null, Season? forcedSeason = null)
        {
            now = clock ?? (() => DateTime.Now);
            if (random == null)
            {
                var r = new Random();
                random = r.NextDouble;
            }
            rng = random;
            seasonOverride = forcedSeason;
            State = state ?? GameState.New(now());
            EnsureDaily();
            ApplyOffline();
            RefreshSeason(true);
        }

        void Emit(GameEvent e)
        {
            var h = Emitted;
            if (h != null) h(e);
        }

        void Emit(GameEventType t)
        {
            Emit(new GameEvent { Type = t });
        }

        // ---------- rumus ekonomi ----------

        public static long RoundHalfUp(double x) { return (long)Math.Floor(x + 0.5); }

        /// <summary>Pembulatan ke 2 angka penting supaya biaya terlihat rapi (mis. 9.200 bukan 9.187).</summary>
        public static long NiceRound(double n)
        {
            if (n < 100) return RoundHalfUp(n);
            double p = Math.Pow(10, Math.Floor(Math.Log10(n)) - 1);
            return RoundHalfUp(n / p) * (long)p;
        }

        public static int IdleCapHours(int level) { return Cfg.IdleBaseHours + level; }

        public double PriceMult() { return Math.Pow(Cfg.PriceGrowth, State.Level(UpgradeKind.Bumbu)); }

        /// <summary>Batas meja dari tahap saat ini: tahap 1 = 2 meja, tahap 5 = 6 meja.</summary>
        public int SlotCap() { return Math.Min(Cfg.MaxSlots, State.Stage + Cfg.StartSlots); }

        /// <summary>Meja dari upgrade, dibatasi tahap. Tidak termasuk meja tambahan event.</summary>
        public int BaseSlots() { return Math.Min(SlotCap(), Cfg.StartSlots + State.Level(UpgradeKind.Etalase)); }

        public int Slots() { return BaseSlots() + (CurrentSeason == Season.Lebaran ? Cfg.LebaranExtraSlots : 0); }

        public double PerTap() { return 1 + Cfg.TapBonus * State.Level(UpgradeKind.Alat); }

        public int TapsNeeded(string menuId)
        {
            return Math.Max(1, (int)Math.Ceiling(Cfg.FindMenu(menuId).Taps / PerTap() - 1e-9));
        }

        public long Gross(string menuId) { return RoundHalfUp(Cfg.FindMenu(menuId).Price * PriceMult()); }

        public long Net(string menuId) { return Gross(menuId) - Cfg.FindMenu(menuId).Cost; }

        /// <summary>Biaya level berikutnya, atau -1 jika sudah maksimal.</summary>
        public long UpgradeCost(UpgradeKind kind)
        {
            var def = Cfg.FindUpgrade(kind);
            int lvl = State.Level(kind);
            if (lvl >= def.MaxLevel) return -1;
            if (def.Costs != null) return def.Costs[lvl];
            return NiceRound(def.BaseCost * Math.Pow(def.Growth, lvl));
        }

        /// <summary>Tahap berikutnya, atau null jika sudah di tahap akhir.</summary>
        public Stage NextStage()
        {
            return State.Stage < Cfg.Stages.Length ? Cfg.Stages[State.Stage] : null;
        }

        public double StageProgress()
        {
            var next = NextStage();
            if (next == null) return 1;
            long cur = Cfg.Stages[State.Stage - 1].OmzetNeeded;
            double p = (double)(State.Omzet - cur) / (next.OmzetNeeded - cur);
            return Math.Min(1, Math.Max(0, p));
        }

        /// <summary>Perkiraan pemasukan idle per detik (0 jika belum ada karyawan).</summary>
        public void IdleRate(out double net, out double gross)
        {
            net = 0; gross = 0;
            int lvl = State.Level(UpgradeKind.Karyawan);
            if (lvl < 1) return;
            var best = new List<KeyValuePair<long, long>>(); // (net, gross)
            foreach (var id in State.Menu) best.Add(new KeyValuePair<long, long>(Net(id), Gross(id)));
            best.Sort((a, b) => b.Key.CompareTo(a.Key));
            int take = Math.Min(3, best.Count);
            double sn = 0, sg = 0;
            for (int i = 0; i < take; i++) { sn += best[i].Key; sg += best[i].Value; }
            double perSec = (1 / Cfg.KaryawanInterval(lvl)) * Cfg.IdleFactor;
            net = sn / take * perSec;
            gross = sg / take * perSec;
        }

        public double IdleCapSeconds() { return IdleCapHours(State.IdleCapLevel) * 3600.0; }

        // ---------- offline / idle ----------

        void ApplyOffline()
        {
            var s = State;
            long nowMs = Clock.ToMs(now());
            double elapsed = Math.Max(0, (nowMs - s.LastSeenMs) / 1000.0);
            s.LastSeenMs = nowMs;
            if (elapsed < 60) return;
            double rn, rg;
            IdleRate(out rn, out rg);
            if (rn <= 0) return;
            double secs = Math.Min(elapsed, IdleCapSeconds());
            long money = (long)Math.Floor(rn * secs);
            long omzet = (long)Math.Floor(rg * secs);
            if (money < 1) return;
            var p = s.PendingIdle;
            if (p != null)
            {
                p.Money += money;
                p.Omzet += omzet;
                p.Seconds = Math.Min(p.Seconds + secs, IdleCapSeconds());
            }
            else
            {
                s.PendingIdle = new PendingIdle { Money = money, Omzet = omzet, Seconds = secs };
            }
        }

        /// <summary>
        /// Dipanggil saat aplikasi kembali dari latar belakang: menghitung hasil idle selama pemain pergi.
        /// (Di perangkat mobile aplikasi bisa tetap di memori berjam-jam tanpa pernah dimuat ulang.)
        /// </summary>
        public void Resume()
        {
            ApplyOffline();
            RefreshSeason(false);
            Emit(GameEventType.Changed);
        }

        /// <summary>Mengambil hasil idle. multiplier = 2 jika pemain menonton iklan berhadiah.</summary>
        public Result CollectIdle(int multiplier = 1)
        {
            var p = State.PendingIdle;
            if (p == null) return Result.No("Tidak ada hasil idle");
            State.Money += p.Money * multiplier;
            State.Omzet += p.Omzet * multiplier;
            State.PendingIdle = null;
            CheckStage();
            Emit(GameEventType.Changed);
            return Result.Yes;
        }

        // ---------- loop utama ----------

        public void Tick(double dt)
        {
            dt = Math.Min(dt, 1); // tab/aplikasi yang tidur tidak boleh meledakkan simulasi
            sec += dt;
            if (sec >= 1)
            {
                sec = 0;
                EnsureDaily();
                RefreshSeason(false);
            }
            TickRush(dt);

            // pelanggan datang (tidak saat tutorial, supaya pemain bisa belajar dengan tenang)
            if (!Calm) spawnTimer -= dt;
            if (spawnTimer <= 0)
            {
                if (Queue.Count < Slots()) Spawn();
                spawnTimer = NextArrival();
            }

            // kesabaran habis = pelanggan pergi, tanpa denda
            foreach (var c in new List<Customer>(Queue))
            {
                if (c.Frying) c.Doneness = Math.Min(Cfg.DoneCap, c.Doneness + dt / Cfg.FryTime);
                if (!Calm) c.Patience -= dt;
                if (c.Patience <= 0)
                {
                    Queue.Remove(c);
                    State.Stats.Left++;
                    Emit(new GameEvent { Type = GameEventType.Leave, CustomerId = c.Id, Reaction = Reaction.Pergi, Comment = Comment(Reaction.Pergi, null) });
                }
            }

            // karyawan melayani otomatis
            int lvl = Calm ? 0 : State.Level(UpgradeKind.Karyawan);
            if (lvl > 0)
            {
                empTimer += dt;
                double interval = Cfg.KaryawanInterval(lvl);
                if (empTimer >= interval)
                {
                    if (Queue.Count > 0)
                    {
                        empTimer = 0;
                        Serve(Queue[0], true);
                    }
                    else
                    {
                        empTimer = interval; // siaga: langsung bekerja saat ada pelanggan
                    }
                }
            }
        }

        /// <summary>Rata-rata jeda antar pelanggan; makin maju usahanya, makin ramai.</summary>
        public double NextArrival()
        {
            var s = State;
            int ups = 0;
            for (int i = 0; i < s.Upgrades.Length; i++) ups += s.Upgrades[i];
            double reputation = s.Stage * 0.5 + s.Menu.Count * 0.15 + ups * 0.06;
            double mean = Math.Min(7, Math.Max(1.6, 7 - reputation));
            if (CurrentSeason == Season.Lebaran) mean *= Cfg.LebaranArrival;
            if (rushActive) mean *= Cfg.RushArrival;
            return mean * (0.7 + 0.6 * rng());
        }

        T Pick<T>(IList<T> list)
        {
            int i = Math.Min(list.Count - 1, (int)Math.Floor(rng() * list.Count));
            return list[i];
        }

        void Spawn()
        {
            var s = State;
            var chars = new List<Character>();
            foreach (var c in Cfg.Characters)
                if (c.Stage <= s.Stage && (c.Season == Season.None || c.Season == CurrentSeason)) chars.Add(c);
            var evMenu = EventMenu();
            string charId = null;
            int avatar = (int)Math.Floor(rng() * 1000);
            string menuId = Pick(s.Menu);
            if (evMenu.Count > 0)
            {
                double share = CurrentSeason == Season.Ramadan && rushActive ? 0.7 : 0.4;
                if (rng() < share) menuId = Pick(evMenu).Id;
            }
            if (chars.Count > 0 && rng() < 0.4)
            {
                var seasonal = chars.FindAll(c => c.Season != Season.None);
                // karakter event lebih sering muncul karena eventnya singkat
                Character ch = seasonal.Count > 0 && rng() < 0.5 ? Pick(seasonal) : Pick(chars);
                charId = ch.Id;
                bool favOk = s.Menu.Contains(ch.Fav) || evMenu.Exists(m => m.Id == ch.Fav);
                if (favOk && rng() < 0.6) menuId = ch.Fav;
            }
            var cust = new Customer
            {
                Id = nextId++, CharId = charId, AvatarSeed = avatar, MenuId = menuId,
                Patience = Cfg.BasePatience, MaxPatience = Cfg.BasePatience, Progress = 0,
            };
            if (rng() < Cfg.RequestChance) AddRequest(cust);
            Queue.Add(cust);
            Emit(new GameEvent { Type = GameEventType.Spawn, CustomerId = cust.Id });
        }

        void AddRequest(Customer c)
        {
            var fits = new List<RequestDef>();
            foreach (var r in Cfg.Requests) if (r.Fits(c.MenuId)) fits.Add(r);
            if (fits.Count == 0) return;
            RequestDef req = Pick(fits);
            bool usual = false;
            var ch = c.CharId != null ? Cfg.FindCharacter(c.CharId) : null;
            if (ch != null && ch.FavReq != null && rng() < Cfg.FavReqChance)
            {
                var fav = Cfg.FindRequest(ch.FavReq);
                if (fav != null && fav.Fits(c.MenuId)) { req = fav; usual = true; }
            }
            c.Request = req.Id;
            string ask = Pick(req.Asks);
            int aff;
            State.Affinity.TryGetValue(c.CharId ?? "", out aff);
            // langganan yang sudah akrab cukup bilang "seperti biasa"
            c.RequestText = usual && aff >= 3 ? "Seperti biasa ya. " + ask : ask;
        }

        string Comment(Reaction r, string requestId)
        {
            string text = Pick(Cfg.Comments(r));
            var req = requestId != null ? Cfg.FindRequest(requestId) : null;
            return text.Replace("{req}", req != null ? req.Label.ToLowerInvariant() : "");
        }

        // ---------- aksi pemain ----------

        /// <summary>
        /// Satu ketukan pada pelanggan menjalankan langkah masak berikutnya:
        /// siapkan bahan (beberapa ketukan) → goreng di wajan → angkat → langkah akhir → sajikan.
        /// </summary>
        public void Tap(int customerId)
        {
            var c = Queue.Find(x => x.Id == customerId);
            if (c == null) return;
            State.Stats.Taps++;
            if (c.Finishing) { Serve(c, false); return; }
            if (c.Frying)
            {
                // angkat dari wajan; kematangan dinilai sekarang
                c.Frying = false;
                c.Cooked = Cfg.CookOf(c.Doneness, c.Garing);
                StartFinishing(c);
                return;
            }
            c.Progress += 1;
            Emit(new GameEvent { Type = GameEventType.Tap, CustomerId = customerId });
            if (c.Progress < TapsNeeded(c.MenuId)) return;
            if (Cfg.NeedsHeat(c.MenuId))
            {
                c.Frying = true;
                c.Doneness = 0;
                Emit(new GameEvent { Type = GameEventType.Fry, CustomerId = customerId });
            }
            else StartFinishing(c);
        }

        void StartFinishing(Customer c)
        {
            c.Finishing = true;
            Emit(new GameEvent { Type = GameEventType.Finish, CustomerId = c.Id, Cook = c.Cooked });
        }

        /// <summary>Langkah akhir: menambahkan sambal, gula, atau membungkus. Tiap tambahan hanya sekali.</summary>
        public Result AddExtra(int customerId, string extraId)
        {
            var c = Queue.Find(x => x.Id == customerId);
            if (c == null) return Result.No("Pelanggan sudah pergi");
            if (!c.Finishing) return Result.No("Masak dulu pesanannya");
            var ex = Cfg.FindExtra(extraId);
            if (ex == null || !ex.Fits(c.MenuId)) return Result.No("Tidak cocok untuk menu ini");
            if (c.Added.Contains(extraId)) return Result.No("Sudah ditambahkan");
            c.Added.Add(extraId);
            var req = c.Request != null ? Cfg.FindRequest(c.Request) : null;
            Emit(new GameEvent { Type = GameEventType.Extra, CustomerId = customerId, ExtraId = extraId, Ok = req != null && req.Extra == extraId });
            return Result.Yes;
        }

        /// <summary>
        /// Membuang pesanan yang salah (mentah, gosong, atau diberi tambahan yang tidak diminta) lalu memasak ulang dari awal.
        /// Bahannya terbuang (modal menu dipotong), tapi pelanggan bisa tetap dapat pesanan yang benar dan memberi tip.
        /// </summary>
        public Result Redo(int customerId)
        {
            var c = Queue.Find(x => x.Id == customerId);
            if (c == null) return Result.No("Pelanggan sudah pergi");
            if (!c.Finishing) return Result.No("Pesanan belum selesai dimasak");
            // bahan baru dibayar dari kas; kas tidak pernah minus supaya pemain baru tetap bisa memperbaiki pesanan
            long cost = Math.Min(Cfg.FindMenu(c.MenuId).Cost, Math.Max(0, State.Money));
            State.Money -= cost;
            c.Progress = 0;
            c.Frying = false;
            c.Doneness = 0;
            c.Finishing = false;
            c.Cooked = Cook.None;
            c.Added.Clear();
            Emit(new GameEvent { Type = GameEventType.Redo, CustomerId = c.Id, Net = -cost });
            Emit(GameEventType.Changed);
            return Result.Yes;
        }

        /// <summary>Apakah pesanan yang sudah diangkat perlu dimasak ulang supaya benar (mentah, gosong, atau salah tambahan).</summary>
        public static bool NeedsRedo(Customer c)
        {
            return c.Finishing && (c.Cooked == Cook.Mentah || c.Cooked == Cook.Gosong || WrongExtra(c) != null);
        }

        /// <summary>
        /// Penjelasan singkat apa yang masih salah atau kurang pada pesanan yang sedang di langkah akhir, atau null jika sudah benar.
        /// </summary>
        public static string Problem(Customer c)
        {
            if (!c.Finishing) return null;
            bool garing = c.Garing;
            if (c.Cooked == Cook.Mentah) return garing ? "Kurang garing" : "Masih mentah";
            if (c.Cooked == Cook.Gosong) return "Gosong";
            string wrong = WrongExtra(c);
            if (wrong != null)
            {
                var ex = Cfg.FindExtra(wrong);
                return (ex != null ? ex.Label : wrong) + " tidak diminta";
            }
            var req = c.Request != null ? Cfg.FindRequest(c.Request) : null;
            if (req != null && req.Extra != null && !c.Added.Contains(req.Extra))
            {
                var ex = Cfg.FindExtra(req.Extra);
                return "Belum ditambah " + (ex != null ? ex.Label : req.Extra);
            }
            return null;
        }

        /// <summary>Apakah permintaan khusus pelanggan sudah dituruti (true juga jika tidak ada permintaan).</summary>
        public static bool RequestMet(Customer c)
        {
            if (c.Request == null) return true;
            var req = Cfg.FindRequest(c.Request);
            if (req == null) return true;
            if (req.Extra != null) return c.Added.Contains(req.Extra);
            return c.Cooked == Cook.Pas; // garing: digoreng lebih lama sampai pas
        }

        /// <summary>Tambahan yang diberikan padahal tidak diminta, atau null.</summary>
        public static string WrongExtra(Customer c)
        {
            var req = c.Request != null ? Cfg.FindRequest(c.Request) : null;
            foreach (var x in c.Added) if (req == null || req.Extra != x) return x;
            return null;
        }

        void Serve(Customer c, bool auto)
        {
            var s = State;
            Queue.Remove(c);
            double ratio = c.Patience / c.MaxPatience;
            // tip: 0 jika menunggu lama, sampai 50% harga jika dilayani cepat. Karyawan tidak dapat tip.
            double thr = CurrentSeason == Season.Lebaran ? Cfg.LebaranTipMult : 1; // THR Lebaran
            double tipFrac = auto ? 0 : Math.Min(1, Math.Max(0, (ratio - 0.4) / 0.6)) * 0.5 * thr;
            // permintaan khusus dituruti = bonus tip; matang pas = bonus tip.
            // Permintaan terlewat, tambahan yang tidak diminta, mentah, atau gosong = tanpa tip.
            bool hasReq = !auto && c.Request != null;
            bool reqOk = hasReq && RequestMet(c);
            string wrong = auto ? null : WrongExtra(c);
            Cook cook = auto ? Cook.None : c.Cooked;
            bool cookBad = cook == Cook.Mentah || cook == Cook.Gosong;
            bool mistake = (hasReq && !reqOk) || wrong != null || cookBad;
            if (reqOk) tipFrac += Cfg.RequestBonus;
            if (cook == Cook.Pas) tipFrac += Cfg.PerfectBonus;
            if (mistake) tipFrac = 0;
            Reaction reaction;
            if (auto) reaction = Reaction.Biasa;
            else if (mistake) reaction = Reaction.Kecewa;
            else if (reqOk || cook == Cook.Pas || ratio >= 0.6) reaction = Reaction.Senang;
            else if (ratio < 0.3) reaction = Reaction.Kesal;
            else reaction = Reaction.Biasa;
            long baseGross = Gross(c.MenuId);
            long tip = RoundHalfUp(baseGross * tipFrac);
            long gross = baseGross + tip;
            long net = gross - Cfg.FindMenu(c.MenuId).Cost;
            s.Money += net;
            s.Omzet += gross;
            s.Stats.Served++;
            s.Stats.Tips += tip;
            s.Daily.Served++;
            if (tip > 0) s.Daily.Tipped++;
            if (rushActive) rushEarned += net;
            var ev = CurrentProgress();
            if (ev != null && IsEventItemOfSeason(c.MenuId)) ev.Served++;
            if (c.CharId != null) AddAffinity(c.CharId, c.MenuId, reqOk);
            Emit(new GameEvent { Type = GameEventType.Serve, CustomerId = c.Id, Gross = gross, Net = net, Tip = tip, Auto = auto,
                Reaction = reaction, Cook = cook,
                Comment = auto ? null : ServeComment(c, reaction, hasReq && !reqOk, wrong, cookBad) });
            CheckStage();
            Emit(GameEventType.Changed);
        }

        string ServeComment(Customer c, Reaction reaction, bool reqMissed, string wrong, bool cookBad)
        {
            if (reqMissed) return Comment(Reaction.Kecewa, c.Request);
            if (wrong != null)
            {
                var ex = Cfg.FindExtra(wrong);
                return Pick(Cfg.WrongExtraComments).Replace("{extra}", ex != null ? ex.Label.ToLowerInvariant() : wrong);
            }
            if (cookBad) return Pick(Cfg.CookComments(c.Cooked));
            return Comment(reaction, c.Request);
        }

        bool IsEventItemOfSeason(string menuId)
        {
            foreach (var m in Cfg.EventMenu) if (m.Id == menuId && m.Season == CurrentSeason) return true;
            return false;
        }

        void AddAffinity(string charId, string menuId, bool requestOk)
        {
            var ch = Cfg.FindCharacter(charId);
            if (ch == null) return;
            int before;
            State.Affinity.TryGetValue(charId, out before);
            int after = before + 1 + (menuId == ch.Fav ? 1 : 0) + (requestOk ? 1 : 0);
            State.Affinity[charId] = after;
            for (int i = 0; i < ch.Stories.Length; i++)
            {
                if (before < ch.Stories[i].At && after >= ch.Stories[i].At)
                    Emit(new GameEvent { Type = GameEventType.Story, CharId = charId, Index = i });
            }
        }

        bool shopReadyNotified;

        /// <summary>
        /// Omzet sudah cukup untuk tahap berikutnya. Toko tidak naik sendiri: pemain memilih kapan
        /// merenovasi lewat UpgradeShop, supaya terasa sebagai keputusan dan momen besar.
        /// </summary>
        public bool ShopReady()
        {
            var next = NextStage();
            return next != null && State.Omzet >= next.OmzetNeeded;
        }

        /// <summary>Memberi tahu sekali saat omzet baru saja cukup untuk upgrade toko.</summary>
        void CheckStage()
        {
            bool ready = ShopReady();
            if (ready && !shopReadyNotified)
                Emit(new GameEvent { Type = GameEventType.ShopReady, Stage = State.Stage + 1 });
            shopReadyNotified = ready;
        }

        public Result CanUpgradeShop()
        {
            var next = NextStage();
            if (next == null) return Result.No("Sudah tahap tertinggi");
            if (State.Omzet < next.OmzetNeeded) return Result.No("Omzet belum cukup");
            if (State.Money < next.RenovCost) return Result.No("Uang belum cukup");
            return Result.Yes;
        }

        /// <summary>Membayar renovasi dan naik ke tahap berikutnya.</summary>
        public Result UpgradeShop()
        {
            var r = CanUpgradeShop();
            if (!r.Ok) return r;
            var s = State;
            var next = NextStage();
            s.Money -= next.RenovCost;
            s.Stage = next.Id;
            s.Stars += Cfg.StageUpStars;
            shopReadyNotified = false;
            Emit(new GameEvent { Type = GameEventType.Stage, Stage = s.Stage });
            CheckStage();
            Emit(GameEventType.Changed);
            return Result.Yes;
        }

        public Result CanBuyUpgrade(UpgradeKind kind)
        {
            var def = Cfg.FindUpgrade(kind);
            if (State.Stage < def.MinStage) return Result.No("Terbuka di tahap " + def.MinStage);
            long cost = UpgradeCost(kind);
            if (cost < 0) return Result.No("Sudah maksimal");
            if (kind == UpgradeKind.Etalase && BaseSlots() >= SlotCap()) return Result.No("Naik tahap dulu untuk menambah meja");
            if (State.Money < cost) return Result.No("Uang belum cukup");
            return Result.Yes;
        }

        public Result BuyUpgrade(UpgradeKind kind)
        {
            var r = CanBuyUpgrade(kind);
            if (!r.Ok) return r;
            State.Money -= UpgradeCost(kind);
            State.SetLevel(kind, State.Level(kind) + 1);
            State.Daily.Upgrades++;
            Emit(GameEventType.Changed);
            return Result.Yes;
        }

        public Result CanBuyMenu(string id)
        {
            var m = Cfg.FindMenu(id);
            if (m == null || m.Season != Season.None) return Result.No("Menu tidak ada");
            if (State.Menu.Contains(id)) return Result.No("Sudah dibuka");
            if (State.Stage < m.Stage) return Result.No("Terbuka di tahap " + m.Stage);
            if (State.Money < m.UnlockCost) return Result.No("Uang belum cukup");
            return Result.Yes;
        }

        public Result BuyMenu(string id)
        {
            var r = CanBuyMenu(id);
            if (!r.Ok) return r;
            State.Money -= Cfg.FindMenu(id).UnlockCost;
            State.Menu.Add(id);
            State.Daily.Upgrades++;
            Emit(GameEventType.Changed);
            return Result.Yes;
        }

        // ---------- Bintang, dekorasi, misi, iklan ----------

        public Result BuyDecor(string id)
        {
            var d = Cfg.FindDecor(id);
            var s = State;
            if (d == null) return Result.No("Tema tidak ada");
            if (s.DecorOwned.Contains(id))
            {
                s.DecorActive = id;
                Emit(GameEventType.Changed);
                return Result.Yes;
            }
            if (d.EventOnly) return Result.No("Tema ini hadiah event");
            if (s.Stars < d.Cost) return Result.No("Bintang belum cukup");
            s.Stars -= d.Cost;
            s.DecorOwned.Add(id);
            s.DecorActive = id;
            Emit(GameEventType.Changed);
            return Result.Yes;
        }

        public Result BuyIdleCap()
        {
            var s = State;
            if (s.IdleCapLevel >= Cfg.IdleMaxLevel) return Result.No("Sudah maksimal");
            if (s.Stars < Cfg.IdleCapCost) return Result.No("Bintang belum cukup");
            s.Stars -= Cfg.IdleCapCost;
            s.IdleCapLevel++;
            Emit(GameEventType.Changed);
            return Result.Yes;
        }

        MissionDef FindMission(string id)
        {
            foreach (var m in Cfg.Missions) if (m.Id == id) return m;
            return null;
        }

        public MissionProgress GetMissionProgress(string id)
        {
            var m = FindMission(id);
            int value = Math.Min(m.Target, State.Daily.Stat(m.Stat));
            return new MissionProgress { Value = value, Target = m.Target, Done = value >= m.Target, Claimed = State.Daily.Claimed.Contains(id) };
        }

        public Result ClaimMission(string id)
        {
            var m = FindMission(id);
            if (m == null) return Result.No("Misi tidak ada");
            var p = GetMissionProgress(id);
            if (p.Claimed) return Result.No("Sudah diambil");
            if (!p.Done) return Result.No("Misi belum selesai");
            State.Daily.Claimed.Add(id);
            State.Stars += m.Reward;
            Emit(GameEventType.Changed);
            return Result.Yes;
        }

        public int AdsLeft()
        {
            EnsureDaily();
            return Math.Max(0, Cfg.MaxAdsPerDay - State.Daily.Ads);
        }

        /// <summary>Dipanggil SETELAH pemain selesai menonton iklan berhadiah.</summary>
        public Result RewardAd(bool doubleIdle)
        {
            if (AdsLeft() <= 0) return Result.No("Batas iklan hari ini sudah tercapai");
            if (doubleIdle)
            {
                if (State.PendingIdle == null) return Result.No("Tidak ada hasil idle");
                State.Daily.Ads++;
                return CollectIdle(2);
            }
            State.Daily.Ads++;
            State.Stars += Cfg.AdStars;
            Emit(GameEventType.Changed);
            return Result.Yes;
        }

        void EnsureDaily()
        {
            DateTime n = now();
            if (State.Daily.Date != Clock.DateKey(n)) State.Daily = GameState.EmptyDaily(n);
        }

        public void MarkIntroSeen() { State.IntroSeen = true; }

        // ---------- tutorial ----------

        /// <summary>Selama tutorial: pelanggan tidak kehilangan kesabaran dan tidak ada pelanggan baru.</summary>
        public bool Calm { get; private set; }
        public int TutorialCustomerId { get; private set; } = -1;

        /// <summary>
        /// Memulai tutorial memasak: antrean dikosongkan, lalu datang satu pelanggan latihan
        /// (bakwan, minta pedas) yang sabar menunggu.
        /// </summary>
        public Customer StartTutorial()
        {
            Calm = true;
            Queue.Clear();
            return SpawnTutorialCustomer(7, "pedas", "Sambelnya yang banyak ya!");
        }

        /// <summary>Pelanggan latihan kedua: contoh pesanan yang minta dibungkus.</summary>
        public Customer NextTutorialCustomer()
        {
            return SpawnTutorialCustomer(12, "bungkus", "Dibungkus ya, buat di rumah.");
        }

        Customer SpawnTutorialCustomer(int seed, string request, string text)
        {
            var c = new Customer
            {
                Id = nextId++, CharId = null, AvatarSeed = seed, MenuId = "bakwan",
                Patience = Cfg.BasePatience, MaxPatience = Cfg.BasePatience,
                Request = request, RequestText = text,
            };
            TutorialCustomerId = c.Id;
            Queue.Add(c);
            Emit(new GameEvent { Type = GameEventType.Spawn, CustomerId = c.Id });
            return c;
        }

        public void FinishTutorial()
        {
            Calm = false;
            TutorialCustomerId = -1;
            State.TutorialDone = true;
            spawnTimer = Math.Min(spawnTimer, 1.5);
        }

        // ---------- event musiman ----------

        /// <summary>Menu event yang sedang tersedia.</summary>
        public List<MenuItem> EventMenu() { return Cfg.EventMenuFor(CurrentSeason); }

        public string EventKey() { return seasonKeyNow; }

        EventProgress CurrentProgress()
        {
            if (seasonKeyNow == null) return null;
            EventProgress p;
            if (!State.Events.TryGetValue(seasonKeyNow, out p))
            {
                p = new EventProgress();
                State.Events[seasonKeyNow] = p;
            }
            return p;
        }

        /// <summary>Status event untuk tampilan. Null jika tidak ada event.</summary>
        public EventStatus GetEventStatus()
        {
            var p = CurrentProgress();
            if (p == null || CurrentSeason == Season.None) return null;
            var st = new EventStatus { Season = CurrentSeason, Served = p.Served, Seen = p.Seen };
            var def = Cfg.FindSeason(CurrentSeason);
            for (int i = 0; i < def.Milestones.Length; i++)
            {
                var m = new MilestoneStatus
                {
                    Index = i, Milestone = def.Milestones[i],
                    Reached = p.Served >= def.Milestones[i].At, Claimed = p.Claimed.Contains(i),
                };
                st.Milestones.Add(m);
                if (st.Next == null && !m.Reached) st.Next = m;
            }
            return st;
        }

        /// <summary>Status ngabuburit; null di luar Ramadan.</summary>
        public RushState? GetRushState()
        {
            if (CurrentSeason != Season.Ramadan) return null;
            return new RushState { Active = rushActive, Seconds = Math.Max(0, rushT) };
        }

        public void MarkEventSeen()
        {
            var p = CurrentProgress();
            if (p != null) p.Seen = true;
        }

        void Grant(Milestone m)
        {
            if (m.Stars > 0) State.Stars += m.Stars;
            if (!string.IsNullOrEmpty(m.Decor))
            {
                if (State.DecorOwned.Contains(m.Decor)) State.Stars += 10; // sudah punya: diganti Bintang
                else State.DecorOwned.Add(m.Decor);
            }
        }

        public Result ClaimMilestone(int index)
        {
            var st = GetEventStatus();
            if (st == null) return Result.No("Tidak ada event berlangsung");
            if (index < 0 || index >= st.Milestones.Count) return Result.No("Hadiah tidak ada");
            var m = st.Milestones[index];
            if (m.Claimed) return Result.No("Sudah diambil");
            if (!m.Reached) return Result.No("Belum tercapai");
            CurrentProgress().Claimed.Add(index);
            Grant(m.Milestone);
            Emit(GameEventType.Changed);
            return Result.Yes;
        }

        /// <summary>Hadiah event yang sudah tercapai tapi belum diambil diberikan otomatis saat event berakhir.</summary>
        int SettleEvents()
        {
            int total = 0;
            foreach (var kv in State.Events)
            {
                if (kv.Key == seasonKeyNow) continue;
                string name = kv.Key.StartsWith("preview-") ? kv.Key.Substring(8) : kv.Key.Split('-')[0];
                SeasonDef def = null;
                foreach (var d in Cfg.Seasons) if (SeasonCalendar.SeasonName(d.Id) == name) def = d;
                if (def == null) continue;
                var p = kv.Value;
                for (int i = 0; i < def.Milestones.Length; i++)
                {
                    var m = def.Milestones[i];
                    if (p.Served >= m.At && !p.Claimed.Contains(i))
                    {
                        p.Claimed.Add(i);
                        Grant(m);
                        total += m.Stars;
                    }
                }
            }
            return total;
        }

        void RefreshSeason(bool silent)
        {
            Season next = seasonOverride.HasValue ? seasonOverride.Value : SeasonCalendar.SeasonAt(now());
            string key = next == Season.None
                ? null
                : (seasonOverride.HasValue ? "preview-" + SeasonCalendar.SeasonName(next) : SeasonCalendar.Key(next, now()));
            if (key == seasonKeyNow && !silent) return;
            bool changed = key != seasonKeyNow;
            CurrentSeason = next;
            seasonKeyNow = key;
            if (changed)
            {
                rushActive = false;
                rushT = Cfg.RushFirstDelay;
                rushEarned = 0;
            }
            int stars = SettleEvents();
            if (silent) PendingSettled += stars;
            else if (stars > 0) Emit(new GameEvent { Type = GameEventType.Settled, Stars = stars });
            if (!silent && changed)
            {
                Emit(new GameEvent { Type = GameEventType.Season, Season = next });
                Emit(GameEventType.Changed);
            }
        }

        void TickRush(double dt)
        {
            if (CurrentSeason != Season.Ramadan) return;
            rushT -= dt;
            if (rushT > 0) return;
            if (!rushActive)
            {
                rushActive = true;
                rushT = Cfg.RushDuration;
                rushEarned = 0;
                Emit(new GameEvent { Type = GameEventType.Rush, Active = true });
                return;
            }
            // Adzan magrib: ngabuburit selesai, bonus buka puasa
            long bonus = RoundHalfUp(rushEarned * Cfg.BukaBonus);
            rushActive = false;
            rushT = Cfg.RushCooldown;
            rushEarned = 0;
            if (bonus > 0)
            {
                State.Money += bonus;
                State.Omzet += bonus;
                CheckStage();
            }
            Emit(new GameEvent { Type = GameEventType.Rush, Active = false });
            Emit(new GameEvent { Type = GameEventType.Buka, Bonus = bonus });
            Emit(GameEventType.Changed);
        }
    }
}
