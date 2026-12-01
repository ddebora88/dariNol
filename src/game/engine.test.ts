import { describe, expect, it } from 'vitest';
import { CHARACTERS, MENU, STAGES } from './config';
import { Game, GameEvent, niceRound } from './engine';
import { SAVE_KEY, dateKey, loadState, migrate, newState, saveState, type KV } from './state';

const T0 = new Date(2026, 11, 1, 12, 0, 0).getTime();

/** RNG deterministik sederhana (mulberry32). */
function seeded(seed: number) {
  return () => {
    seed |= 0;
    seed = (seed + 0x6d2b79f5) | 0;
    let t = Math.imul(seed ^ (seed >>> 15), 1 | seed);
    t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t;
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
  };
}

function make(patch?: (g: Game) => void, now = T0) {
  const events: GameEvent[] = [];
  const clock = { t: now };
  const g = new Game({ now: () => clock.t, rng: seeded(7), emit: (e) => events.push(e) });
  patch?.(g);
  return { g, events, clock };
}

function spawnOne(g: Game) {
  for (let i = 0; i < 200 && g.queue.length === 0; i++) g.tick(0.1);
  return g.queue[0];
}

describe('ekonomi dasar', () => {
  it('bakwan: 1 ketukan, harga 2.000, laba 1.000 (tanpa tip jika lambat)', () => {
    const { g } = make();
    const c = spawnOne(g);
    expect(g.tapsNeeded(c.menuId)).toBe(menuTaps(c.menuId));
    c.patience = c.maxPatience * 0.3; // sudah lama menunggu => tanpa tip
    c.menuId = 'bakwan';
    g.tap(c.id);
    expect(g.state.money).toBe(1_000);
    expect(g.state.omzet).toBe(2_000);
    expect(g.state.stats.served).toBe(1);
  });

  it('tip maksimal 50% saat dilayani langsung', () => {
    const { g } = make();
    const c = spawnOne(g);
    c.menuId = 'bakwan';
    c.patience = c.maxPatience;
    g.tap(c.id);
    expect(g.state.stats.tips).toBe(1_000);
    expect(g.state.omzet).toBe(3_000);
  });

  it('pelanggan yang menunggu terlalu lama pergi tanpa denda', () => {
    const { g, events } = make();
    spawnOne(g);
    const before = g.state.money;
    for (let i = 0; i < 400; i++) g.tick(0.1); // 40 detik > kesabaran 28 detik
    expect(events.some((e) => e.type === 'leave')).toBe(true);
    expect(g.state.money).toBe(before);
    expect(g.state.stats.left).toBeGreaterThan(0);
  });

  it('upgrade alat mengurangi ketukan yang dibutuhkan', () => {
    const { g } = make((g) => (g.state.upgrades.alat = 0));
    expect(g.tapsNeeded('nasgor')).toBe(3);
    g.state.upgrades.alat = 10; // 2x per ketukan
    expect(g.tapsNeeded('nasgor')).toBe(2);
    g.state.upgrades.alat = 20; // 3x per ketukan
    expect(g.tapsNeeded('nasgor')).toBe(1);
    expect(g.tapsNeeded('bakwan')).toBe(1);
  });

  it('biaya upgrade naik ~1,15x per level dan dibulatkan rapi', () => {
    const { g } = make();
    const c0 = g.upgradeCost('alat')!;
    g.state.upgrades.alat = 1;
    const c1 = g.upgradeCost('alat')!;
    expect(c0).toBe(8_000);
    expect(c1 / c0).toBeGreaterThan(1.1);
    expect(c1 / c0).toBeLessThan(1.2);
    expect(niceRound(9_187)).toBe(9_200);
    g.state.upgrades.alat = 30;
    expect(g.upgradeCost('alat')).toBeNull();
  });

  it('bumbu menaikkan harga ~1,10x per level', () => {
    const { g } = make();
    g.state.upgrades.bumbu = 5;
    expect(g.gross('bakwan')).toBe(Math.round(2_000 * 1.1 ** 5));
  });
});

describe('pembelian dan batasan', () => {
  it('tidak bisa membeli tanpa uang cukup, uang tidak berkurang', () => {
    const { g } = make();
    const r = g.buyUpgrade('alat');
    expect(r.ok).toBe(false);
    expect(g.state.upgrades.alat).toBe(0);
  });

  it('membeli upgrade memotong uang dan menaikkan level', () => {
    const { g } = make((g) => (g.state.money = 10_000));
    expect(g.buyUpgrade('alat').ok).toBe(true);
    expect(g.state.upgrades.alat).toBe(1);
    expect(g.state.money).toBe(2_000);
  });

  it('karyawan baru terbuka di tahap 3', () => {
    const { g } = make((g) => (g.state.money = 1e9));
    expect(g.canBuyUpgrade('karyawan').ok).toBe(false);
    g.state.stage = 3;
    expect(g.canBuyUpgrade('karyawan').ok).toBe(true);
  });

  it('jumlah meja dibatasi tahap', () => {
    const { g } = make((g) => (g.state.money = 1e10));
    expect(g.slots()).toBe(1);
    expect(g.buyUpgrade('etalase').ok).toBe(true);
    expect(g.slots()).toBe(2);
    const r = g.canBuyUpgrade('etalase');
    expect(r.ok).toBe(false); // tahap 1 maksimal 2 meja
    g.state.stage = 3;
    expect(g.canBuyUpgrade('etalase').ok).toBe(true);
  });

  it('resep menu butuh tahap dan uang', () => {
    const { g } = make((g) => (g.state.money = 20_000));
    expect(g.canBuyMenu('esteh').ok).toBe(false); // tahap 2
    expect(g.buyMenu('mendoan').ok).toBe(true);
    expect(g.state.menu).toContain('mendoan');
    expect(g.buyMenu('mendoan').ok).toBe(false);
  });
});

describe('tahap', () => {
  it('naik tahap saat omzet cukup, memberi Bintang, dan memicu event', () => {
    const { g, events } = make();
    const c = spawnOne(g);
    c.menuId = 'bakwan';
    g.state.omzet = STAGES[1].omzetNeeded - 1;
    g.tap(c.id);
    expect(g.state.stage).toBe(2);
    expect(g.state.stars).toBe(10);
    expect(events.some((e) => e.type === 'stage' && e.stage === 2)).toBe(true);
  });

  it('semua menu punya tahap dan taps valid', () => {
    for (const m of MENU) {
      expect(m.taps).toBeGreaterThanOrEqual(1);
      expect(m.taps).toBeLessThanOrEqual(3);
      expect(m.price).toBeGreaterThan(m.cost);
    }
  });
});

describe('karyawan dan idle', () => {
  it('karyawan melayani otomatis tanpa tip', () => {
    const { g } = make((g) => {
      g.state.stage = 3;
      g.state.upgrades.karyawan = 1;
    });
    spawnOne(g);
    for (let i = 0; i < 200; i++) g.tick(0.1);
    expect(g.state.stats.served).toBeGreaterThan(0);
    expect(g.state.stats.tips).toBe(0);
  });

  it('tanpa karyawan tidak ada hasil idle', () => {
    const { g, clock } = make();
    saveState(null, g.state, clock.t);
    const g2 = new Game({ state: g.state, now: () => clock.t + 3 * 3600_000 });
    expect(g2.state.pendingIdle).toBeNull();
  });

  it('hasil idle dibatasi 4 jam dan bisa digandakan lewat iklan', () => {
    const base = newState(T0);
    base.stage = 3;
    base.upgrades.karyawan = 1;
    base.menu = ['bakwan', 'nasgor'];
    const probe = new Game({ state: base, now: () => T0 });
    const rate = probe.idleRate().net;
    expect(rate).toBeGreaterThan(0);

    const g = new Game({ state: base, now: () => T0 + 10 * 3600_000 }); // 10 jam kemudian
    const p = g.state.pendingIdle!;
    expect(p.seconds).toBe(4 * 3600);
    expect(p.money).toBe(Math.floor(rate * 4 * 3600));

    const before = g.state.money;
    expect(g.rewardAd('idle2x').ok).toBe(true);
    expect(g.state.money).toBe(before + p.money * 2);
    expect(g.state.pendingIdle).toBeNull();
  });

  it('offline kurang dari 1 menit tidak menghasilkan idle', () => {
    const base = newState(T0);
    base.stage = 3;
    base.upgrades.karyawan = 3;
    const g = new Game({ state: base, now: () => T0 + 30_000 });
    expect(g.state.pendingIdle).toBeNull();
  });
});

describe('Bintang, misi, iklan', () => {
  it('iklan berhadiah dibatasi 10 per hari dan reset di hari baru', () => {
    const { g, clock } = make();
    for (let i = 0; i < 10; i++) expect(g.rewardAd('stars').ok).toBe(true);
    expect(g.state.stars).toBe(30);
    expect(g.rewardAd('stars').ok).toBe(false);
    clock.t += 24 * 3600_000;
    g.tick(1.1);
    expect(g.adsLeft()).toBe(10);
  });

  it('misi harian: klaim hanya sekali dan hanya jika selesai', () => {
    const { g } = make();
    expect(g.claimMission('layani').ok).toBe(false);
    g.state.daily.served = 20;
    expect(g.claimMission('layani').ok).toBe(true);
    expect(g.state.stars).toBe(5);
    expect(g.claimMission('layani').ok).toBe(false);
  });

  it('dekorasi: beli dengan Bintang lalu bisa dipakai ulang gratis', () => {
    const { g } = make((g) => (g.state.stars = 40));
    expect(g.buyDecor('kafe').ok).toBe(false); // 50
    expect(g.buyDecor('lebaran').ok).toBe(true);
    expect(g.state.stars).toBe(10);
    expect(g.buyDecor('biasa').ok).toBe(true);
    expect(g.state.decor.active).toBe('biasa');
    expect(g.buyDecor('lebaran').ok).toBe(true);
    expect(g.state.stars).toBe(10);
  });

  it('batas idle bisa ditambah dengan Bintang', () => {
    const { g } = make((g) => (g.state.stars = 15));
    expect(g.buyIdleCap().ok).toBe(true);
    expect(g.idleCapSeconds()).toBe(5 * 3600);
    expect(g.buyIdleCap().ok).toBe(false);
  });
});

describe('cerita pelanggan', () => {
  it('cerita terbuka saat keakraban mencapai ambang', () => {
    const { g, events } = make();
    const ch = CHARACTERS[0];
    g.state.affinity[ch.id] = ch.stories[0].at - 1;
    const c = spawnOne(g);
    c.charId = ch.id;
    c.menuId = ch.fav;
    g.tap(c.id);
    expect(events.some((e) => e.type === 'story' && e.charId === ch.id && e.index === 0)).toBe(true);
  });
});

describe('penyimpanan', () => {
  const mem = (): KV & { data: Record<string, string> } => {
    const data: Record<string, string> = {};
    return {
      data,
      getItem: (k) => data[k] ?? null,
      setItem: (k, v) => void (data[k] = v),
      removeItem: (k) => void delete data[k],
    };
  };

  it('simpan dan muat mengembalikan state yang sama', () => {
    const kv = mem();
    const s = newState(T0);
    s.money = 12_345;
    s.stage = 2;
    saveState(kv, s, T0 + 5);
    const loaded = loadState(kv, T0 + 10);
    expect(loaded.money).toBe(12_345);
    expect(loaded.stage).toBe(2);
    expect(loaded.lastSeen).toBe(T0 + 5);
  });

  it('save rusak atau tidak valid tidak membuat game crash', () => {
    const kv = mem();
    kv.setItem(SAVE_KEY, '{bukan json');
    expect(loadState(kv, T0).money).toBe(0);
    const m = migrate({ money: -5, stage: 99, menu: [], upgrades: { alat: 3 } }, T0);
    expect(m.money).toBe(0);
    expect(m.stage).toBe(5);
    expect(m.menu).toEqual(['bakwan']);
    expect(m.upgrades.alat).toBe(3);
    expect(m.upgrades.karyawan).toBe(0);
  });

  it('dateKey memakai tanggal lokal', () => {
    expect(dateKey(T0)).toBe('2026-12-01');
  });
});

describe('simulasi kecepatan progres (bot)', () => {
  /**
   * Bot memainkan game: mengetuk pelanggan terlama tiap 0,4 detik, membeli item termurah
   * yang bisa dibeli. Tujuannya menjaga agar kurva progres tidak rusak saat angka diubah.
   */
  function run(maxMinutes: number) {
    const clock = { t: T0 };
    const g = new Game({ now: () => clock.t, rng: seeded(42) });
    const reached: Record<number, number> = {};
    let tapAcc = 0;
    const dt = 0.1;
    for (let step = 0; step < (maxMinutes * 60) / dt; step++) {
      clock.t += dt * 1000;
      g.tick(dt);
      tapAcc += dt;
      if (tapAcc >= 0.4) {
        tapAcc = 0;
        const c = [...g.queue].sort((a, b) => a.patience - b.patience)[0];
        if (c) g.tap(c.id);
      }
      if (step % 10 === 0) buyCheapest(g);
      if (!(g.state.stage in reached)) reached[g.state.stage] = (step * dt) / 60;
      if (g.state.stage === 5) break;
    }
    return { g, reached };
  }

  function buyCheapest(g: Game) {
    for (;;) {
      const opts: { cost: number; buy: () => void }[] = [];
      for (const m of MENU) if (g.canBuyMenu(m.id).ok) opts.push({ cost: m.unlockCost, buy: () => g.buyMenu(m.id) });
      for (const k of ['alat', 'bumbu', 'etalase', 'karyawan'] as const)
        if (g.canBuyUpgrade(k).ok) opts.push({ cost: g.upgradeCost(k)!, buy: () => g.buyUpgrade(k) });
      if (!opts.length) return;
      opts.sort((a, b) => a.cost - b.cost)[0].buy();
    }
  }

  it('bot aktif mencapai tahap 2 dalam 3–40 menit dan tahap 3 dalam 3 jam', () => {
    const { reached } = run(240);
    // eslint-disable-next-line no-console
    console.log('menit mencapai tahap:', JSON.stringify(reached, (_, v) => (typeof v === 'number' ? Math.round(v * 10) / 10 : v)));
    expect(reached[2]).toBeGreaterThan(3);
    expect(reached[2]).toBeLessThan(40);
    expect(reached[3]).toBeLessThan(180);
  });
});

function menuTaps(id: string) {
  return MENU.find((m) => m.id === id)!.taps;
}

// ---------------------------------------------------------------------------
// Event musiman: Ramadan dan Lebaran
// ---------------------------------------------------------------------------
import { EVENT_MENU, RUSH_DURATION, RUSH_FIRST_DELAY, SEASONS } from './config';
import { seasonAt, seasonKey } from './season';
import type { SeasonId } from './config';

const at = (y: number, m: number, d: number) => new Date(y, m - 1, d, 12).getTime();

function makeSeason(season: SeasonId | null | undefined, now = T0) {
  const events: GameEvent[] = [];
  const clock = { t: now };
  const g = new Game({ now: () => clock.t, rng: seeded(11), emit: (e) => events.push(e), season });
  return { g, events, clock };
}

describe('deteksi musim (kalender Hijriah)', () => {
  it('mengenali Ramadan dan Lebaran 2026, dan tidak di hari biasa', () => {
    expect(seasonAt(at(2026, 3, 1))).toBe('ramadan'); // tengah Ramadan 1447
    expect(seasonAt(at(2026, 3, 23))).toBe('lebaran'); // Syawal 1447
    expect(seasonAt(at(2026, 4, 10))).toBeNull(); // sesudah Lebaran
    expect(seasonAt(at(2026, 12, 1))).toBeNull();
  });

  it('event otomatis muncul lagi tahun depan (Ramadan 1448 ≈ Februari 2027)', () => {
    expect(seasonAt(at(2027, 2, 15))).toBe('ramadan');
    expect(seasonAt(at(2027, 3, 12))).toBe('lebaran');
  });

  it('kunci progres berbeda tiap tahun Hijriah', () => {
    expect(seasonKey('ramadan', at(2026, 3, 1))).toBe('ramadan-1447');
    expect(seasonKey('ramadan', at(2027, 2, 15))).toBe('ramadan-1448');
  });

  it('game memilih musim dari jam yang diberikan, dan tanpa event di hari biasa', () => {
    expect(makeSeason(undefined, at(2026, 3, 1)).g.season).toBe('ramadan');
    expect(makeSeason(undefined, T0).g.season).toBeNull();
  });
});

describe('Ramadan', () => {
  it('menu takjil tersedia di semua tahap dan hanya saat Ramadan', () => {
    const r = makeSeason('ramadan').g;
    expect(r.eventMenu().map((m) => m.id)).toEqual(['kolak', 'cendol', 'esbuah']);
    expect(makeSeason(null).g.eventMenu()).toEqual([]);
  });

  it('pelanggan memesan takjil dan penjualannya dihitung untuk progres event', () => {
    const { g } = makeSeason('ramadan');
    let eventOrders = 0;
    for (let i = 0; i < 60; i++) {
      const c = spawnOne(g);
      if (!c) break;
      if (EVENT_MENU.some((m) => m.id === c.menuId)) eventOrders++;
      g.tap(c.id);
      g.tap(c.id);
      g.tap(c.id);
      g.queue = [];
    }
    expect(eventOrders).toBeGreaterThan(5);
    expect(g.eventStatus()!.served).toBeGreaterThan(0);
    expect(g.eventStatus()!.served).toBeLessThanOrEqual(eventOrders);
  });

  it('menu biasa tidak menambah progres event', () => {
    const { g } = makeSeason('ramadan');
    const c = spawnOne(g);
    c.menuId = 'bakwan';
    g.tap(c.id);
    expect(g.eventStatus()!.served).toBe(0);
  });

  it('jam ngabuburit: mulai setelah jeda, pelanggan lebih cepat, lalu bonus buka puasa 25%', () => {
    const { g, events } = makeSeason('ramadan');
    expect(g.rushState()).toEqual({ active: false, seconds: RUSH_FIRST_DELAY });
    const normalAvg = avg(() => g.nextArrival(), 300); // sebelum rush

    for (let i = 0; i < (RUSH_FIRST_DELAY + 1) * 10 && !g.rushState()!.active; i++) g.tick(0.1);
    expect(events.some((e) => e.type === 'rush' && e.active)).toBe(true);

    // kedatangan selama rush rata-rata setengah dari biasanya
    const rushAvg = avg(() => g.nextArrival(), 300);
    expect(rushAvg / normalAvg).toBeCloseTo(0.5, 1);

    const c = spawnOne(g);
    c.menuId = 'bakwan';
    c.patience = c.maxPatience * 0.1; // tanpa tip
    g.tap(c.id); // laba 1.000 selama rush
    const before = g.state.money;
    expect(before).toBe(1_000);

    for (let i = 0; i < (RUSH_DURATION + 2) * 10 && g.rushState()!.active; i++) g.tick(0.1);
    const buka = events.find((e) => e.type === 'buka') as { type: 'buka'; bonus: number };
    expect(buka.bonus).toBe(250);
    expect(g.state.money).toBe(before + 250);
    expect(g.rushState()!.active).toBe(false);
  });

  it('di luar Ramadan tidak ada ngabuburit', () => {
    const { g, events } = makeSeason('lebaran');
    for (let i = 0; i < 2000; i++) g.tick(0.1);
    expect(g.rushState()).toBeNull();
    expect(events.some((e) => e.type === 'rush')).toBe(false);
  });
});

describe('Lebaran', () => {
  it('menyediakan satu meja tambahan tanpa menghalangi upgrade meja', () => {
    const { g } = makeSeason('lebaran');
    g.state.money = 1e9;
    expect(g.baseSlots()).toBe(1);
    expect(g.slots()).toBe(2);
    expect(g.canBuyUpgrade('etalase').ok).toBe(true); // meja tambahan tidak dihitung ke batas tahap
    expect(makeSeason(null).g.slots()).toBe(1);
  });

  it('THR: tip dua kali lipat saat dilayani cepat', () => {
    const { g } = makeSeason('lebaran');
    const c = spawnOne(g);
    c.menuId = 'bakwan';
    c.patience = c.maxPatience;
    g.tap(c.id);
    expect(g.state.stats.tips).toBe(2_000); // 100% dari harga Rp 2.000 (biasanya 50%)
  });

  it('menu Lebaran mahal dan ada 3 pilihan', () => {
    const items = makeSeason('lebaran').g.eventMenu();
    expect(items.map((m) => m.id)).toEqual(['opor', 'nastar', 'lapis']);
    for (const m of items) expect(m.price).toBeGreaterThan(m.cost);
  });
});

describe('karakter event', () => {
  const seen = (season: SeasonId | null) => {
    const { g } = makeSeason(season);
    const ids = new Set<string | null>();
    for (let i = 0; i < 300; i++) {
      const c = spawnOne(g);
      ids.add(c.charId);
      g.queue = [];
    }
    return ids;
  };

  it('Pak Haji Soleh hanya datang saat Ramadan, Mas Bayu hanya saat Lebaran', () => {
    const r = seen('ramadan');
    expect(r.has('soleh')).toBe(true);
    expect(r.has('bayu')).toBe(false);
    const l = seen('lebaran');
    expect(l.has('bayu')).toBe(true);
    expect(l.has('soleh')).toBe(false);
    const none = seen(null);
    expect(none.has('soleh')).toBe(false);
    expect(none.has('bayu')).toBe(false);
  });
});

describe('hadiah milestone', () => {
  it('belum tercapai atau sudah diambil tidak bisa diklaim', () => {
    const { g } = makeSeason('ramadan');
    expect(g.claimMilestone(0).ok).toBe(false);
    g.eventStatus();
    g.state.events['preview-ramadan'].served = 20;
    expect(g.claimMilestone(0).ok).toBe(true);
    expect(g.state.stars).toBe(3);
    expect(g.claimMilestone(0).ok).toBe(false);
    expect(g.state.stars).toBe(3);
  });

  it('milestone tema memberi dekorasi, atau 10 Bintang jika sudah punya', () => {
    const { g } = makeSeason('ramadan');
    g.eventStatus();
    g.state.events['preview-ramadan'].served = 999;
    const idx = SEASONS[0].milestones.findIndex((m) => m.decor);
    expect(g.claimMilestone(idx).ok).toBe(true);
    expect(g.state.decor.owned).toContain('ramadan');
    expect(g.state.stars).toBe(0);

    const l = makeSeason('lebaran').g;
    l.state.decor.owned.push('lebaran');
    l.eventStatus();
    l.state.events['preview-lebaran'].served = 999;
    const li = SEASONS[1].milestones.findIndex((m) => m.decor);
    expect(l.claimMilestone(li).ok).toBe(true);
    expect(l.state.stars).toBe(10);
  });

  it('tema Ramadan tidak bisa dibeli dengan Bintang', () => {
    const { g } = makeSeason(null);
    g.state.stars = 999;
    expect(g.buyDecor('ramadan').ok).toBe(false);
    expect(g.state.decor.owned).not.toContain('ramadan');
  });

  it('hadiah yang belum diambil diberikan otomatis setelah event berakhir', () => {
    const state = newState(at(2026, 3, 1));
    state.events['ramadan-1447'] = { served: 70, claimed: [], seen: true }; // 20 dan 60 tercapai
    const g = new Game({ state, now: () => at(2026, 4, 20) }); // sesudah Lebaran
    expect(g.state.stars).toBe(3 + 5);
    expect(g.pendingSettled).toBe(8);
    expect(state.events['ramadan-1447'].claimed).toEqual([0, 1]);
    // dibuka ulang: tidak diberikan dua kali
    const again = new Game({ state, now: () => at(2026, 4, 21) });
    expect(again.state.stars).toBe(8);
    expect(again.pendingSettled).toBe(0);
  });

  it('pergantian Ramadan ke Lebaran saat bermain memicu event musim dan menyelesaikan hadiah', () => {
    const clock = { t: at(2026, 3, 19) };
    const events: GameEvent[] = [];
    const g = new Game({ now: () => clock.t, rng: seeded(3), emit: (e) => events.push(e) });
    expect(g.season).toBe('ramadan');
    g.eventStatus();
    g.state.events['ramadan-1447'].served = 25;
    clock.t = at(2026, 3, 22);
    g.tick(1.1);
    expect(g.season).toBe('lebaran');
    expect(events.some((e) => e.type === 'season' && e.season === 'lebaran')).toBe(true);
    expect(events.some((e) => e.type === 'settled' && e.stars === 3)).toBe(true);
    expect(g.state.stars).toBe(3);
  });
});

describe('penyimpanan event', () => {
  it('save lama tanpa field events tetap termuat', () => {
    const m = migrate({ money: 5, stage: 2 }, T0);
    expect(m.events).toEqual({});
  });
});

function avg(fn: () => number, n: number): number {
  let t = 0;
  for (let i = 0; i < n; i++) t += fn();
  return t / n;
}
