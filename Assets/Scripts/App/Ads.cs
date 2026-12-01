using System;
using System.Collections;
using DariNol.App.UI;
using UnityEngine;
using UnityEngine.UI;

namespace DariNol.App
{
    /// <summary>
    /// Lapisan iklan berhadiah. Game hanya memberi hadiah setelah callback `done` dipanggil dengan true.
    /// Di editor dan tanpa SDK iklan: SIMULASI (layar palsu). Di Android dengan Google Mobile Ads terpasang
    /// (define GOOGLE_MOBILE_ADS): iklan AdMob sungguhan.
    /// </summary>
    public interface IAdService
    {
        /// <summary>Menampilkan iklan berhadiah. `done(true)` hanya jika pemain berhak atas hadiahnya.</summary>
        void ShowRewarded(Action<bool> done);
    }

    public static class AdConfig
    {
        /// <summary>ID uji resmi Google (publik, tidak menghasilkan uang). Ganti dengan ID unit iklan sendiri sebelum rilis.</summary>
        public const string TestRewardedAndroid = "ca-app-pub-3940256099942544/5224354917";

        /// <summary>Isi dengan ID unit iklan berhadiah milik sendiri. Kosong = memakai ID uji.</summary>
        public const string RewardedAndroid = "";

        public static string ActiveRewardedId { get { return string.IsNullOrEmpty(RewardedAndroid) ? TestRewardedAndroid : RewardedAndroid; } }
    }

    public static class AdServices
    {
        /// <summary>"simulated", "test", atau "live".</summary>
        public static string Mode
        {
            get
            {
#if GOOGLE_MOBILE_ADS && UNITY_ANDROID && !UNITY_EDITOR
                return string.IsNullOrEmpty(AdConfig.RewardedAndroid) ? "test" : "live";
#else
                return "simulated";
#endif
            }
        }

        public static IAdService Create(Modals modals)
        {
#if GOOGLE_MOBILE_ADS && UNITY_ANDROID && !UNITY_EDITOR
            return new AdMobAdService(AdConfig.ActiveRewardedId);
#else
            return new SimulatedAdService(modals);
#endif
        }
    }

    /// <summary>Iklan palsu untuk pengembangan: layar hitung mundur singkat lalu hadiah.</summary>
    public sealed class SimulatedAdService : IAdService
    {
        public const int Seconds = 4;
        readonly Modals modals;

        public SimulatedAdService(Modals modals) { this.modals = modals; }

        public void ShowRewarded(Action<bool> done)
        {
            modals.Enqueue(modals.Dialog("Iklan (simulasi)", "Di aplikasi Android, di sini tampil iklan sungguhan.", null, panel =>
            {
                modals.IsAd = true;
                var tv = U.Label(panel, "TV", 120, U.T.InkSoft, TextAnchor.MiddleCenter, FontStyle.Bold);
                U.LE(tv.rectTransform, prefH: 160);
                var claim = U.Btn(panel, "Hadiah dalam " + Seconds + " dtk", U.T.Accent, U.T.AccentInk, 38, () => { modals.Close(); done(true); });
                U.LE(claim.GetComponent<RectTransform>(), prefH: 118);
                U.SetEnabled(claim, false, U.T.Accent, U.T.AccentInk);
                var skip = U.Btn(panel, "Lewati (tanpa hadiah)", U.T.Line, U.T.Ink, 36, () => { modals.Close(); done(false); });
                U.LE(skip.GetComponent<RectTransform>(), prefH: 110);
                Anim.Run(Countdown(claim));
            }));
        }

        static IEnumerator Countdown(Button claim)
        {
            for (int left = Seconds; left > 0; left--)
            {
                if (claim == null) yield break;
                claim.GetComponentInChildren<Text>().text = "Hadiah dalam " + left + " dtk";
                float t = 0f;
                while (t < 1f) { t += Time.unscaledDeltaTime; yield return null; }
            }
            if (claim == null) yield break;
            claim.GetComponentInChildren<Text>().text = "Ambil hadiah";
            U.SetEnabled(claim, true, U.T.Accent, U.T.AccentInk);
        }
    }

#if GOOGLE_MOBILE_ADS && UNITY_ANDROID && !UNITY_EDITOR
    /// <summary>
    /// Iklan berhadiah AdMob lewat paket "Google Mobile Ads Unity Plugin".
    /// BELUM DIUJI di perangkat: ditulis dari dokumentasi API, tanpa SDK terpasang di lingkungan pengembangan.
    /// Untuk pemain di Eropa, tambahkan juga permintaan persetujuan (UMP) sebelum menampilkan iklan.
    /// </summary>
    public sealed class AdMobAdService : IAdService
    {
        readonly string adUnitId;
        bool initialized;

        public AdMobAdService(string adUnitId) { this.adUnitId = adUnitId; }

        public void ShowRewarded(Action<bool> done)
        {
            GoogleMobileAds.Api.MobileAds.RaiseAdEventsOnUnityMainThread = true;
            if (initialized) { Load(done); return; }
            GoogleMobileAds.Api.MobileAds.Initialize(status => { initialized = true; Load(done); });
        }

        void Load(Action<bool> done)
        {
            GoogleMobileAds.Api.RewardedAd.Load(adUnitId, new GoogleMobileAds.Api.AdRequest(), (ad, error) =>
            {
                if (error != null || ad == null) { done(false); return; }
                bool rewarded = false;
                ad.OnAdFullScreenContentClosed += () => done(rewarded);
                ad.OnAdFullScreenContentFailed += e => done(false);
                ad.Show(reward => { rewarded = true; });
            });
        }
    }
#endif
}
