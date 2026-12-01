import { describe, expect, it } from 'vitest';
import { AUDIO_KEY, loadPrefs } from './index';
import { LEAD_MAX, LEAD_MIN, Sequencer, THEMES, type Theme } from './music';

function seeded(seed: number) {
  return () => {
    seed |= 0;
    seed = (seed + 0x6d2b79f5) | 0;
    let t = Math.imul(seed ^ (seed >>> 15), 1 | seed);
    t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t;
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
  };
}

const themes = Object.keys(THEMES) as Theme[];

describe('pembangkit musik', () => {
  it('deterministik untuk seed yang sama', () => {
    const a = new Sequencer('default', seeded(5));
    const b = new Sequencer('default', seeded(5));
    for (let i = 0; i < 8; i++) expect(a.bar()).toEqual(b.bar());
  });

  for (const theme of themes) {
    describe(`tema ${theme}`, () => {
      const def = THEMES[theme];
      const seq = new Sequencer(theme, seeded(99));
      const bars = Array.from({ length: 200 }, () => seq.bar());

      it('setiap birama punya bas di ketukan pertama dan minimal satu nada melodi', () => {
        for (const bar of bars) {
          expect(bar.some((n) => n.voice === 'bass' && n.beat === 0)).toBe(true);
          expect(bar.some((n) => n.voice === 'lead')).toBe(true);
        }
      });

      it('semua nada ada di dalam birama dan nilainya valid', () => {
        for (const bar of bars)
          for (const n of bar) {
            expect(n.beat).toBeGreaterThanOrEqual(0);
            expect(n.beat).toBeLessThan(4);
            expect(n.dur).toBeGreaterThan(0);
            expect(n.vel).toBeGreaterThan(0);
            expect(n.vel).toBeLessThanOrEqual(1);
            expect(Number.isFinite(n.midi)).toBe(true);
          }
      });

      it('melodi selalu dalam rentang dan hanya memakai nada tangga nada tema', () => {
        const allowed = new Set(def.scale.map((s) => (def.root + s) % 12));
        for (const bar of bars)
          for (const n of bar.filter((x) => x.voice === 'lead')) {
            expect(n.midi).toBeGreaterThanOrEqual(LEAD_MIN);
            expect(n.midi).toBeLessThanOrEqual(LEAD_MAX);
            expect(allowed.has(n.midi % 12)).toBe(true);
          }
      });

      it('frasa ditutup di nada dasar atau kuint tiap 4 birama', () => {
        const ok = new Set([def.root % 12, (def.root + 7) % 12]);
        for (let i = 3; i < bars.length; i += 4) {
          const leads = bars[i].filter((x) => x.voice === 'lead');
          const last = leads[leads.length - 1];
          expect(last.beat).toBe(3.5);
          expect(ok.has(last.midi % 12)).toBe(true);
        }
      });

      it('melodi tidak melompat jauh antar nada berurutan', () => {
        const leads = bars.flat().filter((x) => x.voice === 'lead');
        let big = 0;
        for (let i = 1; i < leads.length; i++) if (Math.abs(leads[i].midi - leads[i - 1].midi) > 9) big++;
        // lompatan besar hanya boleh terjadi di akhir frasa (kembali ke nada dasar)
        expect(big / leads.length).toBeLessThan(0.1);
      });
    });
  }

  it('Ramadan tanpa perkusi dan lebih pelan; Lebaran paling cepat', () => {
    const r = new Sequencer('ramadan', seeded(1)).bar();
    expect(r.some((n) => n.voice === 'thump' || n.voice === 'tick')).toBe(false);
    expect(r.some((n) => n.voice === 'sparkle')).toBe(true);
    expect(THEMES.ramadan.bpm).toBeLessThan(THEMES.default.bpm);
    expect(THEMES.lebaran.bpm).toBeGreaterThan(THEMES.default.bpm);
  });
});

describe('preferensi audio', () => {
  const mem = (init?: string) => {
    const d: Record<string, string> = init ? { [AUDIO_KEY]: init } : {};
    return { getItem: (k: string) => d[k] ?? null, setItem: (k: string, v: string) => void (d[k] = v), removeItem: (k: string) => void delete d[k] };
  };

  it('default: efek suara dan musik menyala', () => {
    expect(loadPrefs(mem())).toEqual({ sfx: true, music: true });
    expect(loadPrefs(null)).toEqual({ sfx: true, music: true });
  });

  it('membaca pilihan tersimpan dan tahan terhadap data rusak', () => {
    expect(loadPrefs(mem('{"sfx":false,"music":true}'))).toEqual({ sfx: false, music: true });
    expect(loadPrefs(mem('{"sfx":false,"music":false}'))).toEqual({ sfx: false, music: false });
    expect(loadPrefs(mem('{rusak'))).toEqual({ sfx: true, music: true });
  });
});
