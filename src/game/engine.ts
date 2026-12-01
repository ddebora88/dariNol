import {
  AD_STARS,
  BASE_PATIENCE,
  BUKA_BONUS,
  CHARACTERS,
  DECOR,
  EVENT_MENU,
  GENERIC_AVATARS,
  IDLE_BASE_HOURS,
  IDLE_CAP_COST,
  IDLE_FACTOR,
  IDLE_MAX_LEVEL,
  LEBARAN_ARRIVAL,
  LEBARAN_EXTRA_SLOTS,
  LEBARAN_TIP_MULT,
  MAX_ADS_PER_DAY,
  MAX_SLOTS,
  MENU,
  MISSIONS,
  PRICE_GROWTH,
  RUSH_ARRIVAL,
  RUSH_COOLDOWN,
  RUSH_DURATION,
  RUSH_FIRST_DELAY,
  SEASONS,
  STAGES,
  STAGE_UP_STARS,
  TAP_BONUS,
  UPGRADES,
  UpgradeDef,
  UpgradeKind,
  karyawanInterval,
  seasonDef,
  type EventMenuItem,
  type MenuItem,
  type Milestone,
  type SeasonId,
} from './config';
import { seasonAt, seasonKey } from './season';
import { EventProgress, State, dateKey, emptyDaily, newState } from './state';

export interface Customer {
  id: number;
  charId: string | null;
  avatar: string;
  menuId: string;
  patience: number;
  maxPatience: number;
  progress: number;
}

export type GameEvent =
  | { type: 'spawn'; customerId: number }
  | { type: 'tap'; customerId: number }
  | { type: 'serve'; customerId: number; gross: number; net: number; tip: number; auto: boolean }
  | { type: 'leave'; customerId: number }
  | { type: 'stage'; stage: number }
  | { type: 'story'; charId: string; index: number }
  | { type: 'season'; season: SeasonId | null }
  | { type: 'rush'; active: boolean }
  | { type: 'buka'; bonus: number }
  | { type: 'settled'; stars: number }
  | { type: 'changed' };

export interface Options {
  state?: State;
  now?: () => number;
  rng?: () => number;
  emit?: (e: GameEvent) => void;
  /**
   * Memaksa musim tertentu (untuk pratinjau dan tes). `null` = tanpa event, `undefined` = otomatis
   * mengikuti kalender Hijriah.
   */
  season?: SeasonId | null;
}

export type Result = { ok: true } | { ok: false; reason: string };
const ok: Result = { ok: true };
const no = (reason: string): Result => ({ ok: false, reason });

export const menuById = (id: string): MenuItem => MENU.find((m) => m.id === id) ?? EVENT_MENU.find((m) => m.id === id)!;
export const isEventMenu = (id: string): boolean => EVENT_MENU.some((m) => m.id === id);
export const upgradeDef = (k: UpgradeKind): UpgradeDef => UPGRADES.find((u) => u.kind === k)!;

/** Pembulatan ke 2 angka penting supaya biaya terlihat rapi (mis. 9.200 bukan 9.187). */
export function niceRound(n: number): number {
  if (n < 100) return Math.round(n);
  const p = 10 ** (Math.floor(Math.log10(n)) - 1);
  return Math.round(n / p) * p;
}

export function idleCapHours(level: number): number {
  return IDLE_BASE_HOURS + level;
}

export class Game {
  state: State;
  queue: Customer[] = [];
  private nextId = 1;
  private spawnTimer = 1.5;
  private empTimer = 0;
  private sec = 0;
  /** Musim aktif saat ini (null di luar Ramadan dan Lebaran). */
  season: SeasonId | null = null;
  private seasonKeyNow: string | null = null;
  private seasonOverride: SeasonId | null | undefined;
  private rush = { active: false, t: RUSH_FIRST_DELAY, earned: 0 };
  /** Bintang dari hadiah event yang diambil otomatis saat game dibuka (untuk ditampilkan UI). */
  pendingSettled = 0;
  private now: () => number;
  private rng: () => number;
  private emit: (e: GameEvent) => void;

  constructor(opts: Options = {}) {
    this.now = opts.now ?? Date.now;
    this.rng = opts.rng ?? Math.random;
    this.emit = opts.emit ?? (() => {});
    this.state = opts.state ?? newState(this.now());
    this.seasonOverride = opts.season;
    this.ensureDaily();
    this.applyOffline();
    this.refreshSeason(true);
  }

  // ---------- rumus ekonomi ----------

  priceMult(): number {
    return PRICE_GROWTH ** this.state.upgrades.bumbu;
  }

  /** Meja dari upgrade, dibatasi tahap. Tidak termasuk meja tambahan event. */
  baseSlots(): number {
    return Math.min(this.slotCap(), 1 + this.state.upgrades.etalase);
  }

  slots(): number {
    return this.baseSlots() + (this.season === 'lebaran' ? LEBARAN_EXTRA_SLOTS : 0);
  }

  /** Batas slot dari tahap saat ini: tahap 1 = 2 slot, tahap 5 = 6 slot. */
  slotCap(): number {
    return Math.min(MAX_SLOTS, this.state.stage + 1);
  }

  perTap(): number {
    return 1 + TAP_BONUS * this.state.upgrades.alat;
  }

  tapsNeeded(menuId: string): number {
    return Math.max(1, Math.ceil(menuById(menuId).taps / this.perTap() - 1e-9));
  }

  gross(menuId: string): number {
    return Math.round(menuById(menuId).price * this.priceMult());
  }

  net(menuId: string): number {
    return this.gross(menuId) - menuById(menuId).cost;
  }

  upgradeCost(kind: UpgradeKind): number | null {
    const def = upgradeDef(kind);
    const lvl = this.state.upgrades[kind];
    if (lvl >= def.maxLevel) return null;
    if (def.costs) return def.costs[lvl];
    return niceRound(def.baseCost * def.growth ** lvl);
  }

  /** Tahap berikutnya, atau null jika sudah di tahap akhir. */
  nextStage() {
    return STAGES[this.state.stage] ?? null;
  }

  stageProgress(): number {
    const next = this.nextStage();
    if (!next) return 1;
    const cur = STAGES[this.state.stage - 1].omzetNeeded;
    return Math.min(1, Math.max(0, (this.state.omzet - cur) / (next.omzetNeeded - cur)));
  }

  /** Perkiraan pemasukan idle per detik (0 jika belum ada karyawan). */
  idleRate(): { net: number; gross: number } {
    const lvl = this.state.upgrades.karyawan;
    if (lvl < 1) return { net: 0, gross: 0 };
    const best = this.state.menu
      .map((id) => ({ g: this.gross(id), n: this.net(id) }))
      .sort((a, b) => b.n - a.n)
      .slice(0, 3);
    const g = best.reduce((s, x) => s + x.g, 0) / best.length;
    const n = best.reduce((s, x) => s + x.n, 0) / best.length;
    const perSec = (1 / karyawanInterval(lvl)) * IDLE_FACTOR;
    return { net: n * perSec, gross: g * perSec };
  }

  idleCapSeconds(): number {
    return idleCapHours(this.state.idleCapLevel) * 3600;
  }

  // ---------- offline / idle ----------

  private applyOffline(): void {
    const s = this.state;
    const elapsed = Math.max(0, (this.now() - s.lastSeen) / 1000);
    s.lastSeen = this.now();
    if (elapsed < 60) return;
    const rate = this.idleRate();
    if (rate.net <= 0) return;
    const secs = Math.min(elapsed, this.idleCapSeconds());
    const add = { money: Math.floor(rate.net * secs), omzet: Math.floor(rate.gross * secs), seconds: secs };
    if (add.money < 1) return;
    const p = s.pendingIdle;
    s.pendingIdle = p
      ? { money: p.money + add.money, omzet: p.omzet + add.omzet, seconds: Math.min(p.seconds + secs, this.idleCapSeconds()) }
      : add;
  }

  /** Mengambil hasil idle. `multiplier` = 2 jika pemain menonton iklan berhadiah. */
  collectIdle(multiplier = 1): Result {
    const p = this.state.pendingIdle;
    if (!p) return no('Tidak ada hasil idle');
    this.state.money += p.money * multiplier;
    this.state.omzet += p.omzet * multiplier;
    this.state.pendingIdle = null;
    this.checkStage();
    this.emit({ type: 'changed' });
    return ok;
  }

  // ---------- loop utama ----------

  tick(dt: number): void {
    dt = Math.min(dt, 1); // tab yang tidur tidak boleh meledakkan simulasi
    this.sec += dt;
    if (this.sec >= 1) {
      this.sec = 0;
      this.ensureDaily();
      this.refreshSeason();
    }
    this.tickRush(dt);

    // pelanggan datang
    this.spawnTimer -= dt;
    if (this.spawnTimer <= 0) {
      if (this.queue.length < this.slots()) this.spawn();
      this.spawnTimer = this.nextArrival();
    }

    // kesabaran habis = pelanggan pergi, tanpa denda
    for (const c of [...this.queue]) {
      c.patience -= dt;
      if (c.patience <= 0) {
        this.queue = this.queue.filter((x) => x !== c);
        this.state.stats.left++;
        this.emit({ type: 'leave', customerId: c.id });
      }
    }

    // karyawan melayani otomatis
    const lvl = this.state.upgrades.karyawan;
    if (lvl > 0) {
      this.empTimer += dt;
      const interval = karyawanInterval(lvl);
      if (this.empTimer >= interval) {
        const target = this.queue[0];
        if (target) {
          this.empTimer = 0;
          this.serve(target, true);
        } else {
          this.empTimer = interval; // siaga: langsung bekerja saat ada pelanggan
        }
      }
    }
  }

  /** Rata-rata jeda antar pelanggan; makin maju usahanya, makin ramai. */
  nextArrival(): number {
    const s = this.state;
    const ups = s.upgrades.alat + s.upgrades.bumbu + s.upgrades.etalase + s.upgrades.karyawan;
    const reputation = s.stage * 0.5 + s.menu.length * 0.15 + ups * 0.06;
    let mean = Math.min(7, Math.max(1.6, 7 - reputation));
    if (this.season === 'lebaran') mean *= LEBARAN_ARRIVAL;
    if (this.rush.active) mean *= RUSH_ARRIVAL;
    return mean * (0.7 + 0.6 * this.rng());
  }

  private pick<T>(arr: T[]): T {
    return arr[Math.min(arr.length - 1, Math.floor(this.rng() * arr.length))];
  }

  private spawn(): void {
    const s = this.state;
    const chars = CHARACTERS.filter((c) => c.stage <= s.stage && (!c.season || c.season === this.season));
    const evMenu = this.eventMenu();
    let charId: string | null = null;
    let avatar = this.pick(GENERIC_AVATARS);
    let menuId = this.pick(s.menu);
    if (evMenu.length) {
      const share = this.season === 'ramadan' && this.rush.active ? 0.7 : 0.4;
      if (this.rng() < share) menuId = this.pick(evMenu).id;
    }
    if (chars.length && this.rng() < 0.4) {
      const seasonal = chars.filter((c) => c.season);
      // karakter event lebih sering muncul karena eventnya singkat
      const ch = seasonal.length && this.rng() < 0.5 ? this.pick(seasonal) : this.pick(chars);
      charId = ch.id;
      avatar = ch.emoji;
      const favOk = s.menu.includes(ch.fav) || evMenu.some((m) => m.id === ch.fav);
      if (favOk && this.rng() < 0.6) menuId = ch.fav;
    }
    const c: Customer = {
      id: this.nextId++,
      charId,
      avatar,
      menuId,
      patience: BASE_PATIENCE,
      maxPatience: BASE_PATIENCE,
      progress: 0,
    };
    this.queue.push(c);
    this.emit({ type: 'spawn', customerId: c.id });
  }

  // ---------- aksi pemain ----------

  tap(customerId: number): void {
    const c = this.queue.find((x) => x.id === customerId);
    if (!c) return;
    this.state.stats.taps++;
    c.progress += 1;
    this.emit({ type: 'tap', customerId });
    if (c.progress >= this.tapsNeeded(c.menuId)) this.serve(c, false);
  }

  private serve(c: Customer, auto: boolean): void {
    const s = this.state;
    this.queue = this.queue.filter((x) => x !== c);
    const ratio = c.patience / c.maxPatience;
    // tip: 0 jika menunggu lama, sampai 50% harga jika dilayani cepat. Karyawan tidak dapat tip.
    const thr = this.season === 'lebaran' ? LEBARAN_TIP_MULT : 1; // THR Lebaran
    const tipFrac = auto ? 0 : Math.min(1, Math.max(0, (ratio - 0.4) / 0.6)) * 0.5 * thr;
    const base = this.gross(c.menuId);
    const tip = Math.round(base * tipFrac);
    const gross = base + tip;
    const net = gross - menuById(c.menuId).cost;
    s.money += net;
    s.omzet += gross;
    s.stats.served++;
    s.stats.tips += tip;
    s.daily.served++;
    if (tip > 0) s.daily.tipped++;
    if (this.rush.active) this.rush.earned += net;
    const ev = this.currentProgress();
    if (ev && EVENT_MENU.some((m) => m.id === c.menuId && m.season === this.season)) ev.served++;
    if (c.charId) this.addAffinity(c.charId, c.menuId);
    this.emit({ type: 'serve', customerId: c.id, gross, net, tip, auto });
    this.checkStage();
    this.emit({ type: 'changed' });
  }

  private addAffinity(charId: string, menuId: string): void {
    const ch = CHARACTERS.find((x) => x.id === charId);
    if (!ch) return;
    const before = this.state.affinity[charId] ?? 0;
    const after = before + 1 + (menuId === ch.fav ? 1 : 0);
    this.state.affinity[charId] = after;
    ch.stories.forEach((st, i) => {
      if (before < st.at && after >= st.at) this.emit({ type: 'story', charId, index: i });
    });
  }

  private checkStage(): void {
    const s = this.state;
    let next = STAGES[s.stage];
    while (next && s.omzet >= next.omzetNeeded) {
      s.stage = next.id;
      s.stars += STAGE_UP_STARS;
      this.emit({ type: 'stage', stage: next.id });
      next = STAGES[s.stage];
    }
  }

  canBuyUpgrade(kind: UpgradeKind): Result {
    const def = upgradeDef(kind);
    const s = this.state;
    if (s.stage < def.minStage) return no(`Terbuka di tahap ${def.minStage}`);
    const cost = this.upgradeCost(kind);
    if (cost === null) return no('Sudah maksimal');
    if (kind === 'etalase' && this.baseSlots() >= this.slotCap()) return no('Naik tahap dulu untuk menambah meja');
    if (s.money < cost) return no('Uang belum cukup');
    return ok;
  }

  buyUpgrade(kind: UpgradeKind): Result {
    const r = this.canBuyUpgrade(kind);
    if (!r.ok) return r;
    this.state.money -= this.upgradeCost(kind)!;
    this.state.upgrades[kind]++;
    this.state.daily.upgrades++;
    this.emit({ type: 'changed' });
    return ok;
  }

  canBuyMenu(id: string): Result {
    const m = menuById(id);
    const s = this.state;
    if (s.menu.includes(id)) return no('Sudah dibuka');
    if (s.stage < m.stage) return no(`Terbuka di tahap ${m.stage}`);
    if (s.money < m.unlockCost) return no('Uang belum cukup');
    return ok;
  }

  buyMenu(id: string): Result {
    const r = this.canBuyMenu(id);
    if (!r.ok) return r;
    this.state.money -= menuById(id).unlockCost;
    this.state.menu.push(id);
    this.state.daily.upgrades++;
    this.emit({ type: 'changed' });
    return ok;
  }

  // ---------- Bintang, dekorasi, misi, iklan ----------

  buyDecor(id: string): Result {
    const d = DECOR.find((x) => x.id === id);
    const s = this.state;
    if (!d) return no('Tema tidak ada');
    if (s.decor.owned.includes(id)) {
      s.decor.active = id;
      this.emit({ type: 'changed' });
      return ok;
    }
    if (d.eventOnly) return no('Tema ini hadiah event');
    if (s.stars < d.cost) return no('Bintang belum cukup');
    s.stars -= d.cost;
    s.decor.owned.push(id);
    s.decor.active = id;
    this.emit({ type: 'changed' });
    return ok;
  }

  buyIdleCap(): Result {
    const s = this.state;
    if (s.idleCapLevel >= IDLE_MAX_LEVEL) return no('Sudah maksimal');
    if (s.stars < IDLE_CAP_COST) return no('Bintang belum cukup');
    s.stars -= IDLE_CAP_COST;
    s.idleCapLevel++;
    this.emit({ type: 'changed' });
    return ok;
  }

  missionProgress(id: string): { value: number; target: number; done: boolean; claimed: boolean } {
    const m = MISSIONS.find((x) => x.id === id)!;
    const value = Math.min(m.target, this.state.daily[m.stat]);
    return { value, target: m.target, done: value >= m.target, claimed: this.state.daily.claimed.includes(id) };
  }

  claimMission(id: string): Result {
    const m = MISSIONS.find((x) => x.id === id);
    if (!m) return no('Misi tidak ada');
    const p = this.missionProgress(id);
    if (p.claimed) return no('Sudah diambil');
    if (!p.done) return no('Misi belum selesai');
    this.state.daily.claimed.push(id);
    this.state.stars += m.reward;
    this.emit({ type: 'changed' });
    return ok;
  }

  adsLeft(): number {
    this.ensureDaily();
    return Math.max(0, MAX_ADS_PER_DAY - this.state.daily.ads);
  }

  /** Dipanggil SETELAH pemain selesai menonton iklan berhadiah. */
  rewardAd(kind: 'stars' | 'idle2x'): Result {
    if (this.adsLeft() <= 0) return no('Batas iklan hari ini sudah tercapai');
    if (kind === 'idle2x') {
      if (!this.state.pendingIdle) return no('Tidak ada hasil idle');
      this.state.daily.ads++;
      return this.collectIdle(2);
    }
    this.state.daily.ads++;
    this.state.stars += AD_STARS;
    this.emit({ type: 'changed' });
    return ok;
  }

  // ---------- event musiman ----------

  /** Menu event yang sedang tersedia. */
  eventMenu(): EventMenuItem[] {
    return this.season ? EVENT_MENU.filter((m) => m.season === this.season) : [];
  }

  eventKey(): string | null {
    return this.seasonKeyNow;
  }

  private currentProgress(): EventProgress | null {
    const k = this.seasonKeyNow;
    if (!k) return null;
    return (this.state.events[k] ??= { served: 0, claimed: [], seen: false });
  }

  /** Status event untuk tampilan. Null jika tidak ada event. */
  eventStatus(): {
    season: SeasonId;
    served: number;
    milestones: (Milestone & { index: number; reached: boolean; claimed: boolean })[];
    next: Milestone | null;
    seen: boolean;
  } | null {
    const p = this.currentProgress();
    if (!p || !this.season) return null;
    const ms = seasonDef(this.season).milestones.map((m, index) => ({
      ...m,
      index,
      reached: p.served >= m.at,
      claimed: p.claimed.includes(index),
    }));
    return { season: this.season, served: p.served, milestones: ms, next: ms.find((m) => !m.reached) ?? null, seen: p.seen };
  }

  /** Status ngabuburit: sisa detik rush, atau detik menuju rush berikutnya. Null di luar Ramadan. */
  rushState(): { active: boolean; seconds: number } | null {
    if (this.season !== 'ramadan') return null;
    return { active: this.rush.active, seconds: Math.max(0, this.rush.t) };
  }

  markEventSeen(): void {
    const p = this.currentProgress();
    if (p) p.seen = true;
  }

  private grant(m: Milestone): void {
    if (m.stars) this.state.stars += m.stars;
    if (m.decor) {
      if (this.state.decor.owned.includes(m.decor)) this.state.stars += 10; // sudah punya: diganti Bintang
      else this.state.decor.owned.push(m.decor);
    }
  }

  claimMilestone(index: number): Result {
    const status = this.eventStatus();
    if (!status) return no('Tidak ada event berlangsung');
    const m = status.milestones[index];
    if (!m) return no('Hadiah tidak ada');
    if (m.claimed) return no('Sudah diambil');
    if (!m.reached) return no('Belum tercapai');
    this.currentProgress()!.claimed.push(index);
    this.grant(m);
    this.emit({ type: 'changed' });
    return ok;
  }

  /** Hadiah event yang sudah tercapai tapi belum diambil otomatis diberikan saat event berakhir. */
  private settleEvents(): number {
    let total = 0;
    for (const [key, p] of Object.entries(this.state.events)) {
      if (key === this.seasonKeyNow) continue;
      const id = (key.startsWith('preview-') ? key.slice(8) : key.split('-')[0]) as SeasonId;
      const def = SEASONS.find((x) => x.id === id);
      if (!def) continue;
      def.milestones.forEach((m, i) => {
        if (p.served >= m.at && !p.claimed.includes(i)) {
          p.claimed.push(i);
          this.grant(m);
          total += m.stars ?? 0;
        }
      });
    }
    return total;
  }

  private refreshSeason(silent = false): void {
    const ov = this.seasonOverride;
    const next = ov !== undefined ? ov : seasonAt(this.now());
    const key = next ? (ov !== undefined ? `preview-${next}` : seasonKey(next, this.now())) : null;
    if (key === this.seasonKeyNow && silent === false) return;
    const changed = key !== this.seasonKeyNow;
    this.season = next;
    this.seasonKeyNow = key;
    if (changed) this.rush = { active: false, t: RUSH_FIRST_DELAY, earned: 0 };
    const stars = this.settleEvents();
    if (silent) this.pendingSettled += stars;
    else if (stars > 0) this.emit({ type: 'settled', stars });
    if (!silent && changed) {
      this.emit({ type: 'season', season: next });
      this.emit({ type: 'changed' });
    }
  }

  private tickRush(dt: number): void {
    if (this.season !== 'ramadan') return;
    this.rush.t -= dt;
    if (this.rush.t > 0) return;
    if (!this.rush.active) {
      this.rush = { active: true, t: RUSH_DURATION, earned: 0 };
      this.emit({ type: 'rush', active: true });
      return;
    }
    // Adzan magrib: ngabuburit selesai, bonus buka puasa
    const bonus = Math.round(this.rush.earned * BUKA_BONUS);
    this.rush = { active: false, t: RUSH_COOLDOWN, earned: 0 };
    if (bonus > 0) {
      this.state.money += bonus;
      this.state.omzet += bonus;
      this.checkStage();
    }
    this.emit({ type: 'rush', active: false });
    this.emit({ type: 'buka', bonus });
    this.emit({ type: 'changed' });
  }

  private ensureDaily(): void {
    const today = dateKey(this.now());
    if (this.state.daily.date !== today) this.state.daily = emptyDaily(this.now());
  }

  markIntroSeen(): void {
    this.state.introSeen = true;
  }
}
