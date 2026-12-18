using System;
using System.Collections.Generic;
using DariNol.App.Art;
using DariNol.Core;
using UnityEngine;
using UnityEngine.UI;

namespace DariNol.App.UI
{
    /// <summary>Halaman utama: pemandangan warung beranimasi dan kartu pelanggan yang bisa diketuk.</summary>
    public sealed class WarungPage
    {
        sealed class CardView
        {
            public int CustomerId;
            public RectTransform Slot, Visual, Avatar, Body;
            public Image Fill, Face, Bubble;
            public Image[] Dots;
            public RectTransform DotsRow, OptionsRow;
            public CanvasGroup Group;
            public float Seed;
            public bool Leaving;
            public int Mood = -1;
        }

        readonly UiContext ctx;
        readonly RectTransform root;
        RectTransform eventBar, banner, cardsArea, hint;
        Text evTitle, evSub, evGift;
        Image evIcon, evBg, bannerImg, worker, glow;
        RectTransform workerRt;
        GridLayoutGroup grid;
        readonly Dictionary<int, CardView> cards = new Dictionary<int, CardView>();
        readonly List<RectTransform> placeholders = new List<RectTransform>();
        string sceneKey = "";

        public RectTransform Root { get { return root; } }

        public WarungPage(UiContext ctx, RectTransform parent)
        {
            this.ctx = ctx;
            root = U.Node(parent, "WarungPage");
            U.Stretch(root);
            var v = U.VBox(root, 14, 20);
            v.childForceExpandHeight = false;
            BuildEventBar();
            BuildBanner();
            BuildHint();
            BuildCardsArea();
            Refresh();
        }

        // ---------- bagian halaman ----------

        void BuildEventBar()
        {
            eventBar = U.Node(root, "EventBar");
            U.LE(eventBar, prefH: 124);
            evBg = U.Card(eventBar, "Bg", new Color(U.T.Accent.r, U.T.Accent.g, U.T.Accent.b, 0.2f), 32);
            U.Stretch(evBg.rectTransform);
            evBg.raycastTarget = true;
            var stroke = U.Stroke(eventBar, "Stroke", U.T.Accent, 32, 4f);
            U.Stretch(stroke.rectTransform);
            var btn = eventBar.gameObject.AddComponent<Button>();
            btn.targetGraphic = evBg;
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() => { ctx.Audio.Click(); ctx.Go(Tab.Toko); });
            eventBar.gameObject.AddComponent<PressFx>();

            evIcon = U.Box(eventBar, "Icon", UiSprites.Moon(), Color.white);
            U.Fixed(evIcon.rectTransform, new Vector2(0, 0.5f), new Vector2(24, 0), new Vector2(84, 84));
            evTitle = U.Label(eventBar, "", 38, U.T.Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            evTitle.rectTransform.anchorMin = new Vector2(0, 0.5f); evTitle.rectTransform.anchorMax = new Vector2(1, 1);
            evTitle.rectTransform.offsetMin = new Vector2(124, 0); evTitle.rectTransform.offsetMax = new Vector2(-170, -10);
            evSub = U.Label(eventBar, "", 30, U.T.InkSoft, TextAnchor.MiddleLeft);
            evSub.rectTransform.anchorMin = new Vector2(0, 0); evSub.rectTransform.anchorMax = new Vector2(1, 0.5f);
            evSub.rectTransform.offsetMin = new Vector2(124, 10); evSub.rectTransform.offsetMax = new Vector2(-170, 0);
            evGift = U.Label(eventBar, "", 32, U.T.AccentInk, TextAnchor.MiddleCenter, FontStyle.Bold);
            U.Fixed(evGift.rectTransform, new Vector2(1, 0.5f), new Vector2(-24, 0), new Vector2(140, 60));
            eventBar.gameObject.SetActive(false);
        }

        void BuildBanner()
        {
            banner = U.Node(root, "Banner");
            U.LE(banner, prefH: 500);
            bannerImg = U.Box(banner, "Scene", null, Color.white);
            U.Stretch(bannerImg.rectTransform);
            bannerImg.type = Image.Type.Simple;
            glow = U.Box(banner, "Glow", UiSprites.Square(), new Color(1f, 0.6f, 0.2f, 0f));
            U.Stretch(glow.rectTransform);
            var frame = U.Stroke(banner, "Frame", U.T.Line, 36, 6f);
            U.Stretch(frame.rectTransform);
            worker = U.Box(banner, "Worker", null, Color.white);
            workerRt = worker.rectTransform;
            worker.preserveAspect = true;
            U.Fixed(workerRt, new Vector2(1, 0), new Vector2(-70, 34), new Vector2(150, 200));
            workerRt.pivot = new Vector2(0.5f, 0f);
            worker.gameObject.SetActive(false);
        }

        void BuildHint()
        {
            hint = U.Node(root, "Hint");
            U.LE(hint, prefH: 56);
            var t = U.Label(hint, "Pilih permintaan pelanggan, lalu ketuk untuk memasak!", 30, U.T.InkSoft, TextAnchor.MiddleCenter);
            U.Stretch(t.rectTransform);
        }

        void BuildCardsArea()
        {
            cardsArea = U.Node(root, "Cards");
            // tinggi ditentukan sisa ruang halaman, BUKAN preferensi grid (yang bergantung pada ukuran sel -> umpan balik)
            U.LE(cardsArea, minH: 0, prefH: 0, flexH: 1);
            grid = cardsArea.gameObject.AddComponent<GridLayoutGroup>();
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;
            grid.spacing = new Vector2(18, 18);
            grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
            grid.childAlignment = TextAnchor.UpperCenter;
            grid.cellSize = new Vector2(480, 250);
            var watcher = root.gameObject.AddComponent<ResizeWatcher>();
            watcher.OnResize = Relayout;
            var w2 = cardsArea.gameObject.AddComponent<ResizeWatcher>();
            w2.OnResize = Relayout;
        }

        /// <summary>Menghitung ukuran sel dan tinggi banner dari ruang yang tersedia.</summary>
        void Relayout()
        {
            if (cardsArea == null) return;
            float w = cardsArea.rect.width, h = cardsArea.rect.height;
            if (w < 100 || h < 100) return;
            float cellW = (w - grid.spacing.x) / 2f;
            int rows = Mathf.Max(1, Mathf.CeilToInt(ctx.Game.Slots() / 2f));
            float cellH = Mathf.Clamp((h - grid.spacing.y * (rows - 1)) / rows, 200f, 300f);
            grid.cellSize = new Vector2(Mathf.Floor(cellW), Mathf.Floor(cellH));
            // banner mengikuti lebar, tapi tidak lebih dari sepertiga tinggi halaman
            float bw = root.rect.width - 40f;
            float bh = Mathf.Min(bw / 1.8f, root.rect.height * 0.34f);
            U.LE(banner, prefH: Mathf.Max(260f, bh));
        }

        // ---------- sinkronisasi dengan state game ----------

        /// <summary>Menyegarkan seluruh halaman dari state game: pemandangan, bar event, dan jumlah meja.</summary>
        public void Refresh()
        {
            var g = ctx.Game;
            string key = g.State.Stage + "|" + g.State.DecorActive + "|" + g.CurrentSeason;
            if (key != sceneKey)
            {
                sceneKey = key;
                bannerImg.sprite = ctx.Art.Scene(g.State.Stage, g.State.DecorActive, g.CurrentSeason);
            }
            bool hasWorker = g.State.Level(UpgradeKind.Karyawan) > 0;
            worker.gameObject.SetActive(hasWorker);
            if (hasWorker && worker.sprite == null) worker.sprite = ctx.Art.Person(null, 3);
            RefreshEventBar();
            SyncSlots();
            Relayout();
        }

        public void RefreshEventBar()
        {
            var g = ctx.Game;
            var st = g.GetEventStatus();
            if (st == null) { eventBar.gameObject.SetActive(false); return; }
            eventBar.gameObject.SetActive(true);
            var def = Cfg.FindSeason(st.Season);
            evIcon.sprite = st.Season == Season.Ramadan ? UiSprites.Moon() : UiSprites.Fireworks();
            evTitle.text = def.Name + " - " + def.Tagline;
            var rush = g.GetRushState();
            string sub;
            if (rush.HasValue)
                sub = rush.Value.Active ? "JAM NGABUBURIT! Sisa " + Fmt.MinSec(rush.Value.Seconds) : "Ngabuburit berikutnya " + Fmt.MinSec(rush.Value.Seconds);
            else
                sub = "THR: tip 2x, meja tambahan";
            sub += st.Next != null ? "  |  " + st.Served + "/" + st.Next.Milestone.At + " sajian" : "  |  semua hadiah tercapai";
            evSub.text = sub;
            int claimable = st.Milestones.FindAll(m => m.Reached && !m.Claimed).Count;
            evGift.text = claimable > 0 ? "Hadiah " + claimable : "";
            bool rushing = rush.HasValue && rush.Value.Active;
            glow.color = new Color(1f, 0.6f, 0.2f, rushing ? 0.12f : 0f);
        }

        void SyncSlots()
        {
            var g = ctx.Game;
            foreach (var c in g.Queue) if (!cards.ContainsKey(c.Id)) AddCard(c);
            foreach (var p in placeholders)
            {
                if (p == null) continue;
                p.gameObject.SetActive(false); // Destroy baru berlaku di akhir frame; sembunyikan dulu agar grid tidak menghitungnya
                UnityEngine.Object.Destroy(p.gameObject);
            }
            placeholders.Clear();
            int active = 0;
            foreach (var cv in cards.Values) if (!cv.Leaving) active++;
            for (int i = active; i < g.Slots(); i++)
            {
                var slot = U.Node(cardsArea, "Empty");
                var stroke = U.Stroke(slot, "Stroke", new Color(U.T.Line.r, U.T.Line.g, U.T.Line.b, 0.9f), 36, 4f);
                U.Stretch(stroke.rectTransform, 4, 4, 4, 4);
                var t = U.Label(slot, "Menunggu pelanggan...", 30, U.T.InkSoft, TextAnchor.MiddleCenter);
                U.Stretch(t.rectTransform, 16, 16, 0, 0);
                placeholders.Add(slot);
            }
            foreach (var p in placeholders) p.SetAsLastSibling();
        }

        // ---------- kartu pelanggan ----------

        void AddCard(Customer c)
        {
            var g = ctx.Game;
            var menu = Cfg.FindMenu(c.MenuId);
            var ch = c.CharId != null ? Cfg.FindCharacter(c.CharId) : null;
            bool isEvent = Cfg.IsEventMenu(c.MenuId);

            var slot = U.Node(cardsArea, "Customer" + c.Id);
            var visual = U.Node(slot, "Visual");
            U.Stretch(visual);
            var group = visual.gameObject.AddComponent<CanvasGroup>();

            var bg = U.Card(visual, "Bg", U.T.Surface, 36);
            U.Stretch(bg.rectTransform);
            bg.raycastTarget = true;
            var tap = bg.gameObject.AddComponent<TapTarget>();
            int id = c.Id;
            tap.OnTap = () => { if (ctx.Game.Queue.Exists(x => x.Id == id)) ctx.Game.Tap(id); };
            var stroke = U.Stroke(visual, "Stroke", isEvent ? U.T.Accent : U.T.Line, 36, isEvent ? 6f : 4f);
            U.Stretch(stroke.rectTransform);

            // pelanggan
            // pemegang avatar dianimasikan oleh Hop/Punch; badan di dalamnya bernapas dan bergetar tiap frame
            var holder = U.Node(visual, "AvatarHolder");
            holder.anchorMin = new Vector2(0.01f, 0.04f); holder.anchorMax = new Vector2(0.39f, 0.98f);
            holder.offsetMin = holder.offsetMax = Vector2.zero;
            holder.pivot = new Vector2(0.5f, 0f);
            var avatar = U.Box(holder, "Body", ctx.Art.Person(c.CharId, c.AvatarSeed), Color.white);
            avatar.preserveAspect = true;
            U.Stretch(avatar.rectTransform);
            avatar.rectTransform.pivot = new Vector2(0.5f, 0f);
            var art = holder;
            var body = avatar.rectTransform;

            // wajah suasana hati di dekat kepala pelanggan
            var face = U.Box(visual, "Face", UiSprites.Face(0), Color.white);
            face.preserveAspect = true;
            Place(face.rectTransform, 0.27f, 0.74f, 0.40f, 0.98f);

            // pesanan dipegang di depan pelanggan
            var food = U.Box(visual, "Food", ctx.Art.Food(c.MenuId), Color.white);
            food.preserveAspect = true;
            Place(food.rectTransform, 0.22f, 0.03f, 0.40f, 0.36f);

            // nama
            var name = U.Label(visual, ch != null ? ch.Name : "Pelanggan", 30, U.T.Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            Place(name.rectTransform, 0.43f, 0.80f, 0.80f, 0.97f);
            if (isEvent)
            {
                var tag = U.Card(visual, "Tag", U.T.Accent, 14);
                Place(tag.rectTransform, 0.80f, 0.82f, 0.97f, 0.96f);
                var tt = U.Label(tag.transform, "EVENT", 22, U.T.AccentInk, TextAnchor.MiddleCenter, FontStyle.Bold);
                U.Stretch(tt.rectTransform);
            }

            // balon kata: apa yang dipesan, dan permintaan khususnya
            var bubble = U.Box(visual, "Bubble", UiSprites.Bubble(), BubbleColor(0), true);
            Place(bubble.rectTransform, 0.41f, 0.46f, 0.98f, 0.81f);
            var say = U.Label(bubble.transform, OrderLine(c, menu), 26, U.T.Ink, TextAnchor.MiddleLeft);
            U.Stretch(say.rectTransform, 22, 12, 6, 16);
            say.resizeTextForBestFit = true;
            say.resizeTextMinSize = 16;
            say.resizeTextMaxSize = 26;
            say.verticalOverflow = VerticalWrapMode.Truncate;

            // titik kemajuan memasak
            int need = g.TapsNeeded(c.MenuId);
            var dotsRow = U.Node(visual, "Dots");
            Place(dotsRow, 0.43f, 0.22f, 0.98f, 0.42f);
            U.HBox(dotsRow, 12, 0, TextAnchor.MiddleLeft);
            var dots = new Image[need];
            for (int i = 0; i < need; i++)
            {
                var d = U.Card(dotsRow, "Dot" + i, U.T.Line, 12);
                U.LE(d.rectTransform, prefW: 56, prefH: 26);
                dots[i] = d;
            }

            // tombol pilihan permintaan khusus; titik masak muncul setelah memilih
            RectTransform optionsRow = null;
            if (c.Request != null && c.Choice == null && c.Options != null)
            {
                dotsRow.gameObject.SetActive(false);
                optionsRow = U.Node(visual, "Options");
                Place(optionsRow, 0.41f, 0.20f, 0.98f, 0.44f);
                var hb = U.HBox(optionsRow, 8, 0, TextAnchor.MiddleCenter);
                hb.childForceExpandHeight = true;
                foreach (var opt in c.Options)
                {
                    var req = Cfg.FindRequest(opt);
                    if (req == null) continue;
                    string pick = opt;
                    var b = U.Btn(optionsRow, req.Label, U.T.Accent, U.T.AccentInk, 22, () => ctx.Game.Choose(id, pick), "Opt" + opt);
                    U.LE((RectTransform)b.transform, minW: 0, prefW: 10, flexW: 1);
                    var bt = b.GetComponentInChildren<Text>();
                    bt.rectTransform.offsetMin = new Vector2(4, 2); bt.rectTransform.offsetMax = new Vector2(-4, -2);
                    bt.resizeTextForBestFit = true;
                    bt.resizeTextMinSize = 14;
                    bt.resizeTextMaxSize = 22;
                }
            }

            // kesabaran
            var barBg = U.Card(visual, "Patience", U.T.Line, 14);
            Place(barBg.rectTransform, 0.41f, 0.07f, 0.97f, 0.16f);
            var fill = U.Card(barBg.transform, "Fill", U.T.Good, 14);
            U.Stretch(fill.rectTransform);

            var cv = new CardView
            {
                CustomerId = c.Id, Slot = slot, Visual = visual, Avatar = art, Fill = fill, Dots = dots, Group = group,
                Body = body, Seed = c.Id * 1.7f, Face = face, Bubble = bubble, DotsRow = dotsRow, OptionsRow = optionsRow,
            };
            cards[c.Id] = cv;
            UpdateDots(cv, c);

            // masuk: memantul dari kecil sambil memudar muncul
            group.alpha = 0f;
            Anim.PopIn(visual, 0.38f, 0.7f);
            Anim.Run(Anim.Tween(0.25f, p => { if (group != null) group.alpha = p; }));
        }

        /// <summary>Kalimat pesanan di balon kata, mis. "Bakwan. Sambelnya yang banyak ya!".</summary>
        static string OrderLine(Customer c, MenuItem menu)
        {
            if (string.IsNullOrEmpty(c.RequestText)) return menu.Name + " satu, ya!";
            return menu.Name + ". " + c.RequestText;
        }

        /// <summary>Warna balon: 0 biasa, 1 permintaan dituruti, 2 salah pilih.</summary>
        static Color BubbleColor(int state)
        {
            if (state == 1) return new Color(0.86f, 0.96f, 0.86f);
            if (state == 2) return new Color(1f, 0.87f, 0.84f);
            return new Color(1f, 0.95f, 0.85f);
        }

        /// <summary>Wajah pelanggan dari kesabaran dan pilihan pemain: 0 senang, 1 biasa, 2 gelisah, 3 kecewa.</summary>
        static int MoodOf(Customer c, float ratio)
        {
            if (c.Request != null && c.Choice != null && c.Choice != c.Request) return 3;
            if (ratio < 0.3f) return 2;
            if (c.Request != null && c.Choice == c.Request) return 0;
            return ratio > 0.6f ? 0 : 1;
        }

        static int MoodOf(Reaction r)
        {
            switch (r)
            {
                case Reaction.Senang: return 0;
                case Reaction.Kesal: return 2;
                case Reaction.Kecewa:
                case Reaction.Pergi: return 3;
                default: return 1;
            }
        }

        static void Place(RectTransform rt, float x0, float y0, float x1, float y1)
        {
            rt.anchorMin = new Vector2(x0, y0); rt.anchorMax = new Vector2(x1, y1);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        void UpdateDots(CardView cv, Customer c)
        {
            for (int i = 0; i < cv.Dots.Length; i++) cv.Dots[i].color = i < c.Progress ? U.T.Accent : U.T.Line;
        }

        void RemoveCard(int id, bool served)
        {
            CardView cv;
            if (!cards.TryGetValue(id, out cv)) return;
            cv.Leaving = true;
            // lepas dari tata letak grid supaya kartu lain langsung bergeser rapi
            var le = cv.Slot.gameObject.AddComponent<LayoutElement>();
            le.ignoreLayout = true;
            var vis = cv.Visual;
            var group = cv.Group;
            Vector2 start = vis.anchoredPosition;
            Anim.Run(Anim.Tween(served ? 0.35f : 0.45f, p =>
            {
                if (vis == null) return;
                if (served)
                {
                    float k = 1f + 0.1f * Mathf.Sin(p * Mathf.PI * 0.5f);
                    vis.localScale = new Vector3(k, k, 1f);
                    vis.anchoredPosition = start + new Vector2(0f, 50f * Anim.EaseOutCubic(p));
                }
                else
                {
                    vis.anchoredPosition = start + new Vector2(120f * Anim.EaseInCubic(p), 0f);
                }
                if (group != null) group.alpha = 1f - p;
                if (p >= 1f)
                {
                    cards.Remove(id);
                    UnityEngine.Object.Destroy(cv.Slot.gameObject);
                    SyncSlots();
                }
            }));
            SyncSlots();
        }

        // ---------- event dari game ----------

        public void OnEvent(GameEvent e)
        {
            var g = ctx.Game;
            switch (e.Type)
            {
                case GameEventType.Spawn:
                    SyncSlots();
                    break;
                case GameEventType.Tap:
                {
                    CardView cv;
                    var c = g.Queue.Find(x => x.Id == e.CustomerId);
                    if (c != null && cards.TryGetValue(e.CustomerId, out cv))
                    {
                        UpdateDots(cv, c);
                        Anim.Punch(cv.Visual, 0.06f, 0.14f);
                        Anim.Hop(cv.Avatar, 14f, 0.2f);
                    }
                    break;
                }
                case GameEventType.Choose:
                {
                    CardView cv;
                    if (cards.TryGetValue(e.CustomerId, out cv))
                    {
                        if (cv.OptionsRow != null) cv.OptionsRow.gameObject.SetActive(false);
                        cv.DotsRow.gameObject.SetActive(true);
                        cv.Bubble.color = BubbleColor(e.Ok ? 1 : 2);
                        Vector2 at = ctx.Fx.LocalOf(cv.Visual);
                        if (e.Ok)
                        {
                            Anim.Hop(cv.Avatar, 24f, 0.25f);
                            ctx.Fx.FloatText(at + new Vector2(60, 20), "Pas!", new Color(0.25f, 0.75f, 0.4f), 40);
                        }
                        else
                        {
                            Anim.Punch(cv.Visual, 0.05f, 0.2f);
                            ctx.Fx.FloatText(at + new Vector2(60, 20), "Bukan itu...", U.T.Low, 36);
                        }
                    }
                    break;
                }
                case GameEventType.Serve:
                {
                    CardView cv;
                    if (cards.TryGetValue(e.CustomerId, out cv))
                    {
                        Vector2 at = ctx.Fx.LocalOf(cv.Visual);
                        if (!e.Auto) ctx.Fx.Speech(ctx.Fx.LocalOf(cv.Avatar) + new Vector2(0, 40), e.Comment, UiSprites.Face(MoodOf(e.Reaction)));
                        ctx.Fx.Coins(at, e.Tip > 0 ? 11 : 6);
                        ctx.Fx.FloatText(at + new Vector2(0, 40), "+" + Fmt.Rp(e.Net), e.Tip > 0 ? new Color(1f, 0.78f, 0.2f) : new Color(0.25f, 0.75f, 0.4f));
                        Anim.Hop(cv.Avatar, 40f, 0.3f);
                    }
                    RemoveCard(e.CustomerId, true);
                    break;
                }
                case GameEventType.Leave:
                {
                    CardView cv;
                    if (cards.TryGetValue(e.CustomerId, out cv))
                        ctx.Fx.Speech(ctx.Fx.LocalOf(cv.Avatar) + new Vector2(0, 40), e.Comment, UiSprites.Face(MoodOf(e.Reaction)));
                    RemoveCard(e.CustomerId, false);
                    break;
                }
                case GameEventType.Rush:
                    RefreshEventBar();
                    break;
            }
        }

        /// <summary>Dipanggil tiap frame: bar kesabaran, napas pelanggan, dan getaran saat hampir pergi.</summary>
        public void Frame()
        {
            float time = Time.unscaledTime;
            foreach (var c in ctx.Game.Queue)
            {
                CardView cv;
                if (!cards.TryGetValue(c.Id, out cv) || cv.Leaving) continue;
                float r = Mathf.Clamp01((float)(c.Patience / c.MaxPatience));
                var fr = cv.Fill.rectTransform;
                fr.anchorMax = new Vector2(Mathf.Max(0.02f, r), 1f);
                cv.Fill.color = r > 0.6f ? U.T.Good : r > 0.3f ? U.T.Mid : U.T.Low;
                float shake = r < 0.3f ? Mathf.Sin(time * 38f + cv.Seed) * 3.5f : 0f;
                float breathe = 1f + 0.015f * Mathf.Sin(time * 2.6f + cv.Seed);
                cv.Body.anchoredPosition = new Vector2(shake, 0f);
                cv.Body.localScale = new Vector3(1f, breathe, 1f);
                int mood = MoodOf(c, r);
                if (mood != cv.Mood)
                {
                    cv.Mood = mood;
                    cv.Face.sprite = UiSprites.Face(mood);
                    Anim.Punch(cv.Face.rectTransform, 0.15f, 0.2f);
                }
            }
            if (worker.gameObject.activeSelf) workerRt.anchoredPosition = new Vector2(-70f, 34f + Mathf.Abs(Mathf.Sin(time * 3f)) * 6f);
            if (glow.color.a > 0f)
            {
                var gc = glow.color; gc.a = 0.08f + 0.06f * Mathf.Sin(time * 4f); glow.color = gc;
            }
        }
    }
}
