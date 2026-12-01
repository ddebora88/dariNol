import { App } from '@capacitor/app';
import { Capacitor } from '@capacitor/core';

export const isNative = (): boolean => Capacitor.isNativePlatform();

export interface NativeHooks {
  /** Mengembalikan true jika tombol kembali sudah ditangani UI (menutup dialog, pindah ke tab Warung). */
  back: () => boolean;
  /** Pemberitahuan singkat untuk pemain. */
  toast: (text: string) => void;
  /** Aplikasi pindah ke latar belakang. */
  background: () => void;
  /** Aplikasi kembali ke layar. */
  foreground: () => void;
}

const EXIT_WINDOW_MS = 2000;

/** Menyambungkan siklus hidup aplikasi Android. Tidak melakukan apa-apa di web. */
export function initNative(h: NativeHooks): void {
  if (!isNative()) return;
  let lastBack = 0;
  void App.addListener('backButton', () => {
    if (h.back()) return;
    const now = Date.now();
    if (now - lastBack < EXIT_WINDOW_MS) {
      void App.exitApp();
      return;
    }
    lastBack = now;
    h.toast('Tekan kembali sekali lagi untuk keluar');
  });
  void App.addListener('appStateChange', ({ isActive }) => (isActive ? h.foreground() : h.background()));
}
