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
            public RectTransform DotsRow, FryRow, FinishRow;
            public Image FryFill;
            public Text FryLabel;
            public float FryView;
            public readonly Dictionary<string, Button> ExtraButtons = new Dictionary<string, Button>();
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

        // dapur di gambar warung: abang penjual memasak pesanan yang sedang dikerjakan
        RectTransform abangRt, wokRt, wokFoodRt, flameRt, stepRt;
        Image wokFood, flame;
        Text stepText;
        int focusId = -1;
        string wokMenu;
        float stepUntil, sizzleT;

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
            BuildKitchen();
            worker = U.Box(banner, "Worker", null, Color.white);
            workerRt = worker.rectTransform;
            worker.preserveAspect = true;
            U.Fixed(workerRt, new Vector2(1, 0), new Vector2(-70, 34), new Vector2(150, 200));
            workerRt.pivot = new Vector2(0.5f, 0f);
            worker.gameObject.SetActive(false);
        }

        void BuildKitchen()
        {
            var k = U.Node(banner, "Kitchen");
            U.Stretch(k);
            var abang = U.Box(k, "Abang", ctx.Art.Person("abang", 0), Color.white);
            abang.preserveAspect = true;
            abangRt = abang.rectTransform;
            Place(abangRt, 0.06f, 0.12f, 0.30f, 0.66f);
            abangRt.pivot = new Vector2(0.5f, 0f);
            var stove = U.Box(k, "Stove", UiSprites.Stove(), Color.white);
            stove.preserveAspect = true;
            Place(stove.rectTransform, 0.09f, 0.04f, 0.31f, 0.16f);
            flame = U.Box(k, "Flame", UiSprites.Flame(), Color.white);
            flame.preserveAspect = true;
            flameRt = flame.rectTransform;
            Place(flameRt, 0.15f, 0.12f, 0.25f, 0.23f);
            flameRt.pivot = new Vector2(0.5f, 0f);
            var wok = U.Box(k, "Wok", UiSprites.Wok(), Color.white);
            wok.preserveAspect = true;
            wokRt = wok.rectTransform;
            Place(wokRt, 0.08f, 0.19f, 0.32f, 0.37f);
            wokFood = U.Box(k, "WokFood", null, Color.white);
            wokFood.preserveAspect = true;
            wokFoodRt = wokFood.rectTransform;
            Place(wokFoodRt, 0.155f, 0.27f, 0.245f, 0.41f);
            wokFood.gameObject.SetActive(false);

            var step = U.Box(k, "Step", UiSprites.Bubble(), Color.white, true);
            stepRt = step.rectTransform;
            Place(stepRt, 0.02f, 0.66f, 0.46f, 0.92f);
            stepText = U.Label(stepRt, "", 26, U.T.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            U.Stretch(stepText.rectTransform, 14, 14, 4, 14);
            stepText.resizeTextForBestFit = true;
            stepText.resizeTextMinSize = 14;
            stepText.resizeTextMaxSize = 26;
            stepRt.gameObject.SetActive(false);
            flame.gameObject.SetActive(false);
        }

        void Say(string text, float seconds = 1.6f)
        {
            stepText.text = text;
            stepRt.gameObject.SetActive(true);
            stepUntil = Time.unscaledTime + seconds;
            Anim.Punch(stepRt, 0.08f, 0.18f);
        }

        void ShowInWok(Customer c)
        {
            focusId = c.Id;
            if (wokMenu != c.MenuId)
            {
                wokMenu = c.MenuId;
                wokFood.sprite = ctx.Art.Food(c.MenuId);
            }
            wokFood.gameObject.SetActive(true);
        }

        void KitchenPrep(Customer c)
        {
            var menu = Cfg.FindMenu(c.MenuId);
            ShowInWok(c);
            string text;
            if (Cfg.IsGorengan(c.MenuId)) text = "Celup adonan " + menu.Name.ToLowerInvariant() + "...";
            else if (!Cfg.NeedsHeat(c.MenuId)) text = (Cfg.FindExtra("gula").Fits(c.MenuId) ? "Seduh " : "Siapkan ") + menu.Name.ToLowerInvariant() + "...";
            else text = "Siapkan bahan " + menu.Name.ToLowerInvariant() + "...";
            Say(text);
            Anim.Hop(abangRt, 18f, 0.22f);
        }

        void KitchenFry(Customer c)
        {
            var menu = Cfg.FindMenu(c.MenuId);
            ShowInWok(c);
            string verb = Cfg.IsGorengan(c.MenuId) ? "Goreng " : "Masak ";
            Say(verb + menu.Name.ToLowerInvariant() + (c.Garing ? ", yang lama biar garing!" : "... angkat saat hijau!"), 2.4f);
            Anim.Punch(wokRt, 0.12f, 0.2f);
            ctx.Fx.Burst(ctx.Fx.LocalOf(wokRt), UiSprites.Circle(), 8, 220f, 14f, 0.5f, new Color(1f, 0.9f, 0.6f));
        }

        void KitchenFinish(Customer c, Cook cook)
        {
            ShowInWok(c);
            string text;
            if (cook == Cook.Pas) text = c.Garing ? "Angkat! Garing pas!" : "Angkat! Matang pas!";
            else if (cook == Cook.Mentah) text = c.Garing ? "Yah, kurang garing..." : "Waduh, masih mentah...";
            else if (cook == Cook.Gosong) text = "Aduh, gosong!";
            else text = "Siap!";
            Say(text + " Tambah apa?", 2.2f);
            Anim.Hop(abangRt, 26f, 0.28f);
            Anim.Hop(wokFoodRt, 40f, 0.35f);
        }

        void KitchenExtra(int customerId, ExtraDef ex, bool ok)
        {
            if (ex == null) return;
            focusId = customerId;
            Say(ex.Id == "sambal" ? "Tambah sambal!" : ex.Id == "gula" ? "Tambah gula!" : "Dibungkus rapi!", 1.4f);
            Anim.Hop(abangRt, 16f, 0.2f);
            Vector2 at = ctx.Fx.LocalOf(wokFoodRt);
            Color tint = ex.Id == "sambal" ? new Color(0.85f, 0.15f, 0.1f) : ex.Id == "gula" ? Color.white : new Color(0.75f, 0.55f, 0.3f);
            ctx.Fx.Burst(at, UiSprites.Circle(), 10, 180f, 16f, 0.6f, tint);
        }

        void KitchenServed(int customerId)
        {
            if (customerId != focusId) return;
            Say("Silakan, selamat menikmati!", 1.2f);
            Anim.Hop(abangRt, 20f, 0.25f);
            wokFood.gameObject.SetActive(false);
            focusId = -1;
        }

        /// <summary>Animasi dapur tiap frame: api, warna gorengan sesuai kematangan, dan desis minyak.</summary>
        void KitchenFrame(float time)
        {
            var g = ctx.Game;
            Customer c = focusId >= 0 ? g.Queue.Find(x => x.Id == focusId) : null;
            if (c == null)
            {
                // fokus ke pesanan lain yang masih di wajan, kalau ada
                foreach (var x in g.Queue) if (x.Frying && (c == null || x.Doneness > c.Doneness)) c = x;
                if (c != null) ShowInWok(c);
                else if (focusId >= 0) { focusId = -1; wokFood.gameObject.SetActive(false); }
            }

            bool frying = c != null && c.Frying;
            flame.gameObject.SetActive(frying);
            if (frying)
            {
                float f = 1f + 0.12f * Mathf.Sin(time * 22f) + 0.06f * Mathf.Sin(time * 37f);
                flameRt.localScale = new Vector3(1f, f, 1f);
                wokRt.anchoredPosition = new Vector2(Mathf.Sin(time * 18f) * 2f, 0f);
                abangRt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(time * 6f) * 3f);
                wokFoodRt.anchoredPosition = new Vector2(0f, Mathf.Abs(Mathf.Sin(time * 9f)) * 6f);
                sizzleT -= Time.unscaledDeltaTime;
                if (sizzleT <= 0f)
                {
                    sizzleT = 0.18f;
                    ctx.Fx.Burst(ctx.Fx.LocalOf(wokRt) + new Vector2(0f, 20f), UiSprites.Circle(), 2, 90f, 10f, 0.45f, new Color(1f, 1f, 0.9f, 0.9f));
                }
            }
            else
            {
                wokRt.anchoredPosition = Vector2.zero;
                abangRt.localRotation = Quaternion.identity;
                wokFoodRt.anchoredPosition = Vector2.zero;
            }
            if (c != null && wokFood.gameObject.activeSelf) wokFood.color = FoodTint(c);
            if (stepRt.gameObject.activeSelf && time > stepUntil && !frying) stepRt.gameObject.SetActive(false);
        }

        /// <summary>Warna gorengan: pucat saat mentah, normal saat pas, menghitam saat gosong.</summary>
        static Color FoodTint(Customer c)
        {
            if (!Cfg.NeedsHeat(c.MenuId)) return Color.white;
            if (!c.Frying && !c.Finishing) return new Color(1f, 0.95f, 0.75f, 0.85f); // adonan
            double min, burn;
            Cfg.CookZone(c.Garing, out min, out burn);
            float d = (float)c.Doneness;
            var pale = new Color(1f, 0.95f, 0.75f);
            var dark = new Color(0.3f, 0.18f, 0.1f);
            if (d < min) return Color.Lerp(pale, Color.white, d / (float)min);
            if (d <= burn) return Color.white;
            return Color.Lerp(Color.white, dark, (d - (float)burn) / 0.3f);
        }

        void BuildHint()
        {
            hint = U.Node(root, "Hint");
            U.LE(hint, prefH: 56);
            var t = U.Label(hint, "Masak, angkat saat hijau, turuti permintaan, lalu sajikan!", 30, U.T.InkSoft, TextAnchor.MiddleCenter);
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

            // bar kematangan saat di wajan: angkat ketika jarum di daerah hijau
            double zMin, zBurn;
            Cfg.CookZone(c.Garing, out zMin, out zBurn);
            float view = (float)zBurn + 0.25f;
            var fryRow = U.Node(visual, "Fry");
            Place(fryRow, 0.43f, 0.24f, 0.98f, 0.42f);
            var fryBg = U.Card(fryRow, "Bg", U.T.Line, 12);
            U.Stretch(fryBg.rectTransform);
            var zone = U.Card(fryRow, "Zone", new Color(0.25f, 0.75f, 0.4f, 0.45f), 12);
            Place(zone.rectTransform, (float)zMin / view, 0f, (float)zBurn / view, 1f);
            var fryFill = U.Card(fryRow, "Fill", U.T.Mid, 12);
            Place(fryFill.rectTransform, 0f, 0f, 0.02f, 1f);
            var fryLabel = U.Label(fryRow, c.Garing ? "Garing: goreng lebih lama!" : "Angkat saat hijau!", 20, U.T.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            U.Stretch(fryLabel.rectTransform, 6, 6, 0, 0);
            fryLabel.resizeTextForBestFit = true;
            fryLabel.resizeTextMinSize = 12;
            fryLabel.resizeTextMaxSize = 20;
            fryRow.gameObject.SetActive(false);

            // langkah akhir: tambahan yang cocok untuk menu ini, lalu sajikan
            var finishRow = U.Node(visual, "Finish");
            Place(finishRow, 0.41f, 0.20f, 0.98f, 0.44f);
            var hb = U.HBox(finishRow, 6, 0, TextAnchor.MiddleCenter);
            hb.childForceExpandHeight = true;
            var extraButtons = new Dictionary<string, Button>();
            foreach (var ex in Cfg.Extras)
            {
                if (!ex.Fits(c.MenuId)) continue;
                string exId = ex.Id;
                var b = U.Btn(finishRow, ex.Label, U.T.Accent, U.T.AccentInk, 22, () => ctx.Game.AddExtra(id, exId), "Extra" + exId);
                FitButton(b);
                extraButtons[exId] = b;
            }
            var serveBtn = U.Btn(finishRow, "Sajikan", U.T.Good, Color.white, 22, () => { if (ctx.Game.Queue.Exists(x => x.Id == id)) ctx.Game.Tap(id); }, "Serve");
            FitButton(serveBtn);
            finishRow.gameObject.SetActive(false);

            // kesabaran
            var barBg = U.Card(visual, "Patience", U.T.Line, 14);
            Place(barBg.rectTransform, 0.41f, 0.07f, 0.97f, 0.16f);
            var fill = U.Card(barBg.transform, "Fill", U.T.Good, 14);
            U.Stretch(fill.rectTransform);

            var cv = new CardView
            {
                CustomerId = c.Id, Slot = slot, Visual = visual, Avatar = art, Fill = fill, Dots = dots, Group = group,
                Body = body, Seed = c.Id * 1.7f, Face = face, Bubble = bubble, DotsRow = dotsRow,
                FryRow = fryRow, FryFill = fryFill, FryLabel = fryLabel, FryView = view, FinishRow = finishRow,
            };
            foreach (var kv in extraButtons) cv.ExtraButtons[kv.Key] = kv.Value;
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

        static void FitButton(Button b)
        {
            U.LE((RectTransform)b.transform, minW: 0, prefW: 10, flexW: 1);
            var t = b.GetComponentInChildren<Text>();
            t.rectTransform.offsetMin = new Vector2(4, 2); t.rectTransform.offsetMax = new Vector2(-4, -2);
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 12;
            t.resizeTextMaxSize = 22;
        }

        /// <summary>Wajah pelanggan dari kesabaran dan hasil masakan: 0 senang, 1 biasa, 2 gelisah, 3 kecewa.</summary>
        static int MoodOf(Customer c, float ratio)
        {
            if (c.Cooked == Cook.Mentah || c.Cooked == Cook.Gosong || Game.WrongExtra(c) != null) return 3;
            if (ratio < 0.3f) return 2;
            if (c.Request != null && Game.RequestMet(c)) return 0;
            if (c.Frying) return ratio > 0.45f ? 0 : 1; // senang melihat pesanannya dimasak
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
                    if (c != null) KitchenPrep(c);
                    break;
                }
                case GameEventType.Fry:
                {
                    CardView cv;
                    if (cards.TryGetValue(e.CustomerId, out cv))
                    {
                        cv.DotsRow.gameObject.SetActive(false);
                        cv.FryRow.gameObject.SetActive(true);
                    }
                    var c = g.Queue.Find(x => x.Id == e.CustomerId);
                    if (c != null) KitchenFry(c);
                    break;
                }
                case GameEventType.Finish:
                {
                    CardView cv;
                    var c = g.Queue.Find(x => x.Id == e.CustomerId);
                    if (cards.TryGetValue(e.CustomerId, out cv))
                    {
                        cv.DotsRow.gameObject.SetActive(false);
                        cv.FryRow.gameObject.SetActive(false);
                        cv.FinishRow.gameObject.SetActive(true);
                        Anim.PopIn(cv.FinishRow, 0.25f, 0.8f);
                        if (e.Cook == Cook.Mentah || e.Cook == Cook.Gosong) cv.Bubble.color = BubbleColor(2);
                    }
                    if (c != null) KitchenFinish(c, e.Cook);
                    break;
                }
                case GameEventType.Extra:
                {
                    CardView cv;
                    var ex = Cfg.FindExtra(e.ExtraId);
                    if (cards.TryGetValue(e.CustomerId, out cv))
                    {
                        Button b;
                        if (cv.ExtraButtons.TryGetValue(e.ExtraId, out b))
                        {
                            b.interactable = false;
                            ((Image)b.targetGraphic).color = e.Ok ? new Color(0.25f, 0.75f, 0.4f) : U.T.Low;
                            var bt = b.GetComponentInChildren<Text>();
                            bt.text = ex != null ? ex.Done : e.ExtraId;
                            bt.color = Color.white;
                        }
                        cv.Bubble.color = BubbleColor(e.Ok ? 1 : 2);
                        if (e.Ok) Anim.Hop(cv.Avatar, 24f, 0.25f); else Anim.Punch(cv.Visual, 0.05f, 0.2f);
                    }
                    KitchenExtra(e.CustomerId, ex, e.Ok);
                    break;
                }
                case GameEventType.Serve:
                {
                    CardView cv;
                    if (cards.TryGetValue(e.CustomerId, out cv))
                    {
                        Vector2 at = ctx.Fx.LocalOf(cv.Visual);
                        if (!e.Auto) KitchenServed(e.CustomerId);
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
                if (c.Frying)
                {
                    float d = Mathf.Clamp((float)c.Doneness / cv.FryView, 0.02f, 1f);
                    cv.FryFill.rectTransform.anchorMax = new Vector2(d, 1f);
                    var cook = Cfg.CookOf(c.Doneness, c.Garing);
                    cv.FryFill.color = cook == Cook.Pas ? U.T.Good : cook == Cook.Gosong ? new Color(0.35f, 0.2f, 0.12f) : U.T.Mid;
                    if (cook == Cook.Gosong) cv.FryLabel.text = "Gosong! Angkat!";
                    else if (cook == Cook.Pas) cv.FryLabel.text = "ANGKAT SEKARANG!";
                }
                int mood = MoodOf(c, r);
                if (mood != cv.Mood)
                {
                    cv.Mood = mood;
                    cv.Face.sprite = UiSprites.Face(mood);
                    Anim.Punch(cv.Face.rectTransform, 0.15f, 0.2f);
                }
            }
            KitchenFrame(time);
            if (worker.gameObject.activeSelf) workerRt.anchoredPosition = new Vector2(-70f, 34f + Mathf.Abs(Mathf.Sin(time * 3f)) * 6f);
            if (glow.color.a > 0f)
            {
                var gc = glow.color; gc.a = 0.08f + 0.06f * Mathf.Sin(time * 4f); glow.color = gc;
            }
        }
    }
}
