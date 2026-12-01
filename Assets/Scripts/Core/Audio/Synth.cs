using System;

namespace DariNol.Core.Audio
{
    // Sintesis audio ke buffer float[] biasa, tanpa Unity: efek suara dan musik dirender sekali lalu
    // diserahkan ke AudioClip. Semua suara dibuat dari rumus, tanpa berkas audio.

    public enum Wave { Sine, Triangle, Square }

    public enum FilterType { Lowpass, Highpass, Bandpass }

    public struct ToneOpts
    {
        public double Freq;
        public double To;      // frekuensi akhir (meluncur eksponensial); 0 = tetap
        public Wave Wave;
        public double Dur;
        public double Gain;
        public double Attack;  // 0 = default 4 ms
        public double Lp;      // low-pass untuk meredam suara yang terlalu tajam; 0 = tanpa filter
    }

    public struct NoiseOpts
    {
        public double Dur;
        public double Gain;
        public FilterType Type;
        public double Freq;
        public double Q;       // 0 = default
    }

    /// <summary>Filter biquad (resep RBJ Audio EQ Cookbook).</summary>
    public sealed class Biquad
    {
        double b0, b1, b2, a1, a2;
        double x1, x2, y1, y2;

        public static Biquad Create(FilterType type, double freq, double q, int sampleRate)
        {
            freq = Math.Min(freq, sampleRate * 0.45);
            double w0 = 2 * Math.PI * freq / sampleRate;
            double cos = Math.Cos(w0);
            double alpha = Math.Sin(w0) / (2 * q);
            double nb0, nb1, nb2;
            switch (type)
            {
                case FilterType.Highpass:
                    nb0 = (1 + cos) / 2; nb1 = -(1 + cos); nb2 = (1 + cos) / 2; break;
                case FilterType.Bandpass:
                    nb0 = alpha; nb1 = 0; nb2 = -alpha; break;
                default:
                    nb0 = (1 - cos) / 2; nb1 = 1 - cos; nb2 = (1 - cos) / 2; break;
            }
            double a0 = 1 + alpha;
            return new Biquad
            {
                b0 = nb0 / a0, b1 = nb1 / a0, b2 = nb2 / a0,
                a1 = -2 * cos / a0, a2 = (1 - alpha) / a0,
            };
        }

        public double Process(double x)
        {
            double y = b0 * x + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2;
            x2 = x1; x1 = x; y2 = y1; y1 = y;
            return y;
        }
    }

    public sealed class SynthBuffer
    {
        public readonly int SampleRate;
        public readonly float[] Data;
        readonly bool wrap;

        static float[] noise;

        /// <param name="wrap">Jika true, suara yang melewati ujung buffer disambung ke awal (untuk musik yang berulang mulus).</param>
        public SynthBuffer(int sampleRate, double seconds, bool wrap = false)
        {
            SampleRate = sampleRate;
            Data = new float[Math.Max(1, (int)Math.Round(seconds * sampleRate))];
            this.wrap = wrap;
        }

        void Add(int index, float v)
        {
            if (index >= Data.Length)
            {
                if (!wrap) return;
                index %= Data.Length;
            }
            Data[index] += v;
        }

        static float[] NoiseTable()
        {
            if (noise == null)
            {
                // derau deterministik supaya hasil render selalu sama
                var n = new float[22050];
                uint seed = 12345;
                for (int i = 0; i < n.Length; i++)
                {
                    seed = unchecked(seed * 1664525u + 1013904223u);
                    n[i] = (float)(seed / 4294967296.0 * 2 - 1);
                }
                noise = n;
            }
            return noise;
        }

        static double WaveAt(Wave w, double p)
        {
            switch (w)
            {
                case Wave.Triangle: return p < 0.25 ? 4 * p : p < 0.75 ? 2 - 4 * p : 4 * p - 4;
                case Wave.Square: return p < 0.5 ? 1 : -1;
                default: return Math.Sin(2 * Math.PI * p);
            }
        }

        public void Tone(double t, ToneOpts o)
        {
            int sr = SampleRate;
            int start = (int)Math.Round(t * sr);
            int n = (int)(o.Dur * sr);
            if (n <= 0) return;
            double attack = Math.Min(o.Attack > 0 ? o.Attack : 0.004, o.Dur / 2);
            Biquad lp = o.Lp > 0 ? Biquad.Create(FilterType.Lowpass, o.Lp, 0.707, sr) : null;
            const double floorGain = 0.0001;
            double phase = 0;
            for (int i = 0; i < n; i++)
            {
                double tt = i / (double)sr;
                double f = o.To > 0 ? o.Freq * Math.Pow(o.To / o.Freq, tt / o.Dur) : o.Freq;
                phase += f / sr;
                phase -= Math.Floor(phase);
                double s = WaveAt(o.Wave, phase);
                if (lp != null) s = lp.Process(s);
                double env;
                if (tt < attack) env = floorGain + (o.Gain - floorGain) * (tt / attack);
                else env = o.Gain * Math.Pow(floorGain / o.Gain, (tt - attack) / Math.Max(1e-6, o.Dur - attack));
                Add(start + i, (float)(s * env));
            }
        }

        public void Noise(double t, NoiseOpts o)
        {
            int sr = SampleRate;
            int start = (int)Math.Round(t * sr);
            int n = (int)(o.Dur * sr);
            if (n <= 0) return;
            var table = NoiseTable();
            var f = Biquad.Create(o.Type, o.Freq, o.Q > 0 ? o.Q : 0.707, sr);
            const double floorGain = 0.0001;
            for (int i = 0; i < n; i++)
            {
                double tt = i / (double)sr;
                double env = o.Gain * Math.Pow(floorGain / o.Gain, tt / o.Dur);
                double s = f.Process(table[i % table.Length]);
                Add(start + i, (float)(s * env));
            }
        }

        /// <summary>Lonceng/gong: nada dasar ditambah sebagian nada atas yang tidak harmonis dan cepat hilang.</summary>
        public void Bell(double t, double freq, double gain, double dur)
        {
            double[,] parts = { { 1, 1, 1 }, { 2.76, 0.4, 0.6 }, { 5.4, 0.2, 0.35 } };
            for (int i = 0; i < 3; i++)
            {
                if (freq * parts[i, 0] > 12000) continue;
                Tone(t, new ToneOpts { Freq = freq * parts[i, 0], Dur = dur * parts[i, 2], Gain = gain * parts[i, 1], Attack = 0.003 });
            }
        }

        public float Peak()
        {
            float p = 0;
            for (int i = 0; i < Data.Length; i++) { float a = Math.Abs(Data[i]); if (a > p) p = a; }
            return p;
        }
    }
}
