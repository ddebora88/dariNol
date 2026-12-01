/**
 * Lapisan iklan berhadiah.
 *
 * Versi web ini hanya SIMULASI: tidak ada SDK iklan sungguhan. Untuk rilis Android,
 * bungkus game dengan Capacitor lalu ganti `showRewardedAd` dengan pemanggilan AdMob
 * (mis. @capacitor-community/admob). Game hanya memanggil `rewardAd` setelah promise ini
 * bernilai `true`, jadi sisa kode tidak perlu diubah.
 */
export interface AdService {
  /** Menampilkan iklan berhadiah. Resolve true jika pemain menontonnya sampai selesai. */
  showRewardedAd(): Promise<boolean>;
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
