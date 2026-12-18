using DariNol.Core;
using NUnit.Framework;
using static DariNol.Tests.TestKit;

namespace DariNol.Tests
{
    [TestFixture]
    public class PermintaanKhususTests
    {
        /// <summary>Pelanggan bakwan dengan permintaan tertentu (null = tanpa permintaan).</summary>
        static Customer Pelanggan(Harness h, string request, double patience = 1.0)
        {
            var c = SpawnOne(h.Game);
            c.MenuId = "bakwan";
            c.CharId = null;
            c.Request = request;
            c.Patience = c.MaxPatience * patience;
            return c;
        }

        [Test]
        public void Pedas_DiberiSambal_TipNormalDitambahBonus_DanPelangganSenang()
        {
            var h = Make();
            var c = Pelanggan(h, "pedas");
            Layani(h.Game, c);
            // tip cepat 50% (1000) + permintaan 20% (400) + matang pas 10% (200)
            Assert.That(h.Game.State.Stats.Tips, Is.EqualTo(1600));
            var serve = h.Events.Find(e => e.Type == GameEventType.Serve);
            Assert.That(serve.Reaction, Is.EqualTo(Reaction.Senang));
            Assert.That(serve.Comment, Is.Not.Empty);
            Assert.That(h.Events.Exists(e => e.Type == GameEventType.Extra && e.ExtraId == "sambal" && e.Ok), Is.True);
        }

        [Test]
        public void Pedas_LupaSambal_TanpaTip_DanPelangganKecewa()
        {
            var h = Make();
            var c = Pelanggan(h, "pedas");
            Layani(h.Game, c, turutiPermintaan: false);
            Assert.That(h.Game.State.Stats.Tips, Is.EqualTo(0));
            Assert.That(h.Game.State.Money, Is.EqualTo(1000)); // harga tetap dibayar
            var serve = h.Events.Find(e => e.Type == GameEventType.Serve);
            Assert.That(serve.Reaction, Is.EqualTo(Reaction.Kecewa));
            Assert.That(serve.Comment, Does.Contain("pedas"));
            Assert.That(serve.Comment, Does.Not.Contain("{req}"));
        }

        [Test]
        public void TambahanYangTidakDiminta_TanpaTip()
        {
            var h = Make();
            var c = Pelanggan(h, null);
            Layani(h.Game, c, turutiPermintaan: false);
            Assert.That(h.Game.State.Stats.Tips, Is.GreaterThan(0)); // pembanding: tanpa tambahan dapat tip

            var h2 = Make();
            var c2 = Pelanggan(h2, null);
            h2.Game.Tap(c2.Id);
            c2.Doneness = 0.7;
            h2.Game.Tap(c2.Id); // angkat
            Assert.That(h2.Game.AddExtra(c2.Id, "bungkus").Ok, Is.True);
            Assert.That(h2.Events.Exists(e => e.Type == GameEventType.Extra && !e.Ok), Is.True);
            h2.Game.Tap(c2.Id); // sajikan
            var serve = h2.Events.Find(e => e.Type == GameEventType.Serve);
            Assert.That(serve.Tip, Is.EqualTo(0));
            Assert.That(serve.Reaction, Is.EqualTo(Reaction.Kecewa));
            Assert.That(serve.Comment, Does.Contain("bungkus"));
        }

        [Test]
        public void Garing_HarusDigorengLebihLama()
        {
            var h = Make();
            var c = Pelanggan(h, "garing");
            Layani(h.Game, c, 0.7); // pas untuk pelanggan biasa, tapi kurang garing
            var serve = h.Events.Find(e => e.Type == GameEventType.Serve);
            Assert.That(serve.Cook, Is.EqualTo(Cook.Mentah));
            Assert.That(serve.Tip, Is.EqualTo(0));
            Assert.That(serve.Comment, Does.Contain("garing"));

            var h2 = Make();
            var c2 = Pelanggan(h2, "garing");
            Layani(h2.Game, c2, 1.1);
            var ok = h2.Events.Find(e => e.Type == GameEventType.Serve);
            Assert.That(ok.Cook, Is.EqualTo(Cook.Pas));
            Assert.That(ok.Tip, Is.EqualTo(1600));
        }

        [Test]
        public void TambahanHanyaDiLangkahAkhir_DanHanyaSekali()
        {
            var h = Make();
            var c = Pelanggan(h, "bungkus");
            Assert.That(h.Game.AddExtra(c.Id, "bungkus").Ok, Is.False); // belum dimasak
            h.Game.Tap(c.Id);
            c.Doneness = 0.7;
            h.Game.Tap(c.Id);
            Assert.That(c.Finishing, Is.True);
            Assert.That(h.Game.AddExtra(c.Id, "bungkus").Ok, Is.True);
            Assert.That(h.Game.AddExtra(c.Id, "bungkus").Ok, Is.False);
            Assert.That(h.Game.AddExtra(c.Id, "gula").Ok, Is.False); // gula tidak cocok untuk bakwan
        }

        [Test]
        public void KaryawanMengabaikanPermintaan_TanpaDenda()
        {
            var h = Make();
            h.Game.State.Stage = 3;
            h.Game.State.SetLevel(UpgradeKind.Karyawan, 1);
            var c = Pelanggan(h, "pedas");
            for (int i = 0; i < 130 && h.Game.Queue.Contains(c); i++) h.Game.Tick(0.1);
            var serve = h.Events.Find(e => e.Type == GameEventType.Serve && e.CustomerId == c.Id);
            Assert.That(serve.Auto, Is.True);
            Assert.That(serve.Reaction, Is.EqualTo(Reaction.Biasa));
            Assert.That(serve.Cook, Is.EqualTo(Cook.None));
        }

        [Test]
        public void PelangganPergi_MemberiKomentar()
        {
            var h = Make();
            SpawnOne(h.Game);
            for (int i = 0; i < 400; i++) h.Game.Tick(0.1);
            var leave = h.Events.Find(e => e.Type == GameEventType.Leave);
            Assert.That(leave.Reaction, Is.EqualTo(Reaction.Pergi));
            Assert.That(leave.Comment, Is.Not.Empty);
        }

        [Test]
        public void PermintaanSelaluCocokDenganMenu()
        {
            var h = Make(seed: 3);
            int withReq = 0;
            for (int n = 0; n < 300; n++)
            {
                var c = SpawnOne(h.Game);
                if (c.Request != null)
                {
                    withReq++;
                    var req = Cfg.FindRequest(c.Request);
                    Assert.That(req.Fits(c.MenuId), Is.True, c.MenuId + "/" + c.Request);
                    Assert.That(c.RequestText, Is.Not.Empty);
                    if (req.Extra != null) Assert.That(Cfg.FindExtra(req.Extra).Fits(c.MenuId), Is.True, c.MenuId + "/" + req.Extra);
                    if (req.Extra == null) Assert.That(Cfg.NeedsHeat(c.MenuId), Is.True, c.MenuId);
                }
                h.Game.Queue.Clear();
            }
            Assert.That(withReq, Is.InRange(90, 210)); // sekitar separuh
        }

        [Test]
        public void SemuaMenuPunyaMinimalSatuPermintaanYangCocok()
        {
            foreach (var m in Cfg.Menu) Assert.That(System.Array.Exists(Cfg.Requests, r => r.Fits(m.Id)), m.Id);
            foreach (var m in Cfg.EventMenu) Assert.That(System.Array.Exists(Cfg.Requests, r => r.Fits(m.Id)), m.Id);
        }

        [Test]
        public void PermintaanFavoritKarakterValid()
        {
            foreach (var ch in Cfg.Characters)
            {
                if (ch.FavReq == null) continue;
                var r = Cfg.FindRequest(ch.FavReq);
                Assert.That(r, Is.Not.Null, ch.Id);
                Assert.That(r.Fits(ch.Fav), Is.True, ch.Id + " " + ch.FavReq + " tidak cocok dengan " + ch.Fav);
            }
        }

        [Test]
        public void PermintaanDituruti_MenambahKeakrabanLebih()
        {
            var h = Make();
            var ch = Cfg.Characters[0];
            var c = Pelanggan(h, ch.FavReq);
            c.CharId = ch.Id;
            c.MenuId = ch.Fav;
            Layani(h.Game, c);
            // 1 dasar + 1 menu favorit + 1 permintaan dituruti
            Assert.That(h.Game.State.Affinity[ch.Id], Is.EqualTo(3));
        }
    }

    [TestFixture]
    public class MemasakTests
    {
        static Customer Bakwan(Harness h)
        {
            var c = SpawnOne(h.Game);
            c.MenuId = "bakwan";
            c.CharId = null;
            c.Request = null;
            c.Patience = c.MaxPatience * 0.35; // tanpa tip kecepatan supaya angka mudah dibaca
            return c;
        }

        static void Angkat(Game g, Customer c, double doneness)
        {
            for (int i = 0; i < 10 && !c.Finishing; i++)
            {
                if (c.Frying) c.Doneness = doneness;
                g.Tap(c.Id);
            }
        }

        [Test]
        public void Ulangi_PesananMentah_DimasakUlang_BahanTerbuang_TetapDapatTip()
        {
            var h = Make();
            var c = Bakwan(h);
            c.Patience = c.MaxPatience;
            h.Game.State.Money = 10000;
            Angkat(h.Game, c, 0.2);
            Assert.That(c.Cooked, Is.EqualTo(Cook.Mentah));
            Assert.That(Game.NeedsRedo(c), Is.True);
            Assert.That(Game.Problem(c), Is.EqualTo("Masih mentah"));
            long before = h.Game.State.Money;
            Assert.That(h.Game.Redo(c.Id).Ok, Is.True);
            Assert.That(h.Game.State.Money, Is.EqualTo(before - Cfg.FindMenu("bakwan").Cost));
            Assert.That(c.Finishing, Is.False);
            Assert.That(c.Progress, Is.EqualTo(0));
            Assert.That(c.Cooked, Is.EqualTo(Cook.None));
            Assert.That(h.Events.Exists(e => e.Type == GameEventType.Redo && e.CustomerId == c.Id), Is.True);
            Layani(h.Game, c);
            var serve = h.Events.Find(e => e.Type == GameEventType.Serve && e.CustomerId == c.Id);
            Assert.That(serve.Tip, Is.GreaterThan(0));
            Assert.That(serve.Reaction, Is.Not.EqualTo(Reaction.Kecewa));
        }

        [Test]
        public void Masalah_SalahTambahan_DanKurangTambahan()
        {
            var h = Make();
            var c = Bakwan(h);
            c.Request = "pedas";
            Angkat(h.Game, c, 0.7);
            Assert.That(Game.Problem(c), Is.EqualTo("Belum ditambah Sambal"));
            Assert.That(Game.NeedsRedo(c), Is.False); // cukup tekan Sambal
            h.Game.AddExtra(c.Id, "bungkus");
            Assert.That(Game.Problem(c), Is.EqualTo("Bungkus tidak diminta"));
            Assert.That(Game.NeedsRedo(c), Is.True);
            h.Game.Redo(c.Id);
            Assert.That(c.Added.Count, Is.EqualTo(0));
            Angkat(h.Game, c, 0.7);
            h.Game.AddExtra(c.Id, "sambal");
            Assert.That(Game.Problem(c), Is.Null);
        }

        [Test]
        public void Ulangi_KasTidakPernahMinus()
        {
            var h = Make();
            var c = Bakwan(h);
            h.Game.State.Money = 100;
            Angkat(h.Game, c, 2.0);
            Assert.That(h.Game.Redo(c.Id).Ok, Is.True);
            Assert.That(h.Game.State.Money, Is.EqualTo(0));
        }

        [Test]
        public void Ulangi_HanyaSaatLangkahAkhir()
        {
            var h = Make();
            var c = Bakwan(h);
            Assert.That(h.Game.Redo(c.Id).Ok, Is.False);
        }

        [Test]
        public void LangkahMasak_SiapkanGorengAngkatSajikan()
        {
            var h = Make();
            var c = Bakwan(h);
            h.Game.Tap(c.Id); // celup adonan
            Assert.That(c.Frying, Is.True);
            Assert.That(h.Events.Exists(e => e.Type == GameEventType.Fry && e.CustomerId == c.Id), Is.True);
            for (int i = 0; i < 12; i++) h.Game.Tick(0.1);
            Assert.That(c.Doneness, Is.EqualTo(1.2 / Cfg.FryTime).Within(0.02));
            for (int i = 0; i < 6; i++) h.Game.Tick(0.1);
            h.Game.Tap(c.Id); // angkat
            Assert.That(c.Frying, Is.False);
            Assert.That(c.Finishing, Is.True);
            Assert.That(c.Cooked, Is.EqualTo(Cook.Pas));
            Assert.That(h.Game.Queue.Contains(c), Is.True);
            h.Game.Tap(c.Id); // sajikan
            Assert.That(h.Game.Queue.Contains(c), Is.False);
        }

        [Test]
        public void DiangkatPas_BonusTip_DanPelangganSenang()
        {
            var h = Make();
            Layani(h.Game, Bakwan(h), 0.7);
            var serve = h.Events.Find(e => e.Type == GameEventType.Serve);
            Assert.That(serve.Cook, Is.EqualTo(Cook.Pas));
            Assert.That(serve.Tip, Is.EqualTo(200));
            Assert.That(serve.Reaction, Is.EqualTo(Reaction.Senang));
        }

        [Test]
        public void DiangkatTerlaluCepat_Mentah_TanpaTip()
        {
            var h = Make();
            var c = Bakwan(h);
            c.Patience = c.MaxPatience;
            Layani(h.Game, c, 0.2);
            var serve = h.Events.Find(e => e.Type == GameEventType.Serve);
            Assert.That(serve.Cook, Is.EqualTo(Cook.Mentah));
            Assert.That(serve.Tip, Is.EqualTo(0));
            Assert.That(serve.Reaction, Is.EqualTo(Reaction.Kecewa));
            Assert.That(h.Game.State.Money, Is.EqualTo(1000)); // harga tetap dibayar
        }

        [Test]
        public void DiangkatTerlambat_Gosong_TanpaTip()
        {
            var h = Make();
            var c = Bakwan(h);
            c.Patience = c.MaxPatience;
            Layani(h.Game, c, 1.3);
            var serve = h.Events.Find(e => e.Type == GameEventType.Serve);
            Assert.That(serve.Cook, Is.EqualTo(Cook.Gosong));
            Assert.That(serve.Tip, Is.EqualTo(0));
            Assert.That(serve.Comment, Is.Not.Empty);
        }

        [Test]
        public void Minuman_TanpaWajan_LangsungKeLangkahAkhir()
        {
            var h = Make();
            var c = Bakwan(h);
            c.MenuId = "esteh";
            h.Game.Tap(c.Id);
            Assert.That(c.Frying, Is.False);
            Assert.That(c.Finishing, Is.True);
            h.Game.Tap(c.Id);
            Assert.That(h.Events.Find(e => e.Type == GameEventType.Serve).Cook, Is.EqualTo(Cook.None));
        }

        [Test]
        public void KematanganTidakBertambahSetelahDiangkat()
        {
            var h = Make();
            var c = Bakwan(h);
            h.Game.Tap(c.Id);
            c.Doneness = 0.7;
            h.Game.Tap(c.Id);
            for (int i = 0; i < 30; i++) h.Game.Tick(0.1);
            Assert.That(c.Doneness, Is.EqualTo(0.7).Within(1e-9));
            Assert.That(c.Cooked, Is.EqualTo(Cook.Pas));
        }
    }

    [TestFixture]
    public class TutorialTests
    {
        [Test]
        public void Tutorial_SatuPelangganLatihan_YangSabar_TanpaPelangganBaru()
        {
            var h = Make();
            SpawnOne(h.Game);
            var c = h.Game.StartTutorial();
            Assert.That(h.Game.Queue.Count, Is.EqualTo(1));
            Assert.That(c.MenuId, Is.EqualTo("bakwan"));
            Assert.That(c.Request, Is.EqualTo("pedas"));
            Assert.That(h.Game.Calm, Is.True);
            for (int i = 0; i < 600; i++) h.Game.Tick(0.1); // 60 detik
            Assert.That(h.Game.Queue.Count, Is.EqualTo(1));
            Assert.That(c.Patience, Is.EqualTo(c.MaxPatience));
        }

        [Test]
        public void Tutorial_PelangganKedua_ContohDibungkus()
        {
            var h = Make();
            var first = h.Game.StartTutorial();
            Layani(h.Game, first);
            var c = h.Game.NextTutorialCustomer();
            Assert.That(h.Game.Queue.Count, Is.EqualTo(1));
            Assert.That(c.Request, Is.EqualTo("bungkus"));
            Assert.That(h.Game.TutorialCustomerId, Is.EqualTo(c.Id));
            Assert.That(h.Game.Calm, Is.True);
            Layani(h.Game, c);
            Assert.That(h.Game.Queue.Contains(c), Is.False);
        }

        [Test]
        public void SetelahTutorial_PelangganDatangLagi_DanTersimpan()
        {
            var h = Make();
            var c = h.Game.StartTutorial();
            Layani(h.Game, c);
            h.Game.FinishTutorial();
            Assert.That(h.Game.State.TutorialDone, Is.True);
            Assert.That(h.Game.Calm, Is.False);
            for (int i = 0; i < 100; i++) h.Game.Tick(0.1);
            Assert.That(h.Game.Queue.Count, Is.GreaterThan(0));
        }
    }
}
