using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using DariNol.Core;
using DariNol.Core.Audio;
using UnityEngine;

namespace DariNol.App
{
    /// <summary>
    /// Memutar efek suara dan musik latar. Semua suara dirender dari kode (DariNol.Core.Audio) menjadi AudioClip
    /// saat pertama diperlukan, jadi tidak ada berkas audio.
    /// </summary>
    public sealed class AudioPlayer : MonoBehaviour
    {
        const string KeySfx = "darinol.sfx";
        const string KeyMusic = "darinol.music";
        const float MusicVolume = 0.45f;

        AudioSource sfxSrc, musicSrc;
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        readonly Dictionary<SfxId, float> lastPlayed = new Dictionary<SfxId, float>();
        AudioClip musicClip;
        MusicTheme musicClipTheme;
        MusicTheme theme = MusicTheme.Default;
        bool background;

        public bool SfxOn { get; private set; }
        public bool MusicOn { get; private set; }
        public bool AnyOn { get { return SfxOn || MusicOn; } }
        public event Action PrefsChanged;

        void Awake()
        {
            SfxOn = PlayerPrefs.GetInt(KeySfx, 1) != 0;
            MusicOn = PlayerPrefs.GetInt(KeyMusic, 1) != 0;
            sfxSrc = gameObject.AddComponent<AudioSource>();
            sfxSrc.playOnAwake = false;
            musicSrc = gameObject.AddComponent<AudioSource>();
            musicSrc.playOnAwake = false;
            musicSrc.loop = true;
            musicSrc.volume = MusicOn ? MusicVolume : 0f;
            AudioListener.volume = 0.85f;
        }

        void Start()
        {
            // Siapkan semua efek suara di thread latar supaya tidak ada tersendat saat pertama kali dimainkan
            prerender = Task.Run(PreRenderSfx);
            Unlock();
        }

        /// <summary>Memulai musik. Di WebGL harus dipanggil dari gestur pemain; di platform lain aman kapan saja.</summary>
        public void Unlock() { SyncMusic(); }

        // ---------- musik ----------

        Task<float[]> musicTask;
        MusicTheme musicTaskTheme;

        void SyncMusic()
        {
            if (musicSrc == null) return;
            if (MusicOn && !background)
            {
                // klip yang ada mungkin untuk tema lama (mis. tema berganti saat musik dimatikan): render ulang
                if (musicTask == null && (musicClip == null || musicClipTheme != theme)) BuildMusic();
                if (musicClip != null && musicClipTheme == theme && !musicSrc.isPlaying) musicSrc.Play();
            }
            else if (musicSrc.isPlaying)
            {
                musicSrc.Pause();
            }
        }

        /// <summary>Merender musik tema saat ini di thread latar; klip dibuat dan diputar di Update() begitu selesai.</summary>
        void BuildMusic()
        {
            var t = theme;
            musicTaskTheme = t;
            musicTask = Task.Run(() => MusicRenderer.RenderLoop(t, 7));
        }

        void Update()
        {
            if (musicTask != null && musicTask.IsCompleted)
            {
                var task = musicTask;
                musicTask = null;
                if (task.IsFaulted || task.IsCanceled)
                {
                    Debug.LogWarning("Gagal membuat musik latar.");
                }
                else if (musicTaskTheme != theme)
                {
                    BuildMusic(); // tema berganti saat merender: ulangi untuk tema terbaru
                }
                else
                {
                    var data = task.Result;
                    var clip = AudioClip.Create("musik_" + musicTaskTheme, data.Length, 1, MusicRenderer.SampleRate, false);
                    clip.SetData(data, 0);
                    if (musicClip != null) Destroy(musicClip);
                    musicClip = clip;
                    musicClipTheme = musicTaskTheme;
                    musicSrc.clip = clip;
                    if (MusicOn && !background) musicSrc.Play();
                }
            }
            if (prerender != null && prerender.IsCompleted)
            {
                var task = prerender;
                prerender = null;
                if (!task.IsFaulted && !task.IsCanceled)
                    foreach (var kv in task.Result) if (!clips.ContainsKey(kv.Key)) clips[kv.Key] = MakeClip(kv.Key, kv.Value);
            }
        }

        static AudioClip MakeClip(string key, float[] data)
        {
            var clip = AudioClip.Create("sfx_" + key, data.Length, 1, Sfx.SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        Task<Dictionary<string, float[]>> prerender;

        static Dictionary<string, float[]> PreRenderSfx()
        {
            var all = new Dictionary<string, float[]>();
            foreach (SfxId id in System.Enum.GetValues(typeof(SfxId)))
            {
                if (id == SfxId.Tap) { for (int i = 0; i <= 5; i++) all[id + ":" + i] = Sfx.Render(id, i); }
                else all[id + ":0"] = Sfx.Render(id, 0);
            }
            return all;
        }

        void Save()
        {
            PlayerPrefs.SetInt(KeySfx, SfxOn ? 1 : 0);
            PlayerPrefs.SetInt(KeyMusic, MusicOn ? 1 : 0);
            PlayerPrefs.Save();
            if (PrefsChanged != null) PrefsChanged();
        }

        public void SetSfx(bool on) { SfxOn = on; Save(); }

        public void SetMusic(bool on)
        {
            MusicOn = on;
            musicSrc.volume = on ? MusicVolume : 0f;
            SyncMusic();
            Save();
        }

        /// <summary>Tombol cepat: jika ada yang menyala, matikan semua; jika semua mati, nyalakan semua.</summary>
        public void ToggleAll()
        {
            bool on = !AnyOn;
            SfxOn = on;
            MusicOn = on;
            musicSrc.volume = on ? MusicVolume : 0f;
            SyncMusic();
            Save();
        }

        public void SetBackground(bool bg)
        {
            background = bg;
            AudioListener.pause = bg;
            SyncMusic();
        }

        public void SetTheme(Season season)
        {
            var next = season == Season.Ramadan ? MusicTheme.Ramadan : season == Season.Lebaran ? MusicTheme.Lebaran : MusicTheme.Default;
            if (next == theme) return;
            theme = next;
            if (musicSrc != null && MusicOn && musicTask == null) BuildMusic();
        }

        // ---------- efek suara ----------

        static readonly Dictionary<SfxId, float> MinGap = new Dictionary<SfxId, float>
        {
            { SfxId.Tap, 0.03f }, { SfxId.Spawn, 0.4f }, { SfxId.Leave, 0.25f }, { SfxId.Serve, 0.05f }, { SfxId.ServeTip, 0.05f },
        };

        void Play(SfxId id, int arg = 0)
        {
            if (!SfxOn || sfxSrc == null || background) return;
            float now = Time.unscaledTime, last;
            float gap;
            if (MinGap.TryGetValue(id, out gap) && lastPlayed.TryGetValue(id, out last) && now - last < gap) return;
            lastPlayed[id] = now;
            string key = id + ":" + arg;
            AudioClip clip;
            if (!clips.TryGetValue(key, out clip))
            {
                clip = MakeClip(key, Sfx.Render(id, arg)); // cadangan jika persiapan di latar belakang belum selesai
                clips[key] = clip;
            }
            sfxSrc.PlayOneShot(clip, 1f);
        }

        public void Tap(int i) { Play(SfxId.Tap, Mathf.Clamp(i, 0, 5)); }
        public void Serve(bool tip, bool auto) { Play(auto ? SfxId.ServeAuto : tip ? SfxId.ServeTip : SfxId.Serve); }
        public void Spawn() { Play(SfxId.Spawn); }
        public void Leave() { Play(SfxId.Leave); }
        public void Buy() { Play(SfxId.Buy); }
        public void Error() { Play(SfxId.Error); }
        public void Reward() { Play(SfxId.Reward); }
        public void Story() { Play(SfxId.Story); }
        public void Stage() { Play(SfxId.Stage); }
        public void Rush() { Play(SfxId.Rush); }
        public void Buka() { Play(SfxId.Buka); }
        public void EventStart(Season s) { Play(s == Season.Ramadan ? SfxId.EventRamadan : SfxId.EventLebaran); }
        public void Click() { Play(SfxId.Click); }
        public void Coins() { Play(SfxId.Coins); }
    }
}
