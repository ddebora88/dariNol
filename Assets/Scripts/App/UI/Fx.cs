using System.Collections.Generic;
using DariNol.App.Art;
using UnityEngine;
using UnityEngine.UI;

namespace DariNol.App.UI
{
    /// <summary>Efek visual ringan: teks melayang, ledakan koin, dan konfeti. Partikel memakai ulang objek (pool).</summary>
    public sealed class Fx : MonoBehaviour
    {
        sealed class P
        {
            public RectTransform Rt;
            public Image Img;
            public Vector2 Pos, Vel;
            public float Life, Max, Spin, Grav, Size;
            public bool Active;
        }

        RectTransform layer;
        readonly List<P> pool = new List<P>();
        System.Random rnd = new System.Random();

        public static Fx Create(RectTransform layer)
        {
            var fx = layer.gameObject.AddComponent<Fx>();
            fx.layer = layer;
            return fx;
        }

        /// <summary>Posisi tengah sebuah elemen di dalam ruang koordinat layer efek.</summary>
        public Vector2 LocalOf(RectTransform src)
        {
            Vector2 local;
            Vector2 screen = RectTransformUtility.WorldToScreenPoint(null, src.TransformPoint(src.rect.center));
            RectTransformUtility.ScreenPointToLocalPointInRectangle(layer, screen, null, out local);
            return local;
        }

        P Get()
        {
            foreach (var p in pool) if (!p.Active) return p;
            var rt = U.Node(layer, "p");
            var img = rt.gameObject.AddComponent<Image>();
            img.raycastTarget = false;
            var np = new P { Rt = rt, Img = img };
            pool.Add(np);
            return np;
        }

        float R(float a, float b) { return a + (float)rnd.NextDouble() * (b - a); }

        public void Burst(Vector2 at, Sprite sprite, int count, float speed, float size, float life, Color tint)
        {
            for (int i = 0; i < count; i++)
            {
                var p = Get();
                float ang = R(0f, Mathf.PI * 2f);
                float sp = R(speed * 0.4f, speed);
                p.Active = true;
                p.Pos = at;
                p.Vel = new Vector2(Mathf.Cos(ang) * sp, Mathf.Sin(ang) * sp + speed * 0.5f);
                p.Life = p.Max = R(life * 0.7f, life);
                p.Spin = R(-240f, 240f);
                p.Grav = 1400f;
                p.Size = size * R(0.7f, 1.1f);
                p.Img.sprite = sprite;
                p.Img.color = tint;
                p.Rt.gameObject.SetActive(true);
                p.Rt.sizeDelta = new Vector2(p.Size, p.Size);
                p.Rt.anchorMin = p.Rt.anchorMax = new Vector2(0.5f, 0.5f);
                p.Rt.anchoredPosition = at;
                p.Rt.localRotation = Quaternion.identity;
            }
        }

        public void Coins(Vector2 at, int count = 7)
        {
            Burst(at, UiSprites.Coin(), count, 520f, 46f, 0.9f, Color.white);
        }

        public void Confetti(int count = 60)
        {
            Color[] cols = { Hex.C("#e45858"), Hex.C("#f2b134"), Hex.C("#3fa66b"), Hex.C("#4a90d9"), Hex.C("#9b6bd1"), Hex.C("#ef7fa0") };
            float w = layer.rect.width, h = layer.rect.height;
            for (int i = 0; i < count; i++)
            {
                var p = Get();
                p.Active = true;
                p.Pos = new Vector2(R(-w / 2f, w / 2f), h / 2f + R(0f, 200f));
                p.Vel = new Vector2(R(-120f, 120f), R(-500f, -150f));
                p.Life = p.Max = R(1.8f, 3f);
                p.Spin = R(-360f, 360f);
                p.Grav = 120f;
                p.Size = R(18f, 34f);
                p.Img.sprite = UiSprites.Square();
                p.Img.color = cols[rnd.Next(cols.Length)];
                p.Rt.gameObject.SetActive(true);
                p.Rt.sizeDelta = new Vector2(p.Size, p.Size * 0.6f);
                p.Rt.anchorMin = p.Rt.anchorMax = new Vector2(0.5f, 0.5f);
                p.Rt.anchoredPosition = p.Pos;
            }
        }

        public void FloatText(Vector2 at, string text, Color color, int size = 48)
        {
            var t = U.Label(layer, text, size, color, TextAnchor.MiddleCenter, FontStyle.Bold, "float");
            U.Shadow(t, 3f, 0.5f);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            var rt = t.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(600, 80);
            rt.anchoredPosition = at;
            Anim.Run(Anim.Tween(1.0f, p =>
            {
                if (rt == null) return;
                rt.anchoredPosition = at + new Vector2(0f, 110f * Anim.EaseOutCubic(p));
                float s = p < 0.15f ? Mathf.Lerp(0.6f, 1.15f, p / 0.15f) : Mathf.Lerp(1.15f, 1f, (p - 0.15f) / 0.85f);
                rt.localScale = new Vector3(s, s, 1f);
                var c = t.color; c.a = p < 0.6f ? 1f : 1f - (p - 0.6f) / 0.4f; t.color = c;
                if (p >= 1f) Destroy(rt.gameObject);
            }));
        }

        /// <summary>Balon kata yang muncul sebentar lalu memudar, mis. komentar pelanggan setelah dilayani.</summary>
        public void Speech(Vector2 at, string text, Sprite face = null)
        {
            if (string.IsNullOrEmpty(text)) return;
            var bubble = U.Box(layer, "speech", UiSprites.Bubble(), Color.white, true);
            var rt = bubble.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.1f, 0f); // ekor balon di kiri bawah menunjuk ke pelanggan
            rt.sizeDelta = new Vector2(440, 120);
            rt.anchoredPosition = at;
            float textLeft = 24f;
            if (face != null)
            {
                var f = U.Box(rt, "Face", face, Color.white);
                U.Fixed(f.rectTransform, new Vector2(0, 0.5f), new Vector2(46, 6), new Vector2(56, 56));
                textLeft = 82f;
            }
            var t = U.Label(rt, text, 28, new Color(0.2f, 0.13f, 0.08f), TextAnchor.MiddleLeft, FontStyle.Bold);
            U.Stretch(t.rectTransform, textLeft, 20, 10, 26);
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 20;
            t.resizeTextMaxSize = 28;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            var group = rt.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            Anim.Run(Anim.Tween(2.2f, p =>
            {
                if (rt == null) return;
                float s = p < 0.08f ? Mathf.Lerp(0.5f, 1.05f, p / 0.08f) : p < 0.14f ? Mathf.Lerp(1.05f, 1f, (p - 0.08f) / 0.06f) : 1f;
                rt.localScale = new Vector3(s, s, 1f);
                rt.anchoredPosition = at + new Vector2(0f, 30f * p);
                group.alpha = p < 0.75f ? 1f : 1f - (p - 0.75f) / 0.25f;
                if (p >= 1f) Destroy(rt.gameObject);
            }));
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            foreach (var p in pool)
            {
                if (!p.Active) continue;
                p.Life -= dt;
                if (p.Life <= 0f) { p.Active = false; p.Rt.gameObject.SetActive(false); continue; }
                p.Vel.y -= p.Grav * dt;
                p.Pos += p.Vel * dt;
                p.Rt.anchoredPosition = p.Pos;
                p.Rt.Rotate(0f, 0f, p.Spin * dt);
                var c = p.Img.color;
                c.a = Mathf.Clamp01(p.Life / (p.Max * 0.4f));
                p.Img.color = c;
            }
        }
    }

    /// <summary>Pemberitahuan singkat di atas navigasi bawah. Maksimal 3 sekaligus.</summary>
    public sealed class Toasts
    {
        readonly RectTransform host;

        public Toasts(RectTransform layer, float bottomOffset)
        {
            host = U.Node(layer, "Toasts");
            host.anchorMin = new Vector2(0, 0); host.anchorMax = new Vector2(1, 0); host.pivot = new Vector2(0.5f, 0);
            host.anchoredPosition = new Vector2(0, bottomOffset); host.sizeDelta = new Vector2(0, 10);
            var v = U.VBox(host, 12, 30, TextAnchor.LowerCenter);
            v.childForceExpandWidth = true; // kartu selebar layar supaya teks panjang membungkus, bukan meluap
            var fit = host.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        }

        public void Show(string text)
        {
            while (host.childCount >= 3) Object.DestroyImmediate(host.GetChild(0).gameObject);
            var card = U.Card(host, "Toast", new Color(U.T.Ink.r, U.T.Ink.g, U.T.Ink.b, 0.94f), 28);
            U.VBox(card.rectTransform, 0, 22, TextAnchor.MiddleCenter);
            U.Label(card.transform, text, 34, Color.white, TextAnchor.MiddleCenter);
            var group = card.gameObject.AddComponent<CanvasGroup>();
            var rt = card.rectTransform;
            Anim.PopIn(rt, 0.22f, 0.85f);
            Anim.Run(Anim.Tween(3.0f, p =>
            {
                if (group == null) return;
                group.alpha = p < 0.85f ? 1f : 1f - (p - 0.85f) / 0.15f;
                if (p >= 1f && rt != null) Object.Destroy(rt.gameObject);
            }));
        }
    }

    public struct DialogButton
    {
        public string Label;
        public System.Action OnClick;
        public bool Primary;
        public bool Danger;
    }

    /// <summary>Dialog berurutan: satu dialog tampil pada satu waktu, sisanya mengantre.</summary>
    public sealed class Modals
    {
        readonly RectTransform layer;
        readonly Queue<System.Func<RectTransform>> queue = new Queue<System.Func<RectTransform>>();
        RectTransform current;

        public Modals(RectTransform layer) { this.layer = layer; }

        public bool IsOpen { get { return current != null; } }
        public bool IsAd { get; set; }

        public void Enqueue(System.Func<RectTransform> make)
        {
            queue.Enqueue(make);
            Pump();
        }

        void Pump()
        {
            if (current != null) return;
            if (queue.Count == 0) return;
            current = queue.Dequeue()();
        }

        public void Close()
        {
            if (current != null) Object.Destroy(current.gameObject);
            current = null;
            IsAd = false;
            Pump();
        }

        /// <summary>Tombol kembali Android: menekan tombol utama dialog. Iklan tidak bisa ditutup paksa.</summary>
        public bool HandleBack()
        {
            if (current == null) return false;
            if (IsAd) return true;
            foreach (var b in current.GetComponentsInChildren<Button>())
            {
                if (b.name == "Primary") { b.onClick.Invoke(); break; }
            }
            return true;
        }

        public System.Func<RectTransform> Dialog(string title, string body, DialogButton[] buttons, System.Action<RectTransform> custom = null)
        {
            return () => Build(title, body, buttons, custom);
        }

        RectTransform Build(string title, string body, DialogButton[] buttons, System.Action<RectTransform> custom)
        {
            var overlay = U.Box(layer, "Overlay", UiSprites_Square(), new Color(0.16f, 0.1f, 0.03f, 0.58f));
            overlay.raycastTarget = true;
            U.Stretch(overlay.rectTransform);
            var group = overlay.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            Anim.Run(Anim.Tween(0.2f, p => { if (group != null) group.alpha = p; }));

            var panel = U.Card(overlay.transform, "Dialog", U.T.Surface, 48);
            panel.raycastTarget = true;
            var prt = panel.rectTransform;
            prt.anchorMin = prt.anchorMax = prt.pivot = new Vector2(0.5f, 0.5f);
            prt.sizeDelta = new Vector2(920, 0);
            U.VBox(prt, 22, 48);
            U.FitHeight(prt);

            var t = U.Label(panel.transform, title, 54, U.T.Ink, TextAnchor.UpperLeft, FontStyle.Bold, "Title");
            if (!string.IsNullOrEmpty(body))
            {
                var b = U.Label(panel.transform, body, 36, U.T.InkSoft, TextAnchor.UpperLeft, FontStyle.Normal, "Body");
                b.lineSpacing = 1.1f;
            }
            if (custom != null) custom(prt);
            if (buttons != null && buttons.Length > 0)
            {
                var spacer = U.Node(panel.transform, "Gap");
                U.LE(spacer, prefH: 6);
                foreach (var def in buttons)
                {
                    var d = def;
                    Color bg = d.Primary ? U.T.Accent : (d.Danger ? new Color(0, 0, 0, 0) : U.T.Line);
                    Color fg = d.Primary ? U.T.AccentInk : (d.Danger ? U.T.Low : U.T.Ink);
                    var btn = U.Btn(panel.transform, d.Label, bg, fg, 38, () =>
                    {
                        Close();
                        if (d.OnClick != null) d.OnClick();
                    }, d.Primary ? "Primary" : "Secondary");
                    U.LE(btn.GetComponent<RectTransform>(), prefH: 118);
                    if (d.Danger)
                    {
                        var s = U.Stroke(btn.transform, "Stroke", U.T.Low, 28, 4f);
                        U.Stretch(s.rectTransform);
                    }
                }
            }
            Anim.PopIn(prt, 0.3f, 0.85f);
            return overlay.rectTransform;
        }

        static Sprite UiSprites_Square() { return Art.UiSprites.Square(); }
    }
}
