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

        const float Ink = 3f;
        static Color InkC { get { return Characters.InkColor; } }

        static void Shade(Canvas2D c, Shape s, Color col, float dx = -10, float dy = -6)
        {
            float w = c.InkWidth;
            c.NoInk();
            c.Crescent(s, dx, dy, Hex.Dark(col, 0.18f));
            if (w > 0f) c.Ink(w, InkC);
        }

        /// <summary>Bentuk bergaris tepi dengan bayangan sabit.</summary>
        static void Solid(Canvas2D c, Shape s, Color col, float dx = -10, float dy = -6)
        {
            c.Ink(Ink, InkC);
            c.Draw(s, col);
            Shade(c, s, col, dx, dy);
        }

        static void Soft(Canvas2D c, float cx, float cy, float rx, float ry, Color col)
        {
            c.NoInk();
            c.Ellipse(cx, cy, rx, ry, col);
        }

        public static Sprite Draw(int stage, ScenePalette p, Season season)
        {
            var c = new Canvas2D(W, H);
            c.GradientV(0, 0, W, GroundY, C(p.SkyTop), C(p.SkyBottom));
            Sky(c, p);
            Backdrop(c, p);
            Ground(c, p);

            switch (stage)
            {
                case 1: Cart(c); break;
                case 2: Tent(c); break;
                case 3: Warung(c); break;
                case 4: Restaurant(c); break;
                default: Network(c); break;
            }
            c.NoInk();
            if (season == Season.Ramadan) RamadanDecor(c);
            if (season == Season.Lebaran) LebaranDecor(c);
            return c.ToSprite();
        }

        static void Sky(Canvas2D c, ScenePalette p)
        {
            c.NoInk();
            if (p.Mood == Mood.Night)
            {
                float[,] stars = { { 40, 30 }, { 110, 60 }, { 190, 24 }, { 250, 70 }, { 330, 36 }, { 380, 80 }, { 470, 28 }, { 510, 70 }, { 70, 100 }, { 420, 120 } };
                for (int i = 0; i < stars.GetLength(0); i++) c.Star(stars[i, 0], stars[i, 1], 5 + (i % 3), 2.2f, C("#fff6c8", 0.9f));
                c.Circle(468, 62, 34, C("#ffe9a0", 0.15f));
                c.Arc(468, 62, 20, 70, 290, 13, C("#ffe9a0"));
            }
            else if (p.Mood == Mood.Dusk)
            {
                c.Circle(420, 186, 60, C("#fff2b8", 0.2f));
                c.Circle(420, 186, 46, C("#fff2b8", 0.35f));
                c.Circle(420, 186, 30, C("#ffe27a"));
            }
            else
            {
                // matahari dengan sinar
                for (int i = 0; i < 12; i++)
                {
                    float a = i * 30f * Mathf.Deg2Rad;
                    c.Capsule(450 + 38 * Mathf.Cos(a), 56 + 38 * Mathf.Sin(a), 450 + 50 * Mathf.Cos(a), 56 + 50 * Mathf.Sin(a), 3.5f, C("#ffe27a", 0.7f));
                }
                c.Circle(450, 56, 34, C("#fff6c8", 0.5f));
                c.Ink(2.5f, Hex.C("#e8a040"));
                c.Circle(450, 56, 26, C("#ffe27a"));
                c.NoInk();
                c.Circle(442, 48, 8, C("#fff6c8", 0.8f));
                Cloud(c, 120, 52, 1f);
                Cloud(c, 330, 86, 0.75f);
                Cloud(c, 40, 110, 0.55f);
            }
        }

        static void Cloud(Canvas2D c, float x, float y, float k)
        {
            var cl = Sd.Union(Sd.Union(Sd.Circle(x - 24 * k, y + 4 * k, 15 * k), Sd.Circle(x, y - 6 * k, 21 * k)),
                Sd.Union(Sd.Circle(x + 26 * k, y + 2 * k, 16 * k), Sd.RoundRect(x - 38 * k, y, 80 * k, 18 * k, 9 * k)));
            c.Ink(2.5f, C("#e8c8a0"));
            c.Draw(cl, C("#ffffff"));
            c.NoInk();
            c.Inside(cl.Moved(0, 7 * k), cl, C("#fff3e4"));
            c.Inside(Sd.Rect(x - 50 * k, y + 8 * k, 100 * k, 20 * k), cl, C("#f6e4d2"));
        }

        /// <summary>Bukit, rumah-rumah kampung, dan pohon kelapa di kejauhan (tanpa garis tepi, warna pudar).</summary>
        static void Backdrop(Canvas2D c, ScenePalette p)
        {
            c.NoInk();
            Color hills = C(p.Hills), far = Color.Lerp(C(p.Hills), C(p.SkyBottom), 0.35f);
            c.Ellipse(90, GroundY + 10, 150, 60, new Color(hills.r, hills.g, hills.b, 0.8f));
            c.Ellipse(430, GroundY + 14, 170, 70, new Color(hills.r, hills.g, hills.b, 0.65f));

            // deretan rumah kampung
            Color house = Color.Lerp(hills, Color.white, 0.25f), roof = Hex.Dark(hills, 0.25f);
            float[] hx = { 18, 70, 400, 452, 500 };
            float[] hh = { 30, 38, 34, 42, 30 };
            for (int i = 0; i < hx.Length; i++)
            {
                float x = hx[i], top = GroundY - hh[i];
                c.Rect(x, top, 40, hh[i], house);
                c.Poly(new[] { new Vector2(x - 6, top + 2), new Vector2(x + 20, top - 18), new Vector2(x + 46, top + 2) }, roof);
                c.Rect(x + 8, top + 10, 9, 9, Hex.Dark(house, 0.18f));
                c.Rect(x + 24, top + 14, 8, hh[i] - 14, Hex.Dark(house, 0.25f));
            }
            // pohon kelapa
            Palm(c, 130, GroundY, 70, far);
            Palm(c, 380, GroundY, 84, far);
        }

        static void Palm(Canvas2D c, float x, float baseY, float h, Color col)
        {
            Color trunk = Hex.Dark(col, 0.15f), leaf = Hex.Dark(col, 0.05f);
            for (int i = 0; i < 6; i++)
            {
                float t0 = i / 6f, t1 = (i + 1) / 6f;
                c.Capsule(x + 8 * t0 * t0, baseY - h * t0, x + 8 * t1 * t1, baseY - h * t1, 4.5f - 1.2f * t0, trunk);
            }
            float tx = x + 8, ty = baseY - h;
            float[] ang = { 200, 235, 280, 320, 350, 160 };
            foreach (float a in ang)
            {
                float r = a * Mathf.Deg2Rad;
                float ex = tx + 34 * Mathf.Cos(r), ey = ty + 22 * Mathf.Sin(r) + 12;
                c.Capsule(tx, ty, (tx + ex) / 2f, (ty + ey) / 2f - 6, 5, leaf);
                c.Capsule((tx + ex) / 2f, (ty + ey) / 2f - 6, ex, ey, 3.5f, leaf);
            }
            c.Circle(tx - 2, ty + 4, 4, trunk); c.Circle(tx + 5, ty + 5, 4, trunk);
        }

        static void Ground(Canvas2D c, ScenePalette p)
        {
            c.NoInk();
            Color g = C(p.Ground);
            c.Rect(0, GroundY, W, H - GroundY, g);
            c.Rect(0, GroundY, W, 5, Hex.Light(g, 0.3f));
            // trotoar berubin
            c.Rect(0, GroundY + 40, W, 4, Hex.Dark(g, 0.12f));
            for (int i = 0; i < 12; i++) c.Rect(20 + i * 48, GroundY + 5, 2.5f, 35, Hex.Dark(g, 0.08f));
            c.Speckle(Sd.Rect(0, GroundY + 46, W, H - GroundY - 46), 7, 40, 1f, 2.4f, Hex.Dark(g, 0.15f));
            c.Speckle(Sd.Rect(0, GroundY + 46, W, H - GroundY - 46), 8, 25, 1f, 2f, Hex.Light(g, 0.25f));
            // rumput kecil
            float[] gx = { 30, 150, 400, 505 };
            foreach (float x in gx)
            {
                Color grass = Hex.C("#7fae4a");
                c.Capsule(x, GroundY + 2, x - 6, GroundY - 10, 2, grass);
                c.Capsule(x + 4, GroundY + 2, x + 4, GroundY - 13, 2, grass);
                c.Capsule(x + 8, GroundY + 2, x + 14, GroundY - 9, 2, grass);
            }
        }

        static void Wheel(Canvas2D c, float x, float y, float r)
        {
            c.Ink(Ink, InkC);
            c.Circle(x, y, r, C("#4a2f1c"));
            c.NoInk();
            c.Ring(x, y, r - 7, 3, C("#8a6a4a"));
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f * Mathf.Deg2Rad;
                c.Capsule(x, y, x + (r - 7) * Mathf.Cos(a), y + (r - 7) * Mathf.Sin(a), 2, C("#a8845a"));
            }
            c.Ink(2f, InkC);
            c.Circle(x, y, r * 0.22f, C("#e8dcc8"));
            c.NoInk();
            c.Arc(x, y, r - 2, 200, 250, 2, new Color(1, 1, 1, 0.3f));
            c.Ink(Ink, InkC);
        }

        static void Awning(Canvas2D c, float x0, float x1, float yTop, float yBot, int stripes, string a, string b)
        {
            float w = (x1 - x0) / stripes;
            // garis tepi seluruh tenda dulu (satu siluet), lalu isi tanpa tepi supaya tidak ada garis di antara strip
            var all = Sd.Poly(new[] { new Vector2(x0 + 14, yTop), new Vector2(x1 - 14, yTop), new Vector2(x1, yBot), new Vector2(x0, yBot) });
            for (int i = 0; i < stripes; i++) all = Sd.Union(all, Sd.Circle(x0 + (i + 0.5f) * w, yBot, w / 2f));
            c.Ink(Ink, InkC);
            c.Draw(all, C(a));
            c.NoInk();
            for (int i = 0; i < stripes; i++)
            {
                float l = x0 + i * w, r = l + w;
                float lt = Mathf.Lerp(x0 + 14, x1 - 14, i / (float)stripes), rt = Mathf.Lerp(x0 + 14, x1 - 14, (i + 1) / (float)stripes);
                Color col = C(i % 2 == 0 ? a : b);
                var strip = Sd.Union(Sd.Poly(new[] { new Vector2(lt, yTop), new Vector2(rt, yTop), new Vector2(r, yBot), new Vector2(l, yBot) }),
                    Sd.Circle((l + r) / 2f, yBot, w / 2f));
                c.Inside(strip, all, col);
                // bayangan di bawah tiap lengkungan dan lipatan
                c.Inside(Sd.Intersect(Sd.Circle((l + r) / 2f, yBot, w / 2f), Sd.Rect(l, yBot + w * 0.18f, w, w)), all, Hex.Dark(col, 0.15f));
            }
            c.Inside(Sd.Rect(x0, yTop, x1 - x0, (yBot - yTop) * 0.22f), all, new Color(1, 1, 1, 0.22f));
            c.Ink(Ink, InkC);
        }

        static void Steam(Canvas2D c, float x, float y)
        {
            c.NoInk();
            c.Arc(x, y - 10, 8, 90, 270, 4, new Color(1, 1, 1, 0.7f));
            c.Arc(x + 6, y - 26, 8, 270, 450, 4, new Color(1, 1, 1, 0.55f));
            c.Arc(x - 4, y - 40, 6, 90, 270, 3, new Color(1, 1, 1, 0.4f));
        }

        static void Lamp(Canvas2D c, float x, float y)
        {
            c.NoInk();
            c.Circle(x, y, 18, C("#ffe27a", 0.22f));
            c.Ink(2f, InkC);
            c.Capsule(x, y - 18, x, y - 7, 1.2f, C("#5a3a22"));
            c.Circle(x, y, 8, C("#ffe27a"));
            c.NoInk();
            c.Circle(x - 2.5f, y - 2.5f, 2.5f, C("#fffbe0"));
            c.Ink(Ink, InkC);
        }

        /// <summary>
        /// Badan gerobak gorengan: papan kayu, laci, dan papan nama. Dipakai juga oleh UiSprites.Counter (digeser ox, oy)
        /// supaya gerobak yang menutupi abang sama persis dengan gerobak di gambar warung.
        /// Ukuran: 196x74 mulai dari (172 + ox, 146 + oy).
        /// </summary>
        public static void CartBody(Canvas2D c, float ox, float oy)
        {
            Color wood = C("#c97a35"), woodTop = C("#e8a95e");
            var body = Sd.RoundRect(180 + ox, 156 + oy, 180, 64, 10);
            c.Ink(Ink, InkC);
            c.Draw(body, wood);
            c.NoInk();
            for (int i = 1; i < 4; i++) c.Inside(Sd.Rect(180 + ox, 156 + oy + i * 16 - 1.5f, 180, 2.5f), body, Hex.Dark(wood, 0.2f));
            c.Speckle(body, 3, 18, 0.8f, 1.6f, Hex.Dark(wood, 0.15f));
            c.Crescent(body, -12, -4, Hex.Dark(wood, 0.15f));
            // papan nama di depan
            c.Ink(2.5f, InkC);
            c.RoundRect(226 + ox, 168 + oy, 88, 36, 8, C("#fff4e0"));
            c.NoInk();
            c.RoundRect(232 + ox, 174 + oy, 76, 24, 5, C("#d9473f"));
            c.Circle(246 + ox, 186 + oy, 7, C("#f0b64a")); c.Circle(258 + ox, 188 + oy, 6, C("#e0a03a"));
            c.Capsule(270 + ox, 182 + oy, 300 + ox, 182 + oy, 2.5f, C("#fff4e0"));
            c.Capsule(270 + ox, 191 + oy, 292 + ox, 191 + oy, 2.5f, C("#fff4e0", 0.8f));
            // paku sudut
            float[,] n = { { 190, 166 }, { 350, 166 }, { 190, 210 }, { 350, 210 } };
            for (int i = 0; i < 4; i++) c.Circle(n[i, 0] + ox, n[i, 1] + oy, 2.5f, C("#7a4420"));
            // meja atas
            c.Ink(Ink, InkC);
            var top = Sd.RoundRect(172 + ox, 146 + oy, 196, 16, 7);
            c.Draw(top, woodTop);
            c.NoInk();
            c.Inside(Sd.Rect(172 + ox, 146 + oy, 196, 4), top, Hex.Light(woodTop, 0.35f));
            c.Inside(Sd.Rect(172 + ox, 157 + oy, 196, 6), top, Hex.Dark(woodTop, 0.15f));
        }

        /// <summary>Jenis gorengan kecil untuk isi etalase.</summary>
        enum Gor { TahuIsi, Tempe, Pisang, Bakwan, Cireng, Risol }

        /// <summary>Satu gorengan kecil (sekitar 2r lebar) untuk tumpukan di etalase dan peniris.</summary>
        static void Mini(Canvas2D c, Gor kind, float x, float y, float r, int seed)
        {
            c.Ink(1.6f, InkC);
            switch (kind)
            {
                case Gor.TahuIsi:
                    {
                        var t = Sd.Union(Sd.Circle(x, y + r * 0.1f, r * 0.85f), Sd.Poly(new[] { new Vector2(x - r, y + r * 0.6f), new Vector2(x + r, y + r * 0.6f), new Vector2(x, y - r) }));
                        c.Draw(t, C("#d9963a"));
                        c.NoInk();
                        c.Crescent(t, -2, -2, C("#b4732a"));
                        c.Capsule(x - r * 0.3f, y - r * 0.2f, x - r * 0.55f, y - r * 0.9f, 1.1f, C("#f6efc8")); // tauge mencuat
                        c.Capsule(x + r * 0.2f, y - r * 0.3f, x + r * 0.5f, y - r * 0.95f, 1.1f, C("#f6efc8"));
                        break;
                    }
                case Gor.Tempe:
                    {
                        var t = Sd.RoundRect(x - r * 1.2f, y - r * 0.55f, r * 2.4f, r * 1.1f, r * 0.45f);
                        c.Draw(t, C("#e2b458"));
                        c.NoInk();
                        c.Crescent(t, -2, -2, C("#c08a3a"));
                        c.Capsule(x - r * 0.7f, y - r * 0.1f, x - r * 0.2f, y - r * 0.25f, 1.1f, C("#4f9a3a"));
                        c.Capsule(x + r * 0.2f, y + r * 0.2f, x + r * 0.7f, y, 1.1f, C("#4f9a3a"));
                        break;
                    }
                case Gor.Pisang:
                    {
                        var t = Sd.Capsule(x - r, y + r * 0.25f, x + r, y - r * 0.25f, r * 0.48f);
                        c.Draw(t, C("#eeae45"));
                        c.NoInk();
                        c.Crescent(t, -1.5f, -2, C("#c8862c"));
                        c.Speckle(t, seed, 3, 0.6f, 1f, C("#fff0c0"));
                        break;
                    }
                case Gor.Bakwan:
                    {
                        var t = Sd.Union(Sd.Circle(x, y, r * 0.85f), Sd.Union(Sd.Circle(x - r * 0.6f, y + r * 0.1f, r * 0.45f), Sd.Circle(x + r * 0.55f, y - r * 0.2f, r * 0.45f)));
                        c.Draw(t, C("#d9902f"));
                        c.NoInk();
                        c.Crescent(t, -2, -2, C("#b06e20"));
                        c.Circle(x - r * 0.2f, y - r * 0.2f, 1.2f, C("#e8742a"));
                        c.Circle(x + r * 0.3f, y + r * 0.2f, 1.2f, C("#5aa84a"));
                        break;
                    }
                case Gor.Cireng:
                    {
                        var t = Sd.Ellipse(x, y, r * 1.05f, r * 0.7f);
                        c.Draw(t, C("#f1e4c4"));
                        c.NoInk();
                        c.Crescent(t, -2, -2, C("#d8c49a"));
                        c.Speckle(t, seed, 3, 0.6f, 1f, C("#c9b080"));
                        break;
                    }
                default:
                    {
                        var t = Sd.Capsule(x - r * 0.9f, y, x + r * 0.9f, y, r * 0.55f);
                        c.Draw(t, C("#c98a3a"));
                        c.NoInk();
                        c.Speckle(t, seed, 6, 0.6f, 1f, C("#8a5420"));
                        break;
                    }
            }
            c.Ink(Ink, InkC);
        }

        /// <summary>Etalase kaca khas gerobak gorengan: rangka kayu, dua rak penuh gorengan matang. (x, y) = kiri atas.</summary>
        static void Etalase(Canvas2D c, float x, float y, float w, float h)
        {
            Color frame = C("#a85f2a");
            c.Ink(Ink, InkC);
            var box = Sd.RoundRect(x, y, w, h, 4);
            c.Draw(box, C("#e6f4f6"));
            c.NoInk();
            c.Inside(Sd.Rect(x, y, w, h), box, C("#d6edf1"));
            // isi: dua rak, masing-masing tiga tumpukan gorengan matang (tiga di bawah, dua di atas)
            float shelf = y + h * 0.5f;
            Gor[] kinds = { Gor.Pisang, Gor.Cireng, Gor.Risol, Gor.Bakwan, Gor.Tempe, Gor.TahuIsi };
            float gw = (w - 8) / 3f, r = Mathf.Min(gw / 5.2f, h / 9f);
            for (int k = 0; k < 6; k++)
            {
                float gx = x + 4 + (k % 3 + 0.5f) * gw;
                float gy = (k < 3 ? shelf : y + h - 3) - r - 1;
                Gor g = kinds[k];
                for (int i = 0; i < 3; i++) Mini(c, g, gx + (i - 1) * r * 1.6f, gy, r, 200 + k * 10 + i);
                for (int i = 0; i < 2; i++) Mini(c, g, gx + (i - 0.5f) * r * 1.6f, gy - r * 1.1f, r, 205 + k * 10 + i);
            }
            // rak kaca dan rangka kayu
            c.Ink(1.6f, InkC);
            c.Rect(x + 2, shelf, w - 4, 3, C("#bcdde4"));
            c.Ink(Ink, InkC);
            c.Rect(x - 2, y - 4, w + 4, 7, frame);                     // tutup atas
            c.Rect(x - 2, y + h - 3, w + 4, 6, frame);                 // alas
            c.Rect(x - 2, y - 2, 5, h + 2, frame); c.Rect(x + w - 3, y - 2, 5, h + 2, frame);
            c.NoInk();
            c.Rect(x, y - 3, w, 2, Hex.Light(frame, 0.35f));
            // pintu geser kaca dan kilau
            c.Capsule(x + w * 0.5f, y + 4, x + w * 0.5f, y + h - 4, 0.8f, C("#9cc9d3"));
            c.Capsule(x + 7, y + h - 6, x + 15, y + 5, 2, new Color(1, 1, 1, 0.75f));
            c.Capsule(x + 14, y + h - 6, x + 20, y + 12, 1.2f, new Color(1, 1, 1, 0.55f));
            c.Capsule(x + w * 0.5f + 6, y + h - 6, x + w * 0.5f + 13, y + 5, 1.6f, new Color(1, 1, 1, 0.5f));
            c.Ink(Ink, InkC);
        }

        /// <summary>Tabung gas elpiji 3 kg hijau ("tabung melon") dengan regulator dan selang ke kompor.</summary>
        static void GasTank(Canvas2D c, float x, float baseY)
        {
            c.NoInk();
            c.Ellipse(x, baseY + 2, 22, 4, new Color(0, 0, 0, 0.2f));
            c.Ink(Ink, InkC);
            // selang karet dari regulator ke bawah wajan
            c.Capsule(x - 2, baseY - 64, x - 16, baseY - 72, 2.2f, C("#4a4a52"));
            c.Capsule(x - 16, baseY - 72, 358, 186, 2.2f, C("#4a4a52"));
            c.RoundRect(x - 16, baseY - 10, 32, 10, 4, C("#4f9a3a"));  // cincin kaki
            var body = Sd.Ellipse(x, baseY - 30, 22, 22);
            c.Draw(body, C("#6cbf4a"));
            c.NoInk();
            c.Crescent(body, -7, -5, C("#4f9a3a"));
            c.Arc(x - 4, baseY - 34, 13, 200, 250, 3, C("#c6efa8", 0.85f));
            c.Ring(x + 2, baseY - 26, 7, 1.6f, C("#4f9a3a"));          // cap timbul di badan
            // cincin pelindung atas dengan lubang pegangan
            c.Ink(2.2f, InkC);
            var collar = Sd.RoundRect(x - 13, baseY - 62, 26, 14, 5);
            c.Draw(collar, C("#6cbf4a"));
            c.NoInk();
            c.RoundRect(x - 8, baseY - 59, 6, 6, 2, InkC); c.RoundRect(x + 2, baseY - 59, 6, 6, 2, InkC);
            c.Ink(2f, InkC);
            c.RoundRect(x - 6, baseY - 70, 12, 9, 2, C("#c9ccd2"));      // regulator
            c.Circle(x, baseY - 66, 2.5f, C("#e0473f"));
            c.Ink(Ink, InkC);
        }

        static void Cart(Canvas2D c)
        {
            Soft(c, 270, GroundY + 6, 124, 10, new Color(0, 0, 0, 0.18f));
            Wheel(c, 220, 224, 24); Wheel(c, 330, 224, 24);
            GasTank(c, 384, GroundY);
            CartBody(c, 0, 0);
            // tiang dan atap
            c.Ink(Ink, InkC);
            c.Capsule(190, 80, 190, 148, 3, C("#8a5a2a")); c.Capsule(350, 80, 350, 148, 3, C("#8a5a2a"));
            Awning(c, 170, 370, 50, 84, 6, "#d9473f", "#fff4e0");
            c.Ink(Ink, InkC);
            c.RoundRect(176, 42, 188, 10, 5, C("#b5532f"));
            // kantong plastik tergantung di tiang kiri
            c.Capsule(190, 92, 180, 96, 1.2f, C("#5a3a22"));
            c.Ink(2f, InkC);
            c.Poly(new[] { new Vector2(170, 100), new Vector2(186, 100), new Vector2(188, 122), new Vector2(168, 122) }, C("#ff8fb1"));
            c.Poly(new[] { new Vector2(174, 98), new Vector2(188, 98), new Vector2(190, 116), new Vector2(176, 118) }, C("#2b2b2b"));
            c.Ring(178, 98, 4, 1.8f, C("#ff8fb1"));
            c.Ink(Ink, InkC);
            // etalase kaca penuh gorengan di sisi kiri meja
            Etalase(c, 178, 90, 84, 56);
            // cabai rawit dan kertas pembungkus di atas etalase
            c.Ink(1.6f, InkC);
            c.RoundRect(186, 76, 26, 10, 3, C("#f4ecd8"));
            c.RoundRect(188, 72, 24, 6, 2, C("#e9dcc0"));
            c.Ellipse(238, 82, 15, 5, C("#ffffff"));
            c.NoInk();
            for (int i = 0; i < 7; i++)
                c.Capsule(227 + i * 3.5f, 80 - (i % 2) * 2, 230 + i * 3.5f, 75 - (i % 2) * 2, 1.5f, C(i % 3 == 0 ? "#d9302a" : "#3f9a3a"));
            // peniris kawat berisi gorengan yang baru diangkat (kanan wajan)
            c.Ink(2f, InkC);
            c.Capsule(346, 132, 368, 132, 1.5f, C("#9aa0a8"));
            c.Capsule(346, 146, 346, 132, 1.5f, C("#9aa0a8")); c.Capsule(368, 146, 368, 132, 1.5f, C("#9aa0a8"));
            Mini(c, Gor.TahuIsi, 352, 140, 6, 140); Mini(c, Gor.Pisang, 362, 141, 6, 141);
            Lamp(c, 300, 102);
        }

        static void Stool(Canvas2D c, float x, float y)
        {
            c.Ink(2.5f, InkC);
            c.Rect(x + 6, y + 10, 4, 18, C("#2c5d75")); c.Rect(x + 18, y + 10, 4, 18, C("#2c5d75"));
            var seat = Sd.RoundRect(x, y, 28, 12, 5);
            c.Draw(seat, C("#3a7d9c"));
            c.NoInk(); c.Rect(x + 4, y + 2, 20, 2.5f, C("#6fb0cc"));
        }

        static void Tent(Canvas2D c)
        {
            Soft(c, 270, GroundY + 6, 154, 10, new Color(0, 0, 0, 0.18f));
            c.Ink(Ink, InkC);
            c.Capsule(160, 120, 160, 232, 4, C("#6b4a2a")); c.Capsule(380, 120, 380, 232, 4, C("#6b4a2a"));
            // atap tenda bergaris
            int n = 8;
            var roof = Sd.Poly(new[] { new Vector2(250, 58), new Vector2(290, 58), new Vector2(410, 126), new Vector2(130, 126) });
            for (int i = 0; i < n; i++)
            {
                float l = Mathf.Lerp(130f, 410f, i / (float)n), r = Mathf.Lerp(130f, 410f, (i + 1) / (float)n);
                roof = Sd.Union(roof, Sd.Circle((l + r) / 2f, 126, (r - l) / 2f));
            }
            c.Draw(roof, C("#fff4e0"));
            c.NoInk();
            for (int i = 0; i < n; i++)
            {
                float l = Mathf.Lerp(130f, 410f, i / (float)n), r = Mathf.Lerp(130f, 410f, (i + 1) / (float)n);
                float lt = Mathf.Lerp(250f, 290f, i / (float)n), rt = Mathf.Lerp(250f, 290f, (i + 1) / (float)n);
                Color col = C(i % 2 == 0 ? "#e45858" : "#fff4e0");
                var strip = Sd.Union(Sd.Poly(new[] { new Vector2(lt, 58), new Vector2(rt, 58), new Vector2(r, 126), new Vector2(l, 126) }), Sd.Circle((l + r) / 2f, 126, (r - l) / 2f));
                c.Inside(strip, roof, col);
                c.Inside(Sd.Rect(l, 130, r - l, 20), Sd.Intersect(strip, roof), Hex.Dark(col, 0.15f));
            }
            c.Ink(2.5f, InkC);
            c.Circle(270, 56, 8, C("#e8c050"));
            // meja dan kursi
            c.Ink(Ink, InkC);
            c.Rect(190, 186, 8, 48, C("#8a5a2a")); c.Rect(342, 186, 8, 48, C("#8a5a2a"));
            var table = Sd.RoundRect(178, 172, 184, 16, 6);
            c.Draw(table, C("#e8a95e"));
            c.NoInk(); c.Inside(Sd.Rect(178, 172, 184, 4), table, C("#f6c98a"));
            // taplak kotak-kotak
            for (int i = 0; i < 12; i++) c.Inside(Sd.Rect(182 + i * 15, 176, 7, 10), table, C("#d9473f", 0.35f));
            c.Ink(2.5f, InkC);
            c.Ellipse(222, 168, 22, 6, C("#ffffff")); c.Circle(214, 160, 8, C("#e9b95a")); c.Circle(230, 161, 7, C("#d9902f"));
            c.RoundRect(296, 148, 24, 24, 6, C("#e9f5f8")); c.NoInk(); c.RoundRect(299, 156, 18, 13, 4, C("#c4721c"));
            Stool(c, 150, 208); Stool(c, 366, 208);
            Lamp(c, 270, 150);
        }

        static void Window(Canvas2D c, float x, float y, float w, float h)
        {
            c.Ink(Ink, InkC);
            var win = Sd.RoundRect(x, y, w, h, 6);
            c.Draw(win, C("#ffe9a0"));
            c.NoInk();
            c.Inside(Sd.Rect(x, y, w, h * 0.5f), win, C("#ffd56a"));
            c.Inside(Sd.Poly(new[] { new Vector2(x + 6, y + h), new Vector2(x + w * 0.4f, y), new Vector2(x + w * 0.6f, y), new Vector2(x + 16, y + h) }), win, new Color(1, 1, 1, 0.45f));
            c.Ink(2f, InkC);
            c.Capsule(x + w / 2f, y, x + w / 2f, y + h, 2, C("#7a4a2a")); c.Capsule(x, y + h / 2f, x + w, y + h / 2f, 2, C("#7a4a2a"));
            c.Ink(Ink, InkC);
        }

        static void Plant(Canvas2D c, float x, float y)
        {
            c.Ink(Ink, InkC);
            var leaves = Sd.Union(Sd.Circle(x + 12, y - 10, 14), Sd.Union(Sd.Circle(x + 2, y - 4, 9), Sd.Circle(x + 22, y - 2, 9)));
            c.Draw(leaves, C("#5aa84a"));
            Shade(c, leaves, C("#5aa84a"), -6, -6);
            c.NoInk(); c.Circle(x + 8, y - 16, 4, C("#8fd06a"));
            c.Ink(Ink, InkC);
            var pot = Sd.Poly(new[] { new Vector2(x, y), new Vector2(x + 24, y), new Vector2(x + 20, y + 30), new Vector2(x + 4, y + 30) });
            c.Draw(pot, C("#c96a2a"));
            Shade(c, pot, C("#c96a2a"), -6, 0);
            c.NoInk(); c.Rect(x - 1, y, 26, 5, C("#e08a4a"));
        }

        static void Warung(Canvas2D c)
        {
            Soft(c, 270, GroundY + 6, 174, 10, new Color(0, 0, 0, 0.18f));
            var wall = Sd.RoundRect(120, 112, 300, 124, 6);
            Solid(c, wall, C("#f2d9a8"), -14, 0);
            c.NoInk();
            // pola bata di bagian bawah dinding
            for (int r = 0; r < 3; r++)
                for (int i = 0; i < 15; i++)
                    c.Inside(Sd.RoundRect(122 + i * 20 + (r % 2) * 10, 200 + r * 12, 17, 9, 2), wall, C("#e2c08a"));
            // atap genteng
            c.Ink(Ink, InkC);
            var roof = Sd.Poly(new[] { new Vector2(104, 116), new Vector2(150, 74), new Vector2(390, 74), new Vector2(436, 116) });
            c.Draw(roof, C("#c4603a"));
            c.NoInk();
            for (int r = 0; r < 3; r++) c.Inside(Sd.Rect(100, 86 + r * 12, 340, 2.5f), roof, C("#8a3a1f", 0.7f));
            for (int i = 0; i < 12; i++) c.Inside(Sd.Capsule(140 + i * 24, 76, 130 + i * 24 - 6, 116, 1.2f), roof, C("#8a3a1f", 0.45f));
            c.Inside(Sd.Rect(100, 74, 340, 5), roof, C("#e08a5a"));
            // papan nama
            c.Ink(Ink, InkC);
            c.RoundRect(190, 88, 160, 24, 7, C("#2c6fb0"));
            c.NoInk();
            c.Circle(212, 100, 6, C("#f0b64a"));
            c.Capsule(226, 100, 330, 100, 3, C("#fff4e0", 0.9f));
            // pintu
            var door = Sd.RoundRect(238, 150, 64, 86, 6);
            Solid(c, door, C("#8a5432"), -8, 0);
            c.NoInk();
            c.RoundRect(246, 158, 48, 30, 4, C("#a86a42")); c.RoundRect(246, 196, 48, 32, 4, C("#a86a42"));
            c.Ink(2f, InkC); c.Circle(290, 196, 3.5f, C("#e8c050"));
            Window(c, 142, 136, 80, 56);
            Window(c, 322, 136, 80, 56);
            Awning(c, 132, 232, 124, 140, 4, "#d9473f", "#fff4e0");
            Plant(c, 104, 206); Plant(c, 412, 206);
        }

        static void Restaurant(Canvas2D c)
        {
            Soft(c, 270, GroundY + 6, 204, 10, new Color(0, 0, 0, 0.18f));
            var wall = Sd.RoundRect(100, 66, 340, 170, 8);
            Solid(c, wall, C("#f0e0c0"), -16, 0);
            c.NoInk();
            c.Inside(Sd.Rect(100, 66, 340, 10), wall, C("#c9a86a"));
            for (int i = 0; i < 8; i++) c.Inside(Sd.Rect(104 + i * 42, 76, 2, 70), wall, C("#e4d0aa"));
            c.Ink(Ink, InkC);
            c.RoundRect(160, 42, 220, 36, 10, C("#d9473f"));
            c.NoInk();
            c.RoundRect(164, 46, 212, 6, 3, C("#ef7a6a"));
            c.Ink(2f, InkC); c.Star(188, 61, 9, 4, C("#ffe27a"));
            c.NoInk(); c.Capsule(206, 61, 360, 61, 4, C("#fff4e0", 0.95f));
            for (int i = 0; i < 3; i++) Window(c, 128 + i * 100, 92, 72, 46);
            // etalase depan dengan gorengan
            Window(c, 120, 168, 130, 68);
            c.Ink(2f, InkC);
            c.Circle(150, 214, 11, C("#e9b95a")); c.Circle(186, 218, 10, C("#d9902f")); c.Circle(218, 212, 11, C("#e9b95a"));
            var door = Sd.RoundRect(262, 160, 64, 76, 6);
            Solid(c, door, C("#7a4a2a"), -8, 0);
            c.Ink(2f, InkC);
            c.RoundRect(270, 168, 20, 40, 4, C("#bfe3ec")); c.RoundRect(298, 168, 20, 40, 4, C("#bfe3ec"));
            c.NoInk(); c.Capsule(274, 174, 278, 186, 2, new Color(1, 1, 1, 0.7f)); c.Capsule(302, 174, 306, 186, 2, new Color(1, 1, 1, 0.7f));
            Window(c, 344, 168, 76, 68);
            Awning(c, 108, 430, 146, 162, 10, "#2c6fb0", "#fff4e0");
            Plant(c, 76, 206); Plant(c, 440, 206);
        }

        static void Network(Canvas2D c)
        {
            Soft(c, 270, GroundY + 6, 234, 10, new Color(0, 0, 0, 0.18f));
            // gedung latar
            Solid(c, Sd.RoundRect(40, 120, 70, 116, 4), C("#c4b598"), -10, 0);
            Solid(c, Sd.RoundRect(430, 110, 76, 126, 4), C("#c4b598"), -10, 0);
            c.Ink(1.5f, InkC);
            for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++)
                {
                    c.Rect(52 + j * 20, 134 + i * 30, 12, 16, C("#ffe9a0"));
                    c.Rect(442 + j * 22, 124 + i * 30, 12, 16, C("#ffe9a0"));
                }
            // tiga cabang
            Branch(c, 150, 130, 100, "#e45858");
            Branch(c, 320, 130, 100, "#3a7d9c");
            Branch(c, 230, 78, 100, "#d9473f");
            // pin lokasi
            Pin(c, 200, 52); Pin(c, 270, 24); Pin(c, 370, 60);
            // jalan
            c.NoInk();
            c.Rect(0, GroundY + 14, W, 26, C("#5a5a62"));
            c.Rect(0, GroundY + 14, W, 3, C("#3e3e44"));
            for (int i = 0; i < 9; i++) c.Rect(10 + i * 62, GroundY + 25, 32, 4, C("#f4efe0"));
            // bajaj kuning
            c.Ink(Ink, InkC);
            c.Circle(74, GroundY + 30, 6, C("#2b2b2b")); c.Circle(106, GroundY + 30, 6, C("#2b2b2b"));
            var car = Sd.Union(Sd.RoundRect(60, GroundY + 4, 54, 24, 8), Sd.RoundRect(104, GroundY + 12, 24, 16, 5));
            c.Draw(car, C("#f2b134"));
            Shade(c, car, C("#f2b134"), 0, -5);
            c.Ink(2f, InkC); c.RoundRect(66, GroundY + 8, 18, 10, 3, C("#bfe3ec"));
        }

        static void Branch(Canvas2D c, float x, float y, float w, string roof)
        {
            var wall = Sd.RoundRect(x, y, w, 236 - y, 5);
            Solid(c, wall, C("#f2dfb8"), -10, 0);
            c.Ink(Ink, InkC);
            var r = Sd.Poly(new[] { new Vector2(x - 8, y + 6), new Vector2(x + 10, y - 20), new Vector2(x + w - 10, y - 20), new Vector2(x + w + 8, y + 6) });
            c.Draw(r, C(roof));
            c.NoInk();
            c.Inside(Sd.Rect(x - 10, y - 20, w + 20, 5), r, Hex.Light(C(roof), 0.3f));
            c.Inside(Sd.Rect(x - 10, y - 2, w + 20, 8), r, Hex.Dark(C(roof), 0.2f));
            Window(c, x + 10, y + 16, w - 20, 22);
            c.Ink(Ink, InkC);
            c.RoundRect(x + w / 2f - 16, 236 - 50, 32, 50, 4, C("#8a5432"));
            c.Ink(2f, InkC);
            c.Circle(x + 22, 236 - 32, 9, C("#ffe9a0")); c.Circle(x + w - 22, 236 - 32, 9, C("#ffe9a0"));
        }

        static void Pin(Canvas2D c, float x, float y)
        {
            c.Ink(Ink, InkC);
            var pin = Sd.Union(Sd.Poly(new[] { new Vector2(x - 11, y + 2), new Vector2(x + 11, y + 2), new Vector2(x, y + 28) }), Sd.Circle(x, y - 2, 13));
            c.Draw(pin, C("#e0473f"));
            Shade(c, pin, C("#e0473f"), -5, 0);
            c.Ink(2f, InkC);
            c.Circle(x, y - 2, 5, Color.white);
        }

        // ---------- dekorasi event ----------

        static void Lantern(Canvas2D c, float x, float y, string body)
        {
            c.NoInk();
            c.Capsule(x, 0, x, y, 1.5f, C("#5a3a22"));
            c.Circle(x, y + 18, 26, C("#ffd27a", 0.28f));
            c.Ink(2.5f, InkC);
            c.RoundRect(x - 11, y + 2, 22, 36, 9, C(body));
            c.NoInk();
            c.Capsule(x - 3, y + 8, x - 3, y + 32, 2, C("#ffe9a0", 0.7f)); c.Capsule(x + 4, y + 8, x + 4, y + 32, 2, C("#ffe9a0", 0.5f));
            c.Ink(2f, InkC);
            c.Rect(x - 9, y, 18, 5, C("#e8c050")); c.Rect(x - 9, y + 36, 18, 5, C("#e8c050"));
            c.NoInk();
            c.Capsule(x, y + 43, x, y + 52, 1.5f, C("#e8c050"));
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
                c.Ink(2.5f, InkC);
                c.Poly(new[] { new Vector2(x - 14, 78), new Vector2(x, 60), new Vector2(x + 14, 78), new Vector2(x, 96) }, C("#6cae3e"));
                c.NoInk();
                c.Capsule(x - 8, 78, x + 8, 78, 1.5f, C("#3f7a22")); c.Capsule(x, 66, x, 90, 1.5f, C("#3f7a22"));
                c.Capsule(x, 96, x, 110, 1.5f, C("#e45858"));
            }
        }
    }
}
