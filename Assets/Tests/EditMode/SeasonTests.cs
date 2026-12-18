using System.Collections.Generic;
using DariNol.Core;
using NUnit.Framework;
using static DariNol.Tests.TestKit;

namespace DariNol.Tests
{
    [TestFixture]
    public class KalenderHijriahTests
    {
        [Test]
        public void MengenaliRamadanDanLebaran2026_DanBukanDiHariBiasa()
        {
            Assert.That(SeasonCalendar.SeasonAt(At(2026, 3, 1)), Is.EqualTo(Season.Ramadan));  // tengah Ramadan 1447
            Assert.That(SeasonCalendar.SeasonAt(At(2026, 3, 23)), Is.EqualTo(Season.Lebaran)); // Syawal 1447
            Assert.That(SeasonCalendar.SeasonAt(At(2026, 4, 10)), Is.EqualTo(Season.None));    // sesudah Lebaran
            Assert.That(SeasonCalendar.SeasonAt(At(2026, 12, 1)), Is.EqualTo(Season.None));
        }

        [Test]
        public void EventMunculLagiTahunDepan_Ramadan1448KiraKiraFebruari2027()
        {
            Assert.That(SeasonCalendar.SeasonAt(At(2027, 2, 15)), Is.EqualTo(Season.Ramadan));
            Assert.That(SeasonCalendar.SeasonAt(At(2027, 3, 12)), Is.EqualTo(Season.Lebaran));
        }

        [Test]
        public void KunciProgresBerbedaTiapTahunHijriah()
        {
            Assert.That(SeasonCalendar.Key(Season.Ramadan, At(2026, 3, 1)), Is.EqualTo("ramadan-1447"));
            Assert.That(SeasonCalendar.Key(Season.Ramadan, At(2027, 2, 15)), Is.EqualTo("ramadan-1448"));
        }

        [Test]
        public void TanggalDiLuarRentangKalender_TidakMelempar()
        {
            Assert.That(SeasonCalendar.SeasonAt(new System.DateTime(1850, 1, 1)), Is.EqualTo(Season.None));
            Assert.That(SeasonCalendar.SeasonAt(new System.DateTime(2200, 1, 1)), Is.EqualTo(Season.None));
        }

        [Test]
        public void GameMemilihMusimDariJamYangDiberikan()
        {
            Assert.That(Make(null, At(2026, 3, 1)).Game.CurrentSeason, Is.EqualTo(Season.Ramadan));
            Assert.That(Make(null, T0).Game.CurrentSeason, Is.EqualTo(Season.None));
        }

        [Test]
        public void SetiapTahunHijriah_PunyaTepat1Ramadan29Atau30Hari_DanLebaran7Hari()
        {
            // Tahun Hijriah ±11 hari lebih pendek dari Masehi, jadi sesekali satu tahun Masehi memuat DUA Ramadan
            // (2030: awal Januari dan akhir Desember). Karena itu progres dikunci per tahun Hijriah, dan di sini
            // kita menghitung hari event per kunci, bukan per tahun Masehi.
            var ramadan = new Dictionary<string, int>();
            var lebaran = new Dictionary<string, int>();
            var start = new System.DateTime(2026, 1, 1);
            var end = new System.DateTime(2041, 6, 1);
            for (var d = start; d < end; d = d.AddDays(1))
            {
                var s = SeasonCalendar.SeasonAt(d);
                if (s == Season.None) continue;
                var key = SeasonCalendar.Key(s, d);
                var map = s == Season.Ramadan ? ramadan : lebaran;
                int n; map.TryGetValue(key, out n); map[key] = n + 1;
            }
            Assert.That(ramadan.Count, Is.GreaterThanOrEqualTo(15), "jumlah Ramadan 2026-2041");
            foreach (var kv in ramadan) Assert.That(kv.Value, Is.InRange(29, 30), kv.Key);
            foreach (var kv in lebaran) Assert.That(kv.Value, Is.EqualTo(7), kv.Key);
            Assert.That(ramadan.Count, Is.EqualTo(lebaran.Count));
        }

        [Test]
        public void Tahun2030_PunyaDuaRamadan_DenganKunciBerbeda()
        {
            Assert.That(SeasonCalendar.SeasonAt(At(2030, 1, 20)), Is.EqualTo(Season.Ramadan));
            Assert.That(SeasonCalendar.SeasonAt(At(2030, 12, 29)), Is.EqualTo(Season.Ramadan));
            Assert.That(SeasonCalendar.Key(Season.Ramadan, At(2030, 1, 20)), Is.Not.EqualTo(SeasonCalendar.Key(Season.Ramadan, At(2030, 12, 29))));
        }
    }

    [TestFixture]
    public class RamadanTests
    {
        [Test]
        public void MenuTakjilTersediaDiSemuaTahapDanHanyaSaatRamadan()
        {
            var ids = Make(Season.Ramadan).Game.EventMenu().ConvertAll(m => m.Id);
            Assert.That(ids, Is.EqualTo(new List<string> { "kolak", "cendol", "esbuah" }));
            Assert.That(Make(Season.None).Game.EventMenu(), Is.Empty);
        }

        [Test]
        public void PelangganMemesanTakjilDanPenjualannyaDihitungUntukProgresEvent()
        {
            var g = Make(Season.Ramadan).Game;
            int eventOrders = 0;
            for (int i = 0; i < 60; i++)
            {
                var c = SpawnOne(g);
                if (c == null) break;
                if (Cfg.IsEventMenu(c.MenuId)) eventOrders++;
                Layani(g, c);
                g.Queue.Clear();
            }
            Assert.That(eventOrders, Is.GreaterThan(5));
            var st = g.GetEventStatus();
            Assert.That(st.Served, Is.GreaterThan(0));
            Assert.That(st.Served, Is.LessThanOrEqualTo(eventOrders));
        }

        [Test]
        public void MenuBiasaTidakMenambahProgresEvent()
        {
            var g = Make(Season.Ramadan).Game;
            var c = SpawnOne(g);
            c.MenuId = "bakwan";
            Layani(g, c);
            Assert.That(g.GetEventStatus().Served, Is.EqualTo(0));
        }

        [Test]
        public void JamNgabuburit_MulaiSetelahJeda_PelangganLebihCepat_LaluBonusBukaPuasa25Persen()
        {
            var h = Make(Season.Ramadan);
            var g = h.Game;
            Assert.That(g.GetRushState().Value.Active, Is.False);
            Assert.That(g.GetRushState().Value.Seconds, Is.EqualTo(Cfg.RushFirstDelay));
            double normalAvg = Avg(g.NextArrival, 300); // sebelum rush

            for (int i = 0; i < (Cfg.RushFirstDelay + 1) * 10 && !g.GetRushState().Value.Active; i++) g.Tick(0.1);
            Assert.That(h.Events.Exists(e => e.Type == GameEventType.Rush && e.Active), Is.True);

            double rushAvg = Avg(g.NextArrival, 300); // kedatangan selama rush rata-rata setengahnya
            Assert.That(rushAvg / normalAvg, Is.EqualTo(0.5).Within(0.1));

            var c = SpawnOne(g);
            c.MenuId = "bakwan";
            c.Request = null;
            c.Patience = c.MaxPatience * 0.1; // tanpa tip kecepatan
            Layani(g, c); // laba 1.000 + bonus matang pas 200 selama rush
            long before = g.State.Money;
            Assert.That(before, Is.EqualTo(1200));

            for (int i = 0; i < (Cfg.RushDuration + 2) * 10 && g.GetRushState().Value.Active; i++) g.Tick(0.1);
            var buka = h.Events.Find(e => e.Type == GameEventType.Buka);
            Assert.That(buka.Bonus, Is.EqualTo(300));
            Assert.That(g.State.Money, Is.EqualTo(before + 300));
            Assert.That(g.GetRushState().Value.Active, Is.False);
        }

        [Test]
        public void DiLuarRamadan_TidakAdaNgabuburit()
        {
            var h = Make(Season.Lebaran);
            for (int i = 0; i < 2000; i++) h.Game.Tick(0.1);
            Assert.That(h.Game.GetRushState().HasValue, Is.False);
            Assert.That(h.Events.Exists(e => e.Type == GameEventType.Rush), Is.False);
        }
    }

    [TestFixture]
    public class LebaranTests
    {
        [Test]
        public void SatuMejaTambahan_TanpaMenghalangiUpgradeMeja()
        {
            var g = Make(Season.Lebaran).Game;
            g.State.Money = 1000000000;
            Assert.That(g.BaseSlots(), Is.EqualTo(1));
            Assert.That(g.Slots(), Is.EqualTo(2));
            Assert.That(g.CanBuyUpgrade(UpgradeKind.Etalase).Ok, Is.True); // meja tambahan tidak dihitung ke batas tahap
            Assert.That(Make(Season.None).Game.Slots(), Is.EqualTo(1));
        }

        [Test]
        public void THR_TipDuaKaliLipatSaatDilayaniCepat()
        {
            var g = Make(Season.Lebaran).Game;
            var c = SpawnOne(g);
            c.MenuId = "bakwan";
            c.Request = null;
            c.Patience = c.MaxPatience;
            Layani(g, c);
            Assert.That(g.State.Stats.Tips, Is.EqualTo(2200)); // 100% dari Rp 2.000 (biasanya 50%) + 10% matang pas
        }

        [Test]
        public void MenuLebaranTigaPilihan_Menguntungkan()
        {
            var items = Make(Season.Lebaran).Game.EventMenu();
            Assert.That(items.ConvertAll(m => m.Id), Is.EqualTo(new List<string> { "opor", "nastar", "lapis" }));
            foreach (var m in items) Assert.That(m.Price, Is.GreaterThan(m.Cost));
        }
    }

    [TestFixture]
    public class KarakterEventTests
    {
        static HashSet<string> Seen(Season season)
        {
            var g = Make(season).Game;
            var ids = new HashSet<string>();
            for (int i = 0; i < 300; i++)
            {
                var c = SpawnOne(g);
                ids.Add(c.CharId ?? "(umum)");
                g.Queue.Clear();
            }
            return ids;
        }

        [Test]
        public void PakHajiSolehHanyaSaatRamadan_MasBayuHanyaSaatLebaran()
        {
            var r = Seen(Season.Ramadan);
            Assert.That(r.Contains("soleh"), Is.True);
            Assert.That(r.Contains("bayu"), Is.False);
            var l = Seen(Season.Lebaran);
            Assert.That(l.Contains("bayu"), Is.True);
            Assert.That(l.Contains("soleh"), Is.False);
            var none = Seen(Season.None);
            Assert.That(none.Contains("soleh"), Is.False);
            Assert.That(none.Contains("bayu"), Is.False);
        }
    }

    [TestFixture]
    public class HadiahMilestoneTests
    {
        [Test]
        public void BelumTercapaiAtauSudahDiambil_TidakBisaDiklaim()
        {
            var g = Make(Season.Ramadan).Game;
            Assert.That(g.ClaimMilestone(0).Ok, Is.False);
            g.GetEventStatus();
            g.State.Events["preview-ramadan"].Served = 20;
            Assert.That(g.ClaimMilestone(0).Ok, Is.True);
            Assert.That(g.State.Stars, Is.EqualTo(3));
            Assert.That(g.ClaimMilestone(0).Ok, Is.False);
            Assert.That(g.State.Stars, Is.EqualTo(3));
        }

        [Test]
        public void MilestoneTema_MemberiDekorasi_AtauSepuluhBintangJikaSudahPunya()
        {
            var g = Make(Season.Ramadan).Game;
            g.GetEventStatus();
            g.State.Events["preview-ramadan"].Served = 999;
            int idx = System.Array.FindIndex(Cfg.Seasons[0].Milestones, m => !string.IsNullOrEmpty(m.Decor));
            Assert.That(g.ClaimMilestone(idx).Ok, Is.True);
            Assert.That(g.State.DecorOwned, Does.Contain("ramadan"));
            Assert.That(g.State.Stars, Is.EqualTo(0));

            var l = Make(Season.Lebaran).Game;
            l.State.DecorOwned.Add("lebaran");
            l.GetEventStatus();
            l.State.Events["preview-lebaran"].Served = 999;
            int li = System.Array.FindIndex(Cfg.Seasons[1].Milestones, m => !string.IsNullOrEmpty(m.Decor));
            Assert.That(l.ClaimMilestone(li).Ok, Is.True);
            Assert.That(l.State.Stars, Is.EqualTo(10));
        }

        [Test]
        public void TemaRamadan_TidakBisaDibeliDenganBintang()
        {
            var g = Make(Season.None).Game;
            g.State.Stars = 999;
            Assert.That(g.BuyDecor("ramadan").Ok, Is.False);
            Assert.That(g.State.DecorOwned, Does.Not.Contain("ramadan"));
        }

        [Test]
        public void HadiahYangBelumDiambil_DiberikanOtomatisSetelahEventBerakhir()
        {
            var state = GameState.New(At(2026, 3, 1));
            state.Events["ramadan-1447"] = new EventProgress { Served = 70, Seen = true }; // 20 dan 60 tercapai
            var g = new Game(state, () => At(2026, 4, 20)); // sesudah Lebaran
            Assert.That(g.State.Stars, Is.EqualTo(3 + 5));
            Assert.That(g.PendingSettled, Is.EqualTo(8));
            Assert.That(state.Events["ramadan-1447"].Claimed, Is.EqualTo(new List<int> { 0, 1 }));
            // dibuka ulang: tidak diberikan dua kali
            var again = new Game(state, () => At(2026, 4, 21));
            Assert.That(again.State.Stars, Is.EqualTo(8));
            Assert.That(again.PendingSettled, Is.EqualTo(0));
        }

        [Test]
        public void PergantianRamadanKeLebaranSaatBermain_MemicuEventMusimDanMenyelesaikanHadiah()
        {
            var h = Make(null, At(2026, 3, 19));
            var g = h.Game;
            Assert.That(g.CurrentSeason, Is.EqualTo(Season.Ramadan));
            g.GetEventStatus();
            g.State.Events["ramadan-1447"].Served = 25;
            h.Clock.Now = At(2026, 3, 22);
            g.Tick(1.1);
            Assert.That(g.CurrentSeason, Is.EqualTo(Season.Lebaran));
            Assert.That(h.Events.Exists(e => e.Type == GameEventType.Season && e.Season == Season.Lebaran), Is.True);
            Assert.That(h.Events.Exists(e => e.Type == GameEventType.Settled && e.Stars == 3), Is.True);
            Assert.That(g.State.Stars, Is.EqualTo(3));
        }
    }
}
