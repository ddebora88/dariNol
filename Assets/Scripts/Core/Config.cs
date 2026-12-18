using System;
using System.Collections.Generic;

namespace DariNol.Core
{
    // Semua data dan angka keseimbangan game ada di sini supaya mudah diubah tanpa menyentuh logika.

    public enum UpgradeKind { Alat, Bumbu, Etalase, Karyawan }

    public enum Season { None, Ramadan, Lebaran }

    public sealed class Stage
    {
        public int Id;
        public string Name;
        /// <summary>Omzet kumulatif yang dibutuhkan untuk MASUK ke tahap ini.</summary>
        public long OmzetNeeded;
        /// <summary>Biaya renovasi (uang) untuk upgrade toko ke tahap ini, dibayar setelah omzet cukup.</summary>
        public long RenovCost;
        /// <summary>Satu kalimat tentang wujud toko baru, untuk dialog upgrade.</summary>
        public string Look;
        public string Intro;
    }

    public sealed class MenuItem
    {
        public string Id;
        public string Name;
        public Season Season;      // None = menu tetap
        public int Stage;          // tahap minimal untuk dibuka
        public int Price;          // harga jual dasar
        public int Cost;           // modal per porsi
        public int Taps;           // ketukan untuk menyiapkan (1-3)
        public long UnlockCost;    // biaya membuka resep
    }

    public sealed class UpgradeDef
    {
        public UpgradeKind Kind;
        public string Name;
        public int MaxLevel;
        public int MinStage;
        public double BaseCost;
        public double Growth;      // pengali biaya per level
        public long[] Costs;       // jika ada, menimpa BaseCost/Growth
        public Func<int, string> Describe;
    }

    public sealed class Story
    {
        public int At;             // ambang keakraban
        public string Text;
    }

    public sealed class Character
    {
        public string Id;
        public string Name;
        public string Role;
        public int Stage;          // muncul mulai tahap
        public Season Season;      // None = datang kapan saja; selain itu hanya saat event
        public string Fav;         // menu favorit
        public string FavReq;      // permintaan khusus yang biasa diminta (id dari Cfg.Requests), boleh null
        public Story[] Stories;
    }

    /// <summary>Hasil memasak di wajan. None = tidak dimasak (minuman) atau disajikan karyawan.</summary>
    public enum Cook { None, Mentah, Pas, Gosong }

    /// <summary>Reaksi pelanggan yang ditampilkan lewat wajah dan komentar.</summary>
    public enum Reaction { Biasa, Senang, Kecewa, Kesal, Pergi }

    /// <summary>Permintaan khusus pelanggan, mis. pedas atau dibungkus.</summary>
    public sealed class RequestDef
    {
        public string Id;
        public string Label;               // nama singkat, dipakai di komentar
        public Func<string, bool> Fits;    // menu mana yang cocok dengan permintaan ini
        public string[] Asks;              // cara pelanggan mengucapkannya
        public string Extra;               // tambahan di langkah akhir yang memenuhinya; null = lewat cara masak (garing)
    }

    /// <summary>Tambahan di langkah akhir sebelum menyajikan.</summary>
    public sealed class ExtraDef
    {
        public string Id;
        public string Label;               // teks tombol
        public string Done;                // teks saat dilakukan, mis. "+ Sambal"
        public Func<string, bool> Fits;
    }

    public sealed class DecorTheme
    {
        public string Id;
        public string Name;
        public int Cost;           // Bintang
        public bool EventOnly;     // hanya didapat sebagai hadiah event
    }

    public sealed class MissionDef
    {
        public string Id;
        public string Name;
        public int Target;
        public int Reward;         // Bintang
        public string Stat;        // "served" | "upgrades" | "tipped"
    }

    public sealed class Milestone
    {
        public int At;             // jumlah sajian event yang terjual
        public int Stars;
        public string Decor;       // id tema; jika sudah dimiliki diganti Bintang
        public string Label;
    }

    public sealed class SeasonDef
    {
        public Season Id;
        public string Name;
        public string Tagline;
        public string Intro;
        public string[] Rules;
        public Milestone[] Milestones;
    }

    public static class Cfg
    {
        // ---------- konstanta ekonomi ----------
        public const double PriceGrowth = 1.1;        // harga jual naik ~1,10x per level bumbu
        public const double TapBonus = 0.1;           // tiap level alat menambah 10% kemajuan per ketukan
        public const double KaryawanBaseInterval = 12; // detik per porsi untuk karyawan level 1
        public const int MaxSlots = 6;
        public const int StartSlots = 2;              // meja sejak awal, supaya ada pilihan siapa yang dilayani dulu
        public const double BasePatience = 28;        // detik
        public const int IdleBaseHours = 4;
        public const int IdleMaxLevel = 4;            // +1 jam per level (dengan Bintang)
        public const double IdleFactor = 0.3;         // hasil idle = 30% dari bermain aktif
        public const int IdleCapCost = 15;            // Bintang per level
        public const int MaxAdsPerDay = 10;
        public const int AdStars = 3;
        public const int StageUpStars = 10;

        // ---------- event ----------
        public const double RushFirstDelay = 45;      // detik sampai ngabuburit pertama
        public const double RushDuration = 45;
        public const double RushCooldown = 150;
        public const double BukaBonus = 0.25;         // bonus buka puasa = 25% dari laba selama rush
        public const double RushArrival = 0.5;        // jeda pelanggan jadi setengah saat ngabuburit
        public const double LebaranArrival = 0.75;
        public const double LebaranTipMult = 2;       // THR: tip dua kali lipat
        public const int LebaranExtraSlots = 1;

        public static double KaryawanInterval(int level)
        {
            return KaryawanBaseInterval / (1 + 0.1 * (level - 1));
        }

        public static readonly Stage[] Stages =
        {
            new Stage { Id = 1, Name = "Gerobak Gorengan", OmzetNeeded = 0,
                Intro = "Kantor tutup, pesangon tipis. Tapi gerobak bekas Pak RT masih bagus, dan wajan di dapur belum pensiun. Modal kecil, semangat besar. Dari nol, kita mulai!" },
            new Stage { Id = 2, Name = "Warung Tenda", RenovCost = 50000,
                Look = "Tenda terpal oranye, bangku panjang, dan termos es teh.",
                OmzetNeeded = 500000,
                Intro = "Pelanggan mulai hafal suara wajanmu. Ada yang minta kopi, ada yang minta es teh. Saatnya pasang tenda dan tambah menu minuman." },
            new Stage { Id = 3, Name = "Warung Permanen", RenovCost = 500000,
                Look = "Warung berdinding bata, papan nama, etalase lauk, dan meja makan.",
                OmzetNeeded = 5000000,
                Intro = "Tidak perlu bongkar pasang lagi! Warung berdinding sendiri, lengkap dengan nasi dan lauk. Waktunya cari satu orang yang bisa dipercaya untuk membantu." },
            new Stage { Id = 4, Name = "Rumah Makan", RenovCost = 5000000,
                Look = "Bangunan dua lantai dengan jendela besar dan pintu kaca.",
                OmzetNeeded = 50000000,
                Intro = "Dulu cuma gerobak, sekarang orang antre dari luar pintu. Resep-resep daerah masuk ke daftar menu. Ibu pasti bangga." },
            new Stage { Id = 5, Name = "Jaringan Cabang", RenovCost = 50000000,
                Look = "Kantor pusat dengan logo sendiri dan cabang di kota lain.",
                OmzetNeeded = 500000000,
                Intro = "Dari gerobak ke jaringan. Cabang di kota lain sedang disiapkan (segera hadir). Terima kasih sudah ikut dari nol." },
        };

        static MenuItem M(string id, string name, int stage, int price, int cost, int taps, long unlock)
        {
            return new MenuItem { Id = id, Name = name, Season = Season.None, Stage = stage, Price = price, Cost = cost, Taps = taps, UnlockCost = unlock };
        }

        static MenuItem E(string id, string name, Season s, int price, int cost, int taps)
        {
            return new MenuItem { Id = id, Name = name, Season = s, Stage = 1, Price = price, Cost = cost, Taps = taps, UnlockCost = 0 };
        }

        public static readonly MenuItem[] Menu =
        {
            M("bakwan", "Bakwan", 1, 2000, 1000, 1, 0),
            M("mendoan", "Tempe Mendoan", 1, 3000, 1400, 1, 15000),
            M("pisgor", "Pisang Goreng", 1, 4000, 1800, 2, 40000),
            M("esteh", "Es Teh Manis", 2, 4000, 1000, 1, 120000),
            M("kopi", "Kopi Tubruk", 2, 6000, 1800, 2, 300000),
            M("mie", "Mie Rebus", 2, 10000, 4000, 2, 800000),
            M("nasgor", "Nasi Goreng", 3, 18000, 7000, 3, 2500000),
            M("penyet", "Ayam Penyet", 3, 22000, 9000, 3, 5000000),
            M("soto", "Soto Ayam", 3, 20000, 8000, 3, 8000000),
            M("gudeg", "Gudeg Jogja", 4, 30000, 12000, 3, 25000000),
            M("rawon", "Rawon", 4, 32000, 13000, 3, 40000000),
            M("rendang", "Nasi Rendang", 4, 38000, 16000, 3, 70000000),
        };

        /// <summary>Menu khusus event: gratis selama event berlangsung, tersedia di semua tahap.</summary>
        public static readonly MenuItem[] EventMenu =
        {
            E("kolak", "Kolak Pisang", Season.Ramadan, 5000, 2000, 1),
            E("cendol", "Es Cendol", Season.Ramadan, 6000, 2000, 1),
            E("esbuah", "Es Buah Segar", Season.Ramadan, 8000, 3000, 2),
            E("opor", "Ketupat Opor", Season.Lebaran, 25000, 9000, 3),
            E("nastar", "Kue Nastar", Season.Lebaran, 12000, 4000, 1),
            E("lapis", "Lapis Legit", Season.Lebaran, 18000, 7000, 2),
        };

        public static MenuItem FindMenu(string id)
        {
            foreach (var m in Menu) if (m.Id == id) return m;
            foreach (var m in EventMenu) if (m.Id == id) return m;
            return null;
        }

        public static bool IsEventMenu(string id)
        {
            foreach (var m in EventMenu) if (m.Id == id) return true;
            return false;
        }

        public static List<MenuItem> EventMenuFor(Season s)
        {
            var list = new List<MenuItem>();
            if (s == Season.None) return list;
            foreach (var m in EventMenu) if (m.Season == s) list.Add(m);
            return list;
        }

        static string Comma(double v, string fmt)
        {
            return v.ToString(fmt, System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',');
        }

        public static readonly UpgradeDef[] Upgrades =
        {
            new UpgradeDef
            {
                Kind = UpgradeKind.Alat, Name = "Alat Masak", MaxLevel = 30, MinStage = 1, BaseCost = 8000, Growth = 1.15,
                Describe = l => "Memasak lebih cepat: +" + (l * 10) + "% kemajuan per ketukan",
            },
            new UpgradeDef
            {
                Kind = UpgradeKind.Bumbu, Name = "Bumbu Rahasia", MaxLevel = 20, MinStage = 1, BaseCost = 15000, Growth = 1.15,
                Describe = l =>
                {
                    double m = Math.Pow(PriceGrowth, l);
                    return "Harga jual x" + (m < 10 ? Comma(m, "0.00") : ((long)Math.Round(m)).ToString());
                },
            },
            new UpgradeDef
            {
                Kind = UpgradeKind.Etalase, Name = "Etalase & Meja", MaxLevel = 4, MinStage = 1, BaseCost = 0, Growth = 1,
                Costs = new long[] { 30000, 400000, 5000000, 60000000 },
                Describe = l => Math.Min(MaxSlots, StartSlots + l) + " pelanggan bisa dilayani sekaligus",
            },
            new UpgradeDef
            {
                Kind = UpgradeKind.Karyawan, Name = "Karyawan", MaxLevel = 20, MinStage = 3, BaseCost = 1500000, Growth = 1.2,
                Describe = l => l == 0
                    ? "Melayani otomatis dan tetap berjualan saat game ditutup"
                    : "Melayani 1 pelanggan tiap " + Comma(KaryawanInterval(l), "0.0") + " detik",
            },
        };

        public static UpgradeDef FindUpgrade(UpgradeKind k)
        {
            foreach (var u in Upgrades) if (u.Kind == k) return u;
            return null;
        }

        static Story S(int at, string text) { return new Story { At = at, Text = text }; }

        public static readonly Character[] Characters =
        {
            new Character { Id = "dedi", Name = "Bang Dedi", Role = "Driver ojol", Stage = 1, Fav = "bakwan", FavReq = "bungkus", Stories = new[] {
                S(3, "Bang Dedi parkir motornya miring: \"Bakwan dua, Mbak/Mas. Cepetan ya, orderan lagi rame!\""),
                S(10, "\"Dulu saya juga kena PHK, jadi ojol deh. Awalnya malu, sekarang malah punya langganan di mana-mana.\""),
                S(25, "\"Kalau nanti buka cabang, saya jadi tukang antar pertama ya. Gratis ongkir buat gorengan sendiri!\"") } },
            new Character { Id = "rini", Name = "Rini", Role = "Mahasiswa semester akhir", Stage = 1, Fav = "mendoan", FavReq = "pedas", Stories = new[] {
                S(3, "Rini mengetik di laptop sambil menunggu: \"Mendoannya jangan terlalu garing, ya. Skripsi bikin lapar.\""),
                S(10, "\"Revisi ketiga, Kak. Tapi tiap makan mendoan di sini rasanya dosen pembimbing jadi lebih sabar.\""),
                S(25, "\"Aku lulus! Traktiran pertama dari gaji pertamaku nanti di sini, janji.\"") } },
            new Character { Id = "hadi", Name = "Pak Hadi", Role = "Pegawai kantoran", Stage = 2, Fav = "kopi", FavReq = "bungkus", Stories = new[] {
                S(3, "Pak Hadi merapikan dasi: \"Kopi tubruk satu. Jangan pakai gula, hidup sudah cukup manis.\""),
                S(10, "\"Kantor lagi efisiensi. Saya jadi sering mampir sini, lebih tenang daripada rapat.\""),
                S(25, "\"Kalau saya dirumahkan, boleh nggak nyuci piring di sini? Bercanda... tapi serius juga sedikit.\"") } },
            new Character { Id = "tini", Name = "Bu Tini", Role = "Ketua arisan RT", Stage = 2, Fav = "esteh", FavReq = "manis", Stories = new[] {
                S(3, "Bu Tini datang bersama rombongan: \"Es teh sepuluh! Arisan kali ini tuan rumahnya kamu, Nak.\""),
                S(10, "\"Resep sambal Ibu itu rahasia keluarga lho. Tapi buat kamu, boleh Ibu bocorkan satu bahan.\""),
                S(25, "\"Semua ibu-ibu sudah bilang: warungmu paling enak di RT ini. Kami bangga.\"") } },
            new Character { Id = "joko", Name = "Joko", Role = "Anak kos, gamer begadang", Stage = 3, Fav = "mie", FavReq = "pedas", Stories = new[] {
                S(3, "Joko menguap lebar: \"Mie rebus ya. Semalam push rank, sekarang push perut.\""),
                S(10, "\"Dompet tanggal tua itu nyata. Tapi warung ini nggak pernah bikin saya merasa miskin.\""),
                S(25, "\"Saya mau bikin game tentang warung ini. Kalau laku, saya traktir satu RT!\"") } },
            new Character { Id = "slamet", Name = "Pak Slamet", Role = "Satpam komplek", Stage = 3, Fav = "nasgor", FavReq = "pedas", Stories = new[] {
                S(3, "Pak Slamet menepuk perut: \"Nasi goreng satu, pedas. Sudah patroli keliling, sekarang giliran perut.\""),
                S(10, "\"Dua puluh tahun jaga malam. Warung yang buka sampai larut itu penyelamat kami.\""),
                S(25, "\"Tenang, warungmu aman. Saya yang jaga. Bayarannya nasi goreng, deal?\"") } },
            new Character { Id = "soleh", Name = "Pak Haji Soleh", Role = "Takmir masjid", Stage = 1, Season = Season.Ramadan, Fav = "kolak", FavReq = "bungkus", Stories = new[] {
                S(3, "Pak Haji Soleh tersenyum: \"Kolaknya manis, Nak. Sebelum azan nanti, Bapak mau bawa sepuluh bungkus untuk jamaah.\""),
                S(8, "\"Rezeki itu kalau dibagi malah bertambah. Kamu sudah buktikan sendiri dari gerobak kecil ini.\""),
                S(15, "\"Tahun depan, Bapak mau minta kamu jadi penyedia takjil tetap masjid. Insyaallah, ya.\"") } },
            new Character { Id = "bayu", Name = "Mas Bayu", Role = "Perantau yang pulang kampung", Stage = 1, Season = Season.Lebaran, Fav = "opor", FavReq = "bungkus", Stories = new[] {
                S(3, "Mas Bayu turun dari bus sambil menenteng koper: \"Akhirnya sampai! Opor di sini rasanya persis masakan ibu.\""),
                S(6, "\"Setahun merantau, rasanya kangen sama hal-hal kecil. Termasuk suara wajan warung ini.\""),
                S(12, "\"Tahun depan saya pulang bawa cerita besar. Dan kamu, bawa warung yang lebih besar lagi, ya!\"") } },
        };

        // ---------- permintaan khusus dan reaksi pelanggan ----------

        public const double RequestChance = 0.5;      // peluang pelanggan punya permintaan khusus
        public const double RequestBonus = 0.2;       // tip tambahan 20% harga jika permintaan dituruti
        public const double FavReqChance = 0.7;       // pelanggan langganan cenderung minta hal yang sama

        static readonly string[] Drinks = { "esteh", "kopi", "cendol", "esbuah" };
        static readonly string[] Sweets = { "pisgor", "kolak", "nastar", "lapis" };
        static readonly string[] Gorengan = { "bakwan", "mendoan", "pisgor" };

        public static readonly RequestDef[] Requests =
        {
            new RequestDef { Id = "pedas", Label = "Pedas", Extra = "sambal", Fits = Savory,
                Asks = new[] { "Sambelnya yang banyak ya!", "Cabe rawitnya tambahin, dong!", "Yang pedes, ya!" } },
            new RequestDef { Id = "garing", Label = "Garing", Extra = null,
                Fits = m => Array.IndexOf(Gorengan, m) >= 0,
                Asks = new[] { "Gorengnya yang kering, ya!", "Yang garing, kriuk-kriuk!", "Jangan lembek, yang krispi!" } },
            new RequestDef { Id = "manis", Label = "Manis", Extra = "gula", Fits = SweetOk,
                Asks = new[] { "Gulanya banyakin, ya!", "Yang manis, dong!", "Tambah gula, biar semangat!" } },
            new RequestDef { Id = "bungkus", Label = "Bungkus", Extra = "bungkus",
                Fits = m => true,
                Asks = new[] { "Dibungkus ya, buat di rumah.", "Bawa pulang aja, dibungkus.", "Dibungkus, ya. Buru-buru nih!" } },
        };

        // ---------- memasak ----------

        public const double FryTime = 2.4;        // detik dari mentah sampai matang sempurna (kematangan 1)
        public const double DoneMin = 0.55;       // mulai kematangan ini masakan sudah pas
        public const double BurnAt = 1.0;         // lewat dari ini gosong
        public const double GaringMin = 0.9;      // permintaan garing: goreng lebih lama
        public const double GaringBurn = 1.3;
        public const double DoneCap = 1.6;
        public const double PerfectBonus = 0.1;   // tip tambahan 10% harga jika diangkat pas

        static readonly string[] NoHeat = { "esteh", "kopi", "cendol", "esbuah", "nastar", "lapis" };

        /// <summary>Menu yang perlu dimasak di wajan (minuman dan kue siap saji tidak).</summary>
        public static bool NeedsHeat(string menuId) { return Array.IndexOf(NoHeat, menuId) < 0; }

        public static bool IsGorengan(string menuId) { return Array.IndexOf(Gorengan, menuId) >= 0; }

        /// <summary>Batas kematangan pas; garing butuh digoreng lebih lama.</summary>
        public static void CookZone(bool garing, out double min, out double burn)
        {
            min = garing ? GaringMin : DoneMin;
            burn = garing ? GaringBurn : BurnAt;
        }

        public static Cook CookOf(double doneness, bool garing = false)
        {
            double min, burn;
            CookZone(garing, out min, out burn);
            if (doneness < min) return Cook.Mentah;
            if (doneness > burn) return Cook.Gosong;
            return Cook.Pas;
        }

        public static string[] CookComments(Cook c)
        {
            if (c == Cook.Mentah) return new[] { "Kok masih mentah, ya?", "Hmm, kurang mateng nih.", "Belum mateng, Bang..." };
            if (c == Cook.Gosong) return new[] { "Waduh, gosong!", "Kok pahit... gosong ya?", "Item banget, Bang!" };
            return new[] { "Mateng pas, mantap!" };
        }

        static bool Savory(string m) { return Array.IndexOf(Drinks, m) < 0 && Array.IndexOf(Sweets, m) < 0; }
        static bool SweetOk(string m) { return Array.IndexOf(Drinks, m) >= 0 || m == "kolak"; }

        public static readonly ExtraDef[] Extras =
        {
            new ExtraDef { Id = "sambal", Label = "Sambal", Done = "+ Sambal", Fits = Savory },
            new ExtraDef { Id = "gula", Label = "Gula", Done = "+ Gula", Fits = SweetOk },
            new ExtraDef { Id = "bungkus", Label = "Bungkus", Done = "Dibungkus", Fits = m => true },
        };

        public static ExtraDef FindExtra(string id)
        {
            foreach (var x in Extras) if (x.Id == id) return x;
            return null;
        }

        public static readonly string[] WrongExtraComments =
            { "Lho, aku nggak minta {extra}...", "Eh, kok dikasih {extra}?", "Aku kan nggak bilang {extra}." };

        public static RequestDef FindRequest(string id)
        {
            foreach (var r in Requests) if (r.Id == id) return r;
            return null;
        }

        /// <summary>Komentar pelanggan setelah dilayani atau saat pergi. {req} diganti nama permintaannya.</summary>
        public static string[] Comments(Reaction r)
        {
            switch (r)
            {
                case Reaction.Senang: return new[] { "Wah, enak banget!", "Mantap, langganan deh!", "Cepet banget, makasih ya!", "Pas! Persis yang aku mau." };
                case Reaction.Kecewa: return new[] { "Lho, aku kan minta {req}...", "Yah, bukan {req}. Ya udah deh.", "Hmm, kok nggak {req}?" };
                case Reaction.Kesal: return new[] { "Kok lama sih...", "Akhirnya jadi juga.", "Hampir aja aku pergi." };
                case Reaction.Pergi: return new[] { "Kelamaan, nggak jadi deh!", "Aduh, aku duluan ya.", "Lain kali aja deh." };
                default: return new[] { "Makasih ya!", "Oke, sip.", "Lumayan." };
            }
        }

        public static Character FindCharacter(string id)
        {
            foreach (var c in Characters) if (c.Id == id) return c;
            return null;
        }

        public static readonly DecorTheme[] Decor =
        {
            new DecorTheme { Id = "biasa", Name = "Klasik", Cost = 0 },
            new DecorTheme { Id = "lebaran", Name = "Lebaran", Cost = 30 },
            new DecorTheme { Id = "retro", Name = "Retro 90-an", Cost = 30 },
            new DecorTheme { Id = "kafe", Name = "Kafe Kekinian", Cost = 50 },
            new DecorTheme { Id = "ramadan", Name = "Malam Ramadan", Cost = 0, EventOnly = true },
        };

        public static DecorTheme FindDecor(string id)
        {
            foreach (var d in Decor) if (d.Id == id) return d;
            return null;
        }

        public static readonly MissionDef[] Missions =
        {
            new MissionDef { Id = "layani", Name = "Layani 20 pelanggan", Target = 20, Reward = 5, Stat = "served" },
            new MissionDef { Id = "tip", Name = "Dapat tip dari 8 pelanggan", Target = 8, Reward = 5, Stat = "tipped" },
            new MissionDef { Id = "upgrade", Name = "Beli 2 upgrade atau resep", Target = 2, Reward = 5, Stat = "upgrades" },
        };

        public static readonly SeasonDef[] Seasons =
        {
            new SeasonDef
            {
                Id = Season.Ramadan, Name = "Ramadan", Tagline = "Ngabuburit",
                Intro = "Bulan Ramadan tiba. Menjelang magrib, orang-orang ngabuburit mencari takjil, dan gerobakmu jadi tujuan. Menu takjil dibuka gratis selama sebulan penuh.",
                Rules = new[]
                {
                    "Menu takjil (kolak, es cendol, es buah) muncul di semua tahap.",
                    "Setiap beberapa menit datang jam ngabuburit: pelanggan datang dua kali lebih cepat selama 45 detik.",
                    "Setelah ngabuburit selesai, kamu dapat bonus buka puasa 25% dari laba selama rush.",
                },
                Milestones = new[]
                {
                    new Milestone { At = 20, Stars = 3, Label = "20 takjil terjual" },
                    new Milestone { At = 60, Stars = 5, Label = "60 takjil terjual" },
                    new Milestone { At = 120, Stars = 8, Label = "120 takjil terjual" },
                    new Milestone { At = 200, Decor = "ramadan", Label = "200 takjil terjual: Tema Ramadan" },
                    new Milestone { At = 300, Stars = 15, Label = "300 takjil terjual" },
                },
            },
            new SeasonDef
            {
                Id = Season.Lebaran, Name = "Lebaran", Tagline = "Open House",
                Intro = "Selamat Hari Raya! Warungmu ramai tamu dan perantau yang pulang kampung. Selama seminggu, menu Lebaran dibuka gratis dan tip yang dibawa pelanggan dua kali lebih besar.",
                Rules = new[]
                {
                    "Menu Lebaran (ketupat opor, nastar, lapis legit) muncul di semua tahap.",
                    "THR: tip dari pelanggan dua kali lebih besar.",
                    "Ada satu meja tambahan untuk tamu, dan pelanggan datang lebih sering.",
                },
                Milestones = new[]
                {
                    new Milestone { At = 15, Stars = 3, Label = "15 sajian Lebaran terjual" },
                    new Milestone { At = 40, Stars = 5, Label = "40 sajian Lebaran terjual" },
                    new Milestone { At = 80, Stars = 8, Label = "80 sajian Lebaran terjual" },
                    new Milestone { At = 130, Decor = "lebaran", Label = "130 sajian terjual: Tema Lebaran" },
                },
            },
        };

        public static SeasonDef FindSeason(Season s)
        {
            foreach (var d in Seasons) if (d.Id == s) return d;
            return null;
        }

        public const string Prologue = "Kantor tutup, pesangon tipis. Tapi gerobak bekas Pak RT masih bagus, dan wajan di dapur belum pensiun. Modal kecil, semangat besar. Dari nol, kita mulai!";
    }
}
