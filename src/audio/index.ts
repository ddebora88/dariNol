import type { SeasonId } from '../game/config';
import type { KV } from '../game/state';
import { MusicPlayer, type Theme } from './music';
import * as sfx from './sfx';

export const AUDIO_KEY = 'darinol.audio.v1';

export interface AudioPrefs {
  sfx: boolean;
  music: boolean;
}

export function loadPrefs(kv: KV | null): AudioPrefs {
  try {
    const raw = kv?.getItem(AUDIO_KEY);
    if (raw) {
      const p = JSON.parse(raw) as Partial<AudioPrefs>;
      return { sfx: p.sfx !== false, music: p.music !== false };
    }
  } catch {
    /* abaikan */
  }
  return { sfx: true, music: true };
}

/** Jeda minimum antar suara yang sama, supaya tidak berisik saat ramai. */
const MIN_GAP: Partial<Record<string, number>> = { tap: 0.03, spawn: 0.4, leave: 0.25, serve: 0.05 };

/**
 * Pengelola audio. AudioContext baru dibuat setelah gestur pemain pertama (aturan autoplay browser),
 * dan seluruh suara dipaksa lewat kompresor supaya tidak pernah pecah walau banyak suara bersamaan.
 */
export class AudioManager {
  prefs: AudioPrefs;
  /** Jumlah suara yang diputar per nama, berguna untuk debugging dan pengujian. */
  counts: Record<string, number> = {};
  ctx: AudioContext | null = null;
  private sfxBus!: GainNode;
  private musicBus!: GainNode;
  private music: MusicPlayer | null = null;
  private theme: Theme = 'default';
  private last: Record<string, number> = {};
  private onChange: () => void = () => {};

  constructor(private kv: KV | null) {
    this.prefs = loadPrefs(kv);
  }

  /** Dipanggil saat prefs berubah, supaya UI bisa memperbarui ikon. */
  onPrefsChange(fn: () => void): void {
    this.onChange = fn;
  }

  /** Harus dipanggil dari dalam gestur pemain (ketuk/klik). Aman dipanggil berulang kali. */
  unlock(): void {
    if (!this.ctx) {
      const Ctor = window.AudioContext ?? (window as unknown as { webkitAudioContext?: typeof AudioContext }).webkitAudioContext;
      if (!Ctor) return;
      try {
        this.ctx = new Ctor();
      } catch {
        return;
      }
      const comp = this.ctx.createDynamicsCompressor();
      comp.threshold.value = -14;
      comp.ratio.value = 6;
      const master = this.ctx.createGain();
      master.gain.value = 0.85;
      this.sfxBus = this.ctx.createGain();
      this.musicBus = this.ctx.createGain();
      this.sfxBus.gain.value = this.prefs.sfx ? 1 : 0;
      this.musicBus.gain.value = this.prefs.music ? 0.45 : 0;
      this.sfxBus.connect(comp);
      this.musicBus.connect(comp);
      comp.connect(master);
      master.connect(this.ctx.destination);
      this.music = new MusicPlayer(this.ctx, this.musicBus, this.theme);
    }
    if (this.ctx.state !== 'running') void this.ctx.resume().catch(() => {});
    this.syncMusic();
  }

  private syncMusic(): void {
    if (!this.music) return;
    if (this.prefs.music && !document.hidden) this.music.start();
    else this.music.stop();
  }

  private save(): void {
    try {
      this.kv?.setItem(AUDIO_KEY, JSON.stringify(this.prefs));
    } catch {
      /* abaikan */
    }
    this.onChange();
  }

  setSfx(on: boolean): void {
    this.prefs.sfx = on;
    if (this.ctx) this.sfxBus.gain.setTargetAtTime(on ? 1 : 0, this.ctx.currentTime, 0.02);
    this.save();
  }

  setMusic(on: boolean): void {
    this.prefs.music = on;
    if (this.ctx) this.musicBus.gain.setTargetAtTime(on ? 0.45 : 0, this.ctx.currentTime, 0.05);
    this.syncMusic();
    this.save();
  }

  /** Tombol cepat: jika ada yang menyala, matikan semua; jika semua mati, nyalakan semua. */
  toggleAll(): void {
    const on = !(this.prefs.sfx || this.prefs.music);
    this.setSfx(on);
    this.setMusic(on);
  }

  get anyOn(): boolean {
    return this.prefs.sfx || this.prefs.music;
  }

  /** Dipanggil saat tab disembunyikan atau ditampilkan kembali. */
  visibilityChanged(): void {
    this.setBackground(document.hidden);
  }

  /** Aplikasi masuk/keluar latar belakang (di Android lewat siklus aplikasi, di web lewat visibilitas tab). */
  setBackground(background: boolean): void {
    if (!this.ctx) return;
    if (background) {
      this.music?.stop();
      void this.ctx.suspend().catch(() => {});
    } else {
      void this.ctx.resume().catch(() => {});
      this.syncMusic();
    }
  }

  setTheme(season: SeasonId | null): void {
    this.theme = season ?? 'default';
    this.music?.setTheme(this.theme);
  }

  private play(name: string, fn: (ctx: AudioContext, dest: AudioNode, t: number) => number): void {
    const ctx = this.ctx;
    if (!ctx || !this.prefs.sfx || ctx.state !== 'running') return;
    const now = ctx.currentTime;
    const gap = MIN_GAP[name];
    if (gap && now - (this.last[name] ?? -1) < gap) return;
    this.last[name] = now;
    this.counts[name] = (this.counts[name] ?? 0) + 1;
    fn(ctx, this.sfxBus, now + 0.005);
  }

  tap(i: number): void { this.play('tap', (c, d, t) => sfx.sfxTap(c, d, t, i)); }
  serve(tip: boolean, auto: boolean): void { this.play('serve', (c, d, t) => sfx.sfxServe(c, d, t, tip, auto)); }
  spawn(): void { this.play('spawn', sfx.sfxSpawn); }
  leave(): void { this.play('leave', sfx.sfxLeave); }
  buy(): void { this.play('buy', sfx.sfxBuy); }
  error(): void { this.play('error', sfx.sfxError); }
  reward(): void { this.play('reward', sfx.sfxReward); }
  story(): void { this.play('story', sfx.sfxStory); }
  stage(): void { this.play('stage', sfx.sfxStage); }
  rush(): void { this.play('rush', sfx.sfxRush); }
  buka(): void { this.play('buka', sfx.sfxBuka); }
  eventStart(season: SeasonId): void { this.play('eventStart', (c, d, t) => sfx.sfxEventStart(c, d, t, season)); }
  click(): void { this.play('click', sfx.sfxClick); }
  coins(): void { this.play('coins', sfx.sfxCoins); }
}
