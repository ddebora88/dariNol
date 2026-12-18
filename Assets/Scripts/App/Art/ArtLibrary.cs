using System.Collections.Generic;
using DariNol.Core;
using UnityEngine;

namespace DariNol.App.Art
{
    /// <summary>
    /// Pintu satu-satunya ke seluruh gambar game. Semua gambar dibuat dari kode saat pertama kali diminta,
    /// lalu disimpan, jadi tidak ada berkas gambar yang perlu diimpor.
    /// </summary>
    public sealed class ArtLibrary
    {
        readonly Dictionary<string, Sprite> food = new Dictionary<string, Sprite>();
        readonly Dictionary<string, Sprite> chars = new Dictionary<string, Sprite>();
        readonly Dictionary<string, Sprite> scenes = new Dictionary<string, Sprite>();
        string previewKey;
        Sprite preview;

        public Sprite Food(string menuId)
        {
            Sprite s;
            if (!food.TryGetValue(menuId, out s)) { s = Foods.Draw(menuId); food[menuId] = s; }
            return s;
        }

        /// <summary>Karakter bernama (charId) atau pelanggan biasa (seed).</summary>
        public Sprite Person(string charId, int seed)
        {
            string key = charId ?? "g" + (seed % 40); // 40 variasi pelanggan biasa cukup, dan membatasi memori
            Sprite s;
            if (!chars.TryGetValue(key, out s))
            {
                s = Characters.Draw(charId != null ? Characters.Named(charId) : Characters.Generic(seed % 40));
                chars[key] = s;
            }
            return s;
        }

        public Sprite Scene(int stage, string decorId, Season season)
        {
            string key = stage + "|" + decorId + "|" + season;
            Sprite s;
            if (!scenes.TryGetValue(key, out s))
            {
                // buang adegan lama supaya memori tidak menumpuk saat tema atau tahap berganti
                foreach (var old in scenes.Values) if (old != null) Object.Destroy(old.texture);
                scenes.Clear();
                if (key == previewKey && preview != null) { s = preview; preview = null; previewKey = null; } // pratinjau upgrade dipakai ulang
                else s = Scenery.Draw(stage, Scenery.Palette(decorId, season), season);
                scenes[key] = s;
            }
            return s;
        }

        /// <summary>
        /// Gambar toko untuk pratinjau upgrade, disimpan terpisah supaya pemandangan yang sedang tampil tidak dibuang.
        /// Kalau toko jadi di-upgrade, gambar ini dipakai langsung oleh Scene.
        /// </summary>
        public Sprite ScenePreview(int stage, string decorId, Season season)
        {
            string key = stage + "|" + decorId + "|" + season;
            if (key == previewKey && preview != null) return preview;
            if (preview != null) Object.Destroy(preview.texture);
            previewKey = key;
            preview = Scenery.Draw(stage, Scenery.Palette(decorId, season), season);
            return preview;
        }
    }
}
