import { UpgradeKind } from './config';

export const SAVE_VERSION = 1;
export const SAVE_KEY = 'darinol.save.v1';

export interface Daily {
  date: string; // yyyy-mm-dd (waktu lokal)
  served: number;
  upgrades: number;
  tipped: number;
  claimed: string[];
  ads: number;
}

export interface PendingIdle {
  money: number;
  omzet: number;
  seconds: number;
}

export interface EventProgress {
  served: number; // sajian event yang terjual
  claimed: number[]; // indeks milestone yang sudah diambil
  seen: boolean; // pengantar event sudah ditampilkan
}

export interface State {
  version: number;
  money: number; // Rupiah (laba bersih yang bisa dibelanjakan)
  omzet: number; // total pendapatan kotor sepanjang waktu (menentukan tahap)
  stars: number; // Bintang
  stage: number;
  upgrades: Record<UpgradeKind, number>;
  menu: string[]; // id menu yang sudah dibuka
  affinity: Record<string, number>;
  decor: { owned: string[]; active: string };
  idleCapLevel: number;
  stats: { served: number; left: number; tips: number; taps: number };
  daily: Daily;
  pendingIdle: PendingIdle | null;
  /** Progres event, per tahun Hijriah, mis. "ramadan-1448". */
  events: Record<string, EventProgress>;
  lastSeen: number;
  created: number;
  introSeen: boolean;
}

export function dateKey(ms: number): string {
  const d = new Date(ms);
  const m = String(d.getMonth() + 1).padStart(2, '0');
  const day = String(d.getDate()).padStart(2, '0');
  return `${d.getFullYear()}-${m}-${day}`;
}

export function emptyDaily(now: number): Daily {
  return { date: dateKey(now), served: 0, upgrades: 0, tipped: 0, claimed: [], ads: 0 };
}

export function newState(now: number): State {
  return {
    version: SAVE_VERSION,
    money: 0,
    omzet: 0,
    stars: 0,
    stage: 1,
    upgrades: { alat: 0, bumbu: 0, etalase: 0, karyawan: 0 },
    menu: ['bakwan'],
    affinity: {},
    decor: { owned: ['biasa'], active: 'biasa' },
    idleCapLevel: 0,
    stats: { served: 0, left: 0, tips: 0, taps: 0 },
    daily: emptyDaily(now),
    pendingIdle: null,
    events: {},
    lastSeen: now,
    created: now,
    introSeen: false,
  };
}

/** Menggabungkan data tersimpan dengan state baru supaya field baru di versi mendatang tidak merusak save lama. */
export function migrate(raw: unknown, now: number): State {
  const base = newState(now);
  if (!raw || typeof raw !== 'object') return base;
  const r = raw as Partial<State>;
  const num = (v: unknown, d: number) => (typeof v === 'number' && Number.isFinite(v) && v >= 0 ? v : d);
  return {
    ...base,
    money: num(r.money, base.money),
    omzet: num(r.omzet, base.omzet),
    stars: num(r.stars, base.stars),
    stage: Math.min(5, Math.max(1, Math.floor(num(r.stage, 1)))),
    upgrades: { ...base.upgrades, ...(r.upgrades ?? {}) },
    menu: Array.isArray(r.menu) && r.menu.length ? r.menu.filter((x) => typeof x === 'string') : base.menu,
    affinity: { ...(r.affinity ?? {}) },
    decor: {
      owned: Array.isArray(r.decor?.owned) && r.decor!.owned.length ? r.decor!.owned : base.decor.owned,
      active: typeof r.decor?.active === 'string' ? r.decor.active : base.decor.active,
    },
    idleCapLevel: Math.floor(num(r.idleCapLevel, 0)),
    stats: { ...base.stats, ...(r.stats ?? {}) },
    daily: { ...base.daily, ...(r.daily ?? {}) },
    pendingIdle: r.pendingIdle && typeof r.pendingIdle === 'object' ? r.pendingIdle : null,
    events: r.events && typeof r.events === 'object' ? { ...r.events } : {},
    lastSeen: num(r.lastSeen, now),
    created: num(r.created, now),
    introSeen: !!r.introSeen,
  };
}

export interface KV {
  getItem(k: string): string | null;
  setItem(k: string, v: string): void;
  removeItem(k: string): void;
}

export function loadState(kv: KV | null, now: number): State {
  try {
    const s = kv?.getItem(SAVE_KEY);
    if (s) return migrate(JSON.parse(s), now);
  } catch {
    /* save rusak: mulai baru */
  }
  return newState(now);
}

export function saveState(kv: KV | null, state: State, now: number): void {
  state.lastSeen = now;
  try {
    kv?.setItem(SAVE_KEY, JSON.stringify(state));
  } catch {
    /* penyimpanan penuh atau diblokir: abaikan */
  }
}

export function clearSave(kv: KV | null): void {
  try {
    kv?.removeItem(SAVE_KEY);
  } catch {
    /* abaikan */
  }
}
