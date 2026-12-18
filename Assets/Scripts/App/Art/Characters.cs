using System.Collections.Generic;
using UnityEngine;

namespace DariNol.App.Art
{
    public enum Acc { Glasses, Cap, Hijab, Peci, Helmet, Headphones, Bun, Tie, Beard, GradCap, SecurityCap, Suitcase, Apron, Headband }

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
                case "abang": return S("#c98b5e", "#1b1b1b", "#f4f4f4", "#d9473f", 0, Acc.Headband, Acc.Apron); // pemilik warung (pemain)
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

        public static Sprite Draw(CharStyle s)
        {
            var c = new Canvas2D(W, H);
            Color skin = Hex.C(s.Skin), hair = Hex.C(s.Hair), shirt = Hex.C(s.Shirt), accent = Hex.C(s.Accent);
            Color skinShade = Color.Lerp(skin, Color.black, 0.12f);
            Color dark = Hex.C("#2a1d16");
            bool hijab = Has(s, Acc.Hijab);

            // bayangan
            c.Ellipse(96, 246, 58, 8, new Color(0, 0, 0, 0.16f));

            // koper (di belakang)
            if (Has(s, Acc.Suitcase))
            {
                c.RoundRect(128, 190, 52, 46, 8, Hex.C("#a65a1f"));
                c.RoundRect(136, 198, 36, 30, 5, Hex.C("#c97a35"));
                c.RoundRect(144, 182, 20, 12, 5, Hex.C("#5a3a22"));
            }

            // rambut panjang di belakang bahu
            if (s.HairStyle == 1 && !hijab) c.RoundRect(38, 60, 116, 150, 46, hair);

            // jilbab di belakang kepala
            if (hijab) c.Ellipse(96, 112, 66, 78, accent);

            // badan
            c.RoundRect(46, 148, 100, 96, 32, shirt);
            // lengan
            c.Capsule(54, 172, 38, 216, 13, shirt);
            c.Capsule(138, 172, 154, 216, 13, shirt);
            c.Circle(36, 220, 10, skin);
            c.Circle(156, 220, 10, skin);
            // kerah dan leher
            c.Rect(84, 134, 24, 22, skinShade);
            c.Poly(new[] { new Vector2(80, 150), new Vector2(112, 150), new Vector2(96, 172) }, skinShade);
            if (Has(s, Acc.Tie))
            {
                c.Poly(new[] { new Vector2(90, 156), new Vector2(102, 156), new Vector2(106, 176), new Vector2(96, 224), new Vector2(86, 176) }, accent);
            }

            if (Has(s, Acc.Apron))
            {
                c.Capsule(72, 150, 68, 176, 3.5f, accent);
                c.Capsule(120, 150, 124, 176, 3.5f, accent);
                c.RoundRect(64, 174, 64, 70, 12, accent);
                c.RoundRect(80, 196, 32, 20, 6, Color.Lerp(accent, Color.white, 0.25f)); // kantong
            }

            // rambut belakang (gaya pendek, acak)
            if (!hijab && (s.HairStyle == 0 || s.HairStyle == 2)) c.Ellipse(96, 92, 58, 56, hair);

            // telinga dan kepala
            if (!hijab)
            {
                c.Circle(47, 108, 9, skin);
                c.Circle(145, 108, 9, skin);
                c.Circle(96, 108, 49, skin);
            }
            else
            {
                c.Ellipse(96, 112, 44, 50, skin);
            }

            // poni
            if (!hijab)
            {
                if (s.HairStyle == 0) c.Ellipse(96, 66, 47, 21, hair);
                if (s.HairStyle == 1)
                {
                    c.Ellipse(96, 66, 49, 23, hair);
                    c.Capsule(52, 80, 48, 120, 8, hair);
                    c.Capsule(140, 80, 144, 120, 8, hair);
                }
                if (s.HairStyle == 2)
                {
                    c.Ellipse(96, 66, 48, 22, hair);
                    c.Poly(new[] { new Vector2(60, 64), new Vector2(66, 36), new Vector2(80, 60) }, hair);
                    c.Poly(new[] { new Vector2(82, 58), new Vector2(96, 28), new Vector2(110, 58) }, hair);
                    c.Poly(new[] { new Vector2(112, 60), new Vector2(126, 36), new Vector2(134, 64) }, hair);
                }
                if (s.HairStyle == 3 && !Has(s, Acc.Peci)) c.Ellipse(96, 64, 26, 8, Color.Lerp(hair, skin, 0.5f));
            }

            // jenggot
            if (Has(s, Acc.Beard))
                c.Poly(new[] { new Vector2(56, 118), new Vector2(136, 118), new Vector2(130, 150), new Vector2(96, 166), new Vector2(62, 150) }, hair);

            // wajah
            c.Circle(79, 108, 7, dark);
            c.Circle(113, 108, 7, dark);
            c.Circle(81, 106, 2.5f, Color.white);
            c.Circle(115, 106, 2.5f, Color.white);
            c.Circle(64, 124, 9, new Color(0.95f, 0.45f, 0.45f, 0.35f));
            c.Circle(128, 124, 9, new Color(0.95f, 0.45f, 0.45f, 0.35f));
            c.Capsule(70, 94, 87, 92, 2.2f, new Color(dark.r, dark.g, dark.b, 0.7f));
            c.Capsule(105, 92, 122, 94, 2.2f, new Color(dark.r, dark.g, dark.b, 0.7f));
            c.Arc(96, 118, 13, 25, 155, 4f, Has(s, Acc.Beard) ? Color.white : dark);

            // aksesori
            if (Has(s, Acc.Glasses))
            {
                c.Ring(79, 108, 14, 4, dark);
                c.Ring(113, 108, 14, 4, dark);
                c.Capsule(92, 106, 100, 106, 2, dark);
            }
            if (Has(s, Acc.Headband))
            {
                c.RoundRect(47, 72, 98, 13, 6, accent);
                c.Capsule(142, 80, 160, 70, 4, accent);
                c.Capsule(142, 80, 162, 88, 4, accent);
            }
            if (Has(s, Acc.Cap))
            {
                c.Ellipse(96, 72, 50, 26, accent);
                c.Capsule(100, 90, 150, 86, 6, accent);
            }
            if (Has(s, Acc.Helmet))
            {
                c.Ellipse(96, 76, 55, 40, accent);
                c.RoundRect(56, 80, 80, 10, 5, Color.Lerp(accent, Color.black, 0.25f));
                c.Capsule(104, 96, 150, 92, 6, Color.Lerp(accent, Color.white, 0.2f));
            }
            if (Has(s, Acc.Peci))
            {
                c.RoundRect(58, 46, 76, 36, 12, Hex.C("#161616"));
                c.Rect(58, 70, 76, 5, Hex.C("#d4af37"));
            }
            if (Has(s, Acc.Headphones))
            {
                c.Arc(96, 104, 56, 200, 340, 9, Hex.C("#3a3a3a"));
                c.Circle(44, 112, 14, Hex.C("#e45858"));
                c.Circle(148, 112, 14, Hex.C("#e45858"));
            }
            if (Has(s, Acc.Bun))
            {
                c.Circle(96, 40, 24, hair);
                c.Ellipse(96, 68, 48, 22, hair);
            }
            if (Has(s, Acc.GradCap))
            {
                c.RoundRect(66, 52, 60, 26, 8, accent);
                c.Poly(new[] { new Vector2(96, 30), new Vector2(166, 52), new Vector2(96, 72), new Vector2(26, 52) }, accent);
                c.Capsule(150, 56, 154, 88, 3, Hex.C("#d4af37"));
                c.Circle(154, 92, 6, Hex.C("#d4af37"));
            }
            if (Has(s, Acc.SecurityCap))
            {
                c.Ellipse(96, 68, 52, 28, accent);
                c.Capsule(100, 88, 148, 84, 6, Color.Lerp(accent, Color.black, 0.3f));
                c.Star(96, 62, 11, 5, Hex.C("#d4af37"));
            }
            return c.ToSprite();
        }
    }
}
