using System.Collections.Generic;
using DariNol.Core;
using UnityEngine;

namespace DariNol.App.Art
{
    /// <summary>Bentuk dan ikon antarmuka, digambar putih supaya bisa diwarnai lewat Image.color.</summary>
    public static class UiSprites
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        static Color White { get { return Color.white; } }
        static Color C(string h, float a = 1f) { return Hex.C(h, a); }

        static Sprite Cached(string key, System.Func<Sprite> make)
        {
            Sprite s;
            if (!cache.TryGetValue(key, out s)) { s = make(); cache[key] = s; }
            return s;
        }

        /// <summary>Persegi panjang membulat, siap dipakai sebagai Image tipe Sliced.</summary>
        public static Sprite Round(int r)
        {
            return Cached("round" + r, () =>
            {
                int size = 2 * r + 8;
                var c = new Canvas2D(size, size);
                c.RoundRect(0, 0, size, size, r, White);
                float b = r + 3;
                return c.ToSprite(new Vector4(b, b, b, b));
            });
        }

        public static Sprite RoundStroke(int r, float thick)
        {
            return Cached("stroke" + r + "_" + thick, () =>
            {
                int size = 2 * r + 8;
                var c = new Canvas2D(size, size);
                c.RoundRectStroke(0, 0, size, size, r, thick, White);
                float b = r + 3;
                return c.ToSprite(new Vector4(b, b, b, b));
            });
        }

        public static Sprite Circle()
        {
            return Cached("circle", () => { var c = new Canvas2D(64, 64); c.Circle(32, 32, 31, White); return c.ToSprite(); });
        }

        public static Sprite Square()
        {
            return Cached("square", () => { var c = new Canvas2D(8, 8); c.Rect(0, 0, 8, 8, White); return c.ToSprite(); });
        }

        /// <summary>Gradasi putih dari penuh (atas) ke transparan (bawah), untuk bayangan lembut.</summary>
        public static Sprite FadeDown()
        {
            return Cached("fade", () =>
            {
                var c = new Canvas2D(4, 64);
                c.GradientV(0, 0, 4, 64, new Color(1, 1, 1, 1), new Color(1, 1, 1, 0));
                return c.ToSprite();
            });
        }

        // ---------- ikon (96x96) ----------

        static Sprite Icon(string key, System.Action<Canvas2D> draw)
        {
            return Cached("icon_" + key, () => { var c = new Canvas2D(96, 96); draw(c); return c.ToSprite(); });
        }

        public static Sprite Coin()
        {
            return Icon("coin", c =>
            {
                c.Circle(48, 50, 40, C("#b8860b")); c.Circle(48, 46, 40, C("#f2c230")); c.Circle(48, 46, 30, C("#ffe27a"));
                c.Ring(48, 46, 30, 4, C("#d9a21a"));
                c.RoundRect(42, 30, 12, 32, 5, C("#c98a14"));
            });
        }

        public static Sprite StarIcon()
        {
            return Icon("star", c =>
            {
                c.Star(48, 52, 42, 19, C("#c98a14"));
                c.Star(48, 48, 42, 19, C("#ffd23f"));
                c.Star(48, 48, 28, 12, C("#ffe27a"));
            });
        }

        public static Sprite Speaker(bool on)
        {
            return Icon(on ? "spk_on" : "spk_off", c =>
            {
                c.Poly(new[] { new Vector2(14, 38), new Vector2(34, 38), new Vector2(56, 18), new Vector2(56, 78), new Vector2(34, 58), new Vector2(14, 58) }, White);
                if (on)
                {
                    c.Arc(56, 48, 16, -50, 50, 6, White);
                    c.Arc(56, 48, 28, -50, 50, 6, White);
                }
                else
                {
                    c.Capsule(66, 36, 86, 60, 4.5f, White);
                    c.Capsule(86, 36, 66, 60, 4.5f, White);
                }
            });
        }

        public static Sprite Gear()
        {
            return Icon("gear", c =>
            {
                for (int i = 0; i < 8; i++)
                {
                    float a = i * 45f * Mathf.Deg2Rad;
                    c.Capsule(48 + 26 * Mathf.Cos(a), 48 + 26 * Mathf.Sin(a), 48 + 36 * Mathf.Cos(a), 48 + 36 * Mathf.Sin(a), 7, White);
                }
                c.Ring(48, 48, 22, 16, White);
            });
        }

        public static Sprite TabWarung()
        {
            return Icon("tab_warung", c =>
            {
                c.Poly(new[] { new Vector2(12, 40), new Vector2(22, 16), new Vector2(74, 16), new Vector2(84, 40) }, White);
                c.RoundRect(18, 40, 60, 40, 5, White);
                c.RoundRect(40, 54, 16, 26, 3, C("#000000", 0.35f));
            });
        }

        public static Sprite TabUpgrade()
        {
            return Icon("tab_upgrade", c =>
            {
                c.Circle(48, 48, 38, White);
                c.Poly(new[] { new Vector2(48, 22), new Vector2(70, 46), new Vector2(56, 46), new Vector2(56, 70), new Vector2(40, 70), new Vector2(40, 46), new Vector2(26, 46) }, C("#000000", 0.4f));
            });
        }

        public static Sprite TabMenu()
        {
            return Icon("tab_menu", c =>
            {
                c.RoundRect(20, 10, 56, 76, 8, White);
                for (int i = 0; i < 4; i++) c.RoundRect(30, 24 + i * 14, 36, 6, 3, C("#000000", 0.35f));
            });
        }

        public static Sprite TabCerita()
        {
            return Icon("tab_cerita", c =>
            {
                c.RoundRect(10, 12, 76, 54, 16, White);
                c.Poly(new[] { new Vector2(26, 60), new Vector2(46, 60), new Vector2(24, 84) }, White);
                c.Circle(32, 39, 6, C("#000000", 0.35f)); c.Circle(48, 39, 6, C("#000000", 0.35f)); c.Circle(64, 39, 6, C("#000000", 0.35f));
            });
        }

        public static Sprite TabToko()
        {
            return Icon("tab_toko", c =>
            {
                c.Star(48, 52, 42, 19, White);
            });
        }

        public static Sprite Lock()
        {
            return Icon("lock", c =>
            {
                c.Arc(48, 36, 18, 180, 360, 9, White);
                c.RoundRect(22, 38, 52, 42, 9, White);
                c.Circle(48, 58, 6, C("#000000", 0.4f));
            });
        }

        public static Sprite Check()
        {
            return Icon("check", c =>
            {
                c.Capsule(22, 50, 40, 68, 7, White);
                c.Capsule(40, 68, 76, 28, 7, White);
            });
        }

        public static Sprite Gift()
        {
            return Icon("gift", c =>
            {
                c.RoundRect(16, 38, 64, 46, 6, C("#e45858"));
                c.RoundRect(12, 28, 72, 18, 6, C("#f26f6f"));
                c.Rect(43, 28, 10, 56, C("#ffe27a"));
                c.Circle(38, 22, 10, C("#ffe27a")); c.Circle(58, 22, 10, C("#ffe27a"));
            });
        }

        public static Sprite Mission()
        {
            return Icon("mission", c =>
            {
                c.Circle(48, 48, 38, White); c.Circle(48, 48, 26, C("#000000", 0.35f)); c.Circle(48, 48, 14, White); c.Circle(48, 48, 5, C("#000000", 0.5f));
            });
        }

        public static Sprite Tv()
        {
            return Icon("tv", c =>
            {
                c.RoundRect(10, 20, 76, 50, 10, White);
                c.Poly(new[] { new Vector2(40, 34), new Vector2(40, 58), new Vector2(62, 46) }, C("#000000", 0.4f));
                c.Capsule(34, 80, 62, 80, 4, White);
            });
        }

        public static Sprite Moon()
        {
            return Icon("moon", c =>
            {
                c.Arc(50, 48, 24, 60, 300, 16, C("#ffe27a"));
                c.Star(72, 24, 9, 4, C("#ffe27a"));
            });
        }

        // ---------- ikon berwarna ----------

        public static Sprite UpgradeIcon(UpgradeKind kind)
        {
            return Icon("up_" + kind, c =>
            {
                switch (kind)
                {
                    case UpgradeKind.Alat: // wajan
                        c.Capsule(62, 46, 88, 30, 6, C("#5a3a22"));
                        c.Ellipse(44, 52, 34, 13, C("#2b2b2b"));
                        c.RoundRect(10, 52, 68, 24, 12, C("#3a3a3a"));
                        c.Ellipse(44, 52, 28, 9, C("#555555"));
                        break;
                    case UpgradeKind.Bumbu: // cabai
                        c.Capsule(26, 70, 64, 34, 12, C("#d12c1f"));
                        c.Capsule(30, 66, 60, 36, 7, C("#ef5a48"));
                        c.Capsule(64, 34, 72, 22, 5, C("#3a7d2c"));
                        c.Circle(60, 28, 9, C("#4f9a3a"));
                        break;
                    case UpgradeKind.Etalase: // meja
                        c.RoundRect(10, 36, 76, 14, 6, C("#c9803a"));
                        c.Rect(18, 50, 8, 32, C("#8a5a2a")); c.Rect(70, 50, 8, 32, C("#8a5a2a"));
                        c.Ellipse(36, 30, 14, 6, C("#ffffff")); c.Circle(36, 24, 7, C("#e9b95a"));
                        c.RoundRect(56, 22, 16, 16, 4, C("#e45858"));
                        break;
                    default: // koki
                        c.Circle(48, 34, 16, C("#ffffff")); c.Circle(34, 40, 14, C("#ffffff")); c.Circle(62, 40, 14, C("#ffffff"));
                        c.RoundRect(34, 44, 28, 14, 4, C("#ffffff"));
                        c.Circle(48, 66, 18, C("#e0a97a")); c.Circle(42, 64, 2.5f, C("#2a1d16")); c.Circle(54, 64, 2.5f, C("#2a1d16"));
                        c.Arc(48, 70, 7, 25, 155, 2.5f, C("#2a1d16"));
                        break;
                }
            });
        }

        /// <summary>Contoh warna tema dekorasi: langit dan tanah.</summary>
        public static Sprite DecorSwatch(string decorId)
        {
            return Cached("decor_" + decorId, () =>
            {
                var pal = Scenery.Palette(decorId, Season.None);
                var c = new Canvas2D(96, 96);
                c.RoundRect(4, 4, 88, 88, 20, C(pal.SkyTop));
                c.RoundRect(4, 30, 88, 62, 20, C(pal.SkyBottom));
                c.Ellipse(30, 78, 40, 18, C(pal.Hills, 0.9f));
                c.RoundRect(4, 70, 88, 22, 14, C(pal.Ground));
                if (decorId == "ramadan") c.Arc(66, 28, 11, 70, 290, 7, C("#ffe9a0"));
                else c.Circle(68, 28, 11, C("#ffe27a"));
                return c.ToSprite();
            });
        }

        public static Sprite Fireworks()
        {
            return Icon("fireworks", c =>
            {
                for (int i = 0; i < 10; i++)
                {
                    float a = i * 36f * Mathf.Deg2Rad;
                    c.Capsule(48 + 10 * Mathf.Cos(a), 48 + 10 * Mathf.Sin(a), 48 + 36 * Mathf.Cos(a), 48 + 36 * Mathf.Sin(a), 3.5f, i % 2 == 0 ? C("#ff7a59") : C("#ffd23f"));
                }
                c.Circle(48, 48, 8, C("#fff4d0"));
            });
        }

        /// <summary>Wajah suasana hati pelanggan: 0 senang, 1 biasa, 2 gelisah, 3 kecewa.</summary>
        public static Sprite Face(int mood)
        {
            return Icon("face" + mood, c =>
            {
                Color fill = mood == 3 ? C("#ff9d7a") : mood == 2 ? C("#ffd56b") : C("#ffe27a");
                Color ink = C("#4a2c1a");
                c.Circle(48, 50, 42, C("#c98a1a"));
                c.Circle(48, 47, 42, fill);
                if (mood == 0)
                {
                    // mata tersenyum dan mulut lebar
                    c.Arc(34, 44, 7, 200, 340, 4f, ink);
                    c.Arc(62, 44, 7, 200, 340, 4f, ink);
                    c.Arc(48, 54, 17, 20, 160, 5f, ink);
                    c.Circle(24, 58, 6, C("#ff7a7a", 0.5f));
                    c.Circle(72, 58, 6, C("#ff7a7a", 0.5f));
                }
                else
                {
                    c.Circle(34, 42, 5, ink);
                    c.Circle(62, 42, 5, ink);
                    if (mood == 1) c.Capsule(36, 66, 60, 66, 3f, ink);
                    if (mood == 2)
                    {
                        c.Arc(48, 74, 12, 210, 330, 4f, ink);
                        c.Ellipse(76, 30, 5, 8, C("#6ec6ff")); // keringat
                    }
                    if (mood == 3)
                    {
                        c.Arc(48, 78, 15, 205, 335, 5f, ink);
                        c.Capsule(26, 30, 40, 35, 3f, ink); // alis turun
                        c.Capsule(70, 30, 56, 35, 3f, ink);
                    }
                }
            });
        }

        /// <summary>Balon kata dengan ekor kecil di kiri bawah, dipakai sebagai Image tipe Sliced.</summary>
        public static Sprite Bubble()
        {
            return Cached("bubble", () =>
            {
                var c = new Canvas2D(72, 72);
                c.RoundRect(0, 0, 72, 60, 22, White);
                c.Poly(new[] { new Vector2(14, 56), new Vector2(34, 56), new Vector2(8, 72) }, White);
                return c.ToSprite(new Vector4(36, 36, 26, 26)); // kiri, bawah, kanan, atas: ekor ikut sudut kiri bawah
            });
        }

        static Color InkC { get { return Characters.InkColor; } }

        /// <summary>Wajan penggorengan dilihat dari samping, 160x80.</summary>
        public static Sprite Wok()
        {
            return Cached("wok", () =>
            {
                var c = new Canvas2D(160, 80);
                c.Ink(3f, InkC);
                c.Capsule(8, 30, 26, 34, 5.5f, C("#8a5432"));          // gagang kayu
                c.NoInk(); c.Capsule(10, 28, 20, 30, 1.5f, C("#b97a4a"));
                c.Ink(3f, InkC);
                c.Ring(146, 30, 6, 3, C("#2b2b2b"));                 // pegangan kanan
                // badan wajan: setengah elips bagian bawah
                var bowl = new Vector2[25];
                for (int i = 0; i <= 24; i++)
                {
                    float a = Mathf.PI * i / 24f;
                    bowl[i] = new Vector2(80 + 64 * Mathf.Cos(a), 32 + 38 * Mathf.Sin(a));
                }
                var body = Sd.Poly(bowl);
                c.Draw(body, C("#3a3a3e"));
                c.NoInk();
                c.Crescent(body, -10, -4, C("#26262a"));
                c.Capsule(34, 46, 48, 60, 3, new Color(1, 1, 1, 0.22f));  // kilau logam
                c.Ink(3f, InkC);
                c.Ellipse(80, 32, 64, 11, C("#55555a"));            // bibir wajan
                c.NoInk();
                c.Ellipse(80, 33, 56, 7.5f, C("#e8b040"));          // minyak panas
                c.Ellipse(80, 35, 50, 5, C("#d89a2a"));
                c.Ellipse(60, 31, 13, 2.5f, C("#fff2b8", 0.85f));  // kilau minyak
                c.Circle(98, 33, 2, C("#fff2b8", 0.8f)); c.Circle(108, 35, 1.5f, C("#fff2b8", 0.8f)); c.Circle(88, 36, 1.5f, C("#fff2b8", 0.7f));
                return c.ToSprite();
            });
        }

        /// <summary>Kompor kecil dengan api; api dianimasikan terpisah.</summary>
        public static Sprite Stove()
        {
            return Cached("stove", () =>
            {
                var c = new Canvas2D(180, 60);
                c.Ink(3f, InkC);
                var body = Sd.RoundRect(4, 12, 172, 45, 10);
                c.Draw(body, C("#7a8698"));
                c.NoInk();
                c.Crescent(body, -10, -4, C("#5f6a7a"));
                c.Inside(Sd.Rect(4, 12, 172, 9), body, C("#9aa6b8"));
                c.Ink(2.5f, InkC);
                c.Circle(30, 40, 7, C("#2b2b2b")); c.Circle(150, 40, 7, C("#2b2b2b"));
                c.NoInk();
                c.Capsule(30, 35, 30, 40, 1.5f, C("#d9473f")); c.Capsule(150, 35, 150, 40, 1.5f, C("#d9473f"));
                c.RoundRect(60, 34, 60, 12, 4, C("#5f6a7a"));
                return c.ToSprite();
            });
        }

        public static Sprite Flame()
        {
            return Icon("flame", c =>
            {
                for (int i = 0; i < 3; i++)
                {
                    float x = 24 + i * 24;
                    var f = Sd.Union(Sd.Ellipse(x, 68, 11, 20), Sd.Poly(new[] { new Vector2(x - 10, 60), new Vector2(x, 26), new Vector2(x + 10, 60) }));
                    c.Ink(2.5f, C("#c2410c"));
                    c.Draw(f, C("#ff7a2a"));
                    c.NoInk();
                    c.Ellipse(x, 72, 6, 13, C("#ffd23f"));
                    c.Ellipse(x, 78, 3, 6, C("#fff6c8"));
                }
            });
        }

        /// <summary>Panah penunjuk ke bawah untuk tutorial (putih, diwarnai lewat Image.color).</summary>
        public static Sprite ArrowDown()
        {
            return Icon("arrowdown", c =>
            {
                c.RoundRect(34, 6, 28, 46, 8, White);
                c.Poly(new[] { new Vector2(12, 44), new Vector2(84, 44), new Vector2(48, 90) }, White);
            });
        }

        /// <summary>Badan gerobak kayu (sama dengan gerobak di gambar warung), dipasang di depan abang. 196x74.</summary>
        public static Sprite Counter()
        {
            return Cached("counter", () =>
            {
                // badan gerobak 196x74 ditambah tepi 4 piksel di tiap sisi untuk garis tepi
                var c = new Canvas2D(204, 82);
                Scenery.CartBody(c, -168, -142);
                return c.ToSprite();
            });
        }

        /// <summary>Sambal di atas gorengan (dipasang di atas gambar makanan).</summary>
        public static Sprite SambalTop()
        {
            return Icon("sambaltop", c =>
            {
                c.Ellipse(44, 40, 24, 11, C("#c92a1e"));
                c.Circle(30, 36, 9, C("#e0402a"));
                c.Circle(58, 34, 8, C("#e0402a"));
                c.Circle(48, 46, 7, C("#a81f14"));
                c.Circle(38, 30, 2.5f, C("#ffd23f"));
                c.Circle(56, 42, 2.5f, C("#ffd23f"));
                c.Circle(40, 44, 3f, C("#ff7a59", 0.8f));
            });
        }

        /// <summary>Taburan gula (kilau putih) di atas makanan atau minuman.</summary>
        public static Sprite SugarTop()
        {
            return Icon("sugartop", c =>
            {
                float[,] p = { { 30, 30 }, { 50, 22 }, { 66, 34 }, { 40, 48 }, { 60, 52 }, { 24, 50 }, { 74, 20 } };
                for (int i = 0; i < p.GetLength(0); i++) c.Star(p[i, 0], p[i, 1], 7 - (i % 3), 2f, C("#ffffff"));
            });
        }

        /// <summary>Ikon permintaan khusus pelanggan, sama dengan ikon di tombol gerobak: pedas, manis, bungkus, garing.</summary>
        public static Sprite RequestIcon(string requestId)
        {
            switch (requestId)
            {
                case "pedas": case "sambal": return Chili();
                case "manis": case "gula": return SugarBowl();
                case "bungkus": return Bag();
                case "garing": return Flame();
                default: return null;
            }
        }

        /// <summary>Cabai merah: tanda permintaan pedas / tombol Sambal.</summary>
        public static Sprite Chili()
        {
            return Icon("chili", c =>
            {
                var body = Sd.Union(Sd.Union(Sd.Circle(30, 36, 16), Sd.Capsule(34, 44, 58, 66, 13)),
                    Sd.Union(Sd.Capsule(58, 66, 72, 78, 8), Sd.Capsule(72, 78, 84, 80, 4)));
                c.Ink(3f, C("#5a1410"));
                c.Draw(body, C("#e0342a"));
                c.NoInk();
                c.Capsule(26, 30, 44, 50, 3.5f, C("#ff8a73", 0.85f));   // kilap
                c.Ink(2.5f, C("#1f4d1a"));
                c.Draw(Sd.Union(Sd.Ellipse(28, 22, 14, 7), Sd.Capsule(22, 18, 12, 6, 3.5f)), C("#4caf3a"));
                c.NoInk();
            });
        }

        /// <summary>Mangkuk gula berbutir: tanda permintaan manis / tombol Gula.</summary>
        public static Sprite SugarBowl()
        {
            return Icon("sugarbowl", c =>
            {
                c.Ink(3f, C("#3b2a1a"));
                c.Draw(Sd.Ellipse(48, 42, 30, 12), C("#ffffff"));                       // gundukan gula
                c.Draw(Sd.Intersect(Sd.Ellipse(48, 46, 36, 34), Sd.Rect(8, 46, 80, 40)), C("#f2a541")); // mangkuk
                c.NoInk();
                c.RoundRect(18, 54, 60, 6, 3, C("#ffd28a"));
                float[,] p = { { 36, 38 }, { 52, 34 }, { 62, 42 }, { 44, 46 } };
                for (int i = 0; i < p.GetLength(0); i++) c.Star(p[i, 0], p[i, 1], 5, 1.6f, C("#9bc4e8"));
                c.Ink(2.5f, C("#3b2a1a"));
                c.Draw(Sd.Capsule(60, 30, 84, 12, 4), C("#c9cdd4"));                   // sendok
                c.NoInk();
            });
        }

        /// <summary>Kantong kertas cokelat berisi pesanan yang dibungkus.</summary>
        public static Sprite Bag()
        {
            return Icon("bag", c =>
            {
                c.Ink(3f, C("#4a2c12"));
                c.Draw(Sd.Union(Sd.RoundRect(18, 30, 60, 58, 8),
                    Sd.Poly(new[] { new Vector2(18, 34), new Vector2(30, 18), new Vector2(66, 18), new Vector2(78, 34) })), C("#c98f55"));
                c.NoInk();
                c.Poly(new[] { new Vector2(20, 34), new Vector2(31, 20), new Vector2(65, 20), new Vector2(76, 34) }, C("#a86c38"));
                c.RoundRect(24, 44, 48, 6, 3, C("#e45858"));          // karet gelang
                c.Capsule(34, 62, 62, 62, 2, C("#8a5a2a", 0.6f));
                c.Capsule(34, 72, 54, 72, 2, C("#8a5a2a", 0.6f));
            });
        }
    }
}
