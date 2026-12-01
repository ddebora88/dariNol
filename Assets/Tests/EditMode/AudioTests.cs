using System;
using System.Collections.Generic;
using DariNol.Core.Audio;
using NUnit.Framework;
using static DariNol.Tests.TestKit;

namespace DariNol.Tests
{
    [TestFixture]
    public class PembangkitMusikTests
    {
        static readonly MusicTheme[] Themes = { MusicTheme.Default, MusicTheme.Ramadan, MusicTheme.Lebaran };

        [Test]
        public void DeterministikUntukSeedYangSama()
        {
            var a = new Sequencer(MusicTheme.Default, Seeded(5));
            var b = new Sequencer(MusicTheme.Default, Seeded(5));
            for (int i = 0; i < 8; i++)
            {
                var x = a.Bar(); var y = b.Bar();
                Assert.That(x.Count, Is.EqualTo(y.Count));
                for (int k = 0; k < x.Count; k++)
                {
                    Assert.That(x[k].Midi, Is.EqualTo(y[k].Midi));
                    Assert.That(x[k].Beat, Is.EqualTo(y[k].Beat));
                }
            }
        }

        static List<List<NoteEv>> Bars(MusicTheme theme, int n)
        {
            var seq = new Sequencer(theme, Seeded(99));
            var bars = new List<List<NoteEv>>();
            for (int i = 0; i < n; i++) bars.Add(seq.Bar());
            return bars;
        }

        [Test]
        public void SetiapBirama_PunyaBasDiKetukanPertamaDanMinimalSatuNadaMelodi()
        {
            foreach (var theme in Themes)
                foreach (var bar in Bars(theme, 200))
                {
                    Assert.That(bar.Exists(n => n.Voice == Voice.Bass && n.Beat == 0), Is.True, theme.ToString());
                    Assert.That(bar.Exists(n => n.Voice == Voice.Lead), Is.True, theme.ToString());
                }
        }

        [Test]
        public void SemuaNadaDiDalamBirama_DanNilainyaValid()
        {
            foreach (var theme in Themes)
                foreach (var bar in Bars(theme, 200))
                    foreach (var n in bar)
                    {
                        Assert.That(n.Beat, Is.GreaterThanOrEqualTo(0));
                        Assert.That(n.Beat, Is.LessThan(4));
                        Assert.That(n.Dur, Is.GreaterThan(0));
                        Assert.That(n.Vel, Is.GreaterThan(0));
                        Assert.That(n.Vel, Is.LessThanOrEqualTo(1));
                    }
        }

        [Test]
        public void Melodi_SelaluDalamRentangDanHanyaMemakaiTanggaNadaTema()
        {
            foreach (var theme in Themes)
            {
                var def = Sequencer.Def(theme);
                var allowed = new HashSet<int>();
                foreach (int s in def.Scale) allowed.Add((def.Root + s) % 12);
                foreach (var bar in Bars(theme, 200))
                    foreach (var n in bar)
                    {
                        if (n.Voice != Voice.Lead) continue;
                        Assert.That(n.Midi, Is.InRange(Sequencer.LeadMin, Sequencer.LeadMax));
                        Assert.That(allowed.Contains(n.Midi % 12), Is.True, theme + " midi " + n.Midi);
                    }
            }
        }

        [Test]
        public void Frasa_DitutupDiNadaDasarAtauKuintTiap4Birama()
        {
            foreach (var theme in Themes)
            {
                var def = Sequencer.Def(theme);
                var ok = new HashSet<int> { def.Root % 12, (def.Root + 7) % 12 };
                var bars = Bars(theme, 200);
                for (int i = 3; i < bars.Count; i += 4)
                {
                    var leads = bars[i].FindAll(x => x.Voice == Voice.Lead);
                    var last = leads[leads.Count - 1];
                    Assert.That(last.Beat, Is.EqualTo(3.5));
                    Assert.That(ok.Contains(last.Midi % 12), Is.True);
                }
            }
        }

        [Test]
        public void Melodi_TidakMelompatJauhAntarNadaBerurutan()
        {
            foreach (var theme in Themes)
            {
                var leads = new List<NoteEv>();
                foreach (var bar in Bars(theme, 200)) leads.AddRange(bar.FindAll(x => x.Voice == Voice.Lead));
                int big = 0;
                for (int i = 1; i < leads.Count; i++) if (Math.Abs(leads[i].Midi - leads[i - 1].Midi) > 9) big++;
                // lompatan besar hanya boleh terjadi di akhir frasa (kembali ke nada dasar)
                Assert.That((double)big / leads.Count, Is.LessThan(0.1), theme.ToString());
            }
        }

        [Test]
        public void Ramadan_TanpaPerkusiDanLebihPelan_LebaranPalingCepat()
        {
            var r = new Sequencer(MusicTheme.Ramadan, Seeded(1)).Bar();
            Assert.That(r.Exists(n => n.Voice == Voice.Thump || n.Voice == Voice.Tick), Is.False);
            Assert.That(r.Exists(n => n.Voice == Voice.Sparkle), Is.True);
            Assert.That(Sequencer.Def(MusicTheme.Ramadan).Bpm, Is.LessThan(Sequencer.Def(MusicTheme.Default).Bpm));
            Assert.That(Sequencer.Def(MusicTheme.Lebaran).Bpm, Is.GreaterThan(Sequencer.Def(MusicTheme.Default).Bpm));
        }
    }

    /// <summary>Memeriksa sinyal audio hasil sintesis: tidak senyap, tidak pecah, tidak NaN, dan tidak terpotong mendadak.</summary>
    [TestFixture]
    public class SinyalAudioTests
    {
        static void Check(float[] d, string name, bool checkTail)
        {
            Assert.That(d.Length, Is.GreaterThan(100), name);
            float peak = 0; double sum = 0;
            for (int i = 0; i < d.Length; i++)
            {
                Assert.That(float.IsNaN(d[i]) || float.IsInfinity(d[i]), Is.False, name + " NaN di " + i);
                float a = Math.Abs(d[i]);
                if (a > peak) peak = a;
                sum += d[i] * d[i];
            }
            double rms = Math.Sqrt(sum / d.Length);
            Assert.That(peak, Is.LessThanOrEqualTo(1f), name + " pecah (clipping)");
            Assert.That(peak, Is.GreaterThan(0.02f), name + " nyaris senyap");
            Assert.That(rms, Is.GreaterThan(0.002), name + " nyaris senyap");
            Assert.That(Math.Abs(d[0]), Is.LessThan(0.02f), name + " klik di awal");
            if (checkTail)
            {
                int tailN = Math.Min(d.Length, 441); // 10 ms terakhir
                float tail = 0;
                for (int i = d.Length - tailN; i < d.Length; i++) tail = Math.Max(tail, Math.Abs(d[i]));
                Assert.That(tail, Is.LessThan(0.02f), name + " terpotong di akhir");
            }
        }

        [Test]
        public void SemuaEfekSuara_Sehat()
        {
            foreach (SfxId id in Enum.GetValues(typeof(SfxId)))
            {
                var data = Sfx.Render(id, id == SfxId.Tap ? 3 : 0);
                Check(data, id.ToString(), true);
            }
        }

        [Test]
        public void NadaKetukanMemasak_NaikTiapKetukan()
        {
            // Tap ke-4 harus terdengar lebih tinggi dari ke-0: hitung persilangan nol pada awal sinyal.
            Func<int, int> crossings = i =>
            {
                var d = Sfx.Render(SfxId.Tap, i);
                int n = 0;
                for (int k = 1; k < 1500 && k < d.Length; k++) if ((d[k - 1] < 0) != (d[k] < 0)) n++;
                return n;
            };
            Assert.That(crossings(4), Is.GreaterThan(crossings(0)));
        }

        [Test]
        public void EfekPalingKeras_MasihJauhDariBatasPecah()
        {
            foreach (SfxId id in Enum.GetValues(typeof(SfxId)))
            {
                float peak = 0;
                foreach (var v in Sfx.Render(id, 0)) peak = Math.Max(peak, Math.Abs(v));
                Assert.That(peak, Is.LessThan(0.75f), id.ToString());
            }
        }

        [Test]
        public void MusikSetiapTema_Sehat_DanBisaDiulangTanpaKlik()
        {
            foreach (MusicTheme theme in Enum.GetValues(typeof(MusicTheme)))
            {
                var d = MusicRenderer.RenderLoop(theme, 7);
                int expected = (int)Math.Round(MusicRenderer.LoopSeconds(theme) * MusicRenderer.SampleRate);
                Assert.That(d.Length, Is.EqualTo(expected), theme.ToString());
                Check(d, "musik " + theme, false);
                float peak = 0;
                foreach (var v in d) peak = Math.Max(peak, Math.Abs(v));
                Assert.That(peak, Is.LessThan(0.9f), theme + " terlalu keras");
                // sambungan akhir -> awal harus mulus: selisih sampel di sambungan tidak lebih besar dari lompatan biasa
                double maxJump = 0;
                for (int i = 1; i < d.Length; i++) maxJump = Math.Max(maxJump, Math.Abs(d[i] - d[i - 1]));
                double seam = Math.Abs(d[0] - d[d.Length - 1]);
                Assert.That(seam, Is.LessThanOrEqualTo(Math.Max(0.05, maxJump)), theme + " ada klik di sambungan");
            }
        }

        [Test]
        public void RenderMusik_DeterministikUntukSeedSama()
        {
            var a = MusicRenderer.RenderLoop(MusicTheme.Lebaran, 3, 4);
            var b = MusicRenderer.RenderLoop(MusicTheme.Lebaran, 3, 4);
            Assert.That(a.Length, Is.EqualTo(b.Length));
            for (int i = 0; i < a.Length; i += 997) Assert.That(a[i], Is.EqualTo(b[i]));
        }
    }
}
