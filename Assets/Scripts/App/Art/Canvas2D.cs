using System;
using UnityEngine;

namespace DariNol.App.Art
{
    /// <summary>
    /// Kanvas piksel kecil untuk menggambar bentuk vektor dengan anti-alias, dipakai untuk membuat seluruh
    /// gambar game (karakter, makanan, warung, ikon) dari kode. Koordinat: titik asal di kiri ATAS, sumbu y ke bawah.
    /// </summary>
    public sealed class Canvas2D
    {
        public readonly int W, H;
        readonly float[] px; // RGBA, alpha lurus (bukan premultiplied), 4 float per piksel

        public Canvas2D(int w, int h)
        {
            W = w; H = h;
            px = new float[w * h * 4];
        }

        static float Cov(float signedDistance)
        {
            return Mathf.Clamp01(0.5f - signedDistance);
        }

        void Blend(int x, int y, Color c, float cov)
        {
            if (cov <= 0f) return;
            int i = (y * W + x) * 4;
            float sa = c.a * cov;
            float da = px[i + 3];
            float oa = sa + da * (1f - sa);
            if (oa <= 0f) return;
            float k = da * (1f - sa);
            px[i] = (c.r * sa + px[i] * k) / oa;
            px[i + 1] = (c.g * sa + px[i + 1] * k) / oa;
            px[i + 2] = (c.b * sa + px[i + 2] * k) / oa;
            px[i + 3] = oa;
        }

        // ---------- tinta (garis tepi kartun) ----------

        float inkW;
        Color inkColor;

        /// <summary>
        /// Mulai sekarang setiap bentuk diberi garis tepi gelap selebar w di luarnya (gaya kartun).
        /// Panggil NoInk() untuk detail kecil yang tidak perlu garis tepi.
        /// </summary>
        public void Ink(float w, Color c) { inkW = w; inkColor = c; }
        public void NoInk() { inkW = 0f; }
        public float InkWidth { get { return inkW; } }

        void Fill(Func<float, float, float> sdf, float minX, float minY, float maxX, float maxY, Color c)
        {
            if (inkW > 0f)
            {
                float w = inkW;
                Raster((x, y) => sdf(x, y) - w, minX - w, minY - w, maxX + w, maxY + w, inkColor, inkColor);
            }
            Raster(sdf, minX, minY, maxX, maxY, c, c);
        }

        /// <summary>Isi bentuk tanpa garis tepi, warna bergradasi dari atas (top) ke bawah (bottom) sepanjang batas bentuk.</summary>
        void Raster(Func<float, float, float> sdf, float minX, float minY, float maxX, float maxY, Color top, Color bottom)
        {
            int x0 = Mathf.Max(0, Mathf.FloorToInt(minX) - 1);
            int y0 = Mathf.Max(0, Mathf.FloorToInt(minY) - 1);
            int x1 = Mathf.Min(W - 1, Mathf.CeilToInt(maxX) + 1);
            int y1 = Mathf.Min(H - 1, Mathf.CeilToInt(maxY) + 1);
            float h = Mathf.Max(1f, maxY - minY);
            for (int y = y0; y <= y1; y++)
            {
                Color c = Color.Lerp(top, bottom, (y + 0.5f - minY) / h);
                for (int x = x0; x <= x1; x++)
                    Blend(x, y, c, Cov(sdf(x + 0.5f, y + 0.5f)));
            }
        }

        // ---------- bentuk sebagai nilai (untuk shading dan pemotongan) ----------

        /// <summary>Gambar bentuk (dengan tinta bila aktif).</summary>
        public void Draw(Shape s, Color c) { Fill(s.D, s.X0, s.Y0, s.X1, s.Y1, c); }

        /// <summary>Gambar bentuk dengan gradasi vertikal, misalnya untuk kesan mengilap.</summary>
        public void DrawGradient(Shape s, Color top, Color bottom)
        {
            if (inkW > 0f)
            {
                float w = inkW;
                var d = s.D;
                Raster((x, y) => d(x, y) - w, s.X0 - w, s.Y0 - w, s.X1 + w, s.Y1 + w, inkColor, inkColor);
            }
            Raster(s.D, s.X0, s.Y0, s.X1, s.Y1, top, bottom);
        }

        /// <summary>
        /// Bayangan sabit di dalam bentuk: bagian bentuk yang TIDAK tertutup salinannya yang digeser (dx, dy).
        /// Contoh: geser ke kiri-atas untuk bayangan di sisi kanan-bawah. Tanpa tinta.
        /// </summary>
        public void Crescent(Shape s, float dx, float dy, Color c)
        {
            var d = s.D;
            Raster((x, y) => Mathf.Max(d(x, y), -d(x - dx, y - dy)), s.X0, s.Y0, s.X1, s.Y1, c, c);
        }

        /// <summary>Gambar bentuk 'what' hanya di bagian yang berada di dalam 'clip'. Tanpa tinta.</summary>
        public void Inside(Shape what, Shape clip, Color c)
        {
            var a = what.D; var b = clip.D;
            Raster((x, y) => Mathf.Max(a(x, y), b(x, y)),
                Mathf.Max(what.X0, clip.X0), Mathf.Max(what.Y0, clip.Y0), Mathf.Min(what.X1, clip.X1), Mathf.Min(what.Y1, clip.Y1), c, c);
        }

        /// <summary>Taburan titik acak (remah, wijen, pori-pori) di dalam bentuk. Seed sama = pola sama.</summary>
        public void Speckle(Shape area, int seed, int count, float rMin, float rMax, Color c)
        {
            var r = new System.Random(seed);
            float saved = inkW; inkW = 0f;
            int placed = 0;
            for (int tries = 0; tries < count * 20 && placed < count; tries++)
            {
                float x = Mathf.Lerp(area.X0, area.X1, (float)r.NextDouble());
                float y = Mathf.Lerp(area.Y0, area.Y1, (float)r.NextDouble());
                float rad = Mathf.Lerp(rMin, rMax, (float)r.NextDouble());
                if (area.D(x, y) > -rad) continue;
                Circle(x, y, rad, c);
                placed++;
            }
            inkW = saved;
        }

        public void Circle(float cx, float cy, float r, Color c) { Draw(Sd.Circle(cx, cy, r), c); }

        public void Ring(float cx, float cy, float r, float thick, Color c)
        {
            float half = thick / 2f;
            Fill((x, y) => Mathf.Abs(Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - r) - half,
                cx - r - half, cy - r - half, cx + r + half, cy + r + half, c);
        }

        public void Ellipse(float cx, float cy, float rx, float ry, Color c) { Draw(Sd.Ellipse(cx, cy, rx, ry), c); }

        /// <summary>Persegi panjang membulat. (x, y) = sudut kiri atas.</summary>
        public void RoundRect(float x, float y, float w, float h, float r, Color c) { Draw(Sd.RoundRect(x, y, w, h, r), c); }

        /// <summary>Garis tepi persegi panjang membulat (tanpa isi).</summary>
        public void RoundRectStroke(float x, float y, float w, float h, float r, float thick, Color c)
        {
            r = Mathf.Min(r, Mathf.Min(w, h) / 2f);
            float cx = x + w / 2f, cy = y + h / 2f, hw = w / 2f - r, hh = h / 2f - r, half = thick / 2f;
            Fill((px_, py_) =>
            {
                float qx = Mathf.Abs(px_ - cx) - hw, qy = Mathf.Abs(py_ - cy) - hh;
                float ox = Mathf.Max(qx, 0f), oy = Mathf.Max(qy, 0f);
                float sd = Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
                return Mathf.Abs(sd + half) - half;
            }, x, y, x + w, y + h, c);
        }

        /// <summary>Garis dengan ujung membulat.</summary>
        public void Capsule(float x0, float y0, float x1, float y1, float halfWidth, Color c) { Draw(Sd.Capsule(x0, y0, x1, y1, halfWidth), c); }

        /// <summary>Busur lingkaran dari sudut a0 ke a1 (derajat, 0 = kanan, searah jarum jam karena y ke bawah).</summary>
        public void Arc(float cx, float cy, float r, float a0, float a1, float thick, Color c) { Draw(Sd.Arc(cx, cy, r, a0, a1, thick / 2f), c); }

        public void Poly(Vector2[] pts, Color c) { Draw(Sd.Poly(pts), c); }

        public void Star(float cx, float cy, float outer, float inner, Color c)
        {
            var pts = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float a = (-90f + i * 36f) * Mathf.Deg2Rad;
                float r = i % 2 == 0 ? outer : inner;
                pts[i] = new Vector2(cx + r * Mathf.Cos(a), cy + r * Mathf.Sin(a));
            }
            Poly(pts, c);
        }

        /// <summary>Isi persegi panjang dengan gradasi vertikal (atas -> bawah).</summary>
        public void GradientV(float x, float y, float w, float h, Color top, Color bottom)
        {
            int x0 = Mathf.Max(0, Mathf.FloorToInt(x)), x1 = Mathf.Min(W - 1, Mathf.CeilToInt(x + w) - 1);
            int y0 = Mathf.Max(0, Mathf.FloorToInt(y)), y1 = Mathf.Min(H - 1, Mathf.CeilToInt(y + h) - 1);
            for (int yy = y0; yy <= y1; yy++)
            {
                Color c = Color.Lerp(top, bottom, (yy + 0.5f - y) / h);
                for (int xx = x0; xx <= x1; xx++) Blend(xx, yy, c, 1f);
            }
        }

        public void Rect(float x, float y, float w, float h, Color c) { Draw(Sd.Rect(x, y, w, h), c); }

        internal static float DistSeg(float x, float y, float ax, float ay, float bx, float by)
        {
            float dx = bx - ax, dy = by - ay;
            float len2 = dx * dx + dy * dy;
            float t = len2 <= 0f ? 0f : Mathf.Clamp01(((x - ax) * dx + (y - ay) * dy) / len2);
            float qx = ax + t * dx - x, qy = ay + t * dy - y;
            return Mathf.Sqrt(qx * qx + qy * qy);
        }

        public Texture2D ToTexture()
        {
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
            var data = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int i = (y * W + x) * 4;
                    // tekstur Unity berasal dari kiri BAWAH, kanvas ini dari kiri atas
                    data[(H - 1 - y) * W + x] = new Color32(
                        (byte)Mathf.RoundToInt(Mathf.Clamp01(px[i]) * 255f),
                        (byte)Mathf.RoundToInt(Mathf.Clamp01(px[i + 1]) * 255f),
                        (byte)Mathf.RoundToInt(Mathf.Clamp01(px[i + 2]) * 255f),
                        (byte)Mathf.RoundToInt(Mathf.Clamp01(px[i + 3]) * 255f));
                }
            tex.SetPixels32(data);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.Apply(false, false);
            return tex;
        }

        public Sprite ToSprite(Vector4 border = default(Vector4), float pixelsPerUnit = 100f)
        {
            var tex = ToTexture();
            return Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), pixelsPerUnit, 0, SpriteMeshType.FullRect, border);
        }
    }

    /// <summary>Bentuk dua dimensi sebagai fungsi jarak bertanda (negatif = di dalam) beserta kotak batasnya.</summary>
    public struct Shape
    {
        public Func<float, float, float> D;
        public float X0, Y0, X1, Y1;

        public Shape(Func<float, float, float> d, float x0, float y0, float x1, float y1)
        {
            D = d; X0 = x0; Y0 = y0; X1 = x1; Y1 = y1;
        }

        public Shape Moved(float dx, float dy)
        {
            var d = D;
            return new Shape((x, y) => d(x - dx, y - dy), X0 + dx, Y0 + dy, X1 + dx, Y1 + dy);
        }
    }

    /// <summary>Pembuat bentuk untuk Canvas2D.Draw, Crescent, Inside, dan Speckle.</summary>
    public static class Sd
    {
        public static Shape Circle(float cx, float cy, float r)
        {
            return new Shape((x, y) => Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - r, cx - r, cy - r, cx + r, cy + r);
        }

        public static Shape Ellipse(float cx, float cy, float rx, float ry)
        {
            float m = Mathf.Min(rx, ry);
            return new Shape((x, y) =>
            {
                float dx = (x - cx) / rx, dy = (y - cy) / ry;
                return (Mathf.Sqrt(dx * dx + dy * dy) - 1f) * m;
            }, cx - rx, cy - ry, cx + rx, cy + ry);
        }

        /// <summary>(x, y) = sudut kiri atas.</summary>
        public static Shape RoundRect(float x, float y, float w, float h, float r)
        {
            r = Mathf.Min(r, Mathf.Min(w, h) / 2f);
            float cx = x + w / 2f, cy = y + h / 2f, hw = w / 2f - r, hh = h / 2f - r;
            return new Shape((px, py) =>
            {
                float qx = Mathf.Abs(px - cx) - hw, qy = Mathf.Abs(py - cy) - hh;
                float ox = Mathf.Max(qx, 0f), oy = Mathf.Max(qy, 0f);
                return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
            }, x, y, x + w, y + h);
        }

        public static Shape Capsule(float x0, float y0, float x1, float y1, float halfWidth)
        {
            return new Shape((x, y) => Canvas2D.DistSeg(x, y, x0, y0, x1, y1) - halfWidth,
                Mathf.Min(x0, x1) - halfWidth, Mathf.Min(y0, y1) - halfWidth,
                Mathf.Max(x0, x1) + halfWidth, Mathf.Max(y0, y1) + halfWidth);
        }

        public static Shape Rect(float x, float y, float w, float h)
        {
            return new Shape((px, py) => Mathf.Max(Mathf.Abs(px - (x + w / 2f)) - w / 2f, Mathf.Abs(py - (y + h / 2f)) - h / 2f), x, y, x + w, y + h);
        }

        public static Shape Poly(Vector2[] pts)
        {
            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
            foreach (var p in pts)
            {
                minX = Mathf.Min(minX, p.x); minY = Mathf.Min(minY, p.y);
                maxX = Mathf.Max(maxX, p.x); maxY = Mathf.Max(maxY, p.y);
            }
            return new Shape((x, y) =>
            {
                float d = float.MaxValue;
                bool inside = false;
                for (int i = 0, j = pts.Length - 1; i < pts.Length; j = i++)
                {
                    d = Mathf.Min(d, Canvas2D.DistSeg(x, y, pts[j].x, pts[j].y, pts[i].x, pts[i].y));
                    if (((pts[i].y > y) != (pts[j].y > y)) &&
                        (x < (pts[j].x - pts[i].x) * (y - pts[i].y) / (pts[j].y - pts[i].y) + pts[i].x))
                        inside = !inside;
                }
                return inside ? -d : d;
            }, minX, minY, maxX, maxY);
        }

        /// <summary>Busur lingkaran dari sudut a0 ke a1 (derajat, 0 = kanan, searah jarum jam karena y ke bawah), ujung membulat.</summary>
        public static Shape Arc(float cx, float cy, float r, float a0, float a1, float halfWidth)
        {
            if (a1 < a0) { float t = a0; a0 = a1; a1 = t; }
            float span = a1 - a0;
            float ex0 = cx + r * Mathf.Cos(a0 * Mathf.Deg2Rad), ey0 = cy + r * Mathf.Sin(a0 * Mathf.Deg2Rad);
            float ex1 = cx + r * Mathf.Cos(a1 * Mathf.Deg2Rad), ey1 = cy + r * Mathf.Sin(a1 * Mathf.Deg2Rad);
            return new Shape((x, y) =>
            {
                float dx = x - cx, dy = y - cy;
                float ang = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg - a0;
                ang -= 360f * Mathf.Floor(ang / 360f); // 0..360 dihitung dari a0
                if (span >= 360f || ang <= span) return Mathf.Abs(Mathf.Sqrt(dx * dx + dy * dy) - r) - halfWidth;
                float d0 = Mathf.Sqrt((x - ex0) * (x - ex0) + (y - ey0) * (y - ey0));
                float d1 = Mathf.Sqrt((x - ex1) * (x - ex1) + (y - ey1) * (y - ey1));
                return Mathf.Min(d0, d1) - halfWidth;
            }, cx - r - halfWidth, cy - r - halfWidth, cx + r + halfWidth, cy + r + halfWidth);
        }

        /// <summary>Irisan dua bentuk (hanya bagian yang ada di keduanya).</summary>
        public static Shape Intersect(Shape a, Shape b)
        {
            var da = a.D; var db = b.D;
            return new Shape((x, y) => Mathf.Max(da(x, y), db(x, y)),
                Mathf.Max(a.X0, b.X0), Mathf.Max(a.Y0, b.Y0), Mathf.Min(a.X1, b.X1), Mathf.Min(a.Y1, b.Y1));
        }

        /// <summary>Gabungan dua bentuk.</summary>
        public static Shape Union(Shape a, Shape b)
        {
            var da = a.D; var db = b.D;
            return new Shape((x, y) => Mathf.Min(da(x, y), db(x, y)),
                Mathf.Min(a.X0, b.X0), Mathf.Min(a.Y0, b.Y0), Mathf.Max(a.X1, b.X1), Mathf.Max(a.Y1, b.Y1));
        }
    }

    /// <summary>Warna dari kode heksadesimal "#rrggbb" atau "#rrggbbaa".</summary>
    public static class Hex
    {
        /// <summary>Versi lebih gelap dari warna (untuk bayangan), alpha tetap.</summary>
        public static Color Dark(Color c, float t)
        {
            var d = Color.Lerp(c, new Color(0.16f, 0.08f, 0.1f, c.a), t);
            d.a = c.a;
            return d;
        }

        /// <summary>Versi lebih terang dari warna (untuk kilau), alpha tetap.</summary>
        public static Color Light(Color c, float t)
        {
            var d = Color.Lerp(c, new Color(1f, 0.98f, 0.92f, c.a), t);
            d.a = c.a;
            return d;
        }

        public static Color C(string hex, float alpha = 1f)
        {
            Color c;
            if (!ColorUtility.TryParseHtmlString(hex, out c)) c = Color.magenta;
            c.a *= alpha;
            return c;
        }
    }
}
