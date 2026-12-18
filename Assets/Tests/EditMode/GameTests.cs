using System;
using System.Collections.Generic;
using DariNol.Core;
using NUnit.Framework;
using static DariNol.Tests.TestKit;

namespace DariNol.Tests
{
    [TestFixture]
    public class EkonomiDasarTests
    {
        [Test]
        public void Bakwan_Harga2000_Laba1000_TanpaTipJikaLambat_KecualiBonusMatangPas()
        {
            var h = Make();
            var c = SpawnOne(h.Game);
            c.MenuId = "bakwan";
            c.Request = null;
            c.Patience = c.MaxPatience * 0.3; // sudah lama menunggu => tanpa tip kecepatan
            Layani(h.Game, c);
            // laba 1.000 + bonus matang pas 10% dari 2.000
            Assert.That(h.Game.State.Money, Is.EqualTo(1200));
            Assert.That(h.Game.State.Omzet, Is.EqualTo(2200));
            Assert.That(h.Game.State.Stats.Served, Is.EqualTo(1));
        }

        [Test]
        public void Tip_Maksimal50PersenSaatDilayaniLangsung()
        {
            var h = Make();
            var c = SpawnOne(h.Game);
            c.MenuId = "bakwan";
            c.Request = null; // tanpa permintaan khusus
            c.Patience = c.MaxPatience;
            Layani(h.Game, c);
            Assert.That(h.Game.State.Stats.Tips, Is.EqualTo(1200)); // 50% cepat + 10% matang pas
            Assert.That(h.Game.State.Omzet, Is.EqualTo(3200));
        }

        [Test]
        public void PelangganYangMenungguTerlaluLamaPergiTanpaDenda()
        {
            var h = Make();
            SpawnOne(h.Game);
            long before = h.Game.State.Money;
            for (int i = 0; i < 400; i++) h.Game.Tick(0.1); // 40 detik > kesabaran 28 detik
            Assert.That(h.Events.Exists(e => e.Type == GameEventType.Leave), Is.True);
            Assert.That(h.Game.State.Money, Is.EqualTo(before));
            Assert.That(h.Game.State.Stats.Left, Is.GreaterThan(0));
        }

        [Test]
        public void UpgradeAlat_MengurangiKetukanYangDibutuhkan()
        {
            var g = Make().Game;
            Assert.That(g.TapsNeeded("nasgor"), Is.EqualTo(3));
            g.State.SetLevel(UpgradeKind.Alat, 10); // 2x per ketukan
            Assert.That(g.TapsNeeded("nasgor"), Is.EqualTo(2));
            g.State.SetLevel(UpgradeKind.Alat, 20); // 3x per ketukan
            Assert.That(g.TapsNeeded("nasgor"), Is.EqualTo(1));
            Assert.That(g.TapsNeeded("bakwan"), Is.EqualTo(1));
        }

        [Test]
        public void BiayaUpgrade_Naik115xPerLevelDanDibulatkanRapi()
        {
            var g = Make().Game;
            long c0 = g.UpgradeCost(UpgradeKind.Alat);
            g.State.SetLevel(UpgradeKind.Alat, 1);
            long c1 = g.UpgradeCost(UpgradeKind.Alat);
            Assert.That(c0, Is.EqualTo(8000));
            Assert.That((double)c1 / c0, Is.GreaterThan(1.1));
            Assert.That((double)c1 / c0, Is.LessThan(1.2));
            Assert.That(Game.NiceRound(9187), Is.EqualTo(9200));
            g.State.SetLevel(UpgradeKind.Alat, 30);
            Assert.That(g.UpgradeCost(UpgradeKind.Alat), Is.EqualTo(-1));
        }

        [Test]
        public void Bumbu_MenaikkanHargaJual110xPerLevel()
        {
            var g = Make().Game;
            g.State.SetLevel(UpgradeKind.Bumbu, 5);
            Assert.That(g.Gross("bakwan"), Is.EqualTo(Game.RoundHalfUp(2000 * Math.Pow(1.1, 5))));
        }
    }

    [TestFixture]
    public class PembelianTests
    {
        [Test]
        public void TidakBisaMembeliTanpaUangCukup()
        {
            var g = Make().Game;
            Assert.That(g.BuyUpgrade(UpgradeKind.Alat).Ok, Is.False);
            Assert.That(g.State.Level(UpgradeKind.Alat), Is.EqualTo(0));
        }

        [Test]
        public void MembeliUpgrade_MemotongUangDanMenaikkanLevel()
        {
            var g = Make().Game;
            g.State.Money = 10000;
            Assert.That(g.BuyUpgrade(UpgradeKind.Alat).Ok, Is.True);
            Assert.That(g.State.Level(UpgradeKind.Alat), Is.EqualTo(1));
            Assert.That(g.State.Money, Is.EqualTo(2000));
        }

        [Test]
        public void Karyawan_BaruTerbukaDiTahap3()
        {
            var g = Make().Game;
            g.State.Money = 1000000000;
            Assert.That(g.CanBuyUpgrade(UpgradeKind.Karyawan).Ok, Is.False);
            g.State.Stage = 3;
            Assert.That(g.CanBuyUpgrade(UpgradeKind.Karyawan).Ok, Is.True);
        }

        [Test]
        public void JumlahMeja_DibatasiTahap()
        {
            var g = Make().Game;
            g.State.Money = 10000000000;
            Assert.That(g.Slots(), Is.EqualTo(2)); // dua meja sejak awal
            Assert.That(g.BuyUpgrade(UpgradeKind.Etalase).Ok, Is.True);
            Assert.That(g.Slots(), Is.EqualTo(3));
            Assert.That(g.CanBuyUpgrade(UpgradeKind.Etalase).Ok, Is.False); // tahap 1 maksimal 3 meja
            g.State.Stage = 3;
            Assert.That(g.CanBuyUpgrade(UpgradeKind.Etalase).Ok, Is.True);
        }

        [Test]
        public void ResepMenu_ButuhTahapDanUang()
        {
            var g = Make().Game;
            g.State.Money = 20000;
            Assert.That(g.CanBuyMenu("esteh").Ok, Is.False); // tahap 2
            Assert.That(g.BuyMenu("mendoan").Ok, Is.True);
            Assert.That(g.State.Menu, Does.Contain("mendoan"));
            Assert.That(g.BuyMenu("mendoan").Ok, Is.False);
        }

        [Test]
        public void MenuEvent_TidakBisaDibeli()
        {
            var g = Make().Game;
            g.State.Money = 1000000000;
            Assert.That(g.CanBuyMenu("kolak").Ok, Is.False);
        }
    }

    [TestFixture]
    public class TahapTests
    {
        [Test]
        public void OmzetCukup_TokoSiapUpgradeTapiTidakNaikSendiri()
        {
            var h = Make();
            var c = SpawnOne(h.Game);
            c.MenuId = "bakwan";
            h.Game.State.Omzet = Cfg.Stages[1].OmzetNeeded - 1;
            Layani(h.Game, c);
            Assert.That(h.Game.State.Stage, Is.EqualTo(1));
            Assert.That(h.Game.ShopReady(), Is.True);
            Assert.That(h.Events.FindAll(e => e.Type == GameEventType.ShopReady).Count, Is.EqualTo(1));
            Assert.That(h.Events.Exists(e => e.Type == GameEventType.Stage), Is.False);

            // pemberitahuan hanya sekali, tidak tiap penjualan
            var c2 = SpawnOne(h.Game);
            c2.MenuId = "bakwan";
            Layani(h.Game, c2);
            Assert.That(h.Events.FindAll(e => e.Type == GameEventType.ShopReady).Count, Is.EqualTo(1));
        }

        [Test]
        public void UpgradeToko_MembayarRenovasi_NaikTahap_MemberiBintangDanMemicuEvent()
        {
            var h = Make();
            var next = Cfg.Stages[1];
            h.Game.State.Omzet = next.OmzetNeeded;
            h.Game.State.Money = next.RenovCost + 500;
            int stars = h.Game.State.Stars;
            Assert.That(h.Game.UpgradeShop().Ok, Is.True);
            Assert.That(h.Game.State.Stage, Is.EqualTo(2));
            Assert.That(h.Game.State.Money, Is.EqualTo(500));
            Assert.That(h.Game.State.Stars, Is.EqualTo(stars + Cfg.StageUpStars));
            Assert.That(h.Events.Exists(e => e.Type == GameEventType.Stage && e.Stage == 2), Is.True);
            Assert.That(h.Game.ShopReady(), Is.False);
        }

        [Test]
        public void UpgradeToko_DitolakJikaOmzetAtauUangKurang()
        {
            var h = Make();
            var next = Cfg.Stages[1];
            h.Game.State.Money = next.RenovCost * 10;
            h.Game.State.Omzet = next.OmzetNeeded - 1;
            Assert.That(h.Game.UpgradeShop().Reason, Is.EqualTo("Omzet belum cukup"));
            h.Game.State.Omzet = next.OmzetNeeded;
            h.Game.State.Money = next.RenovCost - 1;
            Assert.That(h.Game.UpgradeShop().Reason, Is.EqualTo("Uang belum cukup"));
            Assert.That(h.Game.State.Stage, Is.EqualTo(1));
        }

        [Test]
        public void UpgradeToko_DiTahapAkhirTidakBisa()
        {
            var h = Make();
            h.Game.State.Stage = Cfg.Stages.Length;
            h.Game.State.Money = long.MaxValue / 2;
            Assert.That(h.Game.CanUpgradeShop().Ok, Is.False);
        }

        [Test]
        public void SemuaTahapPunyaBiayaRenovasiDanGambaran()
        {
            for (int i = 1; i < Cfg.Stages.Length; i++)
            {
                Assert.That(Cfg.Stages[i].RenovCost, Is.GreaterThan(Cfg.Stages[i - 1].RenovCost));
                Assert.That(Cfg.Stages[i].RenovCost, Is.LessThan(Cfg.Stages[i].OmzetNeeded));
                Assert.That(string.IsNullOrEmpty(Cfg.Stages[i].Look), Is.False);
            }
        }

        [Test]
        public void SemuaMenuPunyaDataValid()
        {
            foreach (var m in Cfg.Menu)
            {
                Assert.That(m.Taps, Is.InRange(1, 3), m.Id);
                Assert.That(m.Price, Is.GreaterThan(m.Cost), m.Id);
            }
            foreach (var m in Cfg.EventMenu)
            {
                Assert.That(m.Taps, Is.InRange(1, 3), m.Id);
                Assert.That(m.Price, Is.GreaterThan(m.Cost), m.Id);
                Assert.That(m.Season, Is.Not.EqualTo(Season.None), m.Id);
            }
        }
    }

    [TestFixture]
    public class KaryawanDanIdleTests
    {
        [Test]
        public void KaryawanMelayaniOtomatisTanpaTip()
        {
            var h = Make();
            h.Game.State.Stage = 3;
            h.Game.State.SetLevel(UpgradeKind.Karyawan, 1);
            SpawnOne(h.Game);
            for (int i = 0; i < 200; i++) h.Game.Tick(0.1);
            Assert.That(h.Game.State.Stats.Served, Is.GreaterThan(0));
            Assert.That(h.Game.State.Stats.Tips, Is.EqualTo(0));
        }

        [Test]
        public void TanpaKaryawan_TidakAdaHasilIdle()
        {
            var h = Make();
            var g2 = new Game(h.Game.State, () => T0.AddHours(3));
            Assert.That(g2.State.PendingIdle, Is.Null);
        }

        [Test]
        public void HasilIdleDibatas4JamDanBisaDigandakanLewatIklan()
        {
            var state = GameState.New(T0);
            state.Stage = 3;
            state.SetLevel(UpgradeKind.Karyawan, 1);
            state.Menu = new List<string> { "bakwan", "nasgor" };
            var probe = new Game(state, () => T0);
            double rate, gross;
            probe.IdleRate(out rate, out gross);
            Assert.That(rate, Is.GreaterThan(0));

            var g = new Game(state, () => T0.AddHours(10), Seeded(1)); // 10 jam kemudian
            var p = g.State.PendingIdle;
            Assert.That(p.Seconds, Is.EqualTo(4 * 3600));
            Assert.That(p.Money, Is.EqualTo((long)Math.Floor(rate * 4 * 3600)));

            long before = g.State.Money;
            long expected = p.Money * 2;
            Assert.That(g.RewardAd(true).Ok, Is.True);
            Assert.That(g.State.Money, Is.EqualTo(before + expected));
            Assert.That(g.State.PendingIdle, Is.Null);
        }

        [Test]
        public void OfflineKurangDari1Menit_TidakMenghasilkanIdle()
        {
            var state = GameState.New(T0);
            state.Stage = 3;
            state.SetLevel(UpgradeKind.Karyawan, 3);
            var g = new Game(state, () => T0.AddSeconds(30));
            Assert.That(g.State.PendingIdle, Is.Null);
        }
    }

    [TestFixture]
    public class BintangMisiIklanTests
    {
        [Test]
        public void IklanBerhadiah_Maks10PerHariDanResetDiHariBaru()
        {
            var h = Make();
            var g = h.Game;
            for (int i = 0; i < 10; i++) Assert.That(g.RewardAd(false).Ok, Is.True);
            Assert.That(g.State.Stars, Is.EqualTo(30));
            Assert.That(g.RewardAd(false).Ok, Is.False);
            h.Clock.Now = h.Clock.Now.AddDays(1);
            g.Tick(1.1);
            Assert.That(g.AdsLeft(), Is.EqualTo(10));
        }

        [Test]
        public void MisiHarian_KlaimHanyaSekaliDanHanyaJikaSelesai()
        {
            var g = Make().Game;
            Assert.That(g.ClaimMission("layani").Ok, Is.False);
            g.State.Daily.Served = 20;
            Assert.That(g.ClaimMission("layani").Ok, Is.True);
            Assert.That(g.State.Stars, Is.EqualTo(5));
            Assert.That(g.ClaimMission("layani").Ok, Is.False);
        }

        [Test]
        public void Dekorasi_BeliDenganBintangLaluBisaDipakaiUlangGratis()
        {
            var g = Make().Game;
            g.State.Stars = 40;
            Assert.That(g.BuyDecor("kafe").Ok, Is.False); // 50
            Assert.That(g.BuyDecor("lebaran").Ok, Is.True);
            Assert.That(g.State.Stars, Is.EqualTo(10));
            Assert.That(g.BuyDecor("biasa").Ok, Is.True);
            Assert.That(g.State.DecorActive, Is.EqualTo("biasa"));
            Assert.That(g.BuyDecor("lebaran").Ok, Is.True);
            Assert.That(g.State.Stars, Is.EqualTo(10));
        }

        [Test]
        public void BatasIdleBisaDitambahDenganBintang()
        {
            var g = Make().Game;
            g.State.Stars = 15;
            Assert.That(g.BuyIdleCap().Ok, Is.True);
            Assert.That(g.IdleCapSeconds(), Is.EqualTo(5 * 3600));
            Assert.That(g.BuyIdleCap().Ok, Is.False);
        }
    }

    [TestFixture]
    public class CeritaDanPenyimpananTests
    {
        [Test]
        public void CeritaTerbukaSaatKeakrabanMencapaiAmbang()
        {
            var h = Make();
            var ch = Cfg.Characters[0];
            h.Game.State.Affinity[ch.Id] = ch.Stories[0].At - 1;
            var c = SpawnOne(h.Game);
            c.CharId = ch.Id;
            c.MenuId = ch.Fav;
            c.Request = null;
            Layani(h.Game, c);
            Assert.That(h.Events.Exists(e => e.Type == GameEventType.Story && e.CharId == ch.Id && e.Index == 0), Is.True);
        }

        [Test]
        public void Sanitize_MembersihkanDataRusakTanpaCrash()
        {
            var s = new GameState
            {
                Money = -5, Stage = 99, Menu = new List<string>(), Upgrades = new[] { 3, 0, 0, 99 },
                DecorOwned = null, DecorActive = "tidakada", Affinity = null, Events = null,
            };
            s.Sanitize(T0);
            Assert.That(s.Money, Is.EqualTo(0));
            Assert.That(s.Stage, Is.EqualTo(5));
            Assert.That(s.Menu, Is.EqualTo(new List<string> { "bakwan" }));
            Assert.That(s.Upgrades[0], Is.EqualTo(3));
            Assert.That(s.Upgrades[3], Is.EqualTo(Cfg.FindUpgrade(UpgradeKind.Karyawan).MaxLevel));
            Assert.That(s.DecorActive, Is.EqualTo("biasa"));
            Assert.That(s.Affinity, Is.Not.Null);
            Assert.That(s.Events, Is.Not.Null);
        }

        [Test]
        public void Sanitize_MenghapusMenuEventYangTersimpanSalahDanWaktuMasaDepan()
        {
            var s = GameState.New(T0);
            s.Menu = new List<string> { "bakwan", "kolak", "tidakada" };
            s.LastSeenMs = Clock.ToMs(T0.AddDays(5)); // jam perangkat diubah ke masa depan
            s.Sanitize(T0);
            Assert.That(s.Menu, Is.EqualTo(new List<string> { "bakwan" }));
            Assert.That(s.LastSeenMs, Is.LessThanOrEqualTo(Clock.ToMs(T0)));
        }

        [Test]
        public void DateKey_MemakaiTanggalLokal()
        {
            Assert.That(Clock.DateKey(T0), Is.EqualTo("2026-12-01"));
        }
    }

    [TestFixture]
    public class FormatTests
    {
        [Test]
        public void Rupiah_RingkasGayaIndonesia()
        {
            Assert.That(Fmt.Rp(0), Is.EqualTo("Rp 0"));
            Assert.That(Fmt.Rp(1500), Is.EqualTo("Rp 1.500"));
            Assert.That(Fmt.Rp(9999), Is.EqualTo("Rp 9.999"));
            Assert.That(Fmt.Rp(10000), Is.EqualTo("Rp 10 rb"));
            Assert.That(Fmt.Rp(25500), Is.EqualTo("Rp 25,5 rb"));
            Assert.That(Fmt.Rp(1500000), Is.EqualTo("Rp 1,5 jt"));
            Assert.That(Fmt.Rp(500000000), Is.EqualTo("Rp 500 jt"));
            Assert.That(Fmt.Rp(2300000000), Is.EqualTo("Rp 2,3 M"));
        }

        [Test]
        public void Durasi_DanMenitDetik()
        {
            Assert.That(Fmt.Duration(3 * 3600), Is.EqualTo("3 jam"));
            Assert.That(Fmt.Duration(3600 + 20 * 60), Is.EqualTo("1 jam 20 menit"));
            Assert.That(Fmt.Duration(45 * 60), Is.EqualTo("45 menit"));
            Assert.That(Fmt.MinSec(65), Is.EqualTo("1:05"));
            Assert.That(Fmt.MinSec(0.2), Is.EqualTo("0:01"));
        }

        [Test]
        public void DeskripsiUpgrade_MemakaiKomaDesimal()
        {
            Assert.That(Cfg.FindUpgrade(UpgradeKind.Bumbu).Describe(0), Is.EqualTo("Harga jual x1,00"));
            Assert.That(Cfg.FindUpgrade(UpgradeKind.Karyawan).Describe(1), Is.EqualTo("Melayani 1 pelanggan tiap 12,0 detik"));
        }
    }

    [TestFixture]
    public class SimulasiBotTests
    {
        /// <summary>
        /// Bot memainkan game: mengetuk pelanggan terlama tiap 0,4 detik dan membeli item termurah yang
        /// bisa dibeli. Tujuannya menjaga agar kurva progres tidak rusak saat angka diubah.
        /// </summary>
        static Dictionary<int, double> Run(double maxMinutes)
        {
            var clock = new FakeClock(T0);
            var g = new Game(null, clock.Fn, Seeded(42));
            var reached = new Dictionary<int, double>();
            double tapAcc = 0;
            const double dt = 0.1;
            long steps = (long)(maxMinutes * 60 / dt);
            for (long step = 0; step < steps; step++)
            {
                clock.Now = clock.Now.AddSeconds(dt);
                g.Tick(dt);
                tapAcc += dt;
                if (tapAcc >= 0.4)
                {
                    tapAcc = 0;
                    // pemain wajar: pilih pelanggan paling tidak sabar yang bisa dikerjakan sekarang,
                    // angkat gorengan saat sudah matang pas, dan turuti permintaannya
                    Customer c = null;
                    foreach (var x in g.Queue)
                    {
                        if (x.Frying && x.Doneness < (x.Garing ? Cfg.GaringMin : Cfg.DoneMin) + 0.1) continue;
                        if (c == null || x.Patience < c.Patience) c = x;
                    }
                    if (c != null)
                    {
                        var req = c.Request != null ? Cfg.FindRequest(c.Request) : null;
                        if (c.Finishing && req != null && req.Extra != null && !c.Added.Contains(req.Extra)) g.AddExtra(c.Id, req.Extra);
                        else g.Tap(c.Id);
                    }
                }
                if (step % 10 == 0) BuyCheapest(g);
                if (!reached.ContainsKey(g.State.Stage)) reached[g.State.Stage] = step * dt / 60;
                if (g.State.Stage == 5) break;
            }
            return reached;
        }

        static void BuyCheapest(Game g)
        {
            for (;;)
            {
                long bestCost = long.MaxValue;
                Action buy = null;
                foreach (var m in Cfg.Menu)
                {
                    var id = m.Id;
                    if (g.CanBuyMenu(id).Ok && m.UnlockCost < bestCost) { bestCost = m.UnlockCost; buy = () => g.BuyMenu(id); }
                }
                foreach (UpgradeKind k in Enum.GetValues(typeof(UpgradeKind)))
                {
                    var kind = k;
                    if (g.CanBuyUpgrade(kind).Ok && g.UpgradeCost(kind) < bestCost) { bestCost = g.UpgradeCost(kind); buy = () => g.BuyUpgrade(kind); }
                }
                // renovasi toko didahulukan begitu terjangkau, seperti pemain yang ingin naik tahap
                if (g.CanUpgradeShop().Ok) buy = () => g.UpgradeShop();
                if (buy == null) return;
                buy();
            }
        }

        [Test]
        public void BotAktif_MencapaiTahap2Dalam3Sampai40Menit_DanTahap3Dalam3Jam()
        {
            var reached = Run(240);
            foreach (var kv in reached) TestContext.WriteLine("tahap " + kv.Key + ": menit ke-" + Math.Round(kv.Value, 1));
            Assert.That(reached.ContainsKey(2), Is.True);
            Assert.That(reached[2], Is.GreaterThan(3));
            Assert.That(reached[2], Is.LessThan(40));
            Assert.That(reached.ContainsKey(3), Is.True);
            Assert.That(reached[3], Is.LessThan(180));
        }
    }
}
