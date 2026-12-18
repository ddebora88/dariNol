using System;
using DariNol.App.Art;
using DariNol.Core;

namespace DariNol.App.UI
{
    public enum Tab { Warung, Upgrade, Menu, Cerita, Toko }

    /// <summary>Layanan bersama yang dipakai semua halaman UI.</summary>
    public sealed class UiContext
    {
        public Core.Game Game;
        public ArtLibrary Art;
        public Fx Fx;
        public AudioPlayer Audio;
        public Toasts Toasts;
        public Modals Modals;
        public IAdService Ads;
        public Action<Tab> Go;
        public Action Save;
        public Action Rebuild;
        public Action ShopUpgrade; // membuka dialog upgrade toko (renovasi ke tahap berikutnya)   // membangun ulang seluruh UI (mis. setelah tema berganti)
    }
}
