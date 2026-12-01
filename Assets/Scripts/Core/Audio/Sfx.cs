using System;

namespace DariNol.Core.Audio
{
    public enum SfxId
    {
        Tap, Serve, ServeTip, ServeAuto, Spawn, Leave, Buy, Error, Reward, Story, Stage,
        Rush, Buka, EventRamadan, EventLebaran, Click, Coins,
    }

    /// <summary>
    /// Efek suara. Tiap fungsi menjadwalkan suara ke SynthBuffer mulai waktu t dan mengembalikan
    /// perkiraan durasinya dalam detik. Parameter dipindahkan dari versi web (Web Audio) apa adanya.
    /// </summary>
    public static class Sfx
    {
        public const int SampleRate = 44100;

        public static double Hz(double midi) { return 440 * Math.Pow(2, (midi - 69) / 12); }

        static ToneOpts T(double freq, double dur, double gain, Wave w = Wave.Sine, double to = 0, double lp = 0, double attack = 0)
        {
            return new ToneOpts { Freq = freq, To = to, Wave = w, Dur = dur, Gain = gain, Lp = lp, Attack = attack };
        }

        static NoiseOpts N(double dur, double gain, FilterType type, double freq, double q = 0)
        {
            return new NoiseOpts { Dur = dur, Gain = gain, Type = type, Freq = freq, Q = q };
        }

        /// <summary>Bedug: pukulan drum rendah, khas penanda waktu berbuka.</summary>
        static void Beduk(SynthBuffer b, double t, double power)
        {
            b.Tone(t, T(150, 0.55, 0.55 * power, Wave.Sine, 52, 0, 0.004));
            b.Tone(t, T(320, 0.14, 0.18 * power, Wave.Triangle, 110));
            b.Noise(t, N(0.07, 0.22 * power, FilterType.Lowpass, 320));
        }

        /// <summary>Ketukan memasak: nadanya naik tiap ketukan supaya terasa "hampir jadi".</summary>
        public static double Tap(SynthBuffer b, double t, int i)
        {
            double f = 240 * Math.Pow(2, Math.Min(i, 5) * 2 / 12.0);
            b.Tone(t, T(f * 2, 0.08, 0.26, Wave.Triangle, f * 1.5, 2600));
            b.Noise(t, N(0.05, 0.14, FilterType.Highpass, 3000));
            return 0.12;
        }

        /// <summary>Pesanan selesai: bunyi koin. Tip membuat bunyinya lebih meriah.</summary>
        public static double Serve(SynthBuffer b, double t, bool tip, bool auto)
        {
            if (auto)
            {
                b.Tone(t, T(Hz(84), 0.2, 0.08, Wave.Triangle));
                return 0.25;
            }
            b.Tone(t, T(Hz(88), 0.12, 0.2, Wave.Triangle));
            b.Tone(t + 0.07, T(Hz(95), 0.35, 0.2, Wave.Triangle));
            if (tip)
            {
                b.Tone(t + 0.15, T(Hz(100), 0.5, 0.14));
                b.Noise(t + 0.15, N(0.25, 0.07, FilterType.Highpass, 6000));
                return 0.7;
            }
            return 0.45;
        }

        public static double Spawn(SynthBuffer b, double t) { b.Bell(t, Hz(96), 0.06, 0.45); return 0.5; }

        public static double Leave(SynthBuffer b, double t)
        {
            b.Tone(t, T(330, 0.3, 0.1, Wave.Sine, 200, 900));
            return 0.35;
        }

        public static double Buy(SynthBuffer b, double t)
        {
            double[] m = { 72, 76, 79 };
            for (int i = 0; i < m.Length; i++) b.Tone(t + i * 0.07, T(Hz(m[i]), 0.22, 0.2, Wave.Triangle));
            return 0.45;
        }

        public static double Error(SynthBuffer b, double t)
        {
            b.Tone(t, T(170, 0.12, 0.1, Wave.Square, 130, 700));
            b.Tone(t + 0.11, T(150, 0.14, 0.1, Wave.Square, 110, 700));
            return 0.3;
        }

        public static double Reward(SynthBuffer b, double t)
        {
            double[] m = { 76, 79, 83, 88 };
            for (int i = 0; i < m.Length; i++) b.Tone(t + i * 0.08, T(Hz(m[i]), 0.25, 0.18, Wave.Triangle));
            b.Bell(t + 0.3, Hz(95), 0.14, 0.8);
            return 1.1;
        }

        public static double Story(SynthBuffer b, double t)
        {
            b.Bell(t, Hz(84), 0.15, 1.0);
            b.Bell(t + 0.18, Hz(91), 0.13, 1.0);
            return 1.2;
        }

        public static double StageUp(SynthBuffer b, double t)
        {
            double[] m = { 72, 76, 79, 84 };
            for (int i = 0; i < m.Length; i++) b.Tone(t + i * 0.13, T(Hz(m[i]), 0.3, 0.2, Wave.Triangle));
            for (int i = 0; i < m.Length; i++) b.Tone(t + 0.6, T(Hz(m[i]), 1.2, 0.08, Wave.Triangle));
            b.Bell(t + 0.6, Hz(96), 0.12, 1.4);
            return 1.9;
        }

        /// <summary>Awal jam ngabuburit: pukulan bedug yang makin cepat.</summary>
        public static double Rush(SynthBuffer b, double t)
        {
            double[] d = { 0, 0.45, 0.85, 1.2, 1.5, 1.75 };
            for (int i = 0; i < d.Length; i++) Beduk(b, t + d[i], 0.8 + i * 0.04);
            return 2.4;
        }

        /// <summary>Selesai ngabuburit: gong lembut dan denting pendek. Sengaja bukan tiruan azan.</summary>
        public static double Buka(SynthBuffer b, double t)
        {
            b.Bell(t, 196, 0.28, 2.4);
            double[] m = { 79, 83, 86, 91 };
            for (int i = 0; i < m.Length; i++) b.Tone(t + 0.5 + i * 0.15, T(Hz(m[i]), 0.5, 0.12, Wave.Triangle));
            return 2.5;
        }

        public static double EventStart(SynthBuffer b, double t, Season season)
        {
            if (season == Season.Ramadan)
            {
                Beduk(b, t, 0.8);
                Beduk(b, t + 0.5, 0.9);
                b.Bell(t + 1.0, Hz(88), 0.14, 1.2);
                b.Bell(t + 1.15, Hz(95), 0.12, 1.2);
                return 2.3;
            }
            double[] run = { 72, 76, 79, 84, 88, 91 };
            for (int i = 0; i < run.Length; i++) b.Tone(t + i * 0.08, T(Hz(run[i]), 0.28, 0.18, Wave.Triangle));
            double[] chord = { 72, 79, 84, 88 };
            for (int i = 0; i < chord.Length; i++) b.Tone(t + 0.55, T(Hz(chord[i]), 1.1, 0.08, Wave.Triangle));
            b.Bell(t + 0.55, Hz(100), 0.1, 1.3);
            return 1.8;
        }

        public static double Click(SynthBuffer b, double t)
        {
            b.Tone(t, T(1000, 0.04, 0.1, Wave.Sine, 800));
            return 0.06;
        }

        /// <summary>Beberapa koin berurutan: hasil idle diambil.</summary>
        public static double Coins(SynthBuffer b, double t)
        {
            double[] d = { 0, 0.08, 0.16, 0.26 };
            for (int i = 0; i < d.Length; i++)
            {
                b.Tone(t + d[i], T(Hz(88 + i), 0.12, 0.16, Wave.Triangle));
                b.Tone(t + d[i] + 0.06, T(Hz(95 + i), 0.3, 0.16, Wave.Triangle));
            }
            return 0.8;
        }

        /// <summary>Merender satu efek menjadi data mono 44,1 kHz. `arg` dipakai efek Tap (indeks ketukan).</summary>
        public static float[] Render(SfxId id, int arg = 0)
        {
            var b = new SynthBuffer(SampleRate, 6.0);
            double d;
            const double t0 = 0.005;
            switch (id)
            {
                case SfxId.Tap: d = Tap(b, t0, arg); break;
                case SfxId.Serve: d = Serve(b, t0, false, false); break;
                case SfxId.ServeTip: d = Serve(b, t0, true, false); break;
                case SfxId.ServeAuto: d = Serve(b, t0, false, true); break;
                case SfxId.Spawn: d = Spawn(b, t0); break;
                case SfxId.Leave: d = Leave(b, t0); break;
                case SfxId.Buy: d = Buy(b, t0); break;
                case SfxId.Error: d = Error(b, t0); break;
                case SfxId.Reward: d = Reward(b, t0); break;
                case SfxId.Story: d = Story(b, t0); break;
                case SfxId.Stage: d = StageUp(b, t0); break;
                case SfxId.Rush: d = Rush(b, t0); break;
                case SfxId.Buka: d = Buka(b, t0); break;
                case SfxId.EventRamadan: d = EventStart(b, t0, Season.Ramadan); break;
                case SfxId.EventLebaran: d = EventStart(b, t0, Season.Lebaran); break;
                case SfxId.Click: d = Click(b, t0); break;
                default: d = Coins(b, t0); break;
            }
            int n = Math.Min(b.Data.Length, (int)((d + 0.25) * SampleRate));
            var outData = new float[n];
            Array.Copy(b.Data, outData, n);
            return outData;
        }
    }
}
