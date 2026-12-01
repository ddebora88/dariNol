import { Ctx, hz, noise, tone } from './sfx';

/**
 * Musik latar prosedural: melodi pentatonik yang berjalan acak tapi selalu enak didengar,
 * dengan bas, ketukan lembut, dan "tick" mirip kentongan. Tiap tema punya tempo dan skala sendiri.
 * Pembangkit nada (Sequencer) murni dan deterministik, sehingga bisa dites tanpa audio.
 */

export type Theme = 'default' | 'ramadan' | 'lebaran';
export type Voice = 'lead' | 'bass' | 'thump' | 'tick' | 'sparkle';

export interface NoteEv {
  beat: number; // posisi dalam birama, 0 sampai < 4
  dur: number; // dalam ketukan
  midi: number;
  vel: number; // 0–1
  voice: Voice;
}

export interface ThemeDef {
  bpm: number;
  root: number; // nada dasar (MIDI)
  scale: number[]; // semitone dari nada dasar
  density: number; // peluang sebuah ketukan 1/8 berbunyi (0–1)
  percussion: boolean;
  sparkle: boolean; // lonceng tambahan di awal birama
  lpf: number; // kecerahan suara melodi
}

export const THEMES: Record<Theme, ThemeDef> = {
  // Pentatonik mayor: santai dan hangat
  default: { bpm: 84, root: 60, scale: [0, 2, 4, 7, 9], density: 0.55, percussion: true, sparkle: false, lpf: 2600 },
  // Pentatonik minor: lebih teduh, lebih pelan, tanpa perkusi
  ramadan: { bpm: 68, root: 57, scale: [0, 3, 5, 7, 10], density: 0.42, percussion: false, sparkle: true, lpf: 2000 },
  // Pentatonik mayor yang lebih tinggi dan cepat: meriah
  lebaran: { bpm: 104, root: 62, scale: [0, 2, 4, 7, 9], density: 0.68, percussion: true, sparkle: true, lpf: 3600 },
};

/** Pola 8 slot (nada 1/8) tiap birama; 1 = boleh berbunyi. */
const RHYTHMS = [
  [1, 0, 1, 1, 0, 1, 0, 1],
  [1, 0, 0, 1, 1, 0, 1, 0],
  [1, 1, 0, 1, 0, 0, 1, 1],
  [1, 0, 1, 0, 1, 0, 1, 0],
];

export const LEAD_MIN = 55;
export const LEAD_MAX = 88;

export class Sequencer {
  private pos: number; // posisi pada tangga nada (indeks terus-menerus: oktaf * panjang skala + derajat)
  private barNo = 0;
  readonly def: ThemeDef;

  constructor(readonly theme: Theme, private rng: () => number) {
    this.def = THEMES[theme];
    this.pos = this.def.scale.length; // mulai di oktaf di atas nada dasar
  }

  private midiAt(p: number): number {
    const n = this.def.scale.length;
    const oct = Math.floor(p / n);
    const deg = ((p % n) + n) % n;
    return this.def.root + oct * 12 + this.def.scale[deg];
  }

  private clampPos(p: number): number {
    const n = this.def.scale.length;
    while (this.midiAt(p) > LEAD_MAX) p -= n;
    while (this.midiAt(p) < LEAD_MIN) p += n;
    return p;
  }

  /** Menghasilkan satu birama (4 ketukan). */
  bar(): NoteEv[] {
    const d = this.def;
    const ev: NoteEv[] = [];
    const n = d.scale.length;
    const phraseEnd = this.barNo % 4 === 3; // birama keempat menutup frasa
    const rhythm = RHYTHMS[Math.floor(this.rng() * RHYTHMS.length)];

    // Bas: dasar di ketukan 1, kuint (atau dasar lagi) di ketukan 3
    ev.push({ beat: 0, dur: 1.8, midi: d.root - 12, vel: 0.9, voice: 'bass' });
    ev.push({ beat: 2, dur: 1.6, midi: d.root - 12 + (this.rng() < 0.6 ? 7 : 0), vel: 0.7, voice: 'bass' });

    // Perkusi lembut
    if (d.percussion) {
      ev.push({ beat: 0, dur: 0.25, midi: 0, vel: 0.9, voice: 'thump' });
      ev.push({ beat: 2, dur: 0.25, midi: 0, vel: 0.6, voice: 'thump' });
      ev.push({ beat: 1, dur: 0.1, midi: 0, vel: 0.5, voice: 'tick' });
      ev.push({ beat: 3, dur: 0.1, midi: 0, vel: 0.5, voice: 'tick' });
    }
    if (d.sparkle) ev.push({ beat: 0, dur: 2, midi: d.root + 24 + d.scale[Math.floor(this.rng() * n)], vel: 0.5, voice: 'sparkle' });

    // Melodi: jalan acak pada tangga nada, kecil langkahnya supaya terdengar bernyanyi
    const steps = [-2, -1, -1, 0, 1, 1, 2];
    let lastSlot = -1;
    for (let slot = 0; slot < 8; slot++) {
      const isLast = slot === 7;
      if (!(rhythm[slot] === 1 && (slot === 0 || this.rng() < d.density + 0.25))) {
        if (!(phraseEnd && isLast)) continue;
      }
      if (phraseEnd && isLast) {
        // akhir frasa: kembali ke nada dasar atau kuint
        const target = this.rng() < 0.6 ? 0 : 3;
        const base = Math.floor(this.pos / n) * n;
        this.pos = this.clampPos(base + target);
      } else {
        this.pos = this.clampPos(this.pos + steps[Math.floor(this.rng() * steps.length)]);
      }
      const nextHit = slot + 1;
      ev.push({
        beat: slot / 2,
        dur: isLast || nextHit >= 8 ? 1.2 : 0.9,
        midi: this.midiAt(this.pos),
        vel: slot % 2 === 0 ? 0.85 : 0.6,
        voice: 'lead',
      });
      lastSlot = slot;
    }
    if (lastSlot < 0) {
      // jaring pengaman: setiap birama minimal ada satu nada melodi
      ev.push({ beat: 0, dur: 1.5, midi: this.midiAt(this.pos), vel: 0.8, voice: 'lead' });
    }
    this.barNo++;
    return ev;
  }
}

// ---------------------------------------------------------------------------
// Pemutar

function playNote(ctx: Ctx, dest: AudioNode, t: number, secPerBeat: number, ev: NoteEv, def: ThemeDef): void {
  const dur = ev.dur * secPerBeat;
  switch (ev.voice) {
    case 'lead': {
      const f = hz(ev.midi);
      // petik senar: segitiga + oktaf atas tipis, redam cepat (mirip gitar keroncong/gamelan lembut)
      tone(ctx, dest, t, { freq: f, type: 'triangle', dur: Math.min(1.4, dur * 1.2), gain: 0.2 * ev.vel, attack: 0.006, lp: def.lpf });
      tone(ctx, dest, t, { freq: f * 2, type: 'sine', dur: Math.min(0.5, dur * 0.5), gain: 0.05 * ev.vel, attack: 0.003 });
      break;
    }
    case 'bass':
      tone(ctx, dest, t, { freq: hz(ev.midi), type: 'sine', dur: dur, gain: 0.3 * ev.vel, attack: 0.02 });
      break;
    case 'thump':
      tone(ctx, dest, t, { freq: 130, to: 48, dur: 0.16, gain: 0.32 * ev.vel, attack: 0.003 });
      break;
    case 'tick':
      noise(ctx, dest, t, { dur: 0.03, gain: 0.07 * ev.vel, type: 'bandpass', freq: 2600, q: 3 });
      break;
    case 'sparkle':
      tone(ctx, dest, t, { freq: hz(ev.midi), type: 'sine', dur: 1.6, gain: 0.05 * ev.vel, attack: 0.004 });
      tone(ctx, dest, t, { freq: hz(ev.midi) * 2.76, type: 'sine', dur: 0.8, gain: 0.02 * ev.vel, attack: 0.004 });
      break;
  }
}

/** Menjadwalkan satu birama ke `dest` mulai `t`. Mengembalikan durasi birama dalam detik. */
export function scheduleBar(ctx: Ctx, dest: AudioNode, t: number, seq: Sequencer): number {
  const spb = 60 / seq.def.bpm;
  for (const ev of seq.bar()) playNote(ctx, dest, t + ev.beat * spb, spb, ev, seq.def);
  return 4 * spb;
}

/** Pemutar dengan penjadwalan "look-ahead" supaya tidak terputus walau tab sibuk. */
export class MusicPlayer {
  private timer: ReturnType<typeof setInterval> | null = null;
  private seq: Sequencer;
  private next = 0;
  bars = 0;

  constructor(
    private ctx: AudioContext,
    private dest: AudioNode,
    private theme: Theme = 'default',
    private rng: () => number = Math.random,
  ) {
    this.seq = new Sequencer(theme, rng);
  }

  setTheme(theme: Theme): void {
    if (theme === this.theme) return;
    this.theme = theme;
    this.seq = new Sequencer(theme, this.rng); // berlaku mulai birama berikutnya
  }

  get playing(): boolean {
    return this.timer !== null;
  }

  start(): void {
    if (this.timer) return;
    this.next = this.ctx.currentTime + 0.15;
    this.timer = setInterval(() => this.pump(), 120);
    this.pump();
  }

  stop(): void {
    if (this.timer) clearInterval(this.timer);
    this.timer = null;
  }

  private pump(): void {
    // jika konteks sempat tertidur lama, jangan mengejar ketertinggalan
    if (this.next < this.ctx.currentTime) this.next = this.ctx.currentTime + 0.1;
    while (this.next < this.ctx.currentTime + 1.6) {
      this.next += scheduleBar(this.ctx, this.dest, this.next, this.seq);
      this.bars++;
    }
  }
}
