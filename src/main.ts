import './style.css';
import { createAds } from './ads';
import { AudioManager } from './audio';
import type { SeasonId } from './game/config';
import { Game } from './game/engine';
import { loadState, saveState, type KV } from './game/state';
import { initNative, isNative } from './native';
import { UI, createEventSink } from './ui/ui';

function storage(): KV | null {
  try {
    const s = window.localStorage;
    s.setItem('__t', '1');
    s.removeItem('__t');
    return s;
  } catch {
    return null; // mode privat / diblokir: game tetap jalan tanpa penyimpanan
  }
}

const kv = storage();
const sink = createEventSink();
// Pratinjau event di luar musimnya: ?event=ramadan, ?event=lebaran, atau ?event=off
function seasonFromUrl(): SeasonId | null | undefined {
  const v = new URLSearchParams(location.search).get('event');
  if (v === 'ramadan' || v === 'lebaran') return v;
  if (v === 'off') return null;
  return undefined; // otomatis mengikuti kalender Hijriah
}

const game = new Game({ state: loadState(kv, Date.now()), emit: sink.emit, season: seasonFromUrl() });

const save = () => saveState(kv, game.state, Date.now());

const audio = new AudioManager(kv);
// Browser hanya mengizinkan suara setelah gestur pemain: buka kunci pada ketukan pertama
const unlockAudio = () => audio.unlock();
window.addEventListener('pointerdown', unlockAudio, { passive: true });
window.addEventListener('keydown', unlockAudio, { passive: true });

const ui = new UI({
  game,
  ads: createAds(),
  audio,
  save,
  reset: () => {
    window.removeEventListener('pagehide', save);
    location.reload();
  },
});
sink.on((e) => ui.handle(e));

// Loop permainan
let last = performance.now();
let secAcc = 0;
let saveAcc = 0;
function loop(t: number) {
  const dt = Math.min(1, (t - last) / 1000);
  last = t;
  game.tick(dt);
  ui.frame();
  secAcc += dt;
  saveAcc += dt;
  if (secAcc >= 1) {
    secAcc = 0;
    ui.second();
  }
  if (saveAcc >= 5) {
    saveAcc = 0;
    save();
  }
  requestAnimationFrame(loop);
}
requestAnimationFrame(loop);

// Simpan saat tab disembunyikan atau ditutup
document.addEventListener('visibilitychange', () => {
  if (document.hidden) save();
  audio.visibilityChanged();
});
window.addEventListener('pagehide', save);

// Aplikasi Android: tombol kembali dan siklus hidup (di web tidak melakukan apa-apa)
initNative({
  back: () => ui.handleBack(),
  toast: (t) => ui.toast(t),
  background: () => {
    save();
    audio.setBackground(true);
  },
  foreground: () => audio.setBackground(false),
});

// Offline (PWA). Di aplikasi Android semua berkas sudah ada di dalam paket, jadi tidak perlu service worker.
if (import.meta.env.PROD && 'serviceWorker' in navigator && !isNative()) {
  window.addEventListener('load', () => {
    navigator.serviceWorker.register('./sw.js').catch(() => {});
  });
}

// Untuk debugging di konsol dan pengujian otomatis
Object.assign(window, { __game: game, __audio: audio });
