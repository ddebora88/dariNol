using DariNol.Core;
using UnityEngine;

namespace DariNol.App.Art
{
    public enum Mood { Day, Dusk, Night }

    public sealed class ScenePalette
    {
        public string SkyTop, SkyBottom, Ground, Hills;
        public Mood Mood;
    }

    /// <summary>Menggambar pemandangan warung 540x300 untuk tiap tahap usaha, lengkap dengan dekorasi event.</summary>
    public static class Scenery
    {
        public const int W = 540, H = 300;
        const float GroundY = 236f;

        static Color C(string h, float a = 1f) { return Hex.C(h, a); }

        public static ScenePalette Palette(string decorId, Season season)
        {
            ScenePalette p;
            switch (decorId)
            {
                case "lebaran": p = new ScenePalette { SkyTop = "#bfe8cf", SkyBottom = "#effaf2", Ground = "#c9b27a", Hills = "#9fd4b3" }; break;
                case "retro": p = new ScenePalette { SkyTop = "#9be7e0", SkyBottom = "#fff1f8", Ground = "#b9a1d8", Hills = "#e7a6d6" }; break;
                case "kafe": p = new ScenePalette { SkyTop = "#e4dccd", SkyBottom = "#f8f5ef", Ground = "#c8b89c", Hills = "#bfcab0" }; break;
                case "ramadan": p = new ScenePalette { SkyTop = "#1f2a63", SkyBottom = "#5b6bb5", Ground = "#8a7a52", Hills = "#3a4685", Mood = Mood.Night }; break;
                default: p = new ScenePalette { SkyTop = "#ffd9a0", SkyBottom = "#fff0d4", Ground = "#d9b98a", Hills = "#f2c88a" }; break;
            }
            // Ramadan tanpa tema malam: senja saat ngabuburit
            if (season == Season.Ramadan && p.Mood == Mood.Day)
            {
                p.SkyTop = "#7a5aa8"; p.SkyBottom = "#ffb36b"; p.Hills = "#b5668a"; p.Mood = Mood.Dusk;
            }
            return p;
        }

        public static Sprite Draw(int stage, ScenePalette p, Season season)
        {
            var c = new Canvas2D(W, H);
            c.GradientV(0, 0, W, GroundY, C(p.SkyTop), C(p.SkyBottom));
            Sky(c, p);
            // bukit jauh
            c.Ellipse(90, GroundY + 10, 150, 60, C(p.Hills, 0.8f));
            c.Ellipse(430, GroundY + 14, 170, 70, C(p.Hills, 0.65f));
            // tanah
            c.Rect(0, GroundY, W, H - GroundY, C(p.Ground));
            c.Rect(0, GroundY, W, 5, Color.Lerp(C(p.Ground), Color.white, 0.25f));
            c.Rect(0, GroundY + 40, W, 4, Color.Lerp(C(p.Ground), Color.black, 0.1f));

            switch (stage)
            {
                case 1: Cart(c); break;
                case 2: Tent(c); break;
                case 3: Warung(c); break;
                case 4: Restaurant(c); break;
                default: Network(c); break;
            }
            if (season == Season.Ramadan) RamadanDecor(c);
            if (season == Season.Lebaran) LebaranDecor(c);
            return c.ToSprite();
        }

        static void Sky(Canvas2D c, ScenePalette p)
        {
            if (p.Mood == Mood.Night)
            {
                float[,] stars = { { 40, 30 }, { 110, 60 }, { 190, 24 }, { 250, 70 }, { 330, 36 }, { 380, 80 }, { 470, 28 }, { 510, 70 }, { 70, 100 }, { 420, 120 } };
                for (int i = 0; i < stars.GetLength(0); i++) c.Star(stars[i, 0], stars[i, 1], 5 + (i % 3), 2.2f, C("#fff6c8", 0.9f));
                c.Arc(468, 62, 20, 70, 290, 13, C("#ffe9a0"));
            }
            else if (p.Mood == Mood.Dusk)
            {
                c.Circle(420, 186, 46, C("#fff2b8", 0.35f));
                c.Circle(420, 186, 30, C("#ffe27a"));
            }
            else
            {
                c.Circle(450, 56, 44, C("#fff6c8", 0.4f));
                c.Circle(450, 56, 28, C("#ffe27a"));
                c.Ellipse(120, 50, 40, 14, new Color(1, 1, 1, 0.7f)); c.Ellipse(150, 44, 28, 12, new Color(1, 1, 1, 0.7f));
                c.Ellipse(330, 84, 36, 12, new Color(1, 1, 1, 0.55f));
            }
        }

        static void Wheel(Canvas2D c, float x, float y, float r)
        {
            c.Circle(x, y, r, C("#4a2f1c")); c.Circle(x, y, r * 0.55f, C("#8a6a4a")); c.Circle(x, y, r * 0.2f, C("#e8dcc8"));
        }

        static void Awning(Canvas2D c, float x0, float x1, float yTop, float yBot, int stripes, string a, string b)
        {
            float w = (x1 - x0) / stripes;
            for (int i = 0; i < stripes; i++)
            {
                float l = x0 + i * w, r = l + w;
                float lt = Mathf.Lerp(x0 + 14, x1 - 14, i / (float)stripes), rt = Mathf.Lerp(x0 + 14, x1 - 14, (i + 1) / (float)stripes);
                c.Poly(new[] { new Vector2(lt, yTop), new Vector2(rt, yTop), new Vector2(r, yBot), new Vector2(l, yBot) }, C(i % 2 == 0 ? a : b));
                c.Circle((l + r) / 2f, yBot, w / 2f, C(i % 2 == 0 ? a : b));
            }
        }

        static void Steam(Canvas2D c, float x, float y)
        {
            c.Arc(x, y - 10, 8, 90, 270, 4, new Color(1, 1, 1, 0.6f));
            c.Arc(x + 6, y - 26, 8, 270, 450, 4, new Color(1, 1, 1, 0.5f));
        }

        static void Cart(Canvas2D c)
        {
            c.Ellipse(270, GroundY + 6, 120, 10, new Color(0, 0, 0, 0.15f));
            Wheel(c, 220, 224, 24); Wheel(c, 330, 224, 24);
            c.RoundRect(180, 156, 180, 64, 10, C("#c97a35"));
            c.RoundRect(172, 146, 196, 16, 7, C("#e8a95e"));
            c.RoundRect(194, 112, 96, 38, 8, C("#ffffff", 0.55f));
            c.Circle(214, 134, 10, C("#d9902f")); c.Circle(238, 138, 10, C("#e0a03a")); c.Circle(262, 134, 10, C("#d9902f")); c.Circle(278, 140, 7, C("#c98024"));
            c.Ellipse(328, 142, 26, 8, C("#2b2b2b")); c.Rect(352, 136, 16, 5, C("#2b2b2b"));
            Steam(c, 326, 138);
            Awning(c, 170, 370, 72, 112, 6, "#d9473f", "#fff4e0");
            c.Capsule(190, 112, 190, 160, 3, C("#8a5a2a")); c.Capsule(350, 112, 350, 160, 3, C("#8a5a2a"));
            c.Capsule(270, 112, 270, 126, 1.5f, C("#5a3a22")); c.Circle(270, 132, 8, C("#ffe27a")); c.Circle(270, 132, 14, C("#ffe27a", 0.3f));
        }

        static void Tent(Canvas2D c)
        {
            c.Ellipse(270, GroundY + 6, 150, 10, new Color(0, 0, 0, 0.15f));
            c.Capsule(160, 120, 160, 232, 4, C("#6b4a2a")); c.Capsule(380, 120, 380, 232, 4, C("#6b4a2a"));
            // atap tenda bergaris
            int n = 8;
            for (int i = 0; i < n; i++)
            {
                float l = Mathf.Lerp(130f, 410f, i / (float)n), r = Mathf.Lerp(130f, 410f, (i + 1) / (float)n);
                float lt = Mathf.Lerp(250f, 290f, i / (float)n), rt = Mathf.Lerp(250f, 290f, (i + 1) / (float)n);
                c.Poly(new[] { new Vector2(lt, 58), new Vector2(rt, 58), new Vector2(r, 126), new Vector2(l, 126) }, C(i % 2 == 0 ? "#e45858" : "#fff4e0"));
                c.Circle((l + r) / 2f, 126, (r - l) / 2f, C(i % 2 == 0 ? "#e45858" : "#fff4e0"));
            }
            c.Circle(270, 56, 8, C("#d4af37"));
            // meja dan kursi
            c.RoundRect(178, 172, 184, 16, 6, C("#e8a95e")); c.Rect(190, 188, 8, 46, C("#8a5a2a")); c.Rect(342, 188, 8, 46, C("#8a5a2a"));
            c.Ellipse(222, 168, 22, 6, C("#ffffff")); c.Circle(214, 158, 9, C("#e9b95a")); c.Circle(230, 160, 8, C("#d9902f"));
            c.RoundRect(296, 150, 24, 22, 6, C("#ffffff", 0.7f)); c.RoundRect(299, 158, 18, 12, 4, C("#c4721c"));
            c.RoundRect(150, 208, 28, 12, 5, C("#3a7d9c")); c.Rect(158, 220, 4, 16, C("#2c5d75")); c.Rect(168, 220, 4, 16, C("#2c5d75"));
            c.RoundRect(366, 208, 28, 12, 5, C("#3a7d9c")); c.Rect(374, 220, 4, 16, C("#2c5d75")); c.Rect(384, 220, 4, 16, C("#2c5d75"));
            c.Capsule(270, 126, 270, 140, 1.5f, C("#5a3a22")); c.Circle(270, 148, 8, C("#ffe27a")); c.Circle(270, 148, 14, C("#ffe27a", 0.3f));
        }

        static void Warung(Canvas2D c)
        {
            c.Ellipse(270, GroundY + 6, 170, 10, new Color(0, 0, 0, 0.15f));
            c.RoundRect(120, 112, 300, 124, 6, C("#f2d9a8"));
            c.Poly(new[] { new Vector2(104, 116), new Vector2(150, 74), new Vector2(390, 74), new Vector2(436, 116) }, C("#b5532f"));
            for (int i = 0; i < 6; i++) c.Capsule(150 + i * 40, 78, 140 + i * 40 - 4, 112, 2, C("#8a3a1f", 0.6f));
            c.RoundRect(190, 90, 160, 22, 6, C("#2c6fb0")); c.Circle(214, 101, 5, C("#fff4e0")); c.Capsule(228, 101, 330, 101, 3, C("#fff4e0", 0.8f));
            c.RoundRect(238, 150, 64, 86, 6, C("#7a4a2a")); c.Circle(290, 196, 3.5f, C("#d4af37"));
            c.RoundRect(142, 136, 80, 56, 6, C("#8fd0f0")); c.RoundRect(142, 136, 80, 56, 6, C("#ffe9a0", 0.55f));
            c.Capsule(182, 136, 182, 192, 2, C("#7a4a2a")); c.Capsule(142, 164, 222, 164, 2, C("#7a4a2a"));
            c.RoundRect(322, 136, 80, 56, 6, C("#8fd0f0")); c.RoundRect(322, 136, 80, 56, 6, C("#ffe9a0", 0.55f));
            c.Capsule(362, 136, 362, 192, 2, C("#7a4a2a")); c.Capsule(322, 164, 402, 164, 2, C("#7a4a2a"));
            Awning(c, 132, 232, 126, 140, 4, "#d9473f", "#fff4e0");
            c.RoundRect(104, 206, 24, 30, 6, C("#b5651d")); c.Circle(116, 198, 14, C("#4f9a3a")); c.Circle(108, 204, 9, C("#6cbf5a"));
            c.RoundRect(412, 206, 24, 30, 6, C("#b5651d")); c.Circle(424, 198, 14, C("#4f9a3a")); c.Circle(432, 204, 9, C("#6cbf5a"));
        }

        static void Restaurant(Canvas2D c)
        {
            c.Ellipse(270, GroundY + 6, 200, 10, new Color(0, 0, 0, 0.15f));
            c.RoundRect(100, 66, 340, 170, 8, C("#f0e0c0"));
            c.Rect(100, 66, 340, 10, C("#c9a86a"));
            c.RoundRect(160, 44, 220, 34, 10, C("#d9473f")); c.Star(188, 61, 9, 4, C("#ffe27a")); c.Capsule(206, 61, 360, 61, 4, C("#fff4e0", 0.9f));
            for (int i = 0; i < 3; i++)
            {
                float x = 128 + i * 100;
                c.RoundRect(x, 92, 72, 46, 6, C("#8fd0f0")); c.RoundRect(x, 92, 72, 46, 6, C("#ffe9a0", 0.5f));
                c.Capsule(x + 36, 92, x + 36, 138, 2, C("#7a4a2a"));
            }
            c.RoundRect(120, 168, 130, 68, 6, C("#8fd0f0")); c.RoundRect(120, 168, 130, 68, 6, C("#ffe9a0", 0.55f));
            c.Circle(150, 206, 12, C("#e9b95a")); c.Circle(186, 210, 10, C("#d9902f")); c.Circle(218, 204, 11, C("#e9b95a"));
            c.RoundRect(262, 160, 64, 76, 6, C("#7a4a2a")); c.RoundRect(270, 168, 20, 40, 4, C("#8fd0f0", 0.8f)); c.RoundRect(298, 168, 20, 40, 4, C("#8fd0f0", 0.8f));
            c.RoundRect(344, 168, 76, 68, 6, C("#8fd0f0")); c.RoundRect(344, 168, 76, 68, 6, C("#ffe9a0", 0.55f));
            Awning(c, 108, 430, 148, 164, 10, "#2c6fb0", "#fff4e0");
        }

        static void Network(Canvas2D c)
        {
            c.Ellipse(270, GroundY + 6, 230, 10, new Color(0, 0, 0, 0.15f));
            // gedung latar
            c.RoundRect(40, 120, 70, 116, 4, C("#b5a58a")); c.RoundRect(430, 110, 76, 126, 4, C("#b5a58a"));
            for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++)
                {
                    c.Rect(52 + j * 20, 134 + i * 30, 12, 16, C("#ffe9a0", 0.85f));
                    c.Rect(442 + j * 22, 124 + i * 30, 12, 16, C("#ffe9a0", 0.85f));
                }
            // tiga cabang
            Branch(c, 150, 130, 100, "#e45858");
            Branch(c, 320, 130, 100, "#3a7d9c");
            Branch(c, 230, 78, 100, "#d9473f");
            // pin lokasi
            Pin(c, 200, 52); Pin(c, 270, 24); Pin(c, 370, 60);
            // jalan
            c.Rect(0, GroundY + 14, W, 26, C("#5a5a62")); for (int i = 0; i < 9; i++) c.Rect(10 + i * 62, GroundY + 25, 32, 4, C("#f4efe0"));
            c.RoundRect(60, GroundY + 6, 54, 22, 6, C("#f2b134")); c.RoundRect(104, GroundY + 12, 22, 16, 4, C("#f2b134")); c.Circle(74, GroundY + 30, 6, C("#2b2b2b")); c.Circle(106, GroundY + 30, 6, C("#2b2b2b"));
        }

        static void Branch(Canvas2D c, float x, float y, float w, string roof)
        {
            c.RoundRect(x, y, w, 236 - y, 5, C("#f2dfb8"));
            c.Poly(new[] { new Vector2(x - 8, y + 6), new Vector2(x + 10, y - 20), new Vector2(x + w - 10, y - 20), new Vector2(x + w + 8, y + 6) }, C(roof));
            c.RoundRect(x + 10, y + 16, w - 20, 22, 4, C("#8fd0f0"));
            c.RoundRect(x + w / 2f - 16, 236 - 50, 32, 50, 4, C("#7a4a2a"));
            c.Circle(x + 22, 236 - 32, 10, C("#ffe9a0", 0.9f)); c.Circle(x + w - 22, 236 - 32, 10, C("#ffe9a0", 0.9f));
        }

        static void Pin(Canvas2D c, float x, float y)
        {
            c.Poly(new[] { new Vector2(x - 11, y), new Vector2(x + 11, y), new Vector2(x, y + 28) }, C("#d9473f"));
            c.Circle(x, y - 2, 13, C("#d9473f")); c.Circle(x, y - 2, 5, Color.white);
        }

        // ---------- dekorasi event ----------

        static void Lantern(Canvas2D c, float x, float y, string body)
        {
            c.Capsule(x, 0, x, y, 1.5f, C("#5a3a22"));
            c.Circle(x, y + 18, 26, C("#ffd27a", 0.28f));
            c.RoundRect(x - 11, y + 2, 22, 36, 9, C(body));
            c.Rect(x - 9, y, 18, 5, C("#d4af37")); c.Rect(x - 9, y + 36, 18, 5, C("#d4af37"));
            c.Capsule(x - 3, y + 8, x - 3, y + 32, 2, C("#ffe9a0", 0.7f)); c.Capsule(x + 4, y + 8, x + 4, y + 32, 2, C("#ffe9a0", 0.5f));
            c.Capsule(x, y + 41, x, y + 52, 1.5f, C("#d4af37"));
        }

        static void RamadanDecor(Canvas2D c)
        {
            Lantern(c, 70, 30, "#d9473f"); Lantern(c, 270, 16, "#2f9e6a"); Lantern(c, 190, 26, "#e8a020"); Lantern(c, 360, 24, "#d9473f");
            c.Arc(500, 40, 14, 70, 290, 8, C("#ffe9a0"));
            c.Star(520, 70, 6, 2.5f, C("#fff6c8"));
        }

        static void LebaranDecor(Canvas2D c)
        {
            string[] cols = { "#e45858", "#f2b134", "#3fa66b", "#4a90d9", "#9b6bd1" };
            for (int row = 0; row < 2; row++)
            {
                float y0 = 6 + row * 22;
                for (int i = 0; i < 13; i++)
                {
                    float x = 14 + i * 42, sag = 10f * Mathf.Sin(Mathf.PI * (i % 13) / 12f);
                    c.Poly(new[] { new Vector2(x, y0 + sag), new Vector2(x + 28, y0 + sag), new Vector2(x + 14, y0 + sag + 28) }, C(cols[(i + row) % cols.Length]));
                }
            }
            // ketupat gantung
            for (int i = 0; i < 3; i++)
            {
                float x = 100 + i * 170;
                c.Capsule(x, 38, x, 62, 1.5f, C("#5a3a22"));
                c.Poly(new[] { new Vector2(x - 14, 78), new Vector2(x, 60), new Vector2(x + 14, 78), new Vector2(x, 96) }, C("#6cae3e"));
                c.Capsule(x - 8, 78, x + 8, 78, 1.5f, C("#3f7a22")); c.Capsule(x, 66, x, 90, 1.5f, C("#3f7a22"));
                c.Capsule(x, 96, x, 110, 1.5f, C("#e45858"));
            }
        }
    }
}
