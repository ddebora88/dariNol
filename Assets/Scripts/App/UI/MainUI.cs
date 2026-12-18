using System;
using System.Collections.Generic;
using DariNol.App.Art;
using DariNol.Core;
using UnityEngine;
using UnityEngine.UI;

namespace DariNol.App.UI
{
    /// <summary>Kerangka layar: HUD, bilah tahap, halaman, navigasi bawah, dialog, dan penanganan event game.</summary>
    public sealed class MainUI
    {
        const float HudH = 150f, StageH = 136f, NavH = 176f;

        readonly UiContext ctx;
        readonly GameApp app;
        RectTransform safe;
        Text moneyText, starsText, stageName, stageHint;
        Image stageFill, soundIcon;
        VerticalLayoutGroup stageBox;
        Button shopBtn;
        WarungPage warung;
        readonly Dictionary<Tab, PanelPage> panels = new Dictionary<Tab, PanelPage>();
        readonly Dictionary<Tab, Image> tabBg = new Dictionary<Tab, Image>();
        readonly Dictionary<Tab, Text> tabLabel = new Dictionary<Tab, Text>();
        readonly Dictionary<Tab, Image> tabIcon = new Dictionary<Tab, Image>();
        Tab current = Tab.Warung;

        public MainUI(GameApp app, UiContext ctx, RectTransform canvasRoot)
        {
            this.app = app;
            this.ctx = ctx;
            Build(canvasRoot);
        }

        // ---------- membangun layar ----------

        void Build(RectTransform canvasRoot)
        {
            var bg = U.Box(canvasRoot, "Background", UiSprites.Square(), U.T.Bg);
            U.Stretch(bg.rectTransform);

            safe = U.Node(canvasRoot, "SafeArea");
            U.Stretch(safe);
            safe.gameObject.AddComponent<SafeAreaFitter>();

            BuildHud();
            BuildStageBar();

            var content = U.Node(safe, "Content");
            U.Stretch(content, 20, 20, HudH + StageH, NavH);
            warung = new WarungPage(ctx, content);
            foreach (Tab t in new[] { Tab.Upgrade, Tab.Menu, Tab.Cerita, Tab.Toko })
            {
                var page = new PanelPage(ctx, content, t);
                page.Root.gameObject.SetActive(false);
                panels[t] = page;
            }
            BuildNav();
            ShowTab(Tab.Warung);
            RefreshHud();
        }

        Image Pill(Transform parent, string name, Sprite icon, out Text label, float width)
        {
            var card = U.Card(parent, name, U.T.Surface, 40);
            var stroke = U.Stroke(card.transform, "Stroke", U.T.Line, 40, 4f);
            U.Stretch(stroke.rectTransform);
            stroke.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            U.HBox(card.rectTransform, 14, 18, TextAnchor.MiddleLeft);
            if (width > 0) U.LE(card.rectTransform, prefW: width, prefH: 100);
            else U.LE(card.rectTransform, flexW: 1, prefH: 100);
            var ic = U.Box(card.transform, "Icon", icon, Color.white);
            ic.preserveAspect = true;
            U.LE(ic.rectTransform, prefW: 64, prefH: 64);
            label = U.Label(card.transform, "0", 44, U.T.Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            U.LE(label.rectTransform, flexW: 1);
            return card;
        }

        Button IconButton(Transform parent, Sprite icon, Action onClick, out Image iconImg)
        {
            var b = U.Btn(parent, "", U.T.Surface, U.T.Ink, 20, onClick, "IconBtn");
            U.LE(b.GetComponent<RectTransform>(), prefW: 100, prefH: 100);
            var stroke = U.Stroke(b.transform, "Stroke", U.T.Line, 28, 4f);
            U.Stretch(stroke.rectTransform);
            iconImg = U.Box(b.transform, "Icon", icon, U.T.Ink);
            iconImg.preserveAspect = true;
            U.Stretch(iconImg.rectTransform, 22, 22, 22, 22);
            return b;
        }

        void BuildHud()
        {
            var hud = U.Node(safe, "Hud");
            U.Top(hud, 0, HudH);
            U.HBox(hud, 14, 18, TextAnchor.MiddleCenter);
            Pill(hud, "Money", UiSprites.Coin(), out moneyText, 0);
            Text st;
            Pill(hud, "Stars", UiSprites.StarIcon(), out st, 250);
            starsText = st;
            Image icon;
            IconButton(hud, UiSprites.Speaker(ctx.Audio.AnyOn), () =>
            {
                ctx.Audio.Unlock();
                ctx.Audio.ToggleAll();
                ctx.Audio.Click();
            }, out icon);
            soundIcon = icon;
            ctx.Audio.PrefsChanged += RefreshSound;
            Image gear;
            IconButton(hud, UiSprites.Gear(), () => { ctx.Audio.Click(); ShowSettings(); }, out gear);
        }

        void RefreshSound()
        {
            if (soundIcon != null) soundIcon.sprite = UiSprites.Speaker(ctx.Audio.AnyOn);
        }

        void BuildStageBar()
        {
            var bar = U.Node(safe, "StageBar");
            U.Top(bar, HudH, StageH);
            stageBox = U.VBox(bar, 6, 20, TextAnchor.MiddleLeft);
            stageName = U.Label(bar, "", 38, U.T.Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            var track = U.Card(bar, "Track", U.T.Line, 14);
            U.LE(track.rectTransform, prefH: 24);
            stageFill = U.Card(track.transform, "Fill", U.T.Accent, 14);
            stageFill.rectTransform.anchorMin = Vector2.zero; stageFill.rectTransform.anchorMax = new Vector2(0.01f, 1f);
            stageFill.rectTransform.offsetMin = stageFill.rectTransform.offsetMax = Vector2.zero;
            stageHint = U.Label(bar, "", 28, U.T.InkSoft, TextAnchor.MiddleLeft);

            // tombol besar yang muncul saat omzet cukup untuk renovasi ke tahap berikutnya
            shopBtn = U.Btn(bar, "Upgrade\nToko", U.T.Good, Color.white, 32, ShowShopUpgrade, "ShopUpgrade");
            shopBtn.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            U.Fixed((RectTransform)shopBtn.transform, new Vector2(1f, 0.5f), new Vector2(-16f, 0f), new Vector2(250f, 112f));
            shopBtn.gameObject.SetActive(false);
        }

        void BuildNav()
        {
            var nav = U.Card(safe, "Nav", U.T.Surface, 0);
            U.Bottom(nav.rectTransform, 0, NavH);
            var line = U.Box(nav.transform, "Line", UiSprites.Square(), U.T.Line);
            U.Top(line.rectTransform, 0, 3);
            U.HBox(nav.rectTransform, 0, 0, TextAnchor.MiddleCenter).childForceExpandWidth = true;

            var items = new[]
            {
                new { Tab = Tab.Warung, Label = "Warung", Icon = UiSprites.TabWarung() },
                new { Tab = Tab.Upgrade, Label = "Upgrade", Icon = UiSprites.TabUpgrade() },
                new { Tab = Tab.Menu, Label = "Menu", Icon = UiSprites.TabMenu() },
                new { Tab = Tab.Cerita, Label = "Cerita", Icon = UiSprites.TabCerita() },
                new { Tab = Tab.Toko, Label = "Toko", Icon = UiSprites.TabToko() },
            };
            foreach (var it in items)
            {
                var tab = it.Tab;
                var cell = U.Node(nav.transform, "Tab_" + it.Label);
                U.LE(cell, flexW: 1, flexH: 1);
                var hl = U.Card(cell, "Highlight", U.T.Accent, 30);
                U.Stretch(hl.rectTransform, 10, 10, 14, 14);
                hl.color = new Color(U.T.Accent.r, U.T.Accent.g, U.T.Accent.b, 0f);
                hl.raycastTarget = true;
                var btn = cell.gameObject.AddComponent<Button>();
                btn.targetGraphic = hl;
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() => { ctx.Audio.Click(); ShowTab(tab); });
                cell.gameObject.AddComponent<PressFx>();
                var v = U.Node(cell, "Stack");
                U.Stretch(v);
                U.VBox(v, 2, 8, TextAnchor.MiddleCenter);
                var ic = U.Box(v, "Icon", it.Icon, U.T.InkSoft);
                ic.preserveAspect = true;
                U.LE(ic.rectTransform, prefW: 70, prefH: 70);
                var lb = U.Label(v, it.Label, 28, U.T.InkSoft, TextAnchor.MiddleCenter, FontStyle.Bold);
                U.LE(lb.rectTransform, prefH: 36);
                tabBg[tab] = hl; tabLabel[tab] = lb; tabIcon[tab] = ic;
            }
        }

        // ---------- tab ----------

        public void ShowTab(Tab tab)
        {
            current = tab;
            warung.Root.gameObject.SetActive(tab == Tab.Warung);
            foreach (var kv in panels) kv.Value.Root.gameObject.SetActive(kv.Key == tab);
            if (tab == Tab.Warung) warung.Refresh();
            else panels[tab].Refresh(true);
            foreach (var kv in tabBg)
            {
                bool on = kv.Key == tab;
                kv.Value.color = new Color(U.T.Accent.r, U.T.Accent.g, U.T.Accent.b, on ? 0.22f : 0f);
                tabLabel[kv.Key].color = on ? U.T.Ink : U.T.InkSoft;
                tabIcon[kv.Key].color = on ? U.T.Accent : U.T.InkSoft;
                if (on) Anim.Punch(tabIcon[kv.Key].rectTransform, 0.18f, 0.22f);
            }
        }

        // ---------- HUD ----------

        public void RefreshHud()
        {
            var g = ctx.Game;
            var s = g.State;
            moneyText.text = Fmt.Rp(s.Money);
            starsText.text = s.Stars.ToString();
            var st = Cfg.Stages[s.Stage - 1];
            stageName.text = "Tahap " + st.Id + ": " + st.Name;
            var fr = stageFill.rectTransform;
            fr.anchorMax = new Vector2(Mathf.Max(0.015f, (float)g.StageProgress()), 1f);
            var next = g.NextStage();
            bool ready = g.ShopReady();
            stageHint.text = ready
                ? "Omzet cukup! Renovasi jadi " + next.Name
                : next != null
                ? "Omzet " + Fmt.Rp(s.Omzet) + " / " + Fmt.Rp(next.OmzetNeeded) + " untuk jadi " + next.Name
                : "Omzet " + Fmt.Rp(s.Omzet) + "  |  tahap tertinggi tercapai";
            if (shopBtn.gameObject.activeSelf != ready)
            {
                shopBtn.gameObject.SetActive(ready);
                stageBox.padding = new RectOffset(20, ready ? 286 : 20, 20, 20);
                if (ready) Anim.PopIn((RectTransform)shopBtn.transform, 0.35f, 0.6f);
            }
        }

        // ---------- siklus ----------

        /// <summary>Tiap frame: animasi kartu pelanggan.</summary>
        public void Frame()
        {
            if (current == Tab.Warung) warung.Frame();
            if (shopBtn.gameObject.activeSelf)
            {
                // denyut pelan supaya tombol upgrade toko terlihat
                float k = 1f + 0.05f * Mathf.Sin(Time.unscaledTime * 4f);
                shopBtn.transform.localScale = new Vector3(k, k, 1f);
            }
        }

        /// <summary>Sekali per detik: angka HUD, bar event, dan keterjangkauan tombol di daftar.</summary>
        public void Second()
        {
            RefreshHud();
            warung.RefreshEventBar();
            if (current != Tab.Warung) panels[current].Refresh();
        }

        // ---------- event dari game ----------

        public void OnGameEvent(GameEvent e)
        {
            var g = ctx.Game;
            switch (e.Type)
            {
                case GameEventType.Spawn:
                    ctx.Audio.Spawn();
                    warung.OnEvent(e);
                    break;
                case GameEventType.Tap:
                {
                    var c = g.Queue.Find(x => x.Id == e.CustomerId);
                    ctx.Audio.Tap(c != null ? c.Progress - 1 : 0);
                    warung.OnEvent(e);
                    break;
                }
                case GameEventType.Serve:
                    ctx.Audio.Serve(e.Tip > 0, e.Auto);
                    warung.OnEvent(e);
                    break;
                case GameEventType.Leave:
                    ctx.Audio.Leave();
                    warung.OnEvent(e);
                    break;
                case GameEventType.Fry:
                    ctx.Audio.Tap(4);
                    warung.OnEvent(e);
                    break;
                case GameEventType.Finish:
                    if (e.Cook == Cook.Mentah || e.Cook == Cook.Gosong) ctx.Audio.Error(); else ctx.Audio.Tap(5);
                    warung.OnEvent(e);
                    break;
                case GameEventType.Extra:
                    if (e.Ok) ctx.Audio.Reward(); else ctx.Audio.Error();
                    warung.OnEvent(e);
                    break;
                case GameEventType.Redo:
                    ctx.Audio.Click();
                    warung.OnEvent(e);
                    break;
                case GameEventType.Stage:
                    ctx.Audio.Stage();
                    ctx.Fx.Confetti(70);
                    if (current != Tab.Warung) ShowTab(Tab.Warung); // tunjukkan toko baru
                    warung.PlayRenovation();
                    StageDialogLater(e.Stage);
                    break;
                case GameEventType.ShopReady:
                    ctx.Audio.Reward();
                    ctx.Toasts.Show("Usahamu berkembang! Tekan Upgrade Toko untuk renovasi jadi " + Cfg.Stages[e.Stage - 1].Name + ".");
                    RefreshHud();
                    break;
                case GameEventType.Story:
                    ctx.Audio.Story();
                    ctx.Toasts.Show("Cerita baru dari " + Cfg.FindCharacter(e.CharId).Name + "! Cek tab Cerita.");
                    break;
                case GameEventType.Season:
                    ctx.Audio.SetTheme(e.Season);
                    if (e.Season != Season.None)
                    {
                        var st = g.GetEventStatus();
                        if (st != null && !st.Seen) ctx.Modals.Enqueue(ctx.Modals.Dialog(EventTitle(e.Season), EventBody(e.Season), new[] { Primary("Ayo mulai!", () => { g.MarkEventSeen(); ctx.Save(); }) }));
                        ctx.Audio.EventStart(e.Season);
                    }
                    else ctx.Toasts.Show("Event selesai. Terima kasih sudah ikut merayakan!");
                    warung.Refresh();
                    break;
                case GameEventType.Rush:
                    if (e.Active) ctx.Audio.Rush();
                    ctx.Toasts.Show(e.Active ? "Jam ngabuburit! Pelanggan membludak selama 45 detik." : "Adzan magrib berkumandang. Selamat berbuka!");
                    warung.OnEvent(e);
                    break;
                case GameEventType.Buka:
                    ctx.Audio.Buka();
                    if (e.Bonus > 0) ctx.Toasts.Show("Bonus buka puasa +" + Fmt.Rp(e.Bonus));
                    break;
                case GameEventType.Settled:
                    ctx.Audio.Reward();
                    ctx.Toasts.Show("Hadiah event diambil otomatis: Bintang +" + e.Stars);
                    break;
                case GameEventType.Changed:
                    RefreshHud();
                    warung.RefreshEventBar();
                    if (current != Tab.Warung) panels[current].Refresh();
                    break;
            }
        }

        // ---------- dialog ----------

        static DialogButton Primary(string label, Action onClick)
        {
            return new DialogButton { Label = label, OnClick = onClick, Primary = true };
        }

        static DialogButton Secondary(string label, Action onClick)
        {
            return new DialogButton { Label = label, OnClick = onClick };
        }

        /// <summary>Dialog tahap baru menunggu sinar renovasi selesai, supaya toko barunya sempat terlihat.</summary>
        void StageDialogLater(int stage)
        {
            bool shown = false;
            Anim.Run(Anim.Tween(1.2f, p =>
            {
                if (p < 1f || shown) return;
                shown = true;
                ctx.Modals.Enqueue(ctx.Modals.Dialog(StageTitle(stage), StageBody(stage), new[] { Primary("Lanjut", () => ctx.Save()) }));
            }));
        }

        string StageTitle(int stage) { return "Toko baru: " + Cfg.Stages[stage - 1].Name + "!"; }

        string StageBody(int stage)
        {
            var lines = new List<string> { Cfg.Stages[stage - 1].Intro };
            lines.AddRange(StagePerks(stage));
            if (stage > 1) lines.Add("Bintang +" + Cfg.StageUpStars + "!");
            return string.Join("\n\n", lines.ToArray());
        }

        /// <summary>Hal baru yang terbuka di tahap ini: resep, pelanggan, karyawan, dan meja.</summary>
        static List<string> StagePerks(int stage)
        {
            var lines = new List<string>();
            var menus = new List<string>();
            foreach (var m in Cfg.Menu) if (m.Stage == stage && stage > 1) menus.Add(m.Name);
            if (menus.Count > 0) lines.Add("Resep baru bisa dibuka: " + string.Join(", ", menus.ToArray()));
            var chars = new List<string>();
            foreach (var c in Cfg.Characters) if (c.Stage == stage && c.Season == Season.None && stage > 1) chars.Add(c.Name);
            if (chars.Count > 0) lines.Add("Pelanggan baru: " + string.Join(", ", chars.ToArray()));
            if (stage == 3) lines.Add("Karyawan sekarang bisa direkrut di tab Upgrade.");
            if (stage > 1) lines.Add("Meja maksimal naik jadi " + Math.Min(Cfg.MaxSlots, stage + Cfg.StartSlots) + ".");
            return lines;
        }

        /// <summary>
        /// Dialog upgrade toko: gambar toko baru, apa saja yang terbuka, dan biaya renovasi.
        /// Dipanggil dari tombol di bilah tahap dan dari tab Upgrade.
        /// </summary>
        public void ShowShopUpgrade()
        {
            var g = ctx.Game;
            var next = g.NextStage();
            if (next == null || ctx.Modals.IsOpen) return;
            ctx.Audio.Click();
            var cur = Cfg.Stages[g.State.Stage - 1];
            var can = g.CanUpgradeShop();
            var lines = new List<string> { cur.Name + "  >  " + next.Name, next.Look };
            lines.AddRange(StagePerks(next.Id));
            string cost = "Biaya renovasi: " + Fmt.Rp(next.RenovCost);
            if (!g.ShopReady()) cost += "\nOmzet dibutuhkan: " + Fmt.Rp(next.OmzetNeeded) + " (sekarang " + Fmt.Rp(g.State.Omzet) + ")";
            else if (!can.Ok) cost += "\nUangmu baru " + Fmt.Rp(g.State.Money) + ". Kumpulkan sedikit lagi, ya!";
            lines.Add(cost);
            var preview = ctx.Art.ScenePreview(next.Id, g.State.DecorActive, g.CurrentSeason);
            System.Action<RectTransform> custom = panel =>
            {
                var img = U.Box(panel, "Preview", preview, Color.white);
                img.preserveAspect = true;
                U.LE(img.rectTransform, prefH: 824f * Scenery.H / Scenery.W);
                var frame = U.Stroke(img.transform, "Frame", U.T.Line, 24, 5f);
                U.Stretch(frame.rectTransform);
            };
            var buttons = can.Ok
                ? new[]
                {
                    Primary("Renovasi " + Fmt.Rp(next.RenovCost), () =>
                    {
                        var r = g.UpgradeShop();
                        if (!r.Ok) { ctx.Toasts.Show(r.Reason); ctx.Audio.Error(); }
                        ctx.Save();
                    }),
                    Secondary("Nanti dulu", null),
                }
                : new[] { Primary("Oke", null) };
            ctx.Modals.Enqueue(ctx.Modals.Dialog("Upgrade toko?", string.Join("\n\n", lines.ToArray()), buttons, custom));
        }

        static string EventTitle(Season s) { return "Event " + Cfg.FindSeason(s).Name + "!"; }

        static string EventBody(Season s)
        {
            var def = Cfg.FindSeason(s);
            var lines = new List<string> { def.Intro };
            foreach (var r in def.Rules) lines.Add("- " + r);
            lines.Add("Hadiah dari event ada di tab Toko. Event berakhir otomatis, dan hadiah yang belum diambil akan diberikan.");
            return string.Join("\n\n", lines.ToArray());
        }

        /// <summary>Dialog yang muncul saat game dibuka: prolog, hasil idle, dan pengantar event.</summary>
        public void ShowStartupModals()
        {
            var g = ctx.Game;
            if (!g.State.IntroSeen)
            {
                ctx.Modals.Enqueue(ctx.Modals.Dialog("Dari Nol",
                    Cfg.Prologue + "\n\nIkuti petunjuk singkat untuk belajar memasak. Tidak ada kalah, pelanggan yang bosan menunggu cuma pergi.",
                    new[] { Primary("Mulai berjualan", () => { g.MarkIntroSeen(); ctx.Save(); }) }));
            }
            var p = g.State.PendingIdle;
            if (p != null) ctx.Modals.Enqueue(IdleDialog(p.Money, p.Seconds));
            var ev = g.GetEventStatus();
            if (ev != null && !ev.Seen)
                ctx.Modals.Enqueue(ctx.Modals.Dialog(EventTitle(ev.Season), EventBody(ev.Season), new[] { Primary("Ayo mulai!", () => { g.MarkEventSeen(); ctx.Save(); }) }));
            if (!g.State.TutorialDone && !warung.TutorialActive) warung.StartTutorial();
            if (g.PendingSettled > 0)
            {
                ctx.Toasts.Show("Hadiah event yang belum diambil diberikan otomatis: Bintang +" + g.PendingSettled);
                g.PendingSettled = 0;
            }
        }

        /// <summary>Dipakai saat aplikasi kembali dari latar belakang: tampilkan hasil idle jika belum ada dialog lain terbuka.</summary>
        public void ShowIdleIfAny()
        {
            var p = ctx.Game.State.PendingIdle;
            if (p == null || ctx.Modals.IsOpen) return;
            ctx.Modals.Enqueue(IdleDialog(p.Money, p.Seconds));
        }

        Func<RectTransform> IdleDialog(long money, double seconds)
        {
            var g = ctx.Game;
            var buttons = new List<DialogButton>
            {
                Primary("Ambil " + Fmt.Rp(money), () => { g.CollectIdle(1); ctx.Audio.Coins(); ctx.Save(); }),
            };
            if (g.AdsLeft() > 0)
            {
                buttons.Add(Secondary("Tonton iklan, ambil " + Fmt.Rp(money * 2) + " (2x)", () =>
                {
                    ctx.Ads.ShowRewarded(watched =>
                    {
                        if (watched && g.RewardAd(true).Ok) ctx.Audio.Coins();
                        else if (g.State.PendingIdle != null) g.CollectIdle(1); // iklan dilewati: tetap beri hasil normal
                        ctx.Save();
                    });
                }));
            }
            return ctx.Modals.Dialog("Selamat datang kembali!",
                "Selama " + Fmt.Duration(seconds) + " kamu pergi, karyawan tetap berjualan dan mengumpulkan:\n\n" + Fmt.Rp(money),
                buttons.ToArray());
        }

        void ShowSettings()
        {
            ctx.Modals.Enqueue(ctx.Modals.Dialog("Pengaturan", null, new[]
            {
                Primary("Tutup", null),
                Secondary("Ulangi tutorial memasak", () => { ctx.Go(Tab.Warung); if (!warung.TutorialActive) warung.StartTutorial(); }),
                new DialogButton { Label = "Hapus semua progres", Danger = true, OnClick = ConfirmReset },
            }, prt =>
            {
                SwitchRow(prt, "Efek suara", ctx.Audio.SfxOn, on => { ctx.Audio.Unlock(); ctx.Audio.SetSfx(on); ctx.Audio.Click(); });
                SwitchRow(prt, "Musik latar", ctx.Audio.MusicOn, on => { ctx.Audio.Unlock(); ctx.Audio.SetMusic(on); });
                string ads = app.AdsMode == "simulated" ? " | iklan di editor/web hanya simulasi" : app.AdsMode == "test" ? " | mode iklan uji" : "";
                U.Label(prt, "Progres tersimpan otomatis di perangkat ini.\nDari Nol v" + Application.version + ads, 28, U.T.InkSoft, TextAnchor.UpperLeft);
            }));
        }

        void SwitchRow(RectTransform parent, string label, bool initial, Action<bool> onChange)
        {
            var row = U.Node(parent, "Switch");
            U.LE(row, prefH: 100);
            U.HBox(row, 20, 0, TextAnchor.MiddleLeft);
            var t = U.Label(row, label, 38, U.T.Ink, TextAnchor.MiddleLeft);
            U.LE(t.rectTransform, flexW: 1);
            bool state = initial;
            Button b = null;
            Action paint = () =>
            {
                var tx = b.GetComponentInChildren<Text>();
                tx.text = state ? "Hidup" : "Mati";
                ((Image)b.targetGraphic).color = state ? U.T.Accent : U.T.Line;
                tx.color = state ? U.T.AccentInk : U.T.InkSoft;
            };
            b = U.Btn(row, "", U.T.Accent, U.T.AccentInk, 34, () => { state = !state; paint(); onChange(state); });
            U.LE(b.GetComponent<RectTransform>(), prefW: 200, prefH: 90);
            paint();
        }

        void ConfirmReset()
        {
            ctx.Modals.Enqueue(ctx.Modals.Dialog("Hapus semua progres?", "Semua kemajuan akan hilang dan kamu mulai dari nol lagi. Ini tidak bisa dibatalkan.", new[]
            {
                Secondary("Batal", null),
                new DialogButton { Label = "Ya, hapus", Danger = true, OnClick = () => app.ResetProgress() },
            }));
        }

        /// <summary>Tombol kembali Android. Mengembalikan true jika sudah ditangani.</summary>
        public bool HandleBack()
        {
            if (ctx.Modals.HandleBack()) return true;
            if (current != Tab.Warung)
            {
                ctx.Audio.Click();
                ShowTab(Tab.Warung);
                return true;
            }
            return false;
        }
    }
}
