import { adsMode, type AdService } from '../ads';
import type { AudioManager } from '../audio';
import {
  AD_STARS,
  CHARACTERS,
  DECOR,
  IDLE_CAP_COST,
  IDLE_MAX_LEVEL,
  MAX_ADS_PER_DAY,
  MENU,
  MISSIONS,
  PROLOGUE,
  STAGES,
  seasonDef,
  type SeasonId,
  UPGRADES,
  type UpgradeKind,
} from '../game/config';
import { Game, GameEvent, idleCapHours, isEventMenu, menuById } from '../game/engine';
import { duration, rp } from '../game/format';
import { clearSave } from '../game/state';

type Tab = 'warung' | 'upgrade' | 'menu' | 'cerita' | 'toko';

export interface UIDeps {
  game: Game;
  ads: AdService;
  audio: AudioManager;
  save: () => void;
  reset: () => void;
}

const $ = <T extends HTMLElement>(sel: string, root: ParentNode = document) => root.querySelector<T>(sel)!;

export function createEventSink(): { emit: (e: GameEvent) => void; on: (fn: (e: GameEvent) => void) => void } {
  let handler: (e: GameEvent) => void = () => {};
  return { emit: (e) => handler(e), on: (fn) => (handler = fn) };
}

export class UI {
  private tab: Tab = 'warung';
  private view = $('#view');
  private modalRoot = $('#modal');
  private toasts = $('#toasts');
  private cards = new Map<number, HTMLElement>();
  private lastPanelHtml = '';
  private modalQueue: (() => HTMLElement)[] = [];
  private modalOpen = false;
  private adBusy = false;
  private scene!: HTMLElement;
  private grid!: HTMLElement;

  constructor(private d: UIDeps) {
    this.bindStatic();
    this.renderTab();
    this.refreshHud();
    this.applyTheme();
    this.bindSound();
    this.d.audio.setTheme(this.d.game.season);
    this.startupModals();
  }

  // ---------- pintu masuk dari game ----------

  handle(e: GameEvent): void {
    switch (e.type) {
      case 'spawn':
        this.syncCards();
        this.d.audio.spawn();
        break;
      case 'tap': {
        const c = this.d.game.queue.find((x) => x.id === e.customerId);
        this.d.audio.tap(c ? c.progress - 1 : 0);
        const el = this.cards.get(e.customerId);
        if (el) {
          el.classList.remove('bump');
          void el.offsetWidth;
          el.classList.add('bump');
        }
        navigator.vibrate?.(8);
        break;
      }
      case 'serve':
        this.floatText(e.customerId, `+${rp(e.net)}${e.tip > 0 ? ' 💛' : ''}`, e.tip > 0 ? 'tip' : '');
        this.removeCard(e.customerId, 'served');
        this.d.audio.serve(e.tip > 0, e.auto);
        break;
      case 'leave':
        this.removeCard(e.customerId, 'left');
        this.d.audio.leave();
        break;
      case 'stage':
        this.d.audio.stage();
        this.queueModal(() => this.stageModal(e.stage));
        this.applyTheme();
        break;
      case 'story':
        this.d.audio.story();
        this.toast(`💬 Cerita baru dari ${CHARACTERS.find((c) => c.id === e.charId)!.name}! Cek tab Cerita.`);
        break;
      case 'season':
        this.applyTheme();
        this.d.audio.setTheme(e.season);
        if (e.season) {
          const st = this.d.game.eventStatus();
          if (st && !st.seen) this.queueModal(() => this.eventIntro(e.season!));
        } else {
          this.toast('🎉 Event selesai. Terima kasih sudah ikut merayakan!');
        }
        this.renderTab();
        break;
      case 'rush':
        if (e.active) this.d.audio.rush();
        this.toast(e.active ? '🌇 Jam ngabuburit! Pelanggan membludak selama 45 detik.' : '🕌 Adzan magrib berkumandang. Selamat berbuka!');
        this.refreshEventBar();
        break;
      case 'buka':
        this.d.audio.buka();
        if (e.bonus > 0) this.toast(`🌙 Bonus buka puasa +${rp(e.bonus)}`);
        break;
      case 'settled':
        this.d.audio.reward();
        this.toast(`🎁 Hadiah event diambil otomatis: ⭐ +${e.stars}`);
        break;
      case 'changed':
        this.refreshHud();
        this.refreshEventBar();
        if (this.tab !== 'warung') this.renderPanel();
        break;
    }
  }

  /** Dipanggil tiap frame untuk memperbarui bar kesabaran. */
  frame(): void {
    if (this.tab !== 'warung') return;
    for (const c of this.d.game.queue) {
      const el = this.cards.get(c.id);
      if (!el) continue;
      const fill = el.querySelector<HTMLElement>('.patience i')!;
      const r = c.patience / c.maxPatience;
      fill.style.width = `${Math.max(0, r) * 100}%`;
      fill.dataset.level = r > 0.6 ? 'good' : r > 0.3 ? 'mid' : 'low';
    }
  }

  /** Pembaruan ringan sekali per detik (afordabilitas tombol di panel). */
  second(): void {
    this.refreshHud();
    this.refreshEventBar();
    if (this.tab !== 'warung') this.renderPanel();
  }

  // ---------- HUD ----------

  refreshHud(): void {
    const g = this.d.game;
    const s = g.state;
    $('#money').textContent = rp(s.money);
    $('#stars').textContent = String(s.stars);
    const st = STAGES[s.stage - 1];
    $('#stage-emoji').textContent = st.emoji;
    $('#stage-name').textContent = `Tahap ${st.id}: ${st.name}`;
    ($('#stage-fill') as HTMLElement).style.width = `${g.stageProgress() * 100}%`;
    const next = g.nextStage();
    $('#stage-hint').textContent = next
      ? `Omzet ${rp(s.omzet)} / ${rp(next.omzetNeeded)} untuk jadi ${next.name}`
      : `Omzet ${rp(s.omzet)} · tahap tertinggi tercapai 🎉`;
  }

  private applyTheme(): void {
    document.documentElement.dataset.theme = this.d.game.state.decor.active;
    document.documentElement.dataset.stage = String(this.d.game.state.stage);
    document.documentElement.dataset.season = this.d.game.season ?? '';
  }

  // ---------- tab ----------

  private bindStatic(): void {
    $('#tabs').addEventListener('click', (ev) => {
      const b = (ev.target as HTMLElement).closest<HTMLElement>('[data-tab]');
      if (!b) return;
      this.d.audio.click();
      this.tab = b.dataset.tab as Tab;
      document.querySelectorAll('#tabs button').forEach((x) => x.classList.toggle('on', x === b));
      this.renderTab();
    });
    $('#settings').addEventListener('click', () => this.settingsModal());
  }

  private renderTab(): void {
    this.cards.clear();
    this.lastPanelHtml = '';
    if (this.tab === 'warung') {
      this.view.innerHTML = `
        <section class="scene" id="scene">
          <div class="eventbar" id="eventbar" hidden>
            <span class="ev-icon" id="ev-icon"></span>
            <div class="ev-main"><b id="ev-title"></b><small id="ev-sub"></small></div>
            <span class="ev-gift" id="ev-gift"></span>
          </div>
          <div class="banner"><div class="stall" id="stall"></div></div>
          <p class="hint">Ketuk pelanggan untuk memasak pesanannya. Cepat = tip lebih besar!</p>
          <div class="grid" id="grid"></div>
        </section>`;
      this.scene = $('#scene');
      this.grid = $('#grid');
      this.grid.addEventListener('pointerdown', (ev) => {
        const card = (ev.target as HTMLElement).closest<HTMLElement>('[data-cid]');
        if (!card) return;
        ev.preventDefault();
        this.d.game.tap(Number(card.dataset.cid));
        this.updateProgress(Number(card.dataset.cid));
      });
      this.renderStall();
      this.syncCards();
      $('#eventbar').addEventListener('click', () => this.switchTab('toko'));
      this.refreshEventBar();
    } else {
      this.view.innerHTML = `<section class="panel" id="panel"></section>`;
      this.bindPanel();
      this.renderPanel();
    }
  }

  private renderStall(): void {
    const g = this.d.game;
    const s = g.state;
    const st = STAGES[s.stage - 1];
    const crew = s.upgrades.karyawan > 0 ? ' 🧑‍🍳' : '';
    const deco =
      g.season === 'ramadan'
        ? '<span class="deco l">🏮</span><span class="deco r">🌙</span>'
        : g.season === 'lebaran'
          ? '<span class="deco l">🎆</span><span class="deco r">🏮</span>'
          : '';
    $('#stall').innerHTML = `${deco}<span class="stall-emoji">${st.emoji}</span><span class="stall-crew">${crew}</span>`;
  }

  // ---------- kartu pelanggan ----------

  private syncCards(): void {
    if (this.tab !== 'warung') return;
    const g = this.d.game;
    this.renderStall();
    for (const c of g.queue) {
      if (this.cards.has(c.id)) continue;
      const m = menuById(c.menuId);
      const ch = CHARACTERS.find((x) => x.id === c.charId);
      const el = document.createElement('button');
      el.className = isEventMenu(c.menuId) ? 'card event' : 'card';
      el.dataset.cid = String(c.id);
      el.innerHTML = `
        <div class="who"><span class="avatar">${c.avatar}</span><span class="name">${ch ? ch.name : 'Pelanggan'}</span></div>
        <div class="order"><span class="food">${m.emoji}</span><span>${m.name}</span>${isEventMenu(c.menuId) ? '<em class="tag">Event</em>' : ''}</div>
        <div class="progress">${'<i></i>'.repeat(g.tapsNeeded(c.menuId))}</div>
        <div class="patience"><i data-level="good"></i></div>`;
      this.grid.appendChild(el);
      this.cards.set(c.id, el);
      this.updateProgress(c.id);
    }
    // slot kosong sebagai placeholder
    this.grid.querySelectorAll('.empty').forEach((x) => x.remove());
    for (let i = g.queue.length; i < g.slots(); i++) {
      const e = document.createElement('div');
      e.className = 'card empty';
      e.innerHTML = `<span>Menunggu pelanggan…</span>`;
      this.grid.appendChild(e);
    }
    this.grid.dataset.slots = String(g.slots());
  }

  private updateProgress(id: number): void {
    const c = this.d.game.queue.find((x) => x.id === id);
    const el = this.cards.get(id);
    if (!c || !el) return;
    el.querySelectorAll('.progress i').forEach((dot, i) => dot.classList.toggle('on', i < c.progress));
  }

  private removeCard(id: number, why: 'served' | 'left'): void {
    const el = this.cards.get(id);
    this.cards.delete(id);
    if (el) {
      el.classList.add(why);
      el.removeAttribute('data-cid');
      setTimeout(() => {
        el.remove();
        this.syncCards();
      }, 350);
    }
  }

  private floatText(id: number, text: string, cls: string): void {
    const el = this.cards.get(id);
    if (!el || this.tab !== 'warung') return;
    const sr = this.scene.getBoundingClientRect();
    const r = el.getBoundingClientRect();
    const f = document.createElement('div');
    f.className = `float ${cls}`;
    f.textContent = text;
    f.style.left = `${r.left - sr.left + r.width / 2}px`;
    f.style.top = `${r.top - sr.top + 8}px`;
    this.scene.appendChild(f);
    setTimeout(() => f.remove(), 1000);
  }

  // ---------- panel (upgrade, menu, cerita, toko) ----------

  private bindPanel(): void {
    $('#panel').addEventListener('click', (ev) => {
      const b = (ev.target as HTMLElement).closest<HTMLButtonElement>('[data-act]');
      if (!b || b.disabled) return;
      const g = this.d.game;
      const act = b.dataset.act!;
      const id = b.dataset.id!;
      let r: { ok: boolean; reason?: string } = { ok: true };
      if (act === 'upgrade') r = g.buyUpgrade(id as UpgradeKind);
      else if (act === 'menu') r = g.buyMenu(id);
      else if (act === 'decor') r = g.buyDecor(id);
      else if (act === 'mission') r = g.claimMission(id);
      else if (act === 'milestone') {
        r = g.claimMilestone(Number(id));
        if (r.ok) this.toast('🎁 Hadiah event diambil!');
      }
      else if (act === 'idlecap') r = g.buyIdleCap();
      else if (act === 'ad') {
        void this.watchAd('stars');
        return;
      }
      if (!r.ok && 'reason' in r && r.reason) this.toast(r.reason);
      if (!r.ok) this.d.audio.error();
      else if (act === 'mission' || act === 'milestone') this.d.audio.reward();
      else this.d.audio.buy();
      if (act === 'decor') this.applyTheme();
      this.d.save();
    });
  }

  private renderPanel(): void {
    if (this.tab === 'warung') return;
    const html = {
      upgrade: () => this.upgradeHtml(),
      menu: () => this.menuHtml(),
      cerita: () => this.storyHtml(),
      toko: () => this.shopHtml(),
    }[this.tab]();
    if (html === this.lastPanelHtml) return; // hindari render ulang yang menelan klik
    this.lastPanelHtml = html;
    $('#panel').innerHTML = html;
  }

  private upgradeHtml(): string {
    const g = this.d.game;
    const s = g.state;
    const rows = UPGRADES.map((u) => {
      const lvl = s.upgrades[u.kind];
      const cost = g.upgradeCost(u.kind);
      const r = g.canBuyUpgrade(u.kind);
      const locked = s.stage < u.minStage;
      const label = locked ? `🔒 Tahap ${u.minStage}` : cost === null ? 'Maksimal' : rp(cost);
      const verb = u.kind === 'karyawan' && lvl === 0 ? 'Rekrut' : 'Beli';
      const nextDesc = cost !== null && !locked ? `<small class="next">Berikutnya: ${u.describe(lvl + 1)}</small>` : '';
      return `
        <div class="row ${locked ? 'locked' : ''}">
          <div class="ico">${u.emoji}</div>
          <div class="info">
            <b>${u.name} <em>Lv ${lvl}${u.maxLevel ? `/${u.maxLevel}` : ''}</em></b>
            <span>${u.describe(lvl)}</span>${nextDesc}
            ${!r.ok && !locked && cost !== null && r.reason !== 'Uang belum cukup' ? `<small class="warn">${r.reason}</small>` : ''}
          </div>
          <button class="btn small" data-act="upgrade" data-id="${u.kind}" ${r.ok ? '' : 'disabled'}>${r.ok ? `${verb}<br>${label}` : label}</button>
        </div>`;
    }).join('');
    return `<h2>Upgrade</h2><p class="sub">Biaya naik sekitar 1,15× tiap level, jadi pilih yang paling terasa dulu.</p>${rows}`;
  }

  private menuHtml(): string {
    const g = this.d.game;
    const s = g.state;
    const rows = MENU.map((m) => {
      const owned = s.menu.includes(m.id);
      const r = g.canBuyMenu(m.id);
      const lockedStage = s.stage < m.stage;
      const stats = `Jual ${rp(g.gross(m.id))} · laba ${rp(g.net(m.id))} · ${g.tapsNeeded(m.id)} ketukan`;
      let btn = '';
      if (owned) btn = `<span class="badge">Dibuka</span>`;
      else if (lockedStage) btn = `<span class="badge lock">🔒 Tahap ${m.stage}</span>`;
      else btn = `<button class="btn small" data-act="menu" data-id="${m.id}" ${r.ok ? '' : 'disabled'}>Buka<br>${rp(m.unlockCost)}</button>`;
      return `
        <div class="row ${owned ? 'owned' : lockedStage ? 'locked' : ''}">
          <div class="ico">${m.emoji}</div>
          <div class="info"><b>${m.name}</b><span>${lockedStage ? 'Resep belum terbuka' : stats}</span></div>
          ${btn}
        </div>`;
    }).join('');
    const evItems = g.eventMenu();
    const evRows = evItems
      .map(
        (m) => `
        <div class="row owned">
          <div class="ico">${m.emoji}</div>
          <div class="info"><b>${m.name}</b><span>Jual ${rp(g.gross(m.id))} · laba ${rp(g.net(m.id))} · ${g.tapsNeeded(m.id)} ketukan</span></div>
          <span class="badge">Gratis</span>
        </div>`,
      )
      .join('');
    const evSection = g.season
      ? `<div class="section-title">Menu event ${seasonDef(g.season).name}</div>${evRows}<div class="section-title">Menu tetap</div>`
      : '';
    return `<h2>Menu</h2><p class="sub">Pelanggan memesan acak dari menu yang sudah kamu buka.</p>${evSection}${rows}`;
  }

  private storyHtml(): string {
    const s = this.d.game.state;
    const stageStories = STAGES.filter((st) => st.id <= s.stage)
      .map((st) => `<div class="story main"><b>${st.emoji} Tahap ${st.id}: ${st.name}</b><p>${st.intro}</p></div>`)
      .join('');
    const chars = CHARACTERS.map((c) => {
      if (c.season && (s.affinity[c.id] ?? 0) === 0 && this.d.game.season !== c.season) {
        return `<div class="char locked"><div class="ico">❔</div><div class="info"><b>???</b><span>Hanya datang saat event ${seasonDef(c.season).name}</span></div></div>`;
      }
      if (c.stage > s.stage) {
        return `<div class="char locked"><div class="ico">❔</div><div class="info"><b>???</b><span>Akan datang di tahap ${c.stage}</span></div></div>`;
      }
      const aff = s.affinity[c.id] ?? 0;
      const fav = menuById(c.fav);
      const unlocked = c.stories.filter((st) => aff >= st.at);
      const nextAt = c.stories.find((st) => aff < st.at)?.at;
      return `
        <div class="char">
          <div class="ico">${c.emoji}</div>
          <div class="info">
            <b>${c.name} <em>${c.role}</em></b>
            <span>Suka: ${fav.emoji} ${fav.name} · Keakraban ${aff}${nextAt ? ` / ${nextAt}` : ' (tamat)'}</span>
            ${unlocked.map((st) => `<p class="quote">${st.text}</p>`).join('')}
          </div>
        </div>`;
    }).join('');
    return `<h2>Cerita</h2><div class="section-title">Perjalanan</div>${stageStories}<div class="section-title">Pelanggan langgananmu</div>${chars}`;
  }

  private shopHtml(): string {
    const g = this.d.game;
    const s = g.state;
    const missions = MISSIONS.map((m) => {
      const p = g.missionProgress(m.id);
      const btn = p.claimed
        ? `<span class="badge">Diambil</span>`
        : `<button class="btn small" data-act="mission" data-id="${m.id}" ${p.done ? '' : 'disabled'}>⭐ ${m.reward}</button>`;
      return `
        <div class="row ${p.claimed ? 'owned' : ''}">
          <div class="ico">🎯</div>
          <div class="info"><b>${m.name}</b><div class="bar mini"><i style="width:${(p.value / p.target) * 100}%"></i></div><small>${p.value} / ${p.target}</small></div>
          ${btn}
        </div>`;
    }).join('');

    const left = g.adsLeft();
    const ad = `
      <div class="row">
        <div class="ico">📺</div>
        <div class="info"><b>Tonton iklan</b><span>Dapat ⭐ ${AD_STARS}. Sisa hari ini: ${left}/${MAX_ADS_PER_DAY}. Selalu opsional.</span></div>
        <button class="btn small" data-act="ad" ${left > 0 ? '' : 'disabled'}>⭐ +${AD_STARS}</button>
      </div>`;

    const decor = DECOR.map((d) => {
      const owned = s.decor.owned.includes(d.id);
      const active = s.decor.active === d.id;
      const eventLocked = d.eventOnly && !owned;
      const btn = eventLocked
        ? `<span class="badge lock">🔒 Hadiah event</span>`
        : active
        ? `<span class="badge">Dipakai</span>`
        : owned
          ? `<button class="btn small ghost" data-act="decor" data-id="${d.id}">Pakai</button>`
          : `<button class="btn small" data-act="decor" data-id="${d.id}" ${s.stars >= d.cost ? '' : 'disabled'}>⭐ ${d.cost}</button>`;
      return `
        <div class="row ${active ? 'owned' : ''}">
          <div class="ico">${d.emoji}</div>
          <div class="info"><b>Tema ${d.name}</b><span>Hanya mengubah tampilan, tidak memengaruhi angka.</span></div>
          ${btn}
        </div>`;
    }).join('');

    const eventHtml = this.eventCardHtml();
    const capMax = s.idleCapLevel >= IDLE_MAX_LEVEL;
    const idle = `
      <div class="row">
        <div class="ico">🌙</div>
        <div class="info"><b>Batas hasil idle</b><span>Saat ini ${idleCapHours(s.idleCapLevel)} jam. Karyawan tetap berjualan walau game ditutup.</span></div>
        ${capMax ? '<span class="badge">Maks</span>' : `<button class="btn small" data-act="idlecap" ${s.stars >= IDLE_CAP_COST ? '' : 'disabled'}>⭐ ${IDLE_CAP_COST}<br>+1 jam</button>`}
      </div>`;

    return `
      <h2>Toko & Misi</h2>
      <p class="sub">Bintang didapat dari naik tahap, misi harian, dan iklan opsional. Tidak ada hadiah acak.</p>
      ${eventHtml}
      <div class="section-title">Misi harian</div>${missions}
      <div class="section-title">Dapatkan Bintang</div>${ad}
      <div class="section-title">Tampilan warung</div>${decor}
      <div class="section-title">Lainnya</div>${idle}`;
  }

  // ---------- event musiman ----------

  private switchTab(tab: Tab): void {
    this.tab = tab;
    document.querySelectorAll<HTMLElement>('#tabs button').forEach((x) => x.classList.toggle('on', x.dataset.tab === tab));
    this.renderTab();
  }

  private clock(sec: number): string {
    const t = Math.ceil(sec);
    return `${Math.floor(t / 60)}:${String(t % 60).padStart(2, '0')}`;
  }

  /** Memperbarui bar event di tab Warung lewat textContent supaya elemennya tidak diganti (klik tetap tertangkap). */
  private refreshEventBar(): void {
    const bar = document.getElementById('eventbar');
    if (!bar) return;
    const g = this.d.game;
    const st = g.eventStatus();
    if (!st) {
      bar.hidden = true;
      return;
    }
    const def = seasonDef(st.season);
    bar.hidden = false;
    bar.dataset.season = st.season;
    const rush = g.rushState();
    bar.classList.toggle('rush', !!rush?.active);
    $('#ev-icon').textContent = def.emoji;
    $('#ev-title').textContent = `${def.name} · ${def.tagline}`;
    let sub: string;
    if (rush) {
      sub = rush.active ? `🔥 Jam ngabuburit! Sisa ${this.clock(rush.seconds)}` : `Ngabuburit berikutnya ${this.clock(rush.seconds)}`;
    } else {
      sub = 'THR: tip 2× · meja tambahan';
    }
    const next = st.next ? ` · ${st.served}/${st.next.at} sajian` : ' · semua hadiah tercapai';
    $('#ev-sub').textContent = sub + next;
    const claimable = st.milestones.filter((m) => m.reached && !m.claimed).length;
    $('#ev-gift').textContent = claimable > 0 ? `🎁 ${claimable}` : '';
  }

  private eventCardHtml(): string {
    const g = this.d.game;
    const st = g.eventStatus();
    if (!st) {
      return `
        <div class="section-title">Event musiman</div>
        <div class="event-card idle">
          <b>🌙 Ramadan dan 🎆 Lebaran</b>
          <p>Event muncul otomatis mengikuti kalender Hijriah. Hadiah yang belum diambil saat event berakhir akan diberikan otomatis.</p>
        </div>`;
    }
    const def = seasonDef(st.season);
    const last = def.milestones[def.milestones.length - 1].at;
    const rows = st.milestones
      .map((m) => {
        const prize = [m.stars ? `⭐ ${m.stars}` : '', m.decor ? 'Tema warung' : ''].filter(Boolean).join(' + ');
        const btn = m.claimed
          ? `<span class="badge">Diambil</span>`
          : m.reached
            ? `<button class="btn small" data-act="milestone" data-id="${m.index}">Ambil</button>`
            : `<span class="badge lock">${st.served}/${m.at}</span>`;
        return `
          <div class="row ${m.claimed ? 'owned' : m.reached ? '' : 'locked'}">
            <div class="ico">${m.decor ? '🎨' : '⭐'}</div>
            <div class="info"><b>${m.label}</b><span>Hadiah: ${prize}</span></div>
            ${btn}
          </div>`;
      })
      .join('');
    return `
      <div class="section-title">Event ${def.name} sedang berlangsung</div>
      <div class="event-card" data-season="${st.season}">
        <div class="ev-head"><span class="ev-icon">${def.emoji}</span><div><b>${def.tagline}</b><small>${st.served} sajian event terjual</small></div></div>
        <div class="bar"><i style="width:${Math.min(100, (st.served / last) * 100)}%"></i></div>
        <ul>${def.rules.map((r) => `<li>${r}</li>`).join('')}</ul>
      </div>
      ${rows}`;
  }

  private eventIntro(season: SeasonId): HTMLElement {
    const def = seasonDef(season);
    this.d.audio.eventStart(season);
    return this.dialog(
      `${def.emoji} Event ${def.name}!`,
      `<p>${def.intro}</p><ul class="rules">${def.rules.map((r) => `<li>${r}</li>`).join('')}</ul>
       <p class="small">Hadiah dari event ada di tab Toko. Event berakhir otomatis, dan hadiah yang belum diambil akan diberikan.</p>`,
      [
        {
          label: 'Ayo mulai!',
          primary: true,
          onClick: () => {
            this.d.game.markEventSeen();
            this.d.save();
          },
        },
      ],
    );
  }

  /** Tombol kembali Android. Mengembalikan true jika sudah ditangani. */
  handleBack(): boolean {
    const overlay = this.modalRoot.querySelector('.overlay');
    if (overlay) {
      // Iklan tidak boleh ditutup paksa; dialog lain ditutup lewat tombol utamanya
      if (!overlay.querySelector('.ad')) overlay.querySelector<HTMLButtonElement>('.actions .btn:not(.danger)')?.click();
      return true;
    }
    if (this.tab !== 'warung') {
      this.d.audio.click();
      this.switchTab('warung');
      return true;
    }
    return false;
  }

  // ---------- iklan ----------

  private async watchAd(kind: 'stars' | 'idle2x'): Promise<boolean> {
    if (this.adBusy) return false;
    this.adBusy = true;
    try {
      const watched = await this.d.ads.showRewardedAd();
      if (!watched) {
        this.toast('Iklan belum tersedia atau dilewati, jadi belum ada hadiah. Coba lagi nanti.');
        return false;
      }
      const r = this.d.game.rewardAd(kind);
      if (!r.ok) this.toast(r.reason);
      else if (kind === 'stars') {
        this.d.audio.reward();
        this.toast(`⭐ +${AD_STARS} Bintang. Terima kasih!`);
      }
      this.d.save();
      return r.ok;
    } finally {
      this.adBusy = false;
    }
  }

  // ---------- modal ----------

  private startupModals(): void {
    const g = this.d.game;
    if (!g.state.introSeen) {
      this.queueModal(() =>
        this.dialog(
          '🛒 Dari Nol',
          `<p>${PROLOGUE}</p><p class="small">Ketuk pelanggan untuk memasak. Layani cepat untuk dapat tip. Tidak ada kalah, pelanggan yang bosan menunggu cuma pergi.</p>`,
          [{ label: 'Mulai berjualan', primary: true, onClick: () => g.markIntroSeen() }],
        ),
      );
    }
    const p = g.state.pendingIdle;
    if (p) this.queueModal(() => this.idleModal(p.money, p.seconds));
    const ev = g.eventStatus();
    if (ev && !ev.seen) this.queueModal(() => this.eventIntro(ev.season));
    if (g.pendingSettled > 0) {
      this.toast(`🎁 Hadiah event yang belum diambil diberikan otomatis: ⭐ +${g.pendingSettled}`);
      g.pendingSettled = 0;
    }
  }

  private idleModal(money: number, seconds: number): HTMLElement {
    const g = this.d.game;
    const left = g.adsLeft();
    return this.dialog(
      'Selamat datang kembali! 👋',
      `<p>Selama ${duration(seconds)} kamu pergi, karyawan tetap berjualan dan mengumpulkan:</p><div class="big">${rp(money)}</div>`,
      [
        {
          label: `Ambil ${rp(money)}`,
          primary: true,
          onClick: () => {
            g.collectIdle(1);
            this.d.audio.coins();
            this.d.save();
          },
        },
        ...(left > 0
          ? [
              {
                label: `📺 Tonton iklan, ambil ${rp(money * 2)} (2×)`,
                onClick: async () => {
                  const okAd = await this.watchAd('idle2x');
                  if (okAd) this.d.audio.coins();
                  if (!okAd && g.state.pendingIdle) {
                    // iklan dilewati: tetap beri hasil normal, tanpa menghukum pemain
                    g.collectIdle(1);
                    this.d.save();
                  }
                },
              },
            ]
          : []),
      ],
    );
  }

  private stageModal(stage: number): HTMLElement {
    const st = STAGES[stage - 1];
    const unlocked = MENU.filter((m) => m.stage === stage).map((m) => `${m.emoji} ${m.name}`);
    const chars = CHARACTERS.filter((c) => c.stage === stage).map((c) => `${c.emoji} ${c.name}`);
    const extra = [
      unlocked.length ? `<p class="small">Resep baru bisa dibuka: ${unlocked.join(', ')}</p>` : '',
      chars.length ? `<p class="small">Pelanggan baru: ${chars.join(', ')}</p>` : '',
      stage === 3 ? `<p class="small">🧑‍🍳 Karyawan sekarang bisa direkrut di tab Upgrade.</p>` : '',
      stage > 1 ? `<p class="small">Meja maksimal naik jadi ${Math.min(6, stage + 1)}. ⭐ +10 Bintang!</p>` : '',
    ].join('');
    return this.dialog(`${st.emoji} Naik tahap: ${st.name}!`, `<p>${st.intro}</p>${extra}`, [
      { label: 'Lanjut', primary: true, onClick: () => this.d.save() },
    ]);
  }

  private bindSound(): void {
    const btn = $('#sound');
    const update = () => {
      const on = this.d.audio.anyOn;
      btn.textContent = on ? '🔊' : '🔇';
      btn.setAttribute('aria-label', on ? 'Matikan suara' : 'Nyalakan suara');
    };
    update();
    this.d.audio.onPrefsChange(update);
    btn.addEventListener('click', () => {
      this.d.audio.unlock();
      this.d.audio.toggleAll();
      this.d.audio.click();
    });
  }

  private settingsModal(): void {
    this.queueModal(() => {
      const a = this.d.audio;
      const el = this.dialog(
        '⚙️ Pengaturan',
        `<label class="toggle"><input type="checkbox" id="opt-sfx" ${a.prefs.sfx ? 'checked' : ''}><span>🔔 Efek suara</span></label>
         <label class="toggle"><input type="checkbox" id="opt-music" ${a.prefs.music ? 'checked' : ''}><span>🎵 Musik latar</span></label>
         <p class="small">Progres tersimpan otomatis di perangkat ini.</p>
         <p class="small">Dari Nol v0.1${adsMode === 'simulated' ? ' · iklan di versi web hanya simulasi.' : adsMode === 'test' ? ' · mode iklan uji.' : ''}</p>`,
        [
          { label: 'Tutup', primary: true, onClick: () => {} },
          {
            label: 'Hapus semua progres',
            danger: true,
            onClick: () => {
              if (confirm('Hapus semua progres dan mulai dari nol lagi? Ini tidak bisa dibatalkan.')) {
                clearSave(localStorageOrNull());
                this.d.reset();
              }
            },
          },
        ],
      );
      $<HTMLInputElement>('#opt-sfx', el).addEventListener('change', (ev) => {
        a.unlock();
        a.setSfx((ev.target as HTMLInputElement).checked);
        a.click();
      });
      $<HTMLInputElement>('#opt-music', el).addEventListener('change', (ev) => {
        a.unlock();
        a.setMusic((ev.target as HTMLInputElement).checked);
      });
      return el;
    });
  }

  private queueModal(make: () => HTMLElement): void {
    this.modalQueue.push(make);
    this.pumpModal();
  }

  private pumpModal(): void {
    if (this.modalOpen) return;
    const make = this.modalQueue.shift();
    if (!make) return;
    this.modalOpen = true;
    const el = make();
    this.modalRoot.appendChild(el);
  }

  private dialog(
    title: string,
    body: string,
    buttons: { label: string; primary?: boolean; danger?: boolean; onClick: () => void | Promise<void> }[],
  ): HTMLElement {
    const wrap = document.createElement('div');
    wrap.className = 'overlay';
    wrap.innerHTML = `<div class="dialog" role="dialog" aria-modal="true"><h3>${title}</h3><div class="body">${body}</div><div class="actions"></div></div>`;
    const actions = $('.actions', wrap);
    for (const b of buttons) {
      const btn = document.createElement('button');
      btn.className = `btn${b.primary ? '' : ' ghost'}${b.danger ? ' danger' : ''}`;
      btn.textContent = b.label;
      btn.addEventListener('click', async () => {
        this.d.audio.click();
        btn.disabled = true;
        await b.onClick();
        wrap.remove();
        this.modalOpen = false;
        this.refreshHud();
        this.pumpModal();
      });
      actions.appendChild(btn);
    }
    return wrap;
  }

  toast(text: string): void {
    const t = document.createElement('div');
    t.className = 'toast';
    t.textContent = text;
    while (this.toasts.children.length >= 3) this.toasts.firstElementChild?.remove(); // maksimal 3 toast di layar
    this.toasts.appendChild(t);
    setTimeout(() => t.remove(), 2600);
  }
}

function localStorageOrNull(): Storage | null {
  try {
    return window.localStorage;
  } catch {
    return null;
  }
}

