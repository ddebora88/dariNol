using System;
using DariNol.App.Art;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DariNol.App.UI
{
    public sealed class UiTheme
    {
        public Color Bg, Surface, Ink, InkSoft, Accent, AccentInk, Line, Good, Mid, Low;

        static Color C(string h) { return Hex.C(h); }

        public static UiTheme For(string decorId)
        {
            var t = new UiTheme
            {
                Bg = C("#fff4e0"), Surface = C("#ffffff"), Ink = C("#3b2a1a"), InkSoft = C("#7a6552"),
                Accent = C("#f4a340"), AccentInk = C("#4a2a00"), Line = C("#ecd9bd"),
                Good = C("#3fa66b"), Mid = C("#e6a23c"), Low = C("#d9534f"),
            };
            switch (decorId)
            {
                case "lebaran": t.Bg = C("#eef7ee"); t.Accent = C("#2f9e6a"); t.AccentInk = C("#ffffff"); t.Line = C("#cfe3d4"); break;
                case "retro": t.Bg = C("#fdeaf3"); t.Accent = C("#e6459b"); t.AccentInk = C("#ffffff"); t.Line = C("#f0c9de"); break;
                case "kafe": t.Bg = C("#f3efe8"); t.Accent = C("#6f8f6a"); t.AccentInk = C("#ffffff"); t.Ink = C("#2c2a26"); t.Line = C("#ddd4c3"); break;
                case "ramadan": t.Bg = C("#eceffb"); t.Accent = C("#d4a017"); t.AccentInk = C("#2a1f00"); t.Line = C("#cfd5ee"); break;
            }
            return t;
        }
    }

    /// <summary>Pembuat elemen uGUI dari kode. Semua gambar berasal dari UiSprites (digambar dari kode).</summary>
    public static class U
    {
        public static UiTheme T = UiTheme.For("biasa");
        static Font font;

        public static Font Font
        {
            get
            {
                if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return font;
            }
        }

        public static RectTransform Node(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            return rt;
        }

        public static void Stretch(RectTransform rt, float l = 0, float r = 0, float t = 0, float b = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(l, b);
            rt.offsetMax = new Vector2(-r, -t);
        }

        /// <summary>Menempel di tepi atas dengan tinggi tetap dan lebar penuh.</summary>
        public static void Top(RectTransform rt, float y, float height)
        {
            rt.anchorMin = new Vector2(0, 1); rt.anchorMax = new Vector2(1, 1); rt.pivot = new Vector2(0.5f, 1);
            rt.anchoredPosition = new Vector2(0, -y); rt.sizeDelta = new Vector2(0, height);
        }

        public static void Bottom(RectTransform rt, float y, float height)
        {
            rt.anchorMin = new Vector2(0, 0); rt.anchorMax = new Vector2(1, 0); rt.pivot = new Vector2(0.5f, 0);
            rt.anchoredPosition = new Vector2(0, y); rt.sizeDelta = new Vector2(0, height);
        }

        /// <summary>Ukuran tetap dengan jangkar dan titik putar yang sama (0..1).</summary>
        public static void Fixed(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = anchor; rt.anchorMax = anchor; rt.pivot = anchor;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
        }

        public static Image Box(Transform parent, string name, Sprite sprite, Color color, bool sliced = false)
        {
            var rt = Node(parent, name);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            if (sliced && sprite != null) img.type = Image.Type.Sliced;
            img.raycastTarget = false;
            return img;
        }

        public static Image Card(Transform parent, string name, Color color, int radius = 28)
        {
            return Box(parent, name, UiSprites.Round(radius), color, true);
        }

        public static Image Stroke(Transform parent, string name, Color color, int radius = 28, float thick = 4f)
        {
            return Box(parent, name, UiSprites.RoundStroke(radius, thick), color, true);
        }

        public static Text Label(Transform parent, string text, int size, Color color,
            TextAnchor anchor = TextAnchor.MiddleLeft, FontStyle style = FontStyle.Normal, string name = "Text")
        {
            var rt = Node(parent, name);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = anchor;
            t.fontStyle = style;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.supportRichText = false;
            t.raycastTarget = false;
            return t;
        }

        /// <summary>Menambahkan bayangan teks tipis supaya terbaca di atas gambar.</summary>
        public static void Shadow(Text t, float dist = 2f, float alpha = 0.35f)
        {
            var s = t.gameObject.AddComponent<Shadow>();
            s.effectColor = new Color(0, 0, 0, alpha);
            s.effectDistance = new Vector2(dist, -dist);
        }

        public static LayoutElement LE(RectTransform rt, float minW = -1, float minH = -1, float prefW = -1, float prefH = -1, float flexW = -1, float flexH = -1)
        {
            var le = rt.GetComponent<LayoutElement>();
            if (le == null) le = rt.gameObject.AddComponent<LayoutElement>();
            le.minWidth = minW; le.minHeight = minH; le.preferredWidth = prefW; le.preferredHeight = prefH;
            le.flexibleWidth = flexW; le.flexibleHeight = flexH;
            return le;
        }

        public static VerticalLayoutGroup VBox(RectTransform rt, float spacing = 0, int pad = 0, TextAnchor align = TextAnchor.UpperLeft, bool expandWidth = true)
        {
            var g = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            g.spacing = spacing;
            g.padding = new RectOffset(pad, pad, pad, pad);
            g.childAlignment = align;
            g.childControlWidth = true; g.childControlHeight = true;
            g.childForceExpandWidth = expandWidth; g.childForceExpandHeight = false;
            return g;
        }

        public static HorizontalLayoutGroup HBox(RectTransform rt, float spacing = 0, int pad = 0, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var g = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            g.spacing = spacing;
            g.padding = new RectOffset(pad, pad, pad, pad);
            g.childAlignment = align;
            g.childControlWidth = true; g.childControlHeight = true;
            g.childForceExpandWidth = false; g.childForceExpandHeight = false;
            return g;
        }

        public static void FitHeight(RectTransform rt)
        {
            var f = rt.gameObject.AddComponent<ContentSizeFitter>();
            f.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            f.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        }

        /// <summary>Tombol berlatar bulat dengan efek tekan. Mengembalikan komponen Button.</summary>
        public static Button Btn(Transform parent, string label, Color bg, Color fg, int fontSize, Action onClick, string name = "Button")
        {
            var img = Card(parent, name, bg, 28);
            img.raycastTarget = true;
            var b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            b.transition = Selectable.Transition.None;
            if (onClick != null) b.onClick.AddListener(() => onClick());
            img.gameObject.AddComponent<PressFx>();
            var t = Label(img.transform, label, fontSize, fg, TextAnchor.MiddleCenter, FontStyle.Bold);
            Stretch(t.rectTransform, 8, 8, 4, 4);
            return b;
        }

        public static void SetEnabled(Button b, bool on, Color enabledBg, Color enabledFg)
        {
            b.interactable = on;
            var img = b.targetGraphic as Image;
            if (img != null) img.color = on ? enabledBg : T.Line;
            var t = b.GetComponentInChildren<Text>();
            if (t != null) t.color = on ? enabledFg : T.InkSoft;
        }

        /// <summary>Daftar yang bisa digulir. Mengembalikan ScrollRect; isi ditaruh di `content` (VerticalLayoutGroup).</summary>
        public static ScrollRect Scroll(Transform parent, out RectTransform content, float spacing = 16, int pad = 24)
        {
            var root = Node(parent, "Scroll");
            Stretch(root);
            var sr = root.gameObject.AddComponent<ScrollRect>();
            var viewport = Node(root, "Viewport");
            Stretch(viewport);
            var vimg = viewport.gameObject.AddComponent<Image>();
            vimg.color = new Color(0, 0, 0, 0);          // perlu agar viewport menerima sentuhan
            viewport.gameObject.AddComponent<RectMask2D>();
            content = Node(viewport, "Content");
            content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1); content.pivot = new Vector2(0.5f, 1);
            content.anchoredPosition = Vector2.zero; content.sizeDelta = Vector2.zero;
            VBox(content, spacing, pad);
            FitHeight(content);
            sr.viewport = viewport;
            sr.content = content;
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Elastic;
            sr.scrollSensitivity = 40f;
            sr.inertia = true;
            return sr;
        }
    }

    /// <summary>Elemen mengecil sedikit saat ditekan.</summary>
    public sealed class PressFx : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public void OnPointerDown(PointerEventData e) { transform.localScale = new Vector3(0.95f, 0.95f, 1f); }
        public void OnPointerUp(PointerEventData e) { transform.localScale = Vector3.one; }
        public void OnPointerExit(PointerEventData e) { transform.localScale = Vector3.one; }
    }

    /// <summary>Memanggil aksi segera saat jari menyentuh (bukan saat dilepas), supaya mengetuk pelanggan terasa responsif.</summary>
    public sealed class TapTarget : MonoBehaviour, IPointerDownHandler
    {
        public Action OnTap;
        public void OnPointerDown(PointerEventData e) { if (OnTap != null) OnTap(); }
    }

    /// <summary>Memberi tahu saat ukuran RectTransform berubah (rotasi, area aman, ukuran jendela).</summary>
    public sealed class ResizeWatcher : UIBehaviour
    {
        public Action OnResize;
        protected override void OnRectTransformDimensionsChange()
        {
            base.OnRectTransformDimensionsChange();
            if (OnResize != null) OnResize();
        }
    }

    /// <summary>Menyesuaikan RectTransform ke area aman layar (lekuk kamera, bilah navigasi).</summary>
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        Rect last;
        Vector2Int lastScreen;

        void Update()
        {
            var sa = Screen.safeArea;
            if (sa == last && lastScreen.x == Screen.width && lastScreen.y == Screen.height) return;
            last = sa;
            lastScreen = new Vector2Int(Screen.width, Screen.height);
            if (Screen.width <= 0 || Screen.height <= 0) return;
            var rt = (RectTransform)transform;
            rt.anchorMin = new Vector2(sa.xMin / Screen.width, sa.yMin / Screen.height);
            rt.anchorMax = new Vector2(sa.xMax / Screen.width, sa.yMax / Screen.height);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
