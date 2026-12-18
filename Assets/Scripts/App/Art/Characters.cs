using System.Collections.Generic;
using UnityEngine;

namespace DariNol.App.Art
{
    public enum Acc { Glasses, Cap, Hijab, Peci, Helmet, Headphones, Bun, Tie, Beard, GradCap, SecurityCap, Suitcase, Apron, Headband, Towel }

    public sealed class CharStyle
    {
        public string Skin = "#e0a97a";
        public string Hair = "#2b1b12";
        public string Shirt = "#4a90d9";
        public string Accent = "#2b2b2b";  // warna aksesori utama
        public int HairStyle;              // 0 pendek, 1 panjang, 2 acak, 3 botak
        public Acc[] Accs = new Acc[0];
    }

    /// <summary>Menggambar karakter chibi 192x256 dari bentuk-bentuk sederhana.</summary>
    public static class Characters
    {
        public const int W = 192, H = 256;

        static CharStyle S(string skin, string hair, string shirt, string accent, int hairStyle, params Acc[] acc)
        {
            return new CharStyle { Skin = skin, Hair = hair, Shirt = shirt, Accent = accent, HairStyle = hairStyle, Accs = acc };
        }

        /// <summary>Tampilan khas tiap karakter bernama.</summary>
        public static CharStyle Named(string id)
        {
            switch (id)
            {
                case "dedi": return S("#d9a066", "#1b1b1b", "#3fa66b", "#3fa66b", 0, Acc.Helmet);
                case "rini": return S("#f2c9a0", "#3a2418", "#f4f4f4", "#1b1b1b", 1, Acc.GradCap);
                case "hadi": return S("#e0a97a", "#1b1b1b", "#9cc4ec", "#d9473f", 0, Acc.Glasses, Acc.Tie);
                case "tini": return S("#e0a97a", "#b9b9b9", "#9b6bd1", "#9b6bd1", 3, Acc.Bun);
                case "joko": return S("#d9a066", "#2b1b12", "#6f7a8a", "#3a3a3a", 2, Acc.Headphones);
                case "slamet": return S("#a8683f", "#1b1b1b", "#2c3e68", "#2c3e68", 0, Acc.SecurityCap);
                case "soleh": return S("#d9a066", "#f0f0f0", "#fafafa", "#151515", 3, Acc.Peci, Acc.Beard);
                case "abang": return S("#c98b5e", "#1b1b1b", "#f4f4f4", "#d9473f", 0, Acc.Headband, Acc.Apron, Acc.Towel); // pemilik warung (pemain): penjual gorengan dengan handuk di bahu
                case "bayu": return S("#d9a066", "#1b1b1b", "#ef8a3c", "#2c6fb0", 0, Acc.Cap, Acc.Suitcase);
                default: return S("#e0a97a", "#2b1b12", "#4a90d9", "#2b2b2b", 0);
            }
        }

        static readonly string[] Skins = { "#f2c9a0", "#e0a97a", "#c98b5e", "#a8683f", "#8a4f2c" };
        static readonly string[] Hairs = { "#2b1b12", "#4a2b18", "#1b1b1b", "#6b4a2a", "#8a8a8a" };
        static readonly string[] Shirts = { "#e45858", "#4a90d9", "#58b368", "#f2b134", "#9b6bd1", "#3fb5a8", "#ef7fa0", "#6f7a8a" };
        static readonly string[] Accents = { "#d9473f", "#2c6fb0", "#3fa66b", "#f2b134", "#7a4fb0", "#2b2b2b" };

        /// <summary>Pelanggan biasa: tampilan ditentukan seed, selalu sama untuk seed yang sama.</summary>
        public static CharStyle Generic(int seed)
        {
            var r = new System.Random(seed * 7919 + 13);
            var acc = new List<Acc>();
            int style = r.Next(4);
            double roll = r.NextDouble();
            if (roll < 0.18) { acc.Add(Acc.Hijab); style = 0; }
            else if (roll < 0.34) acc.Add(Acc.Glasses);
            else if (roll < 0.46) acc.Add(Acc.Cap);
            else if (roll < 0.54) acc.Add(Acc.Headphones);
            return new CharStyle
            {
                Skin = Skins[r.Next(Skins.Length)],
                Hair = Hairs[r.Next(Hairs.Length)],
                Shirt = Shirts[r.Next(Shirts.Length)],
                Accent = Accents[r.Next(Accents.Length)],
                HairStyle = style,
                Accs = acc.ToArray(),
            };
        }

        static bool Has(CharStyle s, Acc a)
        {
            foreach (var x in s.Accs) if (x == a) return true;
            return false;
        }

        /// <summary>Warna garis tepi kartun (cokelat tua, lebih hangat daripada hitam).</summary>
        public static readonly Color InkColor = new Color(0.20f, 0.12f, 0.09f, 1f);
        const float Ink = 3.5f;

        public static Sprite Draw(CharStyle s)
        {
            var c = new Canvas2D(W, H);
            Color skin = Hex.C(s.Skin), hair = Hex.C(s.Hair), shirt = Hex.C(s.Shirt), accent = Hex.C(s.Accent);
            Color skinShade = Hex.Dark(skin, 0.2f), skinLight = Hex.Light(skin, 0.3f);
            Color hairShade = Hex.Dark(hair, 0.3f), hairShine = Hex.Light(hair, hair.r + hair.g + hair.b < 0.6f ? 0.28f : 0.45f);
            Color shirtShade = Hex.Dark(shirt, 0.22f), shirtLight = Hex.Light(shirt, 0.3f);
            Color dark = InkColor;
            bool hijab = Has(s, Acc.Hijab);
            bool girly = s.HairStyle == 1 || hijab || Has(s, Acc.Bun);

            // bayangan di lantai
            c.Ellipse(96, 247, 62, 8, new Color(0, 0, 0, 0.18f));

            c.Ink(Ink, dark);

            // koper (di belakang)
            if (Has(s, Acc.Suitcase))
            {
                c.RoundRect(144, 180, 22, 14, 6, Hex.C("#5a3a22"));
                var bag = Sd.RoundRect(126, 190, 56, 48, 9);
                c.Draw(bag, Hex.C("#c97a35"));
                c.NoInk();
                c.Crescent(bag, -8, -6, Hex.C("#a65a1f"));
                c.Rect(130, 210, 48, 5, Hex.C("#7a4420"));
                c.Circle(134, 202, 3, Hex.C("#e8c070")); c.Circle(174, 202, 3, Hex.C("#e8c070"));
                c.Ink(Ink, dark);
            }

            // rambut panjang di belakang bahu
            if (s.HairStyle == 1 && !hijab)
            {
                var back = Sd.RoundRect(36, 58, 120, 156, 48);
                c.Draw(back, hair);
                c.NoInk(); c.Crescent(back, 10, -6, hairShade); c.Ink(Ink, dark);
            }

            // jilbab di belakang kepala, menjuntai ke bahu
            if (hijab)
            {
                var veil = Sd.Union(Sd.Ellipse(96, 110, 66, 76), Sd.RoundRect(38, 120, 116, 64, 30));
                c.Draw(veil, accent);
                c.NoInk(); c.Crescent(veil, -12, -4, Hex.Dark(accent, 0.22f)); c.Ink(Ink, dark);
            }

            // lengan (di belakang badan)
            foreach (int side in new[] { -1, 1 })
            {
                float sx = 96 + side * 42, ex = 96 + side * 58;
                var arm = Sd.Capsule(sx, 170, ex, 214, 14);
                c.Draw(arm, shirt);
                c.NoInk();
                c.Crescent(arm, side * -7, -4, shirtShade);
                c.Capsule(ex - side * 1, 220, ex + side * 1, 222, 12, Hex.Dark(shirt, 0.1f)); // manset
                c.Ink(Ink, dark);
                var hand = Sd.Circle(ex, 224, 11);
                c.Draw(hand, skin);
                c.NoInk(); c.Crescent(hand, -side * 4, -4, skinShade); c.Ink(Ink, dark);
            }

            // badan
            var body = Sd.RoundRect(46, 146, 100, 104, 34);
            c.Draw(body, shirt);
            c.NoInk();
            c.Crescent(body, -16, -6, shirtShade);
            c.Inside(Sd.Ellipse(70, 166, 16, 10), body, new Color(shirtLight.r, shirtLight.g, shirtLight.b, 0.55f));
            // lipatan baju
            c.Arc(70, 236, 18, 250, 300, 2.5f, shirtShade);
            c.Arc(124, 232, 16, 240, 290, 2.5f, shirtShade);
            c.Ink(Ink, dark);

            // leher
            var neck = Sd.RoundRect(82, 128, 28, 30, 10);
            if (!hijab) c.Draw(neck, skinShade);

            // kerah kemeja
            if (!hijab && !Has(s, Acc.Apron))
            {
                c.Poly(new[] { new Vector2(74, 148), new Vector2(96, 154), new Vector2(88, 168) }, shirtLight);
                c.Poly(new[] { new Vector2(118, 148), new Vector2(96, 154), new Vector2(104, 168) }, shirtLight);
            }

            if (Has(s, Acc.Tie))
            {
                c.Poly(new[] { new Vector2(90, 156), new Vector2(102, 156), new Vector2(98, 164), new Vector2(94, 164) }, Hex.Dark(accent, 0.15f));
                c.Poly(new[] { new Vector2(93, 164), new Vector2(99, 164), new Vector2(106, 210), new Vector2(96, 224), new Vector2(86, 210) }, accent);
                c.NoInk(); c.Capsule(92, 180, 102, 174, 1.6f, Hex.Light(accent, 0.35f)); c.Capsule(90, 198, 104, 190, 1.6f, Hex.Light(accent, 0.35f)); c.Ink(Ink, dark);
            }
            else if (!Has(s, Acc.Apron) && !hijab)
            {
                c.NoInk();
                for (int i = 0; i < 3; i++) c.Circle(96, 182 + i * 18, 3.2f, Hex.Dark(shirt, 0.35f));
                c.Ink(Ink, dark);
            }

            if (Has(s, Acc.Apron))
            {
                Color apronLight = Hex.Light(accent, 0.3f);
                c.Capsule(74, 150, 70, 178, 3.2f, accent);
                c.Capsule(118, 150, 122, 178, 3.2f, accent);
                var apron = Sd.RoundRect(62, 174, 68, 74, 12);
                c.Draw(apron, accent);
                c.NoInk();
                c.Crescent(apron, -10, -4, Hex.Dark(accent, 0.2f));
                c.Rect(66, 180, 60, 4, apronLight);                     // jahitan atas
                c.Ink(2.5f, dark);
                c.RoundRect(80, 200, 32, 22, 6, apronLight);            // kantong
                c.NoInk();
                c.Capsule(84, 205, 108, 205, 1.2f, Hex.Dark(accent, 0.15f));
                c.Capsule(105, 196, 105, 214, 2.2f, Hex.C("#f2c230")); // sutil di kantong
                c.Ink(Ink, dark);
            }

            if (Has(s, Acc.Towel))
            {
                // handuk kecil tersampir di bahu kiri, khas abang gorengan
                var towel = Sd.Union(Sd.Capsule(60, 150, 82, 146, 9), Sd.RoundRect(52, 148, 20, 50, 8));
                c.Draw(towel, Hex.C("#ffd45a"));
                c.NoInk();
                c.Crescent(towel, -5, 0, Hex.C("#e8b23a"));
                c.Inside(Sd.Rect(50, 184, 26, 4), towel, Hex.C("#d9473f"));
                c.Inside(Sd.Rect(50, 190, 26, 2.5f), towel, Hex.C("#d9473f"));
                c.Ink(Ink, dark);
            }

            // rambut belakang (gaya pendek, acak)
            if (!hijab && (s.HairStyle == 0 || s.HairStyle == 2))
            {
                var back = Sd.Ellipse(96, 92, 58, 56);
                c.Draw(back, hair);
                c.NoInk(); c.Crescent(back, 8, -4, hairShade); c.Ink(Ink, dark);
            }

            // telinga dan kepala
            Shape head;
            if (!hijab)
            {
                foreach (int side in new[] { -1, 1 })
                {
                    float ex = 96 + side * 49;
                    c.Circle(ex, 110, 10, skin);
                    c.NoInk(); c.Circle(ex + side * 1.5f, 110, 4.5f, skinShade); c.Ink(Ink, dark);
                }
                head = Sd.Circle(96, 106, 49);
            }
            else head = Sd.Ellipse(96, 112, 44, 50);
            c.Draw(head, skin);
            c.NoInk();
            c.Crescent(head, -9, -9, Hex.Dark(skin, 0.1f));
            c.Inside(Sd.Ellipse(72, 82, 18, 11), head, new Color(skinLight.r, skinLight.g, skinLight.b, 0.6f));
            if (hijab)
            {
                // tepi jilbab yang membingkai wajah
                c.Ink(Ink, dark);
                c.Arc(96, 112, 48, 195, 345, 9, accent);
                c.NoInk();
            }
            c.Ink(Ink, dark);

            // poni
            if (!hijab)
            {
                if (s.HairStyle == 0)
                {
                    var fringe = Sd.Union(Sd.Ellipse(96, 66, 50, 24), Sd.Poly(new[] { new Vector2(52, 70), new Vector2(70, 60), new Vector2(66, 90) }));
                    c.Draw(fringe, hair);
                    c.NoInk();
                    c.Crescent(fringe, 0, -6, hairShade);
                    c.Arc(80, 74, 22, 210, 260, 4, hairShine);
                    c.Ink(Ink, dark);
                }
                if (s.HairStyle == 1)
                {
                    var fringe = Sd.Union(Sd.Ellipse(96, 66, 51, 25), Sd.Union(Sd.Capsule(52, 76, 48, 128, 9), Sd.Capsule(140, 76, 144, 128, 9)));
                    c.Draw(fringe, hair);
                    c.NoInk();
                    c.Crescent(fringe, 0, -6, hairShade);
                    c.Arc(80, 76, 24, 210, 262, 4.5f, hairShine);
                    c.Arc(124, 80, 20, 250, 300, 3.5f, hairShine);
                    c.Ink(Ink, dark);
                }
                if (s.HairStyle == 2)
                {
                    var spikes = Sd.Union(Sd.Ellipse(96, 66, 50, 23), Sd.Union(
                        Sd.Poly(new[] { new Vector2(56, 66), new Vector2(62, 32), new Vector2(82, 58) }),
                        Sd.Union(Sd.Poly(new[] { new Vector2(80, 58), new Vector2(96, 24), new Vector2(112, 58) }),
                                 Sd.Poly(new[] { new Vector2(110, 58), new Vector2(130, 32), new Vector2(136, 66) }))));
                    c.Draw(spikes, hair);
                    c.NoInk();
                    c.Crescent(spikes, 0, -6, hairShade);
                    c.Capsule(90, 44, 96, 34, 2.5f, hairShine); c.Capsule(66, 50, 64, 40, 2.2f, hairShine);
                    c.Ink(Ink, dark);
                }
                if (s.HairStyle == 3 && !Has(s, Acc.Peci))
                {
                    c.NoInk();
                    c.Ellipse(96, 64, 26, 8, Color.Lerp(hair, skin, 0.5f));
                    c.Ellipse(82, 70, 10, 5, new Color(1, 1, 1, 0.35f)); // kilau kepala botak
                    c.Ink(Ink, dark);
                }
            }

            // jenggot
            if (Has(s, Acc.Beard))
            {
                var beard = Sd.Poly(new[] { new Vector2(54, 116), new Vector2(138, 116), new Vector2(132, 150), new Vector2(96, 170), new Vector2(60, 150) });
                c.Draw(beard, hair);
                c.NoInk(); c.Crescent(beard, 0, -6, Hex.Dark(hair, 0.15f)); c.Ink(Ink, dark);
            }

            Face(c, s, skin, skinShade, girly);

            // aksesori
            c.Ink(Ink, dark);
            if (Has(s, Acc.Glasses))
            {
                c.NoInk();
                c.Circle(78, 106, 15, new Color(0.8f, 0.92f, 1f, 0.25f));
                c.Circle(114, 106, 15, new Color(0.8f, 0.92f, 1f, 0.25f));
                c.Ring(78, 106, 15, 4.5f, dark);
                c.Ring(114, 106, 15, 4.5f, dark);
                c.Capsule(93, 104, 99, 104, 2.2f, dark);
                c.Capsule(70, 98, 74, 95, 1.6f, new Color(1, 1, 1, 0.8f));
                c.Capsule(106, 98, 110, 95, 1.6f, new Color(1, 1, 1, 0.8f));
                c.Ink(Ink, dark);
            }
            if (Has(s, Acc.Headband))
            {
                c.Capsule(142, 80, 162, 68, 4.5f, accent);
                c.Capsule(142, 80, 164, 90, 4.5f, accent);
                var band = Sd.RoundRect(46, 71, 100, 14, 7);
                c.Draw(band, accent);
                c.NoInk(); c.Rect(52, 74, 88, 2.5f, Hex.Light(accent, 0.35f)); c.Ink(Ink, dark);
                c.Circle(143, 79, 6, Hex.Dark(accent, 0.1f)); // simpul
            }
            if (Has(s, Acc.Cap))
            {
                c.Capsule(102, 84, 152, 80, 6.5f, Hex.Dark(accent, 0.15f));
                var cap = Sd.Intersect(Sd.Ellipse(96, 76, 52, 32), Sd.Rect(30, 30, 132, 58));
                c.Draw(cap, accent);
                c.NoInk();
                c.Crescent(cap, -10, 0, Hex.Dark(accent, 0.2f));
                c.Arc(96, 76, 30, 225, 315, 2.5f, Hex.Dark(accent, 0.25f));
                c.Capsule(76, 56, 70, 66, 3, Hex.Light(accent, 0.35f));
                c.Ink(Ink, dark);
                c.Circle(96, 44, 4, accent);
            }
            if (Has(s, Acc.Helmet))
            {
                var helm = Sd.Intersect(Sd.Ellipse(96, 80, 57, 44), Sd.Rect(30, 30, 132, 58));
                c.Draw(helm, accent);
                c.NoInk();
                c.Crescent(helm, -10, 0, Hex.Dark(accent, 0.2f));
                c.Capsule(72, 50, 64, 64, 4, Hex.Light(accent, 0.4f));
                c.Ink(Ink, dark);
                c.RoundRect(42, 80, 108, 9, 4.5f, Hex.Dark(accent, 0.25f));
                c.Capsule(106, 74, 150, 70, 6, Hex.Light(accent, 0.25f)); // kaca helm terangkat
            }
            if (Has(s, Acc.Peci))
            {
                var peci = Sd.RoundRect(58, 44, 76, 38, 10);
                c.Draw(peci, Hex.C("#1d1d1f"));
                c.NoInk();
                c.Rect(60, 70, 72, 5, Hex.C("#d4af37"));
                c.Capsule(66, 52, 82, 50, 2, new Color(1, 1, 1, 0.25f));
                c.Ink(Ink, dark);
            }
            if (Has(s, Acc.Headphones))
            {
                c.Arc(96, 102, 57, 200, 340, 9, Hex.C("#3a3a3a"));
                foreach (int side in new[] { -1, 1 })
                {
                    var cup = Sd.RoundRect(96 + side * 52 - 12, 94, 24, 34, 11);
                    c.Draw(cup, Hex.C("#e45858"));
                    c.NoInk(); c.Crescent(cup, 0, -5, Hex.C("#b33b3b")); c.Ink(Ink, dark);
                }
            }
            if (Has(s, Acc.Bun))
            {
                var bun = Sd.Circle(96, 38, 24);
                c.Draw(bun, hair);
                c.NoInk(); c.Crescent(bun, 6, -4, hairShade); c.Arc(90, 36, 14, 200, 260, 3, hairShine); c.Ink(Ink, dark);
                var top = Sd.Ellipse(96, 68, 50, 23);
                c.Draw(top, hair);
                c.NoInk(); c.Crescent(top, 0, -6, hairShade); c.Arc(82, 76, 22, 215, 260, 3.5f, hairShine); c.Ink(Ink, dark);
                c.RoundRect(84, 54, 24, 8, 4, Hex.C("#d9473f")); // ikat rambut
            }
            if (Has(s, Acc.GradCap))
            {
                c.RoundRect(64, 50, 64, 28, 8, accent);
                c.Poly(new[] { new Vector2(96, 28), new Vector2(168, 50), new Vector2(96, 72), new Vector2(24, 50) }, accent);
                c.NoInk();
                c.Poly(new[] { new Vector2(96, 34), new Vector2(150, 50), new Vector2(96, 44) }, Hex.Light(accent, 0.2f));
                c.Ink(2.5f, dark);
                c.Capsule(150, 54, 154, 88, 2.5f, Hex.C("#d4af37"));
                c.Circle(154, 92, 6, Hex.C("#e8c050"));
                c.Ink(Ink, dark);
            }
            if (Has(s, Acc.SecurityCap))
            {
                c.Capsule(102, 84, 150, 80, 6.5f, Hex.Dark(accent, 0.35f));
                var cap = Sd.Intersect(Sd.Ellipse(96, 72, 54, 32), Sd.Rect(30, 30, 132, 56));
                c.Draw(cap, accent);
                c.NoInk(); c.Crescent(cap, -10, 0, Hex.Dark(accent, 0.25f)); c.Ink(Ink, dark);
                c.Rect(46, 76, 100, 8, Hex.Dark(accent, 0.3f));
                c.Star(96, 60, 11, 5, Hex.C("#e8c050"));
            }
            c.NoInk();
            return c.ToSprite();
        }

        static void Face(Canvas2D c, CharStyle s, Color skin, Color skinShade, bool girly)
        {
            Color dark = InkColor;
            Color brow = Color.Lerp(Hex.C(s.Hair), dark, 0.5f);
            bool beard = Has(s, Acc.Beard);
            c.NoInk();

            // pipi merona
            c.Ellipse(62, 124, 10, 7, new Color(0.96f, 0.42f, 0.42f, 0.38f));
            c.Ellipse(130, 124, 10, 7, new Color(0.96f, 0.42f, 0.42f, 0.38f));

            // alis tebal dan ekspresif
            c.Capsule(66, 88, 88, 85, 3.2f, brow);
            c.Capsule(104, 85, 126, 88, 3.2f, brow);

            // mata besar: putih, iris, pupil, dua kilau
            foreach (float ex in new[] { 78f, 114f })
            {
                c.Ink(2.2f, dark);
                c.Ellipse(ex, 106, 10, 12, Color.white);
                c.NoInk();
                c.Circle(ex + 1, 108, 7.5f, Hex.C("#5a3420"));
                c.Circle(ex + 1, 109, 4.2f, Hex.C("#140b08"));
                c.Circle(ex + 3.5f, 104.5f, 2.8f, Color.white);
                c.Circle(ex - 2, 112, 1.3f, new Color(1, 1, 1, 0.8f));
                if (girly)
                {
                    float side = ex < 96 ? -1f : 1f;
                    c.Capsule(ex + side * 8, 98, ex + side * 13, 94, 1.6f, dark);
                    c.Capsule(ex + side * 4, 95, ex + side * 7, 90, 1.6f, dark);
                }
            }

            // hidung kecil
            c.Arc(96, 116, 4, 20, 160, 2.6f, skinShade);

            // mulut: senyum terbuka dengan lidah
            var mouth = Sd.Intersect(Sd.Ellipse(96, 124, 12, 11), Sd.Rect(80, 124, 32, 14));
            c.Ink(2.4f, dark);
            c.Draw(mouth, Hex.C("#7a2a22"));
            c.NoInk();
            c.Inside(Sd.Ellipse(98, 134, 8, 5), mouth, Hex.C("#e8706a"));
            c.Inside(Sd.Rect(80, 124, 32, 3.5f), mouth, Color.white);
            if (beard) c.Arc(96, 124, 12, 20, 160, 2f, new Color(1, 1, 1, 0.6f));
        }
    }
}
