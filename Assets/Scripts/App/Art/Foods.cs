using UnityEngine;

namespace DariNol.App.Art
{
    /// <summary>Ikon makanan 128x128, digambar dari bentuk sederhana. Satu fungsi per menu.</summary>
    public static class Foods
    {
        public const int S = 128;

        static Color C(string h, float a = 1f) { return Hex.C(h, a); }

        static void Plate(Canvas2D c)
        {
            c.Ellipse(64, 96, 58, 20, new Color(0, 0, 0, 0.14f));
            c.Ellipse(64, 92, 58, 20, C("#f6f1ea"));
            c.Ellipse(64, 90, 46, 14, C("#ffffff"));
        }

        static void Bowl(Canvas2D c, string color)
        {
            c.Ellipse(64, 106, 46, 8, new Color(0, 0, 0, 0.14f));
            c.RoundRect(14, 56, 100, 52, 26, C(color));
            c.Ellipse(64, 58, 50, 14, Color.Lerp(C(color), Color.white, 0.35f));
        }

        static void Glass(Canvas2D c)
        {
            c.Ellipse(64, 118, 28, 6, new Color(0, 0, 0, 0.14f));
            c.RoundRect(34, 24, 60, 94, 12, C("#ffffff", 0.45f));
        }

        public static Sprite Draw(string id)
        {
            var c = new Canvas2D(S, S);
            switch (id)
            {
                case "bakwan":
                    c.Ellipse(64, 108, 44, 8, new Color(0, 0, 0, 0.14f));
                    c.Circle(64, 68, 44, C("#c98024"));
                    c.Circle(60, 62, 38, C("#e0a03a"));
                    c.Circle(46, 54, 6, C("#5aa84a")); c.Circle(80, 50, 5, C("#e8742a")); c.Circle(70, 76, 6, C("#5aa84a"));
                    c.Circle(50, 82, 5, C("#e8742a")); c.Circle(86, 72, 5, C("#5aa84a")); c.Circle(62, 48, 4, C("#f3d27a"));
                    c.Arc(60, 62, 30, 200, 260, 5, C("#fff1c4", 0.6f));
                    break;
                case "mendoan":
                    c.Ellipse(64, 106, 50, 8, new Color(0, 0, 0, 0.14f));
                    c.RoundRect(14, 34, 100, 66, 28, C("#b97a2c"));
                    c.RoundRect(20, 38, 88, 54, 24, C("#dca24a"));
                    c.Capsule(34, 58, 50, 52, 4, C("#5aa84a")); c.Capsule(70, 70, 88, 62, 4, C("#5aa84a")); c.Capsule(44, 80, 60, 78, 4, C("#5aa84a"));
                    c.Arc(60, 62, 34, 195, 245, 5, C("#fff1c4", 0.5f));
                    break;
                case "pisgor":
                    c.Ellipse(64, 108, 48, 8, new Color(0, 0, 0, 0.14f));
                    c.Capsule(28, 84, 100, 54, 18, C("#c88a2c")); c.Capsule(30, 82, 98, 52, 13, C("#f0b64a"));
                    c.Capsule(34, 100, 102, 76, 16, C("#c88a2c")); c.Capsule(36, 98, 100, 74, 11, C("#f0b64a"));
                    c.Capsule(40, 78, 70, 66, 3, C("#fff1c4", 0.6f));
                    break;
                case "esteh":
                    Glass(c);
                    c.RoundRect(38, 46, 52, 68, 9, C("#c4721c"));
                    c.RoundRect(44, 56, 18, 18, 4, C("#ffe9c8", 0.85f)); c.RoundRect(66, 70, 18, 18, 4, C("#ffe9c8", 0.85f)); c.RoundRect(46, 88, 18, 18, 4, C("#ffe9c8", 0.85f));
                    c.Capsule(80, 8, 68, 70, 4, C("#e35d5b"));
                    c.Ellipse(64, 46, 26, 4, C("#e08a3a"));
                    break;
                case "kopi":
                    c.Ellipse(64, 110, 52, 8, new Color(0, 0, 0, 0.14f));
                    c.Ellipse(58, 104, 48, 9, C("#efe7da"));
                    c.RoundRect(24, 54, 64, 52, 16, C("#ffffff"));
                    c.Ring(94, 78, 14, 6, C("#ffffff"));
                    c.Ellipse(56, 58, 30, 9, C("#4a2c17")); c.Ellipse(50, 56, 12, 3, C("#8a5a34", 0.7f));
                    c.Capsule(46, 40, 52, 22, 3, C("#ffffff", 0.55f)); c.Capsule(66, 40, 60, 18, 3, C("#ffffff", 0.55f));
                    break;
                case "mie":
                    Bowl(c, "#d6504a");
                    c.Ellipse(64, 52, 44, 16, C("#f0cf6a"));
                    c.Arc(50, 52, 14, 190, 350, 3, C("#d9a93a")); c.Arc(76, 52, 14, 190, 350, 3, C("#d9a93a")); c.Arc(64, 48, 12, 10, 170, 3, C("#d9a93a"));
                    c.Circle(80, 46, 13, C("#ffffff")); c.Circle(80, 46, 6, C("#f4a81c"));
                    c.Capsule(40, 42, 46, 46, 3, C("#5aa84a")); c.Capsule(54, 58, 60, 60, 3, C("#5aa84a"));
                    break;
                case "nasgor":
                    Plate(c);
                    c.Ellipse(64, 72, 40, 28, C("#e0aa4e")); c.Ellipse(60, 66, 32, 20, C("#efc772"));
                    c.Circle(80, 62, 14, C("#ffffff")); c.Circle(80, 62, 6, C("#f4a81c"));
                    c.Circle(38, 92, 8, C("#6cbf5a")); c.Circle(50, 98, 7, C("#6cbf5a"));
                    c.Circle(52, 58, 3, C("#8a4a1f")); c.Circle(64, 80, 3, C("#8a4a1f")); c.Circle(44, 72, 3, C("#d9473f"));
                    break;
                case "penyet":
                    Plate(c);
                    c.Ellipse(86, 84, 20, 9, C("#d12c1f")); c.Circle(80, 82, 3, C("#ffd1cc", 0.7f));
                    c.Capsule(40, 74, 84, 52, 9, C("#e8dcc8")); c.Circle(86, 50, 7, C("#e8dcc8"));
                    c.Ellipse(48, 72, 30, 22, C("#b8651f")); c.Ellipse(44, 68, 22, 14, C("#d98a3a"));
                    c.Circle(26, 94, 7, C("#6cbf5a"));
                    break;
                case "soto":
                    Bowl(c, "#e9eef5");
                    c.Ellipse(64, 54, 44, 14, C("#f2c230"));
                    c.RoundRect(34, 46, 22, 12, 5, C("#ead9b0")); c.RoundRect(64, 50, 22, 12, 5, C("#ead9b0"));
                    c.Capsule(50, 54, 62, 50, 3, C("#5aa84a")); c.Capsule(78, 46, 90, 52, 3, C("#5aa84a"));
                    c.Circle(94, 44, 8, C("#a8d36a"));
                    break;
                case "gudeg":
                    Plate(c);
                    c.Ellipse(58, 76, 38, 22, C("#7a3f18")); c.Ellipse(54, 72, 28, 14, C("#9a5626"));
                    c.Ellipse(92, 70, 14, 18, C("#7a3f18")); c.Ellipse(90, 66, 8, 11, C("#c4803a"));
                    c.Ellipse(86, 92, 22, 9, C("#fffaf0"));
                    c.Circle(34, 94, 6, C("#d9473f"));
                    break;
                case "rawon":
                    Bowl(c, "#3a2a2a");
                    c.Ellipse(64, 54, 44, 14, C("#1d1414"));
                    c.RoundRect(34, 48, 20, 12, 5, C("#8a5230")); c.RoundRect(64, 52, 22, 12, 5, C("#8a5230"));
                    c.Capsule(44, 40, 44, 28, 2, C("#f4efe0")); c.Capsule(52, 40, 56, 26, 2, C("#f4efe0")); c.Capsule(80, 44, 86, 30, 2, C("#f4efe0"));
                    c.Capsule(56, 56, 70, 58, 3, C("#5aa84a"));
                    break;
                case "rendang":
                    Plate(c);
                    c.Ellipse(44, 76, 24, 20, C("#fffaf0"));
                    c.RoundRect(62, 56, 30, 22, 9, C("#5a2410")); c.RoundRect(52, 72, 30, 22, 9, C("#6b2a14")); c.RoundRect(80, 70, 28, 20, 9, C("#52200e"));
                    c.Circle(70, 62, 3, C("#a0603a")); c.Circle(62, 78, 3, C("#a0603a"));
                    c.Capsule(28, 94, 36, 88, 3, C("#6cbf5a"));
                    break;
                case "kolak":
                    Bowl(c, "#c97a3a");
                    c.Ellipse(64, 54, 44, 14, C("#b5651d"));
                    c.Circle(44, 52, 9, C("#f3dc8a")); c.Circle(66, 56, 9, C("#f3dc8a")); c.Circle(84, 48, 8, C("#f3dc8a"));
                    c.RoundRect(52, 42, 18, 14, 5, C("#e0792b")); c.RoundRect(34, 58, 16, 12, 5, C("#e0792b"));
                    break;
                case "cendol":
                    Glass(c);
                    c.RoundRect(38, 42, 52, 72, 9, C("#f4f1e8"));
                    c.RoundRect(38, 92, 52, 22, 9, C("#8a4a1f"));
                    c.Capsule(46, 70, 58, 62, 3, C("#5fbf4a")); c.Capsule(62, 76, 80, 68, 3, C("#5fbf4a")); c.Capsule(48, 86, 70, 84, 3, C("#5fbf4a"));
                    c.Capsule(54, 52, 70, 54, 3, C("#5fbf4a")); c.Capsule(72, 94, 84, 88, 3, C("#5fbf4a"));
                    c.Capsule(80, 8, 68, 66, 4, C("#e35d5b"));
                    break;
                case "esbuah":
                    Glass(c);
                    c.RoundRect(38, 40, 52, 74, 9, C("#f7a6bb"));
                    c.RoundRect(44, 48, 14, 14, 3, C("#e63946")); c.RoundRect(64, 60, 14, 14, 3, C("#ffffff")); c.RoundRect(48, 74, 14, 14, 3, C("#ffd166"));
                    c.RoundRect(68, 86, 14, 14, 3, C("#e63946")); c.RoundRect(46, 98, 14, 12, 3, C("#ffffff"));
                    c.Circle(78, 38, 9, C("#c1121f")); c.Capsule(78, 30, 86, 14, 2, C("#3a7d2c"));
                    break;
                case "opor":
                    Plate(c);
                    c.Ellipse(70, 80, 40, 16, C("#f0b52b"));
                    c.Poly(new[] { new Vector2(40, 54), new Vector2(60, 34), new Vector2(80, 54), new Vector2(60, 74) }, C("#6cae3e"));
                    c.Capsule(46, 54, 74, 54, 2, C("#3f7a22")); c.Capsule(60, 40, 60, 68, 2, C("#3f7a22"));
                    c.RoundRect(78, 60, 26, 18, 8, C("#d9902f"));
                    c.Capsule(94, 90, 104, 88, 3, C("#5aa84a"));
                    break;
                case "nastar":
                    c.Ellipse(64, 106, 42, 8, new Color(0, 0, 0, 0.14f));
                    c.Circle(64, 66, 40, C("#d9902f")); c.Circle(64, 62, 36, C("#efb94a"));
                    c.Circle(64, 60, 14, C("#c98a14")); c.Circle(64, 58, 10, C("#f2c230"));
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i * 45f * Mathf.Deg2Rad;
                        c.Capsule(64 + 22 * Mathf.Cos(a), 62 + 22 * Mathf.Sin(a), 64 + 32 * Mathf.Cos(a), 62 + 32 * Mathf.Sin(a), 2, C("#c98024", 0.7f));
                    }
                    break;
                case "lapis":
                    c.Ellipse(64, 108, 50, 8, new Color(0, 0, 0, 0.14f));
                    c.RoundRect(14, 34, 100, 70, 10, C("#6b3a1e"));
                    for (int i = 0; i < 6; i++) c.Rect(16, 38 + i * 11, 96, 6, i % 2 == 0 ? C("#e9c58a") : C("#7a4a2a"));
                    c.Poly(new[] { new Vector2(14, 34), new Vector2(34, 22), new Vector2(128, 22), new Vector2(114, 34) }, C("#f4d9a8"));
                    break;
                default:
                    c.Circle(64, 64, 40, C("#d9902f"));
                    break;
            }
            return c.ToSprite();
        }
    }
}
