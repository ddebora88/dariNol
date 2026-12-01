using System;
using System.Collections;
using UnityEngine;

namespace DariNol.App.UI
{
    /// <summary>Animasi sederhana berbasis coroutine. Runner diisi sekali oleh GameApp.</summary>
    public static class Anim
    {
        public static MonoBehaviour Runner;

        public static Coroutine Run(IEnumerator e)
        {
            return Runner != null ? Runner.StartCoroutine(e) : null;
        }

        public static float EaseOutCubic(float t) { t = 1f - t; return 1f - t * t * t; }
        public static float EaseInCubic(float t) { return t * t * t; }
        public static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            float u = t - 1f;
            return 1f + c3 * u * u * u + c1 * u * u;
        }
        public static float EaseInOut(float t) { return t < 0.5f ? 2f * t * t : 1f - Mathf.Pow(-2f * t + 2f, 2f) / 2f; }

        /// <summary>Memanggil step(0..1) tiap frame selama dur detik (waktu nyata, tidak terpengaruh timeScale).</summary>
        public static IEnumerator Tween(float dur, Action<float> step)
        {
            float t = 0f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                step(Mathf.Clamp01(t / dur));
                yield return null;
            }
            step(1f);
        }

        /// <summary>Muncul dengan membesar dari kecil, sedikit melampaui lalu mengendap.</summary>
        public static void PopIn(RectTransform rt, float dur = 0.32f, float from = 0.5f)
        {
            if (rt == null) return;
            rt.localScale = Vector3.one * from;
            Run(Tween(dur, p =>
            {
                if (rt == null) return;
                float k = Mathf.LerpUnclamped(from, 1f, EaseOutBack(p));
                rt.localScale = new Vector3(k, k, 1f);
            }));
        }

        /// <summary>Denyut singkat (mis. saat diketuk).</summary>
        public static void Punch(RectTransform rt, float amount = 0.1f, float dur = 0.18f)
        {
            if (rt == null) return;
            Run(Tween(dur, p =>
            {
                if (rt == null) return;
                float k = 1f - amount * Mathf.Sin(p * Mathf.PI);
                rt.localScale = new Vector3(k, k, 1f);
            }));
        }

        /// <summary>Loncat kecil ke atas lalu turun (mis. pelanggan senang).</summary>
        public static void Hop(RectTransform rt, float height = 36f, float dur = 0.35f)
        {
            if (rt == null) return;
            Vector2 start = rt.anchoredPosition;
            Run(Tween(dur, p =>
            {
                if (rt == null) return;
                float y = Mathf.Sin(p * Mathf.PI) * height;
                // sedikit memanjang saat naik dan memipih saat mendarat
                float sy = 1f + 0.12f * Mathf.Sin(p * Mathf.PI) - (p > 0.85f ? 0.1f * (p - 0.85f) / 0.15f : 0f);
                rt.anchoredPosition = start + new Vector2(0f, y);
                rt.localScale = new Vector3(1f / Mathf.Max(0.5f, sy), sy, 1f);
            }));
        }

        public static void FadeOut(CanvasGroup g, float dur, Action done = null)
        {
            Run(Tween(dur, p =>
            {
                if (g == null) return;
                g.alpha = 1f - p;
                if (p >= 1f && done != null) done();
            }));
        }
    }
}
