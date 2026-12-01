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

        void Fill(Func<float, float, float> sdf, float minX, float minY, float maxX, float maxY, Color c)
        {
            int x0 = Mathf.Max(0, Mathf.FloorToInt(minX) - 1);
            int y0 = Mathf.Max(0, Mathf.FloorToInt(minY) - 1);
            int x1 = Mathf.Min(W - 1, Mathf.CeilToInt(maxX) + 1);
            int y1 = Mathf.Min(H - 1, Mathf.CeilToInt(maxY) + 1);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                    Blend(x, y, c, Cov(sdf(x + 0.5f, y + 0.5f)));
        }

        public void Circle(float cx, float cy, float r, Color c)
        {
            Fill((x, y) => Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - r, cx - r, cy - r, cx + r, cy + r, c);
        }

        public void Ring(float cx, float cy, float r, float thick, Color c)
        {
            float half = thick / 2f;
            Fill((x, y) => Mathf.Abs(Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - r) - half,
                cx - r - half, cy - r - half, cx + r + half, cy + r + half, c);
        }

        public void Ellipse(float cx, float cy, float rx, float ry, Color c)
        {
            float m = Mathf.Min(rx, ry);
            Fill((x, y) =>
            {
                float dx = (x - cx) / rx, dy = (y - cy) / ry;
                return (Mathf.Sqrt(dx * dx + dy * dy) - 1f) * m;
            }, cx - rx, cy - ry, cx + rx, cy + ry, c);
        }

        /// <summary>Persegi panjang membulat. (x, y) = sudut kiri atas.</summary>
        public void RoundRect(float x, float y, float w, float h, float r, Color c)
        {
            r = Mathf.Min(r, Mathf.Min(w, h) / 2f);
            float cx = x + w / 2f, cy = y + h / 2f, hw = w / 2f - r, hh = h / 2f - r;
            Fill((px_, py_) =>
            {
                float qx = Mathf.Abs(px_ - cx) - hw, qy = Mathf.Abs(py_ - cy) - hh;
                float ox = Mathf.Max(qx, 0f), oy = Mathf.Max(qy, 0f);
                return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
            }, x, y, x + w, y + h, c);
        }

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
        public void Capsule(float x0, float y0, float x1, float y1, float halfWidth, Color c)
        {
            Fill((x, y) => DistSeg(x, y, x0, y0, x1, y1) - halfWidth,
                Mathf.Min(x0, x1) - halfWidth, Mathf.Min(y0, y1) - halfWidth,
                Mathf.Max(x0, x1) + halfWidth, Mathf.Max(y0, y1) + halfWidth, c);
        }

        /// <summary>Busur lingkaran dari sudut a0 ke a1 (derajat, 0 = kanan, searah jarum jam karena y ke bawah).</summary>
        public void Arc(float cx, float cy, float r, float a0, float a1, float thick, Color c)
        {
            int steps = Mathf.Max(6, Mathf.CeilToInt(Mathf.Abs(a1 - a0) / 8f));
            float px_ = cx + r * Mathf.Cos(a0 * Mathf.Deg2Rad), py_ = cy + r * Mathf.Sin(a0 * Mathf.Deg2Rad);
            for (int i = 1; i <= steps; i++)
            {
                float a = Mathf.Lerp(a0, a1, i / (float)steps) * Mathf.Deg2Rad;
                float nx = cx + r * Mathf.Cos(a), ny = cy + r * Mathf.Sin(a);
                Capsule(px_, py_, nx, ny, thick / 2f, c);
                px_ = nx; py_ = ny;
            }
        }

        public void Poly(Vector2[] pts, Color c)
        {
            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
            foreach (var p in pts)
            {
                minX = Mathf.Min(minX, p.x); minY = Mathf.Min(minY, p.y);
                maxX = Mathf.Max(maxX, p.x); maxY = Mathf.Max(maxY, p.y);
            }
            Fill((x, y) =>
            {
                float d = float.MaxValue;
                bool inside = false;
                for (int i = 0, j = pts.Length - 1; i < pts.Length; j = i++)
                {
                    d = Mathf.Min(d, DistSeg(x, y, pts[j].x, pts[j].y, pts[i].x, pts[i].y));
                    if (((pts[i].y > y) != (pts[j].y > y)) &&
                        (x < (pts[j].x - pts[i].x) * (y - pts[i].y) / (pts[j].y - pts[i].y) + pts[i].x))
                        inside = !inside;
                }
                return inside ? -d : d;
            }, minX, minY, maxX, maxY, c);
        }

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

        public void Rect(float x, float y, float w, float h, Color c)
        {
            Fill((px_, py_) => Mathf.Max(Mathf.Abs(px_ - (x + w / 2f)) - w / 2f, Mathf.Abs(py_ - (y + h / 2f)) - h / 2f),
                x, y, x + w, y + h, c);
        }

        static float DistSeg(float x, float y, float ax, float ay, float bx, float by)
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

    /// <summary>Warna dari kode heksadesimal "#rrggbb" atau "#rrggbbaa".</summary>
    public static class Hex
    {
        public static Color C(string hex, float alpha = 1f)
        {
            Color c;
            if (!ColorUtility.TryParseHtmlString(hex, out c)) c = Color.magenta;
            c.a *= alpha;
            return c;
        }
    }
}
