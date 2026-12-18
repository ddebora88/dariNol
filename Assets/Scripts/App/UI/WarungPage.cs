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
            public Image Fill, Face, Bubble, Food, Sambal, Sugar, Stroke;
            public Color StrokeColor;
            public Text Say;
            public Image[] Dots;
            public RectTransform DotsRow, FryRow, FinishRow;
            public Image ChipBg;
            public Text Chip;
            public string ChipKey;
            public Image FryFill;
            public Text FryLabel;
            public float FryView;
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
        RectTransform abangRt, counterRt, wokRt, wokFoodRt, flameRt, stepRt, bigBar, panel;
        Image wokFood, wokSambal, wokSugar, flame, bigZone, bigFill;
        Text stepText, bigLabel;
        RectTransform bigGaring;   // tanda api "GARING" di samping bar kematangan
        Image bigZoneFlame;
        readonly Dictionary<string, Button> panelButtons = new Dictionary<string, Button>();
        int focusId = -1, kitchenStage;
        string panelKey;
        float stepUntil, sizzleT, bigView = 1.25f;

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
            BuildCoach();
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
            BuildKitchen();
            var frame = U.Stroke(banner, "Frame", U.T.Line, 36, 6f);
            U.Stretch(frame.rectTransform);
            worker = U.Box(banner, "Worker", null, Color.white);
            workerRt = worker.rectTransform;
            worker.preserveAspect = true;
            U.Fixed(workerRt, new Vector2(1, 0), new Vector2(-70, 34), new Vector2(150, 200));
            workerRt.pivot = new Vector2(0.5f, 0f);
            worker.gameObject.SetActive(false);
        }

        // ---------- dapur: abang penjual memasak di gerobak ----------

        const float SceneW = 540f, SceneH = 300f; // ukuran gambar warung (Scenery.W/H)

        /// <summary>Menaruh elemen memakai koordinat piksel gambar warung (y ke bawah).</summary>
        static void PlaceScene(RectTransform rt, float x0, float yTop, float x1, float yBottom)
        {
            Place(rt, x0 / SceneW, 1f - yBottom / SceneH, x1 / SceneW, 1f - yTop / SceneH);
        }

        static Image Img(Transform parent, string name, Sprite sprite)
        {
            var i = U.Box(parent, name, sprite, Color.white);
            i.preserveAspect = true;
            return i;
        }

        void BuildKitchen()
        {
            var k = U.Node(banner, "Kitchen");
            U.Stretch(k);
            abangRt = Img(k, "Abang", ctx.Art.Person("abang", 0)).rectTransform;
            abangRt.pivot = new Vector2(0.5f, 0f);
            var counter = Img(k, "Counter", UiSprites.Counter());
            counter.preserveAspect = false; // harus pas menutupi badan gerobak di gambar warung
            counterRt = counter.rectTransform;
            flame = Img(k, "Flame", UiSprites.Flame());
            flameRt = flame.rectTransform;
            flameRt.pivot = new Vector2(0.5f, 0f);
            var wok = Img(k, "Wok", UiSprites.Wok());
            wokRt = wok.rectTransform;
            wokFood = Img(k, "WokFood", null);
            wokFoodRt = wokFood.rectTransform;
            wokSambal = Img(wokFoodRt, "Sambal", UiSprites.SambalTop());
            U.Stretch(wokSambal.rectTransform);
            wokSugar = Img(wokFoodRt, "Gula", UiSprites.SugarTop());
            U.Stretch(wokSugar.rectTransform);
            wokFood.gameObject.SetActive(false);
            flame.gameObject.SetActive(false);

            // wajan bisa diketuk untuk mengangkat gorengan
            wok.raycastTarget = true;
            wok.gameObject.AddComponent<TapTarget>().OnTap = KitchenTap;

            // balon kata langkah yang sedang dikerjakan
            var step = U.Box(k, "Step", UiSprites.Bubble(), Color.white, true);
            stepRt = step.rectTransform;
            stepText = U.Label(stepRt, "", 28, U.T.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            U.Stretch(stepText.rectTransform, 14, 14, 4, 14);
            stepText.resizeTextForBestFit = true;
            stepText.resizeTextMinSize = 14;
            stepText.resizeTextMaxSize = 28;
            stepRt.gameObject.SetActive(false);

            // bar kematangan besar
            bigBar = U.Node(k, "BigBar");
            PlaceScene(bigBar, 180, 8, 528, 40);
            var bg = U.Card(bigBar, "Bg", new Color(1f, 1f, 1f, 0.9f), 16);
            U.Stretch(bg.rectTransform);
            bg.raycastTarget = true;
            bg.gameObject.AddComponent<TapTarget>().OnTap = KitchenTap;
            bigZone = U.Card(bigBar, "Zone", new Color(0.25f, 0.75f, 0.4f, 0.55f), 16);
            bigFill = U.Card(bigBar, "Fill", U.T.Mid, 16);
            Place(bigFill.rectTransform, 0f, 0f, 0.02f, 1f);
            var stroke = U.Stroke(bigBar, "Stroke", U.T.Ink, 16, 4f);
            U.Stretch(stroke.rectTransform);
            bigLabel = U.Label(bigBar, "", 28, U.T.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            U.Stretch(bigLabel.rectTransform, 10, 10, 0, 0);
            bigLabel.resizeTextForBestFit = true;
            bigLabel.resizeTextMinSize = 14;
            bigLabel.resizeTextMaxSize = 28;
            bigZoneFlame = Img(bigZone.rectTransform, "Flame", UiSprites.Flame());
            ZoneFlame(bigZoneFlame.rectTransform);
            bigBar.gameObject.SetActive(false);

            // pesanan garing: tanda api besar di kiri bar, supaya jelas harus digoreng lebih lama
            bigGaring = U.Node(k, "Garing");
            PlaceScene(bigGaring, 92, 0, 174, 48);
            var gBg = U.Card(bigGaring, "Bg", new Color(1f, 0.55f, 0.2f), 16);
            U.Stretch(gBg.rectTransform);
            var gStroke = U.Stroke(bigGaring, "Stroke", U.T.Ink, 16, 4f);
            U.Stretch(gStroke.rectTransform);
            var gIcon = Img(bigGaring, "Icon", UiSprites.Flame());
            Place(gIcon.rectTransform, 0.04f, 0.08f, 0.40f, 0.92f);
            var gText = U.Label(bigGaring, "GARING", 24, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            Place(gText.rectTransform, 0.38f, 0f, 0.98f, 1f);
            gText.resizeTextForBestFit = true;
            gText.resizeTextMinSize = 10;
            gText.resizeTextMaxSize = 24;
            bigGaring.gameObject.SetActive(false);

            // tombol langkah akhir besar di bawah gerobak
            panel = U.Node(k, "FinishPanel");
            PlaceScene(panel, 16, 250, 524, 296);
            var hb = U.HBox(panel, 14, 0, TextAnchor.MiddleCenter);
            hb.childForceExpandHeight = true;
            foreach (var ex in Cfg.Extras)
            {
                string exId = ex.Id;
                var b = U.Btn(panel, ex.Label, U.T.Accent, U.T.AccentInk, 34, () => { if (focusId >= 0) ctx.Game.AddExtra(focusId, exId); }, "Extra" + exId);
                U.LE((RectTransform)b.transform, minW: 0, prefW: 10, flexW: 1);
                // ikon sama dengan tanda permintaan di balon kata pelanggan
                var bIcon = U.Box(b.transform, "Icon", UiSprites.RequestIcon(exId), Color.white);
                bIcon.preserveAspect = true;
                bIcon.raycastTarget = false;
                Place(bIcon.rectTransform, 0.03f, 0.08f, 0.33f, 0.92f);
                var bText = b.GetComponentInChildren<Text>();
                Place(bText.rectTransform, 0.31f, 0.04f, 0.98f, 0.96f);
                bText.resizeTextForBestFit = true;
                bText.resizeTextMinSize = 14;
                bText.resizeTextMaxSize = 34;
                panelButtons[exId] = b;
            }
            // pesanan salah (mentah, gosong, salah tambahan): buang dan masak ulang
            panelRedo = U.Btn(panel, "Ulangi", U.T.Low, Color.white, 34, () =>
            {
                if (focusId < 0) return;
                var r = ctx.Game.Redo(focusId);
                if (!r.Ok) Say(r.Reason, 1.6f);
            }, "Redo");
            U.LE((RectTransform)panelRedo.transform, minW: 0, prefW: 10, flexW: 1);
            var redoText = panelRedo.GetComponentInChildren<Text>();
            redoText.resizeTextForBestFit = true;
            redoText.resizeTextMinSize = 14;
            redoText.resizeTextMaxSize = 34;
            panelRedo.gameObject.SetActive(false);
            var serve = panelServe = U.Btn(panel, "Sajikan", U.T.Good, Color.white, 34, () => { if (focusId >= 0) ctx.Game.Tap(focusId); }, "Serve");
            U.LE((RectTransform)serve.transform, minW: 0, prefW: 10, flexW: 1.3f);
            panel.gameObject.SetActive(false);
            LayoutKitchen(1);
        }

        /// <summary>
        /// Tahap 1: abang berdiri di belakang gerobak, di samping etalase gorengan (badan gerobak digambar ulang di depannya).
        /// Tahap lain: gerobak kecil sendiri di sisi kiri, supaya tidak menutupi bangunan.
        /// </summary>
        void LayoutKitchen(int stage)
        {
            kitchenStage = stage;
            float cx = stage == 1 ? 270f : 100f;  // tengah gerobak
            float ct = stage == 1 ? 146f : 166f;  // tinggi permukaan meja gerobak
            float ax = stage == 1 ? 300f : cx;   // abang dan wajan; tahap 1 bergeser ke kanan, etalase gorengan di kiri
            PlaceScene(abangRt, ax - 49, ct - 106, ax + 49, ct + 24);
            PlaceScene(counterRt, cx - 102, ct - 4, cx + 102, ct + 78); // gerobak 196x74 + tepi 4
            PlaceScene(flameRt, ax - 18, ct - 14, ax + 18, ct + 6);
            PlaceScene(wokRt, ax - 45, ct - 28, ax + 45, ct + 17);
            PlaceScene(wokFoodRt, ax - 19, ct - 40, ax + 19, ct - 4);
            if (stage == 1) PlaceScene(stepRt, 6, 44, 166, 104);
            else PlaceScene(stepRt, cx + 54, ct - 120, cx + 244, ct - 62);
        }

        /// <summary>
        /// Ketukan pada kartu pelanggan: menjalankan langkah masak berikutnya. Kalau pesanannya sudah di langkah akhir,
        /// ketukan hanya memilih pesanan itu supaya tombol di gerobak bekerja untuknya (menyajikan lewat tombol Sajikan).
        /// </summary>
        void TapCard(int id)
        {
            var c = ctx.Game.Queue.Find(x => x.Id == id);
            if (c == null) return;
            if (c.Finishing)
            {
                bool changed = focusId != id;
                Focus(c);
                if (changed)
                {
                    Say("Pesanan " + Cfg.FindMenu(c.MenuId).Name.ToLowerInvariant() + ": tambah apa?", 1.4f);
                    ctx.Audio.Click();
                }
                CardView cv;
                if (cards.TryGetValue(id, out cv)) Anim.Punch(cv.Visual, 0.04f, 0.12f);
                return;
            }
            ctx.Game.Tap(id);
        }

        void KitchenTap()
        {
            var c = focusId >= 0 ? ctx.Game.Queue.Find(x => x.Id == focusId) : null;
            if (c != null && c.Frying) ctx.Game.Tap(c.Id);
        }

        void Say(string text, float seconds = 1.6f)
        {
            stepText.text = text;
            stepRt.gameObject.SetActive(true);
            stepUntil = Time.unscaledTime + seconds;
            Anim.Punch(stepRt, 0.08f, 0.18f);
        }

        void Focus(Customer c)
        {
            if (focusId != c.Id)
            {
                focusId = c.Id;
                double min, burn;
                Cfg.CookZone(c.Garing, out min, out burn);
                bigView = (float)burn + 0.25f;
                Place(bigZone.rectTransform, (float)min / bigView, 0f, (float)burn / bigView, 1f);
                bigZoneFlame.gameObject.SetActive(c.Garing);
            }
            wokFood.gameObject.SetActive(true);
            ApplyExtras(wokFood, wokSambal, wokSugar, c);
            panelKey = null;
        }

        /// <summary>Tampilan pesanan sesuai tambahan: sambal di atasnya, kilau gula, atau kantong kertas.</summary>
        void ApplyExtras(Image food, Image sambal, Image sugar, Customer c)
        {
            bool bag = c.Added.Contains("bungkus");
            food.sprite = bag ? UiSprites.Bag() : ctx.Art.Food(c.MenuId);
            sambal.gameObject.SetActive(!bag && c.Added.Contains("sambal"));
            sugar.gameObject.SetActive(!bag && c.Added.Contains("gula"));
        }

        void KitchenPrep(Customer c)
        {
            var menu = Cfg.FindMenu(c.MenuId);
            Focus(c);
            string name = menu.Name.ToLowerInvariant();
            string text;
            if (Cfg.IsGorengan(c.MenuId)) text = "Celup adonan " + name + "...";
            else if (!Cfg.NeedsHeat(c.MenuId)) text = (Cfg.FindExtra("gula").Fits(c.MenuId) ? "Seduh " : "Siapkan ") + name + "...";
            else text = "Siapkan bahan " + name + "...";
            Say(text);
            Anim.Hop(abangRt, 18f, 0.22f);
        }

        void KitchenFry(Customer c)
        {
            var menu = Cfg.FindMenu(c.MenuId);
            Focus(c);
            string verb = Cfg.IsGorengan(c.MenuId) ? "Goreng " : "Masak ";
            Say(verb + menu.Name.ToLowerInvariant() + (c.Garing ? ", yang lama biar garing!" : "..."), 2.4f);
            Anim.Punch(wokRt, 0.12f, 0.2f);
            ctx.Fx.Burst(ctx.Fx.LocalOf(wokRt), UiSprites.Circle(), 8, 220f, 14f, 0.5f, new Color(1f, 0.9f, 0.6f));
        }

        void KitchenFinish(Customer c, Cook cook)
        {
            Focus(c);
            string text;
            if (cook == Cook.Pas) text = c.Garing ? "Angkat! Garing pas!" : "Angkat! Matang pas!";
            else if (cook == Cook.Mentah) text = c.Garing ? "Yah, kurang garing..." : "Waduh, masih mentah...";
            else if (cook == Cook.Gosong) text = "Aduh, gosong!";
            else text = "Siap!";
            Say(text, 2.2f);
            Anim.Hop(abangRt, 26f, 0.28f);
            Anim.Hop(wokFoodRt, 40f, 0.35f);
        }

        void KitchenExtra(Customer c, ExtraDef ex)
        {
            if (ex == null || c == null) return;
            Focus(c);
            Say(ex.Id == "sambal" ? "Tuang sambal!" : ex.Id == "gula" ? "Tambah gula!" : "Dibungkus rapi!", 1.4f);
            Anim.Hop(abangRt, 16f, 0.2f);
            Anim.Punch(wokFoodRt, 0.25f, 0.25f);
            Vector2 at = ctx.Fx.LocalOf(wokFoodRt);
            Color tint = ex.Id == "sambal" ? new Color(0.85f, 0.15f, 0.1f) : ex.Id == "gula" ? Color.white : new Color(0.75f, 0.55f, 0.3f);
            ctx.Fx.Burst(at + new Vector2(0f, 60f), UiSprites.Circle(), 12, 160f, 16f, 0.6f, tint);
        }

        void KitchenRedo(Customer c)
        {
            Focus(c);
            Say("Buang, masak ulang!", 1.6f);
            Anim.Hop(abangRt, 22f, 0.25f);
            ApplyExtras(wokFood, wokSambal, wokSugar, c);
            wokFood.gameObject.SetActive(false);
            panelKey = null;
        }

        void KitchenServed(int customerId)
        {
            if (customerId != focusId) return;
            Say("Silakan, selamat menikmati!", 1.2f);
            Anim.Hop(abangRt, 20f, 0.25f);
            wokFood.gameObject.SetActive(false);
            focusId = -1;
            panelKey = null;
        }

        /// <summary>Menyesuaikan tombol langkah akhir dengan pesanan yang sedang dipegang abang.</summary>
        void RefreshPanel(Customer c)
        {
            bool show = c != null && c.Finishing;
            string key = show ? c.Id + ":" + string.Join(",", c.Added.ToArray()) : "-";
            if (key == panelKey) return;
            bool wasShown = panel.gameObject.activeSelf;
            panelKey = key;
            panel.gameObject.SetActive(show);
            if (!show) return;
            foreach (var kv in panelButtons)
            {
                var ex = Cfg.FindExtra(kv.Key);
                var b = kv.Value;
                b.gameObject.SetActive(ex.Fits(c.MenuId));
                bool added = c.Added.Contains(kv.Key);
                var req = c.Request != null ? Cfg.FindRequest(c.Request) : null;
                bool wanted = req != null && req.Extra == kv.Key;
                b.interactable = !added;
                // hijau = memang diminta, merah = tidak diminta (sama dengan warna balon kata pelanggan)
                ((Image)b.targetGraphic).color = !added ? U.T.Accent : wanted ? new Color(0.25f, 0.75f, 0.4f) : U.T.Low;
                var t = b.GetComponentInChildren<Text>();
                t.text = added ? ex.Done : ex.Label;
                t.color = added ? Color.white : U.T.AccentInk;
            }
            bool redo = Game.NeedsRedo(c);
            bool wasRedo = panelRedo.gameObject.activeSelf;
            panelRedo.gameObject.SetActive(redo);
            if (redo && !wasRedo && wasShown) Anim.PopIn((RectTransform)panelRedo.transform, 0.25f, 0.6f);
            // masih ada yang salah atau kurang = disajikan tanpa tip; beri tahu di tombolnya
            var st = panelServe.GetComponentInChildren<Text>();
            st.text = Game.Problem(c) != null ? "Sajikan\n(tanpa tip)" : "Sajikan";
            st.resizeTextForBestFit = true;
            st.resizeTextMinSize = 14;
            st.resizeTextMaxSize = 34;
            if (!wasShown) Anim.PopIn(panel, 0.25f, 0.8f);
        }

        /// <summary>Animasi dapur tiap frame: api, warna gorengan, desis minyak, bar besar, dan tombol akhir.</summary>
        void KitchenFrame(float time)
        {
            var g = ctx.Game;
            if ((g.State.Stage == 1) != (kitchenStage == 1)) LayoutKitchen(g.State.Stage);
            Customer c = focusId >= 0 ? g.Queue.Find(x => x.Id == focusId) : null;
            if (c == null)
            {
                // pindah ke pesanan lain yang masih di wajan atau menunggu disajikan
                foreach (var x in g.Queue) if (x.Frying && (c == null || x.Doneness > c.Doneness)) c = x;
                if (c == null) foreach (var x in g.Queue) if (x.Finishing) { c = x; break; }
                if (c != null) Focus(c);
                else if (focusId >= 0) { focusId = -1; wokFood.gameObject.SetActive(false); }
            }

            bool frying = c != null && c.Frying;
            flame.gameObject.SetActive(frying);
            bigBar.gameObject.SetActive(frying);
            bool garing = frying && c.Garing;
            if (bigGaring.gameObject.activeSelf != garing)
            {
                bigGaring.gameObject.SetActive(garing);
                if (garing) Anim.PopIn(bigGaring, 0.25f, 0.6f);
            }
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
                float d = Mathf.Clamp((float)c.Doneness / bigView, 0.02f, 1f);
                bigFill.rectTransform.anchorMax = new Vector2(d, 1f);
                var cook = Cfg.CookOf(c.Doneness, c.Garing);
                bigFill.color = cook == Cook.Pas ? U.T.Good : cook == Cook.Gosong ? new Color(0.35f, 0.2f, 0.12f) : U.T.Mid;
                bigLabel.text = cook == Cook.Pas ? "ANGKAT SEKARANG! (ketuk wajan)" : cook == Cook.Gosong ? "Gosong! Angkat!" : c.Garing ? "Goreng lebih lama, tunggu hijau..." : "Tunggu sampai hijau...";
                bigLabel.color = cook == Cook.Gosong ? Color.white : U.T.Ink;
            }
            else
            {
                wokRt.anchoredPosition = Vector2.zero;
                abangRt.localRotation = Quaternion.identity;
                wokFoodRt.anchoredPosition = Vector2.zero;
            }
            if (c != null && wokFood.gameObject.activeSelf) wokFood.color = c.Added.Contains("bungkus") ? Color.white : FoodTint(c);
            RefreshPanel(c);
            if (stepRt.gameObject.activeSelf && time > stepUntil) stepRt.gameObject.SetActive(false);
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

        // ---------- tutorial memasak ----------

        RectTransform coach, arrow;
        Text coachText, coachStep;
        Button coachOk;
        int tutStep = -1;
        string tutNote = "";
        float tutSpawnAt = -1f;   // waktu munculnya pelanggan latihan kedua (contoh dibungkus)
        float lastTime;
        Button panelServe, panelRedo;

        public bool TutorialActive { get { return tutStep >= 0; } }

        void BuildCoach()
        {
            coach = U.Node(root, "Coach");
            coach.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            coach.anchorMin = new Vector2(0f, 0f); coach.anchorMax = new Vector2(1f, 0f);
            coach.pivot = new Vector2(0.5f, 0f);
            coach.sizeDelta = new Vector2(-40f, 330f);
            coach.anchoredPosition = new Vector2(0f, 20f);
            var bg = U.Card(coach, "Bg", U.T.Surface, 32);
            U.Stretch(bg.rectTransform);
            bg.raycastTarget = true;
            var stroke = U.Stroke(coach, "Stroke", U.T.Accent, 32, 6f);
            U.Stretch(stroke.rectTransform);
            coachStep = U.Label(coach, "", 28, U.T.AccentInk, TextAnchor.MiddleLeft, FontStyle.Bold);
            Place(coachStep.rectTransform, 0.04f, 0.78f, 0.96f, 0.96f);
            coachText = U.Label(coach, "", 34, U.T.Ink, TextAnchor.UpperLeft);
            Place(coachText.rectTransform, 0.04f, 0.26f, 0.96f, 0.78f);
            coachText.resizeTextForBestFit = true;
            coachText.resizeTextMinSize = 20;
            coachText.resizeTextMaxSize = 34;
            coachText.verticalOverflow = VerticalWrapMode.Truncate;
            var skip = U.Btn(coach, "Lewati", U.T.Line, U.T.InkSoft, 28, () => EndTutorial(), "Skip");
            Place((RectTransform)skip.transform, 0.04f, 0.05f, 0.30f, 0.22f);
            coachOk = U.Btn(coach, "Mulai berjualan!", U.T.Good, Color.white, 30, () => EndTutorial(), "Ok");
            Place((RectTransform)coachOk.transform, 0.50f, 0.05f, 0.96f, 0.22f);
            coach.gameObject.SetActive(false);

            var a = U.Box(root, "Arrow", UiSprites.ArrowDown(), U.T.Accent);
            a.preserveAspect = true;
            arrow = a.rectTransform;
            arrow.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            arrow.anchorMin = arrow.anchorMax = new Vector2(0.5f, 0.5f);
            arrow.pivot = new Vector2(0.5f, 0f);
            arrow.sizeDelta = new Vector2(90f, 90f);
            arrow.gameObject.SetActive(false);
        }

        /// <summary>Memulai tutorial memasak dengan satu pelanggan latihan yang sabar.</summary>
        public void StartTutorial()
        {
            var g = ctx.Game;
            g.StartTutorial();
            foreach (var id in new List<int>(cards.Keys))
                if (!g.Queue.Exists(x => x.Id == id)) RemoveCard(id, false);
            SyncSlots();
            tutNote = "";
            tutSpawnAt = -1f;
            SetTutStep(0);
        }

        void EndTutorial()
        {
            tutStep = -1;
            tutSpawnAt = -1f;
            coach.gameObject.SetActive(false);
            arrow.gameObject.SetActive(false);
            ctx.Game.FinishTutorial();
            if (ctx.Save != null) ctx.Save();
        }

        void SetTutStep(int step)
        {
            tutStep = step;
            coach.gameObject.SetActive(true);
            coach.SetAsLastSibling();
            arrow.SetAsLastSibling();
            string text;
            switch (step)
            {
                case 0: text = "Ada pelanggan datang! Ketuk kartunya untuk mulai memasak. Abang akan mencelup adonan lalu menggorengnya di wajan."; break;
                case 1: text = "Bakwan sedang digoreng. Lihat bar di atas gerobak: tunggu sampai HIJAU, lalu ketuk wajan untuk mengangkat. Terlalu cepat = mentah, terlambat = gosong."; break;
                case 2: text = "Lihat balon kata pelanggan: ada ikon cabai dan tulisan PEDAS. Tekan tombol Sambal (ikon cabai) di gerobak.\n(Pedas = Sambal, manis = Gula, dibawa pulang = Bungkus, garing = goreng lebih lama.)"; break;
                case 3: text = "Sekarang tekan Sajikan untuk memberikan pesanannya."; break;
                case 4: text = "Satu pelanggan lagi! Lihat balon katanya: ada ikon kantong dan tulisan BUNGKUS, artinya dia mau dibawa pulang. Ketuk kartunya untuk memasak."; break;
                case 5: text = "Angkat lagi saat bar sudah HIJAU dengan mengetuk wajan."; break;
                case 6: text = "Dia minta DIBUNGKUS. Tekan tombol Bungkus (ikon kantong) di gerobak. Pesanannya akan masuk ke kantong."; break;
                case 7: text = "Tekan Sajikan untuk memberikan bungkusannya."; break;
                default: text = "Mantap, itu dia caranya! Selalu lihat ikon di balon kata pelanggan, lalu tekan tombol dengan ikon yang sama. Pesanan yang matang pas dan sesuai permintaan memberi tip lebih besar."; break;
            }
            coachStep.text = step < TutSteps ? "Tutorial " + (step + 1) + "/" + TutSteps : "Tutorial selesai";
            coachText.text = tutNote + text;
            tutNote = "";
            coachOk.gameObject.SetActive(step >= TutSteps);
            Anim.PopIn(coach, 0.25f, 0.9f);
        }

        const int TutSteps = 8;

        void TutorialOnEvent(GameEvent e)
        {
            if (tutStep < 0 || e.CustomerId != ctx.Game.TutorialCustomerId) return;
            switch (e.Type)
            {
                case GameEventType.Fry:
                    if (tutStep == 0) SetTutStep(1);
                    else if (tutStep == 4) SetTutStep(5);
                    break;
                case GameEventType.Finish:
                    if (e.Cook == Cook.Mentah) tutNote = "Masih mentah, tidak apa-apa, nanti coba tunggu sampai hijau. ";
                    else if (e.Cook == Cook.Gosong) tutNote = "Kelewatan sampai gosong, tidak apa-apa, lain kali angkat lebih cepat. ";
                    else tutNote = "Pas! ";
                    if (tutStep <= 1) SetTutStep(2);
                    else if (tutStep <= 5) SetTutStep(6);
                    break;
                case GameEventType.Extra:
                    tutNote = e.Ok ? "Sip, sesuai permintaan! " : "Itu bukan yang diminta, tapi tidak apa-apa. ";
                    if (tutStep <= 2) SetTutStep(3);
                    else if (tutStep <= 6) SetTutStep(7);
                    break;
                case GameEventType.Redo:
                    // masak ulang: kembali ke langkah ketuk kartu
                    tutNote = "Oke, kita masak ulang. ";
                    SetTutStep(tutStep <= 3 ? 0 : 4);
                    break;
                case GameEventType.Serve:
                case GameEventType.Leave:
                    if (tutStep <= 3)
                    {
                        // contoh kedua: pelanggan yang minta dibungkus datang sebentar lagi
                        tutNote = "Bagus! ";
                        SetTutStep(4);
                        tutSpawnAt = lastTime + 1.2f;
                    }
                    else SetTutStep(TutSteps);
                    break;
            }
        }

        RectTransform TutTarget()
        {
            CardView cv;
            switch (tutStep)
            {
                case 0: return cards.TryGetValue(ctx.Game.TutorialCustomerId, out cv) && !cv.Leaving ? cv.Visual : null;
                case 1: return wokRt;
                case 2:
                    Button b;
                    return panelButtons.TryGetValue("sambal", out b) && b.gameObject.activeInHierarchy ? (RectTransform)b.transform : null;
                case 3: case 7: return panelServe != null && panelServe.gameObject.activeInHierarchy ? (RectTransform)panelServe.transform : null;
                case 4: return tutSpawnAt < 0f && cards.TryGetValue(ctx.Game.TutorialCustomerId, out cv) && !cv.Leaving ? cv.Visual : null;
                case 5: return wokRt;
                case 6:
                    Button bb;
                    return panelButtons.TryGetValue("bungkus", out bb) && bb.gameObject.activeInHierarchy ? (RectTransform)bb.transform : null;
                default: return null;
            }
        }

        void TutorialFrame(float time)
        {
            lastTime = time;
            if (tutStep < 0) return;
            if (tutSpawnAt >= 0f && time >= tutSpawnAt)
            {
                tutSpawnAt = -1f;
                ctx.Game.NextTutorialCustomer();
            }
            var t = TutTarget();
            arrow.gameObject.SetActive(t != null);
            if (t == null) return;
            arrow.position = t.TransformPoint(new Vector3(t.rect.center.x, t.rect.yMax, 0f));
            arrow.anchoredPosition += new Vector2(0f, 6f + Mathf.Abs(Mathf.Sin(time * 5f)) * 22f);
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

        /// <summary>
        /// Momen renovasi: pemandangan bersinar putih, toko lama berganti toko baru di puncak sinar, lalu memudar.
        /// </summary>
        public void PlayRenovation()
        {
            var flash = U.Box(banner, "Renovasi", UiSprites.Square(), new Color(1f, 0.98f, 0.88f, 0f));
            U.Stretch(flash.rectTransform);
            flash.raycastTarget = false;
            bool swapped = false;
            Anim.Run(Anim.Tween(1.1f, p =>
            {
                if (flash == null) return;
                float a = p < 0.3f ? p / 0.3f : 1f - (p - 0.3f) / 0.7f;
                flash.color = new Color(1f, 0.98f, 0.88f, 0.95f * a);
                if (!swapped && p >= 0.3f)
                {
                    swapped = true;
                    Refresh();
                    Anim.Punch(banner, -0.06f, 0.35f);
                }
                if (p >= 1f) UnityEngine.Object.Destroy(flash.gameObject);
            }));
        }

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
            tap.OnTap = () => TapCard(id);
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
            var sambal = Img(food.rectTransform, "Sambal", UiSprites.SambalTop());
            U.Stretch(sambal.rectTransform);
            sambal.gameObject.SetActive(false);
            var sugar = Img(food.rectTransform, "Gula", UiSprites.SugarTop());
            U.Stretch(sugar.rectTransform);
            sugar.gameObject.SetActive(false);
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
            var reqDef = c.Request != null ? Cfg.FindRequest(c.Request) : null;
            U.Stretch(say.rectTransform, 22, reqDef != null ? 84 : 12, 6, 16);
            if (reqDef != null)
            {
                // tanda permintaan: ikon yang sama dengan tombol di gerobak, plus namanya
                var reqBox = U.Node(bubble.transform, "Request");
                reqBox.anchorMin = new Vector2(1f, 0f); reqBox.anchorMax = new Vector2(1f, 1f);
                reqBox.pivot = new Vector2(1f, 0.5f);
                reqBox.sizeDelta = new Vector2(80f, -10f);
                reqBox.anchoredPosition = new Vector2(-6f, 3f);
                var icon = U.Box(reqBox, "Icon", UiSprites.RequestIcon(reqDef.Id), Color.white);
                icon.preserveAspect = true;
                Place(icon.rectTransform, 0.1f, 0.34f, 0.9f, 1f);
                var reqLabel = U.Label(reqBox, reqDef.Label.ToUpperInvariant(), 18, U.T.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
                Place(reqLabel.rectTransform, 0f, 0f, 1f, 0.36f);
                reqLabel.resizeTextForBestFit = true;
                reqLabel.resizeTextMinSize = 11;
                reqLabel.resizeTextMaxSize = 18;
            }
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
            if (c.Garing) ZoneFlame(Img(zone.rectTransform, "Flame", UiSprites.Flame()).rectTransform);
            var fryFill = U.Card(fryRow, "Fill", U.T.Mid, 12);
            Place(fryFill.rectTransform, 0f, 0f, 0.02f, 1f);
            var fryLabel = U.Label(fryRow, c.Garing ? "Garing: goreng lebih lama!" : "Angkat saat hijau!", 20, U.T.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            U.Stretch(fryLabel.rectTransform, 6, 6, 0, 0);
            fryLabel.resizeTextForBestFit = true;
            fryLabel.resizeTextMinSize = 12;
            fryLabel.resizeTextMaxSize = 20;
            fryRow.gameObject.SetActive(false);

            // langkah akhir dikerjakan lewat tombol di gerobak (satu tempat saja, supaya tidak membingungkan);
            // kartu hanya memberi tahu dan bisa diketuk untuk memilih pesanan ini
            var finishRow = U.Node(visual, "Finish");
            Place(finishRow, 0.41f, 0.20f, 0.98f, 0.44f);
            var chip = U.Card(finishRow, "Bg", new Color(U.T.Accent.r, U.T.Accent.g, U.T.Accent.b, 0.25f), 14);
            U.Stretch(chip.rectTransform);
            var chipText = U.Label(finishRow, "", 22, U.T.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            U.Stretch(chipText.rectTransform, 8, 8, 2, 2);
            chipText.resizeTextForBestFit = true;
            chipText.resizeTextMinSize = 14;
            chipText.resizeTextMaxSize = 22;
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
                Food = food, Sambal = sambal, Sugar = sugar, Stroke = stroke, StrokeColor = stroke.color, Say = say,
                FryRow = fryRow, FryFill = fryFill, FryLabel = fryLabel, FryView = view, FinishRow = finishRow,
                ChipBg = chip, Chip = chipText,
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

        /// <summary>Wajah pelanggan dari kesabaran dan hasil masakan: 0 senang, 1 biasa, 2 gelisah, 3 kecewa.</summary>
        static int MoodOf(Customer c, float ratio)
        {
            if (c.Cooked == Cook.Mentah || c.Cooked == Cook.Gosong || Game.WrongExtra(c) != null) return 3;
            if (ratio < 0.3f) return 2;
            if (c.Request != null && Game.RequestMet(c)) return 0;
            if (c.Progress == 0 && ratio > 0.45f) return 0; // baru datang: ramah dan menunggu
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

        /// <summary>Ikon api kecil di ujung kiri daerah hijau: tanda pesanan garing.</summary>
        static void ZoneFlame(RectTransform rt)
        {
            rt.anchorMin = new Vector2(0f, 0.5f); rt.anchorMax = new Vector2(0f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(30f, 30f);
            rt.anchoredPosition = new Vector2(16f, 0f);
            var img = rt.GetComponent<Image>();
            if (img != null) { img.preserveAspect = true; img.raycastTarget = false; }
        }

        static void Place(RectTransform rt, float x0, float y0, float x1, float y1)
        {
            rt.anchorMin = new Vector2(x0, y0); rt.anchorMax = new Vector2(x1, y1);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        /// <summary>
        /// Keterangan di kartu saat langkah akhir: apa yang masih salah dan cara memperbaikinya,
        /// atau tanda bahwa pesanan sudah benar dan siap disajikan.
        /// </summary>
        void UpdateChip(CardView cv, Customer c)
        {
            string problem = Game.Problem(c);
            bool redo = Game.NeedsRedo(c);
            string key = (problem ?? "ok") + (redo ? "!" : "");
            if (key == cv.ChipKey) return;
            cv.ChipKey = key;
            Color bg; Color fg; string text;
            if (redo) { bg = U.T.Low; fg = Color.white; text = problem + "! Tekan Ulangi di gerobak"; }
            else if (problem != null) { bg = new Color(1f, 0.82f, 0.4f); fg = U.T.Ink; text = problem + ": tekan tombolnya di gerobak"; }
            else { bg = new Color(0.25f, 0.75f, 0.4f); fg = Color.white; text = "Sudah benar! Tekan Sajikan"; }
            cv.ChipBg.color = bg;
            cv.Chip.color = fg;
            cv.Chip.text = text;
            Anim.PopIn(cv.FinishRow, 0.2f, 0.85f);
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
            TutorialOnEvent(e);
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
                        if (e.Cook == Cook.Mentah || e.Cook == Cook.Gosong)
                        {
                            cv.Bubble.color = BubbleColor(2);
                            cv.Say.text = e.Cook == Cook.Gosong ? "Yah, gosong..." : c != null && c.Garing ? "Kok kurang garing?" : "Kok masih mentah?";
                        }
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
                        cv.Bubble.color = BubbleColor(e.Ok ? 1 : 2);
                        if (e.Ok) Anim.Hop(cv.Avatar, 24f, 0.25f); else Anim.Punch(cv.Visual, 0.05f, 0.2f);
                    }
                    var ec = g.Queue.Find(x => x.Id == e.CustomerId);
                    if (ec != null && cv != null) ApplyExtras(cv.Food, cv.Sambal, cv.Sugar, ec);
                    KitchenExtra(ec, ex);
                    break;
                }
                case GameEventType.Redo:
                {
                    CardView cv;
                    var c = g.Queue.Find(x => x.Id == e.CustomerId);
                    if (c != null && cards.TryGetValue(e.CustomerId, out cv))
                    {
                        cv.FinishRow.gameObject.SetActive(false);
                        cv.FryRow.gameObject.SetActive(false);
                        cv.FryLabel.text = c.Garing ? "Garing: goreng lebih lama!" : "Angkat saat hijau!";
                        cv.DotsRow.gameObject.SetActive(true);
                        UpdateDots(cv, c);
                        cv.Bubble.color = BubbleColor(0);
                        cv.Say.text = OrderLine(c, Cfg.FindMenu(c.MenuId));
                        cv.ChipKey = null;
                        ApplyExtras(cv.Food, cv.Sambal, cv.Sugar, c);
                        Anim.Punch(cv.Visual, 0.05f, 0.2f);
                        if (e.Net < 0) ctx.Fx.FloatText(ctx.Fx.LocalOf(cv.Visual) + new Vector2(0, 40), "-" + Fmt.Rp(-e.Net) + " bahan", U.T.Low);
                    }
                    if (c != null) KitchenRedo(c);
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
                        if (!e.Auto && e.Reaction == Reaction.Kecewa) ctx.Fx.FloatText(at + new Vector2(0, 100), "Tanpa tip", U.T.Low);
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
                if (c.Finishing) UpdateChip(cv, c);
                bool focused = c.Id == focusId;
                cv.Stroke.color = focused ? U.T.Accent : cv.StrokeColor;
                int mood = MoodOf(c, r);
                if (mood != cv.Mood)
                {
                    cv.Mood = mood;
                    cv.Face.sprite = UiSprites.Face(mood);
                    Anim.Punch(cv.Face.rectTransform, 0.15f, 0.2f);
                }
            }
            KitchenFrame(time);
            TutorialFrame(time);
            if (worker.gameObject.activeSelf) workerRt.anchoredPosition = new Vector2(-70f, 34f + Mathf.Abs(Mathf.Sin(time * 3f)) * 6f);
            if (glow.color.a > 0f)
            {
                var gc = glow.color; gc.a = 0.08f + 0.06f * Mathf.Sin(time * 4f); glow.color = gc;
            }
        }
    }
}
