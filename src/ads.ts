import { Capacitor } from '@capacitor/core';

/**
 * Lapisan iklan berhadiah.
 *
 * - Di web: SIMULASI (layar palsu), tidak ada SDK iklan.
 * - Di aplikasi Android (Capacitor): iklan berhadiah AdMob sungguhan lewat @capacitor-community/admob.
 *
 * Game hanya memanggil `rewardAd` setelah promise `showRewardedAd` bernilai `true`.
 */
export interface AdService {
  /** Menampilkan iklan berhadiah. Resolve true hanya jika pemain berhak atas hadiahnya. */
  showRewardedAd(): Promise<boolean>;
}

/** ID uji resmi dari Google (publik, aman untuk dikembangkan; TIDAK menghasilkan uang). */
export const GOOGLE_TEST_REWARDED_ID = 'ca-app-pub-3940256099942544/5224354917';

/** ID unit iklan berhadiah milik sendiri, diisi saat build lewat VITE_ADMOB_REWARDED_ID. */
const REWARDED_ID: string = import.meta.env.VITE_ADMOB_REWARDED_ID || GOOGLE_TEST_REWARDED_ID;

export type AdsMode = 'simulated' | 'test' | 'live';

/** Mode iklan yang sedang aktif, untuk ditampilkan di Pengaturan. */
export const adsMode: AdsMode = !Capacitor.isNativePlatform() ? 'simulated' : REWARDED_ID === GOOGLE_TEST_REWARDED_ID ? 'test' : 'live';

const AD_TIMEOUT_MS = 150_000;

/** Iklan AdMob sungguhan. Modul plugin dimuat hanya di aplikasi native, jadi build web tidak membawanya. */
export const admobAds: AdService = (() => {
  type AdMobModule = typeof import('@capacitor-community/admob');
  let ready: Promise<AdMobModule> | null = null;

  async function init(): Promise<AdMobModule> {
    const m = await import('@capacitor-community/admob');
    await m.AdMob.initialize({ initializeForTesting: REWARDED_ID === GOOGLE_TEST_REWARDED_ID });
    // Persetujuan pengguna (UMP): wajib untuk pemain di Eropa; di negara lain formulir tidak muncul.
    try {
      const info = await m.AdMob.requestConsentInfo();
      if (info.isConsentFormAvailable && info.status === m.AdmobConsentStatus.REQUIRED) await m.AdMob.showConsentForm();
    } catch {
      /* gagal meminta persetujuan: lanjut, SDK sendiri akan membatasi iklan jika perlu */
    }
    return m;
  }

  return {
    async showRewardedAd(): Promise<boolean> {
      const handles: { remove: () => Promise<void> }[] = [];
      let timer: ReturnType<typeof setTimeout> | undefined;
      try {
        const m = await (ready ??= init().catch((e) => {
          ready = null; // coba inisialisasi lagi pada percobaan berikutnya
          throw e;
        }));
        let rewarded = false;
        let finish: (v: boolean) => void = () => {};
        const done = new Promise<boolean>((resolve) => {
          finish = resolve;
        });
        timer = setTimeout(() => finish(rewarded), AD_TIMEOUT_MS);
        const E = m.RewardAdPluginEvents;
        handles.push(
          await m.AdMob.addListener(E.Rewarded, () => {
            rewarded = true;
          }),
          // Dismissed tidak berarti pemain berhak atas hadiah: cek flag dari event Rewarded
          await m.AdMob.addListener(E.Dismissed, () => finish(rewarded)),
          await m.AdMob.addListener(E.FailedToShow, () => finish(false)),
          await m.AdMob.addListener(E.FailedToLoad, () => finish(false)),
        );
        await m.AdMob.prepareRewardVideoAd({ adId: REWARDED_ID });
        await m.AdMob.showRewardVideoAd();
        return await done;
      } catch {
        return false; // iklan belum tersedia (mis. tidak ada koneksi atau belum ada stok)
      } finally {
        clearTimeout(timer);
        await Promise.all(handles.map((h) => h.remove().catch(() => {})));
      }
    },
  };
})();

export function createAds(): AdService {
  return Capacitor.isNativePlatform() ? admobAds : simulatedAds;
}

export const SIMULATED_AD_SECONDS = 4;

export const simulatedAds: AdService = {
  showRewardedAd(): Promise<boolean> {
    return new Promise((resolve) => {
      const root = document.getElementById('modal')!;
      const wrap = document.createElement('div');
      wrap.className = 'overlay';
      let left = SIMULATED_AD_SECONDS;
      wrap.innerHTML = `
        <div class="dialog ad">
          <div class="ad-tag">Iklan (simulasi)</div>
          <div class="ad-body">📺<br><small>Di versi Android, di sini tampil iklan sungguhan.</small></div>
          <button class="btn" id="ad-close" disabled>Hadiah dalam ${left} dtk</button>
          <button class="btn ghost" id="ad-skip">Lewati (tanpa hadiah)</button>
        </div>`;
      root.appendChild(wrap);
      const close = wrap.querySelector<HTMLButtonElement>('#ad-close')!;
      const done = (v: boolean) => {
        clearInterval(timer);
        wrap.remove();
        resolve(v);
      };
      const timer = setInterval(() => {
        left--;
        if (left <= 0) {
          close.disabled = false;
          close.textContent = 'Ambil hadiah';
          clearInterval(timer);
        } else {
          close.textContent = `Hadiah dalam ${left} dtk`;
        }
      }, 1000);
      close.addEventListener('click', () => done(true));
      wrap.querySelector('#ad-skip')!.addEventListener('click', () => done(false));
    });
  },
};
