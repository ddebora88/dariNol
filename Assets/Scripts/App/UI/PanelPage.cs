using System;
using System.Text;
using DariNol.App.Art;
using DariNol.Core;
using UnityEngine;
using UnityEngine.UI;

namespace DariNol.App.UI
{
    /// <summary>Halaman daftar yang bisa digulir: Upgrade, Menu, Cerita, dan Toko &amp; Misi.</summary>
    public sealed class PanelPage
    {
        readonly UiContext ctx;
        readonly Tab tab;
        readonly RectTransform root;
        readonly ScrollRect scroll;
        readonly RectTransform content;
        string signature = null;

        public RectTransform Root { get { return root; } }

        public PanelPage(UiContext ctx, RectTransform parent, Tab tab)
        {
            this.ctx = ctx;
            this.tab = tab;
            root = U.Node(parent, "Panel_" + tab);
            U.Stretch(root);
            scroll = U.Scroll(root, out content, 14, 22);
            Refresh(true);
        }

        /// <summary>Membangun ulang hanya jika isi yang ditampilkan berubah (supaya klik tidak hilang saat tombol diganti).</summary>
        public void Refresh(bool force = false)
        {
            string sig = Signature();
            if (!force && sig == signature) return;
            signature = sig;
            float keep = content.anchoredPosition.y;
            for (int i = content.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(content.GetChild(i).gameObject);
            // objek lama baru hilang di akhir frame, jadi sembunyikan dulu supaya tidak ikut dihitung tata letak
            for (int i = 0; i < content.childCount; i++) content.GetChild(i).gameObject.SetActive(false);
            switch (tab)
            {
                case Tab.Upgrade: BuildUpgrades(); break;
                case Tab.Menu: BuildMenu(); break;
                case Tab.Cerita: BuildStory(); break;
                default: BuildShop(); break;
            }
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(content);
            content.anchoredPosition = new Vector2(0, keep);
        }

        // ---------- tanda tangan isi ----------

        string Signature()
        {
            var g = ctx.Game;
            var s = g.State;
            var sb = new StringBuilder();
            sb.Append(s.Stage).Append('|').Append(g.CurrentSeason).Append('|').Append(s.DecorActive).Append('|');
            switch (tab)
            {
                case Tab.Upgrade:
                    sb.Append(g.ShopReady() ? 'r' : 'n').Append(g.CanUpgradeShop().Ok ? 'y' : 'n').Append('|');
                    foreach (UpgradeKind k in Enum.GetValues(typeof(UpgradeKind)))
                        sb.Append(s.Level(k)).Append(g.CanBuyUpgrade(k).Ok ? 'y' : 'n').Append(g.CanBuyUpgrade(k).Reason).Append(';');
                    break;
                case Tab.Menu:
                    sb.Append(s.Level(UpgradeKind.Bumbu)).Append(s.Level(UpgradeKind.Alat)).Append('|');
                    foreach (var m in Cfg.Menu) sb.Append(s.Menu.Contains(m.Id) ? 'o' : g.CanBuyMenu(m.Id).Ok ? 'y' : 'n');
                    break;
                case Tab.Cerita:
                    foreach (var kv in s.Affinity) sb.Append(kv.Key).Append(kv.Value).Append(';');
                    break;
                default:
                    sb.Append(s.Stars).Append('|').Append(g.AdsLeft()).Append('|').Append(s.IdleCapLevel).Append('|').Append(string.Join(",", s.DecorOwned));
                    foreach (var m in Cfg.Missions)
                    {
                        var p = g.GetMissionProgress(m.Id);
                        sb.Append(p.Value).Append(p.Claimed ? 'c' : 'n');
                    }
                    var ev = g.GetEventStatus();
                    if (ev != null)
                    {
                        sb.Append('|').Append(ev.Served);
                        foreach (var m in ev.Milestones) sb.Append(m.Claimed ? 'c' : m.Reached ? 'r' : 'n');
                    }
                    break;
            }
            return sb.ToString();
        }

        // ---------- komponen ----------

        void Header(string title, string sub)
        {
            var t = U.Label(content, title, 56, U.T.Ink, TextAnchor.LowerLeft, FontStyle.Bold);
            U.LE(t.rectTransform, prefH: 84);
            if (!string.IsNullOrEmpty(sub))
            {
                var s = U.Label(content, sub, 30, U.T.InkSoft, TextAnchor.UpperLeft);
                U.LE(s.rectTransform, prefH: -1);
            }
        }

        void Section(string text)
        {
            var t = U.Label(content, text.ToUpperInvariant(), 28, U.T.InkSoft, TextAnchor.LowerLeft, FontStyle.Bold);
            U.LE(t.rectTransform, prefH: 70);
        }

        /// <summary>Satu baris: ikon, judul, keterangan, dan tombol atau lencana di kanan.</summary>
        void Row(Sprite icon, Color iconTint, string title, string desc, string extra, string button, bool enabled, Action onClick, string badge = null, bool owned = false, bool dim = false)
        {
            var card = U.Card(content, "Row", owned ? Color.Lerp(U.T.Surface, U.T.Good, 0.14f) : U.T.Surface, 32);
            var stroke = U.Stroke(card.transform, "Stroke", U.T.Line, 32, 4f);
            U.Stretch(stroke.rectTransform);
            stroke.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var h = U.HBox(card.rectTransform, 22, 22, TextAnchor.MiddleLeft);
            h.childForceExpandHeight = false;
            if (dim) { var grp = card.gameObject.AddComponent<CanvasGroup>(); grp.alpha = 0.6f; }

            var ico = U.Box(card.transform, "Icon", icon, iconTint);
            ico.preserveAspect = true;
            U.LE(ico.rectTransform, prefW: 120, prefH: 120);

            var info = U.Node(card.transform, "Info");
            U.VBox(info, 4, 0, TextAnchor.MiddleLeft);
            U.LE(info, flexW: 1, minH: 120);
            U.Label(info, title, 38, U.T.Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            if (!string.IsNullOrEmpty(desc)) U.Label(info, desc, 29, U.T.InkSoft, TextAnchor.UpperLeft);
            if (!string.IsNullOrEmpty(extra)) U.Label(info, extra, 26, new Color(U.T.InkSoft.r, U.T.InkSoft.g, U.T.InkSoft.b, 0.85f), TextAnchor.UpperLeft);

            if (!string.IsNullOrEmpty(button))
            {
                var b = U.Btn(card.transform, button, U.T.Accent, U.T.AccentInk, 30, onClick);
                U.LE(b.GetComponent<RectTransform>(), prefW: 240, prefH: 112);
                U.SetEnabled(b, enabled, U.T.Accent, U.T.AccentInk);
            }
            else if (!string.IsNullOrEmpty(badge))
            {
                var bt = U.Label(card.transform, badge, 28, owned ? U.T.Good : U.T.InkSoft, TextAnchor.MiddleCenter, FontStyle.Bold);
                U.LE(bt.rectTransform, prefW: 190, prefH: 100);
            }
        }

        /// <summary>Menampilkan hasil aksi: nada sukses/gagal, pemberitahuan alasan, dan simpan.</summary>
        void Done(Result r, bool reward = false)
        {
            if (!r.Ok)
            {
                ctx.Toasts.Show(r.Reason);
                ctx.Audio.Error();
            }
            else if (reward) ctx.Audio.Reward();
            else ctx.Audio.Buy();
            ctx.Save();
            Refresh(true);
        }

        // ---------- Upgrade ----------

        void BuildUpgrades()
        {
            var g = ctx.Game;
            Header("Upgrade", "Biaya naik sekitar 1,15x tiap level, jadi pilih yang paling terasa dulu.");
            ShopRow();
            Section("Peralatan & tim");
            foreach (var def in Cfg.Upgrades)
            {
                var kind = def.Kind;
                int lvl = g.State.Level(kind);
                long cost = g.UpgradeCost(kind);
                var can = g.CanBuyUpgrade(kind);
                bool locked = g.State.Stage < def.MinStage;
                string label = locked ? "Tahap " + def.MinStage : cost < 0 ? "Maksimal" : Fmt.Rp(cost);
                string verb = kind == UpgradeKind.Karyawan && lvl == 0 ? "Rekrut" : "Beli";
                string extra = cost >= 0 && !locked ? "Berikutnya: " + def.Describe(lvl + 1) : null;
                if (!can.Ok && !locked && cost >= 0 && can.Reason != "Uang belum cukup") extra = can.Reason;
                Row(UiSprites.UpgradeIcon(kind), Color.white, def.Name + "  (Lv " + lvl + "/" + def.MaxLevel + ")",
                    def.Describe(lvl), extra, can.Ok ? verb + "\n" + label : label, can.Ok,
                    () => Done(g.BuyUpgrade(kind)), dim: locked);
            }
        }

        /// <summary>Baris paling atas: renovasi toko ke tahap berikutnya setelah omzet cukup.</summary>
        void ShopRow()
        {
            var g = ctx.Game;
            var cur = Cfg.Stages[g.State.Stage - 1];
            var next = g.NextStage();
            Section("Toko");
            var icon = UiSprites.TabWarung();
            if (next == null)
            {
                Row(icon, U.T.Accent, cur.Name, "Tokomu sudah di tahap tertinggi. Luar biasa!", null, null, false, null, "Maksimal", owned: true);
                return;
            }
            bool ready = g.ShopReady();
            string extra = ready
                ? (g.CanUpgradeShop().Ok ? "Omzet cukup, siap direnovasi!" : "Omzet cukup, tinggal kumpulkan uang renovasi")
                : "Terbuka setelah omzet " + Fmt.Rp(next.OmzetNeeded);
            Row(icon, U.T.Accent, "Upgrade Toko: " + next.Name, next.Look, extra,
                ready ? "Renovasi\n" + Fmt.Rp(next.RenovCost) : Fmt.Rp(next.RenovCost), ready,
                () => { if (ctx.ShopUpgrade != null) ctx.ShopUpgrade(); });
        }

        // ---------- Menu ----------

        void BuildMenu()
        {
            var g = ctx.Game;
            var s = g.State;
            Header("Menu", "Pelanggan memesan acak dari menu yang sudah kamu buka.");
            var ev = g.EventMenu();
            if (ev.Count > 0)
            {
                Section("Menu event " + Cfg.FindSeason(g.CurrentSeason).Name);
                foreach (var m in ev)
                    Row(ctx.Art.Food(m.Id), Color.white, m.Name, "Jual " + Fmt.Rp(g.Gross(m.Id)) + "  |  laba " + Fmt.Rp(g.Net(m.Id)) + "  |  " + g.TapsNeeded(m.Id) + " ketukan",
                        null, null, false, null, "Gratis", owned: true);
                Section("Menu tetap");
            }
            foreach (var m in Cfg.Menu)
            {
                var id = m.Id;
                bool owned = s.Menu.Contains(id);
                bool lockedStage = s.Stage < m.Stage;
                var can = g.CanBuyMenu(id);
                string desc = lockedStage ? "Resep belum terbuka" : "Jual " + Fmt.Rp(g.Gross(id)) + "  |  laba " + Fmt.Rp(g.Net(id)) + "  |  " + g.TapsNeeded(id) + " ketukan";
                Color tint = lockedStage ? new Color(0.25f, 0.25f, 0.25f, 0.5f) : Color.white;
                if (owned) Row(ctx.Art.Food(id), tint, m.Name, desc, null, null, false, null, "Dibuka", owned: true);
                else if (lockedStage) Row(ctx.Art.Food(id), tint, m.Name, desc, null, null, false, null, "Tahap " + m.Stage, dim: true);
                else Row(ctx.Art.Food(id), tint, m.Name, desc, null, "Buka\n" + Fmt.Rp(m.UnlockCost), can.Ok, () => Done(g.BuyMenu(id)));
            }
        }

        // ---------- Cerita ----------

        void BuildStory()
        {
            var g = ctx.Game;
            var s = g.State;
            Header("Cerita", null);
            Section("Perjalanan");
            foreach (var st in Cfg.Stages)
            {
                if (st.Id > s.Stage) continue;
                var card = U.Card(content, "Story", U.T.Surface, 32);
                var stroke = U.Stroke(card.transform, "Stroke", U.T.Line, 32, 4f);
                U.Stretch(stroke.rectTransform);
                stroke.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                U.VBox(card.rectTransform, 8, 26);
                U.Label(card.transform, "Tahap " + st.Id + ": " + st.Name, 36, U.T.Ink, TextAnchor.UpperLeft, FontStyle.Bold);
                U.Label(card.transform, st.Intro, 29, U.T.InkSoft, TextAnchor.UpperLeft);
            }
            Section("Pelanggan langgananmu");
            foreach (var ch in Cfg.Characters)
            {
                int aff;
                s.Affinity.TryGetValue(ch.Id, out aff);
                bool seasonLocked = ch.Season != Season.None && aff == 0 && g.CurrentSeason != ch.Season;
                if (seasonLocked)
                {
                    Row(UiSprites.Lock(), new Color(0.4f, 0.4f, 0.4f, 0.6f), "???", "Hanya datang saat event " + Cfg.FindSeason(ch.Season).Name, null, null, false, null, dim: true);
                    continue;
                }
                if (ch.Stage > s.Stage)
                {
                    Row(UiSprites.Lock(), new Color(0.4f, 0.4f, 0.4f, 0.6f), "???", "Akan datang di tahap " + ch.Stage, null, null, false, null, dim: true);
                    continue;
                }
                var fav = Cfg.FindMenu(ch.Fav);
                int nextAt = -1;
                foreach (var st in ch.Stories) if (aff < st.At) { nextAt = st.At; break; }
                var card = U.Card(content, "Char", U.T.Surface, 32);
                var stroke = U.Stroke(card.transform, "Stroke", U.T.Line, 32, 4f);
                U.Stretch(stroke.rectTransform);
                stroke.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                U.HBox(card.rectTransform, 22, 22, TextAnchor.UpperLeft);
                var pic = U.Box(card.transform, "Pic", ctx.Art.Person(ch.Id, 0), Color.white);
                pic.preserveAspect = true;
                U.LE(pic.rectTransform, prefW: 150, prefH: 200);
                var info = U.Node(card.transform, "Info");
                U.VBox(info, 6, 0);
                U.LE(info, flexW: 1);
                U.Label(info, ch.Name, 38, U.T.Ink, TextAnchor.UpperLeft, FontStyle.Bold);
                U.Label(info, ch.Role, 28, U.T.InkSoft, TextAnchor.UpperLeft);
                U.Label(info, "Suka: " + fav.Name + "  |  Keakraban " + aff + (nextAt > 0 ? " / " + nextAt : " (tamat)"), 28, U.T.InkSoft, TextAnchor.UpperLeft);
                foreach (var st in ch.Stories)
                {
                    if (aff < st.At) continue;
                    var q = U.Label(info, st.Text, 30, U.T.Ink, TextAnchor.UpperLeft, FontStyle.Italic);
                    q.lineSpacing = 1.05f;
                }
            }
        }

        // ---------- Toko & Misi ----------

        void BuildShop()
        {
            var g = ctx.Game;
            var s = g.State;
            Header("Toko & Misi", "Bintang didapat dari naik tahap, misi harian, dan iklan opsional. Tidak ada hadiah acak.");
            BuildEventCard();

            Section("Misi harian");
            foreach (var m in Cfg.Missions)
            {
                var id = m.Id;
                var p = g.GetMissionProgress(id);
                string desc = p.Value + " / " + p.Target;
                if (p.Claimed) Row(UiSprites.Mission(), U.T.Accent, m.Name, desc, null, null, false, null, "Diambil", owned: true);
                else Row(UiSprites.Mission(), U.T.Accent, m.Name, desc, null, "Ambil\nBintang " + m.Reward, p.Done, () => Done(g.ClaimMission(id), true));
            }

            Section("Dapatkan Bintang");
            int left = g.AdsLeft();
            Row(UiSprites.Tv(), U.T.Accent, "Tonton iklan", "Dapat " + Cfg.AdStars + " Bintang. Sisa hari ini: " + left + "/" + Cfg.MaxAdsPerDay + ". Selalu opsional.", null,
                "Bintang +" + Cfg.AdStars, left > 0, WatchAd);

            Section("Tampilan warung");
            foreach (var d in Cfg.Decor)
            {
                var id = d.Id;
                bool owned = s.DecorOwned.Contains(id);
                bool active = s.DecorActive == id;
                string desc = d.EventOnly ? "Hadiah event. Hanya mengubah tampilan." : "Hanya mengubah tampilan, tidak memengaruhi angka.";
                if (active) Row(UiSprites.DecorSwatch(id), Color.white, "Tema " + d.Name, desc, null, null, false, null, "Dipakai", owned: true);
                else if (owned) Row(UiSprites.DecorSwatch(id), Color.white, "Tema " + d.Name, desc, null, "Pakai", true, () => ApplyDecor(id));
                else if (d.EventOnly) Row(UiSprites.DecorSwatch(id), new Color(1, 1, 1, 0.55f), "Tema " + d.Name, desc, null, null, false, null, "Hadiah event", dim: true);
                else Row(UiSprites.DecorSwatch(id), Color.white, "Tema " + d.Name, desc, null, "Bintang " + d.Cost, s.Stars >= d.Cost, () => ApplyDecor(id));
            }

            Section("Lainnya");
            bool capMax = s.IdleCapLevel >= Cfg.IdleMaxLevel;
            Row(UiSprites.Moon(), U.T.Accent, "Batas hasil idle", "Saat ini " + Core.Game.IdleCapHours(s.IdleCapLevel) + " jam. Karyawan tetap berjualan walau game ditutup.", null,
                capMax ? null : "Bintang " + Cfg.IdleCapCost + "\n+1 jam", s.Stars >= Cfg.IdleCapCost, () => Done(g.BuyIdleCap()), capMax ? "Maks" : null, owned: capMax);
        }

        void ApplyDecor(string id)
        {
            var r = ctx.Game.BuyDecor(id);
            Done(r);
            if (r.Ok) ctx.Rebuild();
        }

        void WatchAd()
        {
            ctx.Ads.ShowRewarded(watched =>
            {
                if (!watched)
                {
                    ctx.Toasts.Show("Iklan belum tersedia atau dilewati, jadi belum ada hadiah. Coba lagi nanti.");
                    return;
                }
                var r = ctx.Game.RewardAd(false);
                if (r.Ok) ctx.Toasts.Show("Bintang +" + Cfg.AdStars + ". Terima kasih!");
                Done(r, true);
            });
        }

        void BuildEventCard()
        {
            var g = ctx.Game;
            var st = g.GetEventStatus();
            if (st == null)
            {
                Section("Event musiman");
                var card = U.Card(content, "EventIdle", U.T.Surface, 32);
                var stroke = U.Stroke(card.transform, "Stroke", U.T.Line, 32, 4f);
                U.Stretch(stroke.rectTransform);
                stroke.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                U.VBox(card.rectTransform, 8, 26);
                U.Label(card.transform, "Ramadan dan Lebaran", 36, U.T.Ink, TextAnchor.UpperLeft, FontStyle.Bold);
                U.Label(card.transform, "Event muncul otomatis mengikuti kalender Hijriah. Hadiah yang belum diambil saat event berakhir akan diberikan otomatis.", 29, U.T.InkSoft, TextAnchor.UpperLeft);
                return;
            }
            var def = Cfg.FindSeason(st.Season);
            Section("Event " + def.Name + " sedang berlangsung");
            var c = U.Card(content, "EventCard", U.T.Surface, 32);
            var s2 = U.Stroke(c.transform, "Stroke", U.T.Accent, 32, 6f);
            U.Stretch(s2.rectTransform);
            s2.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            U.VBox(c.rectTransform, 10, 26);
            var head = U.Node(c.transform, "Head");
            U.HBox(head, 18, 0, TextAnchor.MiddleLeft);
            var icon = U.Box(head, "Icon", st.Season == Season.Ramadan ? UiSprites.Moon() : UiSprites.Fireworks(), Color.white);
            U.LE(icon.rectTransform, prefW: 90, prefH: 90);
            var ht = U.Node(head, "T");
            U.VBox(ht, 2, 0);
            U.LE(ht, flexW: 1);
            U.Label(ht, def.Tagline, 40, U.T.Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            U.Label(ht, st.Served + " sajian event terjual", 29, U.T.InkSoft, TextAnchor.MiddleLeft);
            int last = def.Milestones[def.Milestones.Length - 1].At;
            var bar = U.Card(c.transform, "Bar", U.T.Line, 14);
            U.LE(bar.rectTransform, prefH: 22);
            var fill = U.Card(bar.transform, "Fill", U.T.Accent, 14);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(st.Served / (float)last), 1f);
            fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
            foreach (var r in def.Rules) U.Label(c.transform, "- " + r, 28, U.T.InkSoft, TextAnchor.UpperLeft);

            foreach (var m in st.Milestones)
            {
                var ms = m;
                var parts = new System.Collections.Generic.List<string>();
                if (ms.Milestone.Stars > 0) parts.Add("Bintang " + ms.Milestone.Stars);
                if (!string.IsNullOrEmpty(ms.Milestone.Decor)) parts.Add("Tema warung");
                string prize = "Hadiah: " + string.Join(" + ", parts.ToArray());
                var icon2 = !string.IsNullOrEmpty(ms.Milestone.Decor) ? UiSprites.DecorSwatch(ms.Milestone.Decor) : UiSprites.StarIcon();
                if (ms.Claimed) Row(icon2, Color.white, ms.Milestone.Label, prize, null, null, false, null, "Diambil", owned: true);
                else if (ms.Reached) Row(icon2, Color.white, ms.Milestone.Label, prize, null, "Ambil", true, () => Done(ctx.Game.ClaimMilestone(ms.Index), true));
                else Row(icon2, Color.white, ms.Milestone.Label, prize, null, null, false, null, st.Served + "/" + ms.Milestone.At, dim: true);
            }
        }
    }
}
