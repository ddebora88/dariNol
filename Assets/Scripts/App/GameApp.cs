using System;
using DariNol.App.Art;
using DariNol.App.UI;
using DariNol.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DariNol.App
{
    /// <summary>
    /// Titik masuk game. Dibuat otomatis saat game dijalankan (tanpa perlu menaruh apa pun di scene),
    /// lalu membangun logika game, audio, dan seluruh UI dari kode.
    /// </summary>
    public sealed class GameApp : MonoBehaviour
    {
        const float AutosaveSeconds = 5f;
        const float ExitWindowSeconds = 2f;

        Core.Game game;
        SaveStore store;
        AudioPlayer audio;
        ArtLibrary art;
        UiContext ctx;
        MainUI ui;
        GameObject uiRoot;
        float secAcc, saveAcc, lastBack = -10f;

        public string AdsMode { get { return AdServices.Mode; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindFirstObjectByType<GameApp>() != null) return;
            var go = new GameObject("DariNol");
            DontDestroyOnLoad(go);
            go.AddComponent<GameApp>();
        }

        void Awake()
        {
            Application.targetFrameRate = 60;
            Screen.orientation = ScreenOrientation.Portrait;
            Anim.Runner = this;
            EnsureCamera();
            store = new SaveStore();
            audio = gameObject.AddComponent<AudioPlayer>();
            art = new ArtLibrary();
            StartGame(store.Load(DateTime.Now));
        }

        // ---------- memulai dan membangun ulang ----------

        void StartGame(GameState state)
        {
            if (game != null) game.Emitted -= OnGameEvent;
            game = new Core.Game(state, null, null, PreviewSeason());
            game.Emitted += OnGameEvent;
            audio.SetTheme(game.CurrentSeason);
            BuildUi(true);
        }

        /// <summary>Pratinjau event di editor lewat menu Dari Nol > Pratinjau Event. Null = otomatis (kalender Hijriah).</summary>
        static Season? PreviewSeason()
        {
#if UNITY_EDITOR
            switch (UnityEditor.EditorPrefs.GetInt("DariNol.PreviewSeason", -1))
            {
                case 0: return Season.None;
                case 1: return Season.Ramadan;
                case 2: return Season.Lebaran;
            }
#endif
            return null;
        }

        void BuildUi(bool showStartup)
        {
            if (uiRoot != null) Destroy(uiRoot);
            U.T = UiTheme.For(game.State.DecorActive);

            uiRoot = new GameObject("UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            uiRoot.transform.SetParent(transform, false);
            var canvas = uiRoot.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = uiRoot.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0f; // lebar menentukan skala; layar yang lebih tinggi mendapat ruang tambahan
            EnsureEventSystem();

            var root = (RectTransform)uiRoot.transform;
            ctx = new UiContext { Game = game, Art = art, Audio = audio, Save = SaveNow, Rebuild = () => BuildUi(false) };
            ctx.Go = tab => ui.ShowTab(tab);

            // lapisan efek, toast, dan dialog dibuat lebih dulu supaya halaman bisa memakainya
            var fxLayer = U.Node(root, "FxLayer");
            U.Stretch(fxLayer);
            ctx.Fx = Fx.Create(fxLayer);
            var toastLayer = U.Node(root, "ToastLayer");
            U.Stretch(toastLayer);
            ctx.Toasts = new Toasts(toastLayer, 200f);
            var modalLayer = U.Node(root, "ModalLayer");
            U.Stretch(modalLayer);
            ctx.Modals = new Modals(modalLayer);
            ctx.Ads = AdServices.Create(ctx.Modals);

            // halaman dibuat di bawah lapisan efek (urutan sibling menentukan gambar mana di atas)
            var pages = U.Node(root, "Pages");
            U.Stretch(pages);
            ui = new MainUI(this, ctx, pages);
            ctx.ShopUpgrade = ui.ShowShopUpgrade;
            pages.SetAsFirstSibling();
            if (showStartup) ui.ShowStartupModals();
        }

        /// <summary>
        /// Scene boleh kosong: jika tidak ada kamera, buat satu supaya latar layar terdefinisi. Unity juga butuh sebuah
        /// AudioListener agar suara terdengar; tanpanya game bisu tanpa pesan galat.
        /// </summary>
        void EnsureCamera()
        {
            if (Camera.allCamerasCount == 0)
            {
                var go = new GameObject("Camera");
                go.transform.SetParent(transform, false);
                var cam = go.AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(1f, 0.957f, 0.878f);
                cam.cullingMask = 0;
                cam.orthographic = true;
            }
            if (FindFirstObjectByType<AudioListener>() == null) gameObject.AddComponent<AudioListener>();
        }

        static void EnsureEventSystem()
        {
            if (FindFirstObjectByType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_LEGACY_INPUT_MANAGER
            es.AddComponent<StandaloneInputModule>();
#else
            // Project memakai Input System baru: pakai modul UI-nya lewat refleksi supaya tidak butuh referensi paket.
            var t = Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
            if (t != null) es.AddComponent(t);
            else Debug.LogError("Dari Nol: tidak ada modul input UI. Di Project Settings > Player > Active Input Handling pilih 'Both' atau 'Input Manager (Old)'.");
#endif
        }

        // ---------- siklus ----------

        void OnGameEvent(GameEvent e)
        {
            if (ui != null) ui.OnGameEvent(e);
        }

        void Update()
        {
            if (game == null) return;
            game.Tick(Time.unscaledDeltaTime);
            if (ui != null) ui.Frame();
            secAcc += Time.unscaledDeltaTime;
            saveAcc += Time.unscaledDeltaTime;
            if (secAcc >= 1f) { secAcc = 0f; if (ui != null) ui.Second(); }
            if (saveAcc >= AutosaveSeconds) { saveAcc = 0f; SaveNow(); }
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.Escape)) HandleBack(); // tombol kembali Android
#endif
        }

        void HandleBack()
        {
            if (ui != null && ui.HandleBack()) return;
            if (Time.unscaledTime - lastBack < ExitWindowSeconds)
            {
                SaveNow();
                Application.Quit();
                return;
            }
            lastBack = Time.unscaledTime;
            if (ctx != null) ctx.Toasts.Show("Tekan kembali sekali lagi untuk keluar");
        }

        void OnApplicationPause(bool paused)
        {
            if (game == null) return;
            if (paused)
            {
                SaveNow();
                audio.SetBackground(true);
            }
            else
            {
                audio.SetBackground(false);
                game.Resume(); // hasil idle selama aplikasi di latar belakang
                if (ui != null) ui.ShowIdleIfAny();
            }
        }

        void OnApplicationQuit() { SaveNow(); }

        public void SaveNow()
        {
            if (game != null) store.Save(game.State);
        }

        public void ResetProgress()
        {
            store.Delete();
            StartGame(GameState.New(DateTime.Now));
        }
    }
}
