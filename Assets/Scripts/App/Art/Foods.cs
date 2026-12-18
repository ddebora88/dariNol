using UnityEngine;

namespace DariNol.App.Art
{
    /// <summary>Ikon makanan 128x128, digambar dari bentuk sederhana. Satu fungsi per menu.</summary>
    public static class Foods
    {
        public const int S = 128;

        static Color C(string h, float a = 1f) { return Hex.C(h, a); }

        const float Ink = 3f;
        static Color InkC { get { return Characters.InkColor; } }

        static void Shadow(Canvas2D c, float cx, float cy, float rx)
        {
            c.NoInk();
            c.Ellipse(cx, cy, rx, 7, new Color(0, 0, 0, 0.16f));
            c.Ink(Ink, InkC);
        }

        /// <summary>Bentuk utama dengan garis tepi, bayangan sabit di kanan-bawah, dan kilau di kiri-atas.</summary>
        static void Body(Canvas2D c, Shape s, Color col, float shadeDx = -7, float shadeDy = -7)
        {
            c.Ink(Ink, InkC);
            c.Draw(s, col);
            c.NoInk();
            c.Crescent(s, shadeDx, shadeDy, Hex.Dark(col, 0.2f));
        }

        static void Shine(Canvas2D c, float x0, float y0, float x1, float y1, float w = 3f)
        {
            c.NoInk();
            c.Capsule(x0, y0, x1, y1, w, new Color(1f, 1f, 0.94f, 0.75f));
        }

        /// <summary>Gorengan bertepung: warna keemasan, pinggir renyah, remah dan gelembung minyak.</summary>
        static void Fried(Canvas2D c, Shape s, Color col, int seed)
        {
            Body(c, s, col);
            c.Inside(s.Moved(3, 3), s, Hex.Light(col, 0.12f));
            c.Speckle(s, seed, 22, 1.2f, 2.6f, Hex.Dark(col, 0.28f));
            c.Speckle(s, seed + 1, 12, 1f, 2f, Hex.Light(col, 0.45f));
        }

        static void Plate(Canvas2D c)
        {
            Shadow(c, 64, 100, 56);
            c.Draw(Sd.Ellipse(64, 92, 58, 20), C("#e9e2d6"));
            c.NoInk();
            c.Ellipse(64, 89, 46, 13, C("#ffffff"));
            c.Ink(Ink, InkC);
        }

        static void Bowl(Canvas2D c, string color)
        {
            Shadow(c, 64, 110, 44);
            var bowl = Sd.Intersect(Sd.Ellipse(64, 58, 52, 52), Sd.Rect(8, 58, 112, 52));
            Body(c, bowl, C(color), -10, 0);
            c.NoInk();
            c.Capsule(26, 70, 30, 86, 3, new Color(1, 1, 1, 0.45f));
            c.Ink(Ink, InkC);
            c.Draw(Sd.Ellipse(64, 58, 52, 15), Hex.Light(C(color), 0.35f));
            c.NoInk();
            c.Ellipse(64, 59, 45, 11, Hex.Dark(C(color), 0.25f));
        }

        static void Glass(Canvas2D c)
        {
            Shadow(c, 64, 120, 28);
            c.Ink(Ink, InkC);
            c.Draw(Sd.Poly(new[] { new Vector2(32, 24), new Vector2(96, 24), new Vector2(90, 118), new Vector2(38, 118) }), C("#ffffff", 0.55f));
            c.NoInk();
        }

        static void GlassFront(Canvas2D c)
        {
            c.NoInk();
            c.Capsule(40, 34, 44, 108, 3, new Color(1, 1, 1, 0.6f));
            c.Ellipse(64, 26, 30, 4, new Color(1, 1, 1, 0.5f));
        }

        public static Sprite Draw(string id)
        {
            var c = new Canvas2D(S, S);
            c.Ink(Ink, InkC);
            switch (id)
            {
                case "bakwan":
                    {
                        Shadow(c, 64, 110, 44);
                        var b = Sd.Union(Sd.Circle(64, 66, 42), Sd.Union(Sd.Circle(30, 58, 14), Sd.Circle(98, 78, 13)));
                        Fried(c, b, C("#e0a03a"), 11);
                        c.Capsule(44, 50, 52, 44, 3, C("#6cbf5a")); c.Capsule(76, 46, 86, 50, 3, C("#e8742a"));
                        c.Capsule(66, 78, 76, 74, 3, C("#6cbf5a")); c.Capsule(42, 80, 50, 86, 3, C("#e8742a"));
                        c.Capsule(86, 66, 94, 70, 3, C("#6cbf5a"));
                        c.NoInk(); c.Circle(62, 58, 3, C("#f3d27a"));
                        Shine(c, 40, 40, 54, 32);
                        break;
                    }
                case "mendoan":
                    {
                        Shadow(c, 64, 106, 50);
                        var b = Sd.RoundRect(12, 32, 104, 68, 30);
                        Body(c, b, C("#e2ae55"));
                        c.Speckle(b, 21, 14, 1f, 2.2f, C("#b97a2c"));
                        c.NoInk();
                        c.Capsule(32, 58, 50, 50, 4, C("#4f9a3a")); c.Capsule(68, 72, 90, 62, 4, C("#5aa84a")); c.Capsule(42, 82, 62, 78, 4, C("#4f9a3a"));
                        c.Capsule(80, 44, 96, 48, 3, C("#5aa84a"));
                        Shine(c, 28, 44, 52, 38);
                        break;
                    }
                case "pisgor":
                    {
                        Shadow(c, 64, 110, 48);
                        Fried(c, Sd.Capsule(30, 82, 98, 52, 17), C("#f0b64a"), 31);
                        Fried(c, Sd.Capsule(34, 100, 102, 76, 15), C("#e9a83e"), 32);
                        Shine(c, 40, 74, 72, 60);
                        break;
                    }
                case "esteh":
                    Glass(c);
                    c.Inside(Sd.Rect(30, 44, 70, 76), Sd.Poly(new[] { new Vector2(36, 28), new Vector2(92, 28), new Vector2(87, 114), new Vector2(41, 114) }), C("#c4721c"));
                    c.Ink(2f, InkC);
                    c.RoundRect(44, 54, 18, 18, 4, C("#ffeedd", 0.9f)); c.RoundRect(66, 68, 18, 18, 4, C("#ffeedd", 0.9f)); c.RoundRect(48, 86, 18, 18, 4, C("#ffeedd", 0.9f));
                    c.Ink(Ink, InkC);
                    c.Capsule(82, 6, 70, 70, 4, C("#e35d5b"));
                    c.NoInk(); c.Ellipse(64, 45, 26, 4, C("#e08a3a"));
                    GlassFront(c);
                    break;
                case "kopi":
                    Shadow(c, 64, 112, 52);
                    c.Draw(Sd.Ellipse(58, 104, 48, 10), C("#efe7da"));
                    c.Ring(92, 78, 13, 6, C("#ffffff"));
                    Body(c, Sd.RoundRect(22, 52, 66, 56, 16), C("#ffffff"), -10, 0);
                    c.Ink(Ink, InkC);
                    c.Draw(Sd.Ellipse(55, 56, 31, 9), C("#4a2c17"));
                    c.NoInk(); c.Ellipse(48, 54, 12, 3, C("#a06a40", 0.8f));
                    c.Rect(28, 80, 54, 6, C("#d9473f"));
                    c.Arc(48, 30, 8, 90, 270, 3.5f, C("#ffffff", 0.7f)); c.Arc(62, 22, 8, 270, 450, 3.5f, C("#ffffff", 0.6f));
                    break;
                case "mie":
                    Bowl(c, "#d6504a");
                    c.NoInk();
                    c.Ellipse(64, 54, 42, 12, C("#f0cf6a"));
                    for (int i = 0; i < 5; i++) c.Arc(36 + i * 14, 54, 9, 190, 350, 2.5f, C("#d9a93a"));
                    c.Ink(2.5f, InkC);
                    c.Circle(82, 48, 12, C("#ffffff")); c.Circle(82, 48, 5.5f, C("#f4a81c"));
                    c.Capsule(38, 44, 46, 48, 3, C("#5aa84a")); c.Capsule(54, 58, 62, 60, 3, C("#5aa84a"));
                    c.Ink(Ink, InkC);
                    c.Capsule(96, 8, 74, 52, 2.5f, C("#c98a4a")); c.Capsule(104, 12, 80, 54, 2.5f, C("#c98a4a"));
                    break;
                case "nasgor":
                    Plate(c);
                    Body(c, Sd.Ellipse(62, 72, 40, 26), C("#e3ad52"));
                    c.Speckle(Sd.Ellipse(62, 70, 36, 22), 41, 30, 1.5f, 2.6f, C("#f3cf80"));
                    c.Speckle(Sd.Ellipse(62, 70, 34, 20), 42, 8, 1.6f, 2.4f, C("#8a4a1f"));
                    c.Speckle(Sd.Ellipse(62, 70, 34, 20), 43, 5, 1.6f, 2.4f, C("#d9473f"));
                    c.Ink(2.5f, InkC);
                    c.Ellipse(82, 60, 15, 12, C("#ffffff")); c.Circle(82, 60, 6, C("#f4a81c"));
                    c.Ellipse(34, 92, 10, 5, C("#6cbf5a")); c.Ellipse(98, 92, 8, 4, C("#e85a4a"));
                    break;
                case "penyet":
                    Plate(c);
                    c.Ink(2.5f, InkC);
                    c.Ellipse(88, 84, 20, 9, C("#d12c1f"));
                    c.NoInk(); c.Speckle(Sd.Ellipse(88, 84, 18, 7), 51, 6, 1f, 1.6f, C("#ffd1cc", 0.8f));
                    c.Ink(Ink, InkC);
                    c.Capsule(40, 74, 84, 50, 8, C("#f1e8d8")); c.Circle(86, 48, 7, C("#f1e8d8"));
                    Fried(c, Sd.Ellipse(48, 72, 31, 23), C("#cf8236"), 52);
                    Shine(c, 34, 60, 48, 54);
                    c.Ink(2.5f, InkC);
                    c.Ellipse(24, 92, 9, 5, C("#6cbf5a"));
                    break;
                case "soto":
                    Bowl(c, "#e9eef5");
                    c.NoInk();
                    c.Ellipse(64, 56, 44, 11, C("#f2c230"));
                    c.Ink(2.5f, InkC);
                    c.RoundRect(34, 48, 22, 12, 5, C("#ead9b0")); c.RoundRect(64, 52, 22, 12, 5, C("#ead9b0"));
                    c.Ellipse(80, 50, 9, 7, C("#ffffff")); c.Circle(80, 50, 3.5f, C("#f4a81c"));
                    c.NoInk();
                    c.Capsule(50, 56, 62, 52, 2.5f, C("#5aa84a")); c.Capsule(88, 56, 96, 52, 2.5f, C("#5aa84a"));
                    c.Ink(2.5f, InkC);
                    c.Circle(102, 44, 8, C("#a8d36a")); c.NoInk(); c.Circle(102, 44, 4, C("#d7ee9a"));
                    break;
                case "gudeg":
                    Plate(c);
                    c.Draw(Sd.Ellipse(86, 90, 22, 9), C("#fffaf0"));
                    Body(c, Sd.Ellipse(56, 74, 38, 22), C("#8a4a1e"));
                    c.Speckle(Sd.Ellipse(56, 72, 32, 17), 61, 12, 1.5f, 3f, C("#b06a32"));
                    c.Ink(Ink, InkC);
                    Body(c, Sd.Ellipse(94, 68, 14, 17), C("#7a3f18"));
                    c.NoInk(); c.Ellipse(92, 64, 7, 9, C("#d8a45a"));
                    c.Ink(2.5f, InkC); c.Circle(30, 94, 6, C("#d9473f"));
                    Shine(c, 38, 62, 54, 56, 2.5f);
                    break;
                case "rawon":
                    Bowl(c, "#3a2a2a");
                    c.NoInk();
                    c.Ellipse(64, 56, 44, 11, C("#21160f"));
                    c.Ink(2.5f, InkC);
                    c.RoundRect(34, 50, 20, 12, 5, C("#8a5230")); c.RoundRect(64, 52, 22, 12, 5, C("#8a5230"));
                    c.NoInk();
                    c.Capsule(56, 58, 70, 60, 2.5f, C("#5aa84a"));
                    c.Arc(44, 32, 7, 90, 270, 3f, C("#ffffff", 0.7f)); c.Arc(80, 30, 7, 270, 450, 3f, C("#ffffff", 0.6f));
                    c.Ink(2.5f, InkC); c.Ellipse(96, 52, 9, 6, C("#f4efe0"));
                    break;
                case "rendang":
                    Plate(c);
                    c.Ink(2.5f, InkC);
                    c.Ellipse(42, 76, 24, 19, C("#fffaf0"));
                    c.NoInk(); c.Speckle(Sd.Ellipse(42, 76, 20, 15), 71, 10, 1f, 1.6f, C("#efe6d2"));
                    Body(c, Sd.RoundRect(62, 54, 32, 24, 9), C("#6b2a14"));
                    Body(c, Sd.RoundRect(52, 70, 32, 24, 9), C("#5a2410"));
                    Body(c, Sd.RoundRect(80, 68, 30, 22, 9), C("#52200e"));
                    c.Speckle(Sd.RoundRect(52, 54, 58, 40, 9), 72, 14, 1.2f, 2.2f, C("#a0603a"));
                    c.Ink(2.5f, InkC); c.Capsule(26, 96, 36, 88, 3, C("#6cbf5a"));
                    break;
                case "kolak":
                    Bowl(c, "#c97a3a");
                    c.NoInk();
                    c.Ellipse(64, 56, 44, 11, C("#d08a3e"));
                    c.Ink(2.5f, InkC);
                    c.Circle(44, 52, 9, C("#f3dc8a")); c.Circle(66, 56, 9, C("#f3dc8a")); c.Circle(86, 50, 8, C("#f3dc8a"));
                    c.RoundRect(52, 42, 18, 14, 5, C("#e0792b")); c.RoundRect(32, 56, 16, 12, 5, C("#e0792b"));
                    c.NoInk(); c.Circle(42, 49, 2.5f, new Color(1, 1, 1, 0.7f)); c.Circle(64, 53, 2.5f, new Color(1, 1, 1, 0.7f));
                    break;
                case "cendol":
                    Glass(c);
                    {
                        var inner = Sd.Poly(new[] { new Vector2(36, 28), new Vector2(92, 28), new Vector2(87, 114), new Vector2(41, 114) });
                        c.Inside(Sd.Rect(30, 40, 70, 80), inner, C("#f4f1e8"));
                        c.Inside(Sd.Rect(30, 92, 70, 30), inner, C("#8a4a1f"));
                        c.Ink(1.8f, InkC);
                        c.Capsule(46, 70, 58, 62, 3, C("#5fbf4a")); c.Capsule(62, 76, 80, 68, 3, C("#5fbf4a")); c.Capsule(48, 86, 70, 84, 3, C("#5fbf4a"));
                        c.Capsule(54, 52, 70, 54, 3, C("#5fbf4a")); c.Capsule(70, 98, 82, 92, 3, C("#5fbf4a"));
                        c.Ink(Ink, InkC);
                        c.Capsule(82, 6, 70, 64, 4, C("#e35d5b"));
                        GlassFront(c);
                    }
                    break;
                case "esbuah":
                    Glass(c);
                    {
                        var inner = Sd.Poly(new[] { new Vector2(36, 28), new Vector2(92, 28), new Vector2(87, 114), new Vector2(41, 114) });
                        c.Inside(Sd.Rect(30, 40, 70, 80), inner, C("#f7a6bb"));
                        c.Ink(2f, InkC);
                        c.RoundRect(44, 48, 14, 14, 3, C("#e63946")); c.RoundRect(64, 60, 14, 14, 3, C("#ffffff")); c.RoundRect(48, 74, 14, 14, 3, C("#ffd166"));
                        c.RoundRect(68, 86, 14, 14, 3, C("#e63946")); c.RoundRect(48, 98, 14, 10, 3, C("#ffffff"));
                        c.Ink(Ink, InkC);
                        c.Capsule(80, 30, 88, 14, 2, C("#3a7d2c"));
                        c.Circle(78, 38, 9, C("#d1202e")); c.NoInk(); c.Circle(75, 35, 2.5f, new Color(1, 1, 1, 0.8f));
                        GlassFront(c);
                    }
                    break;
                case "opor":
                    Plate(c);
                    c.NoInk(); c.Ellipse(70, 82, 40, 15, C("#f0b52b"));
                    c.Ink(Ink, InkC);
                    Body(c, Sd.Poly(new[] { new Vector2(38, 54), new Vector2(60, 32), new Vector2(82, 54), new Vector2(60, 76) }), C("#6cae3e"));
                    c.NoInk();
                    c.Capsule(46, 54, 74, 54, 2, C("#3f7a22")); c.Capsule(60, 40, 60, 68, 2, C("#3f7a22"));
                    c.Capsule(50, 46, 70, 62, 1.5f, C("#3f7a22", 0.6f)); c.Capsule(70, 46, 50, 62, 1.5f, C("#3f7a22", 0.6f));
                    Body(c, Sd.RoundRect(80, 62, 26, 18, 8), C("#d9902f"));
                    c.Ink(2.5f, InkC); c.Capsule(94, 92, 104, 90, 3, C("#5aa84a"));
                    break;
                case "nastar":
                    Shadow(c, 64, 108, 42);
                    Body(c, Sd.Circle(64, 64, 40), C("#e8a83e"));
                    c.NoInk();
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i * 45f * Mathf.Deg2Rad;
                        c.Capsule(64 + 20 * Mathf.Cos(a), 64 + 20 * Mathf.Sin(a), 64 + 32 * Mathf.Cos(a), 64 + 32 * Mathf.Sin(a), 2, C("#b97a24", 0.8f));
                    }
                    c.Ink(2.5f, InkC);
                    c.Circle(64, 62, 13, C("#c98a14")); c.NoInk(); c.Circle(64, 60, 9, C("#f2c230")); c.Circle(60, 57, 3, new Color(1, 1, 1, 0.7f));
                    Shine(c, 38, 48, 46, 38);
                    break;
                case "lapis":
                    Shadow(c, 64, 110, 50);
                    c.Draw(Sd.Poly(new[] { new Vector2(14, 34), new Vector2(34, 20), new Vector2(118, 20), new Vector2(114, 34) }), C("#f4d9a8"));
                    {
                        var box = Sd.RoundRect(14, 34, 100, 70, 8);
                        c.Draw(box, C("#6b3a1e"));
                        for (int i = 0; i < 6; i++) c.Inside(Sd.Rect(10, 38 + i * 11, 110, 6), box, i % 2 == 0 ? C("#e9c58a") : C("#7a4a2a"));
                        c.Crescent(box, -8, 0, new Color(0, 0, 0, 0.15f));
                    }
                    break;
                default:
                    Body(c, Sd.Circle(64, 64, 40), C("#d9902f"));
                    break;
            }
            c.NoInk();
            return c.ToSprite();
        }
    }
}
