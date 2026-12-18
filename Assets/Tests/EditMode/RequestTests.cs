using DariNol.Core;
using NUnit.Framework;
using static DariNol.Tests.TestKit;

namespace DariNol.Tests
{
    [TestFixture]
    public class PermintaanKhususTests
    {
        /// <summary>Pelanggan bakwan dengan permintaan "pedas", siap dilayani cepat.</summary>
        static Customer PelangganPedas(Harness h)
        {
            var c = SpawnOne(h.Game);
            c.MenuId = "bakwan";
            c.CharId = null;
            c.Request = "pedas";
            c.Options = new[] { "garing", "pedas", "bungkus" };
            c.Choice = null;
            c.Patience = c.MaxPatience;
            return c;
        }

        [Test]
        public void PermintaanDituruti_TipNormalDitambahBonus_DanPelangganSenang()
        {
            var h = Make();
            var c = PelangganPedas(h);
            Assert.That(h.Game.Choose(c.Id, "pedas").Ok, Is.True);
            h.Game.Tap(c.Id);
            // tip cepat 50% (1000) + bonus 20% (400)
            Assert.That(h.Game.State.Stats.Tips, Is.EqualTo(1400));
            var serve = h.Events.Find(e => e.Type == GameEventType.Serve);
            Assert.That(serve.Reaction, Is.EqualTo(Reaction.Senang));
            Assert.That(serve.Comment, Is.Not.Empty);
            Assert.That(h.Events.Exists(e => e.Type == GameEventType.Choose && e.Ok), Is.True);
        }

        [Test]
        public void PilihanSalah_TanpaTip_DanPelangganKecewa()
        {
            var h = Make();
            var c = PelangganPedas(h);
            h.Game.Choose(c.Id, "garing");
            h.Game.Tap(c.Id);
            Assert.That(h.Game.State.Stats.Tips, Is.EqualTo(0));
            Assert.That(h.Game.State.Money, Is.EqualTo(1000)); // harga tetap dibayar
            var serve = h.Events.Find(e => e.Type == GameEventType.Serve);
            Assert.That(serve.Reaction, Is.EqualTo(Reaction.Kecewa));
            Assert.That(serve.Comment, Does.Not.Contain("{req}"));
            Assert.That(h.Events.Exists(e => e.Type == GameEventType.Choose && !e.Ok), Is.True);
        }

        [Test]
        public void LupaMemilih_SamaDenganSalah()
        {
            var h = Make();
            var c = PelangganPedas(h);
            h.Game.Tap(c.Id);
            Assert.That(h.Game.State.Stats.Tips, Is.EqualTo(0));
            Assert.That(h.Events.Find(e => e.Type == GameEventType.Serve).Reaction, Is.EqualTo(Reaction.Kecewa));
        }

        [Test]
        public void PilihanHanyaBisaSekali()
        {
            var h = Make();
            var c = PelangganPedas(h);
            h.Game.Choose(c.Id, "garing");
            Assert.That(h.Game.Choose(c.Id, "pedas").Ok, Is.False);
            Assert.That(c.Choice, Is.EqualTo("garing"));
        }

        [Test]
        public void TanpaPermintaan_TidakBisaMemilih()
        {
            var h = Make();
            var c = SpawnOne(h.Game);
            c.Request = null;
            Assert.That(h.Game.Choose(c.Id, "pedas").Ok, Is.False);
        }

        [Test]
        public void KaryawanMengabaikanPermintaan_TanpaDenda()
        {
            var h = Make();
            h.Game.State.Stage = 3;
            h.Game.State.SetLevel(UpgradeKind.Karyawan, 1);
            var c = PelangganPedas(h);
            for (int i = 0; i < 130 && h.Game.Queue.Contains(c); i++) h.Game.Tick(0.1);
            var serve = h.Events.Find(e => e.Type == GameEventType.Serve && e.CustomerId == c.Id);
            Assert.That(serve.Auto, Is.True);
            Assert.That(serve.Reaction, Is.EqualTo(Reaction.Biasa));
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
        public void PermintaanSelaluCocokDenganMenu_DanPilihanBerisiJawaban()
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
                    Assert.That(c.Options, Has.Length.EqualTo(Cfg.RequestOptions));
                    Assert.That(c.Options, Does.Contain(c.Request));
                    Assert.That(c.Options, Is.Unique);
                    Assert.That(c.RequestText, Is.Not.Empty);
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
            var c = PelangganPedas(h);
            c.CharId = ch.Id;
            c.MenuId = ch.Fav;
            c.Request = ch.FavReq;
            h.Game.Choose(c.Id, ch.FavReq);
            h.Game.Tap(c.Id);
            // 1 dasar + 1 menu favorit + 1 permintaan dituruti
            Assert.That(h.Game.State.Affinity[ch.Id], Is.EqualTo(3));
        }
    }
}
