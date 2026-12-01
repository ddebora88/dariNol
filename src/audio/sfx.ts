/**
 * Efek suara yang disintesis langsung dengan Web Audio (tanpa berkas audio).
 * Setiap fungsi menerima (ctx, dest, t) dan menjadwalkan suara mulai dari waktu `t`,
 * sehingga bisa dipakai di AudioContext biasa maupun OfflineAudioContext (untuk pengujian).
 * Semua fungsi mengembalikan perkiraan durasi suara dalam detik.
 */

export type Ctx = BaseAudioContext;

export const hz = (midi: number): number => 440 * 2 ** ((midi - 69) / 12);

interface ToneOpts {
  freq: number;
  to?: number; // frekuensi akhir (meluncur eksponensial)
  type?: OscillatorType;
  dur: number;
  gain: number;
  attack?: number;
  lp?: number; // low-pass untuk meredam suara yang terlalu tajam
}

export function tone(ctx: Ctx, dest: AudioNode, t: number, o: ToneOpts): void {
  const osc = ctx.createOscillator();
  const g = ctx.createGain();
  osc.type = o.type ?? 'sine';
  osc.frequency.setValueAtTime(o.freq, t);
  if (o.to) osc.frequency.exponentialRampToValueAtTime(o.to, t + o.dur);
  const a = Math.min(o.attack ?? 0.004, o.dur / 2);
  g.gain.setValueAtTime(0.0001, t);
  g.gain.linearRampToValueAtTime(o.gain, t + a);
  g.gain.exponentialRampToValueAtTime(0.0001, t + o.dur);
  let last: AudioNode = osc;
  if (o.lp) {
    const f = ctx.createBiquadFilter();
    f.type = 'lowpass';
    f.frequency.value = o.lp;
    osc.connect(f);
    last = f;
  }
  last.connect(g);
  g.connect(dest);
  osc.start(t);
  osc.stop(t + o.dur + 0.03);
}

const noiseCache = new WeakMap<Ctx, AudioBuffer>();

function noiseBuffer(ctx: Ctx): AudioBuffer {
  let b = noiseCache.get(ctx);
  if (!b) {
    b = ctx.createBuffer(1, Math.floor(ctx.sampleRate * 0.5), ctx.sampleRate);
    const d = b.getChannelData(0);
    // derau deterministik supaya hasil render konsisten
    let seed = 12345;
    for (let i = 0; i < d.length; i++) {
      seed = (seed * 1664525 + 1013904223) >>> 0;
      d[i] = (seed / 4294967296) * 2 - 1;
    }
    noiseCache.set(ctx, b);
  }
  return b;
}

interface NoiseOpts {
  dur: number;
  gain: number;
  type: BiquadFilterType;
  freq: number;
  q?: number;
}

export function noise(ctx: Ctx, dest: AudioNode, t: number, o: NoiseOpts): void {
  const src = ctx.createBufferSource();
  src.buffer = noiseBuffer(ctx);
  const f = ctx.createBiquadFilter();
  f.type = o.type;
  f.frequency.value = o.freq;
  if (o.q) f.Q.value = o.q;
  const g = ctx.createGain();
  g.gain.setValueAtTime(o.gain, t);
  g.gain.exponentialRampToValueAtTime(0.0001, t + o.dur);
  src.connect(f);
  f.connect(g);
  g.connect(dest);
  src.start(t);
  src.stop(t + o.dur + 0.02);
}

/** Lonceng/gong: nada dasar ditambah sebagian nada atas yang tidak harmonis dan cepat hilang. */
export function bell(ctx: Ctx, dest: AudioNode, t: number, freq: number, gain: number, dur: number): void {
  const parts: [number, number, number][] = [
    [1, 1, 1],
    [2.76, 0.4, 0.6],
    [5.4, 0.2, 0.35],
  ];
  for (const [ratio, amp, life] of parts) {
    if (freq * ratio > 12000) continue;
    tone(ctx, dest, t, { freq: freq * ratio, dur: dur * life, gain: gain * amp, attack: 0.003 });
  }
}

/** Bedug: pukulan drum rendah, khas penanda waktu berbuka. */
function beduk(ctx: Ctx, dest: AudioNode, t: number, power = 1): void {
  tone(ctx, dest, t, { freq: 150, to: 52, dur: 0.55, gain: 0.55 * power, attack: 0.004 });
  tone(ctx, dest, t, { freq: 320, to: 110, type: 'triangle', dur: 0.14, gain: 0.18 * power });
  noise(ctx, dest, t, { dur: 0.07, gain: 0.22 * power, type: 'lowpass', freq: 320 });
}

// ---------------------------------------------------------------------------

/** Ketukan memasak: nadanya naik tiap ketukan supaya terasa "hampir jadi". */
export function sfxTap(ctx: Ctx, dest: AudioNode, t: number, i = 0): number {
  const f = 240 * 2 ** ((Math.min(i, 5) * 2) / 12);
  tone(ctx, dest, t, { freq: f * 2, to: f * 1.5, type: 'triangle', dur: 0.08, gain: 0.26, lp: 2600 });
  noise(ctx, dest, t, { dur: 0.05, gain: 0.14, type: 'highpass', freq: 3000 });
  return 0.12;
}

/** Pesanan selesai: bunyi koin. Tip membuat bunyinya lebih meriah. */
export function sfxServe(ctx: Ctx, dest: AudioNode, t: number, tip = false, auto = false): number {
  if (auto) {
    tone(ctx, dest, t, { freq: hz(84), type: 'triangle', dur: 0.2, gain: 0.08 });
    return 0.25;
  }
  tone(ctx, dest, t, { freq: hz(88), type: 'triangle', dur: 0.12, gain: 0.2 });
  tone(ctx, dest, t + 0.07, { freq: hz(95), type: 'triangle', dur: 0.35, gain: 0.2 });
  if (tip) {
    tone(ctx, dest, t + 0.15, { freq: hz(100), type: 'sine', dur: 0.5, gain: 0.14 });
    noise(ctx, dest, t + 0.15, { dur: 0.25, gain: 0.07, type: 'highpass', freq: 6000 });
    return 0.7;
  }
  return 0.45;
}

export function sfxSpawn(ctx: Ctx, dest: AudioNode, t: number): number {
  bell(ctx, dest, t, hz(96), 0.06, 0.45);
  return 0.5;
}

export function sfxLeave(ctx: Ctx, dest: AudioNode, t: number): number {
  tone(ctx, dest, t, { freq: 330, to: 200, dur: 0.3, gain: 0.1, lp: 900 });
  return 0.35;
}

export function sfxBuy(ctx: Ctx, dest: AudioNode, t: number): number {
  [72, 76, 79].forEach((m, i) => tone(ctx, dest, t + i * 0.07, { freq: hz(m), type: 'triangle', dur: 0.22, gain: 0.2 }));
  return 0.45;
}

export function sfxError(ctx: Ctx, dest: AudioNode, t: number): number {
  tone(ctx, dest, t, { freq: 170, to: 130, type: 'square', dur: 0.12, gain: 0.1, lp: 700 });
  tone(ctx, dest, t + 0.11, { freq: 150, to: 110, type: 'square', dur: 0.14, gain: 0.1, lp: 700 });
  return 0.3;
}

export function sfxReward(ctx: Ctx, dest: AudioNode, t: number): number {
  [76, 79, 83, 88].forEach((m, i) => tone(ctx, dest, t + i * 0.08, { freq: hz(m), type: 'triangle', dur: 0.25, gain: 0.18 }));
  bell(ctx, dest, t + 0.3, hz(95), 0.14, 0.8);
  return 1.1;
}

export function sfxStory(ctx: Ctx, dest: AudioNode, t: number): number {
  bell(ctx, dest, t, hz(84), 0.15, 1.0);
  bell(ctx, dest, t + 0.18, hz(91), 0.13, 1.0);
  return 1.2;
}

export function sfxStage(ctx: Ctx, dest: AudioNode, t: number): number {
  [72, 76, 79, 84].forEach((m, i) => tone(ctx, dest, t + i * 0.13, { freq: hz(m), type: 'triangle', dur: 0.3, gain: 0.2 }));
  [72, 76, 79, 84].forEach((m) => tone(ctx, dest, t + 0.6, { freq: hz(m), type: 'triangle', dur: 1.2, gain: 0.08 }));
  bell(ctx, dest, t + 0.6, hz(96), 0.12, 1.4);
  return 1.9;
}

/** Awal jam ngabuburit: pukulan bedug yang makin cepat. */
export function sfxRush(ctx: Ctx, dest: AudioNode, t: number): number {
  [0, 0.45, 0.85, 1.2, 1.5, 1.75].forEach((d, i) => beduk(ctx, dest, t + d, 0.8 + i * 0.04));
  return 2.4;
}

/** Selesai ngabuburit: gong lembut dan denting pendek. Sengaja bukan tiruan azan. */
export function sfxBuka(ctx: Ctx, dest: AudioNode, t: number): number {
  bell(ctx, dest, t, 196, 0.28, 2.4);
  [79, 83, 86, 91].forEach((m, i) => tone(ctx, dest, t + 0.5 + i * 0.15, { freq: hz(m), type: 'triangle', dur: 0.5, gain: 0.12 }));
  return 2.5;
}

export function sfxEventStart(ctx: Ctx, dest: AudioNode, t: number, season: 'ramadan' | 'lebaran'): number {
  if (season === 'ramadan') {
    beduk(ctx, dest, t, 0.8);
    beduk(ctx, dest, t + 0.5, 0.9);
    bell(ctx, dest, t + 1.0, hz(88), 0.14, 1.2);
    bell(ctx, dest, t + 1.15, hz(95), 0.12, 1.2);
    return 2.3;
  }
  [72, 76, 79, 84, 88, 91].forEach((m, i) => tone(ctx, dest, t + i * 0.08, { freq: hz(m), type: 'triangle', dur: 0.28, gain: 0.18 }));
  [72, 79, 84, 88].forEach((m) => tone(ctx, dest, t + 0.55, { freq: hz(m), type: 'triangle', dur: 1.1, gain: 0.08 }));
  bell(ctx, dest, t + 0.55, hz(100), 0.1, 1.3);
  return 1.8;
}

export function sfxClick(ctx: Ctx, dest: AudioNode, t: number): number {
  tone(ctx, dest, t, { freq: 1000, to: 800, dur: 0.04, gain: 0.1 });
  return 0.06;
}

/** Beberapa koin berurutan: hasil idle diambil. */
export function sfxCoins(ctx: Ctx, dest: AudioNode, t: number): number {
  [0, 0.08, 0.16, 0.26].forEach((d, i) => {
    tone(ctx, dest, t + d, { freq: hz(88 + i), type: 'triangle', dur: 0.12, gain: 0.16 });
    tone(ctx, dest, t + d + 0.06, { freq: hz(95 + i), type: 'triangle', dur: 0.3, gain: 0.16 });
  });
  return 0.8;
}
