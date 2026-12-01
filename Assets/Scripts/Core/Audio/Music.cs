using System;
using System.Collections.Generic;

namespace DariNol.Core.Audio
{
    /// <summary>
    /// Musik latar prosedural: melodi pentatonik yang berjalan acak tapi selalu enak didengar, dengan bas,
    /// ketukan lembut, dan "tick" mirip kentongan. Tiap tema punya tempo dan tangga nada sendiri.
    /// Pembangkit nada (Sequencer) murni dan deterministik, sehingga bisa dites tanpa audio.
    /// </summary>
    public enum MusicTheme { Default, Ramadan, Lebaran }

    public enum Voice { Lead, Bass, Thump, Tick, Sparkle }

    public struct NoteEv
    {
        public double Beat;   // posisi dalam birama, 0 sampai < 4
        public double Dur;    // dalam ketukan
        public int Midi;
        public double Vel;    // 0–1
        public Voice Voice;
    }

    public sealed class ThemeDef
    {
        public double Bpm;
        public int Root;          // nada dasar (MIDI)
        public int[] Scale;       // semitone dari nada dasar
        public double Density;    // peluang sebuah ketukan 1/8 berbunyi (0–1)
        public bool Percussion;
        public bool Sparkle;      // lonceng tambahan di awal birama
        public double Lpf;        // kecerahan suara melodi
    }

    public sealed class Sequencer
    {
        public const int LeadMin = 55;
        public const int LeadMax = 88;

        public static ThemeDef Def(MusicTheme t)
        {
            switch (t)
            {
                case MusicTheme.Ramadan:
                    // Pentatonik minor: lebih teduh, lebih pelan, tanpa perkusi
                    return new ThemeDef { Bpm = 68, Root = 57, Scale = new[] { 0, 3, 5, 7, 10 }, Density = 0.42, Percussion = false, Sparkle = true, Lpf = 2000 };
                case MusicTheme.Lebaran:
                    // Pentatonik mayor yang lebih tinggi dan cepat: meriah
                    return new ThemeDef { Bpm = 104, Root = 62, Scale = new[] { 0, 2, 4, 7, 9 }, Density = 0.68, Percussion = true, Sparkle = true, Lpf = 3600 };
                default:
                    // Pentatonik mayor: santai dan hangat
                    return new ThemeDef { Bpm = 84, Root = 60, Scale = new[] { 0, 2, 4, 7, 9 }, Density = 0.55, Percussion = true, Sparkle = false, Lpf = 2600 };
            }
        }

        /// <summary>Pola 8 slot (nada 1/8) tiap birama; 1 = boleh berbunyi.</summary>
        static readonly int[][] Rhythms =
        {
            new[] { 1, 0, 1, 1, 0, 1, 0, 1 },
            new[] { 1, 0, 0, 1, 1, 0, 1, 0 },
            new[] { 1, 1, 0, 1, 0, 0, 1, 1 },
            new[] { 1, 0, 1, 0, 1, 0, 1, 0 },
        };

        public readonly MusicTheme Theme;
        public readonly ThemeDef Settings;
        readonly Func<double> rng;
        int pos;        // posisi pada tangga nada (indeks menerus: oktaf * panjang skala + derajat)
        int barNo;

        public Sequencer(MusicTheme theme, Func<double> rng)
        {
            Theme = theme;
            Settings = Def(theme);
            this.rng = rng;
            pos = Settings.Scale.Length; // mulai di oktaf di atas nada dasar
        }

        int MidiAt(int p)
        {
            int n = Settings.Scale.Length;
            int oct = (int)Math.Floor(p / (double)n);
            int deg = ((p % n) + n) % n;
            return Settings.Root + oct * 12 + Settings.Scale[deg];
        }

        int ClampPos(int p)
        {
            int n = Settings.Scale.Length;
            while (MidiAt(p) > LeadMax) p -= n;
            while (MidiAt(p) < LeadMin) p += n;
            return p;
        }

        /// <summary>Menghasilkan satu birama (4 ketukan).</summary>
        public List<NoteEv> Bar()
        {
            var d = Settings;
            var ev = new List<NoteEv>();
            int n = d.Scale.Length;
            bool phraseEnd = barNo % 4 == 3; // birama keempat menutup frasa
            int[] rhythm = Rhythms[(int)Math.Floor(rng() * Rhythms.Length)];

            // Bas: dasar di ketukan 1, kuint (atau dasar lagi) di ketukan 3
            ev.Add(new NoteEv { Beat = 0, Dur = 1.8, Midi = d.Root - 12, Vel = 0.9, Voice = Voice.Bass });
            ev.Add(new NoteEv { Beat = 2, Dur = 1.6, Midi = d.Root - 12 + (rng() < 0.6 ? 7 : 0), Vel = 0.7, Voice = Voice.Bass });

            // Perkusi lembut
            if (d.Percussion)
            {
                ev.Add(new NoteEv { Beat = 0, Dur = 0.25, Vel = 0.9, Voice = Voice.Thump });
                ev.Add(new NoteEv { Beat = 2, Dur = 0.25, Vel = 0.6, Voice = Voice.Thump });
                ev.Add(new NoteEv { Beat = 1, Dur = 0.1, Vel = 0.5, Voice = Voice.Tick });
                ev.Add(new NoteEv { Beat = 3, Dur = 0.1, Vel = 0.5, Voice = Voice.Tick });
            }
            if (d.Sparkle)
                ev.Add(new NoteEv { Beat = 0, Dur = 2, Midi = d.Root + 24 + d.Scale[(int)Math.Floor(rng() * n)], Vel = 0.5, Voice = Voice.Sparkle });

            // Melodi: jalan acak pada tangga nada, langkah kecil supaya terdengar bernyanyi
            int[] steps = { -2, -1, -1, 0, 1, 1, 2 };
            int lastSlot = -1;
            for (int slot = 0; slot < 8; slot++)
            {
                bool isLast = slot == 7;
                bool play = rhythm[slot] == 1 && (slot == 0 || rng() < d.Density + 0.25);
                if (!play && !(phraseEnd && isLast)) continue;
                if (phraseEnd && isLast)
                {
                    // akhir frasa: kembali ke nada dasar atau kuint
                    int target = rng() < 0.6 ? 0 : 3;
                    int basePos = (int)Math.Floor(pos / (double)n) * n;
                    pos = ClampPos(basePos + target);
                }
                else
                {
                    pos = ClampPos(pos + steps[(int)Math.Floor(rng() * steps.Length)]);
                }
                ev.Add(new NoteEv
                {
                    Beat = slot / 2.0, Dur = isLast ? 1.2 : 0.9, Midi = MidiAt(pos),
                    Vel = slot % 2 == 0 ? 0.85 : 0.6, Voice = Voice.Lead,
                });
                lastSlot = slot;
            }
            if (lastSlot < 0)
            {
                // jaring pengaman: setiap birama minimal ada satu nada melodi
                ev.Add(new NoteEv { Beat = 0, Dur = 1.5, Midi = MidiAt(pos), Vel = 0.8, Voice = Voice.Lead });
            }
            barNo++;
            return ev;
        }
    }

    public static class MusicRenderer
    {
        public const int SampleRate = 32000;
        public const int LoopBars = 8;

        static void PlayNote(SynthBuffer b, double t, double spb, NoteEv ev, ThemeDef def)
        {
            double dur = ev.Dur * spb;
            switch (ev.Voice)
            {
                case Voice.Lead:
                {
                    double f = Sfx.Hz(ev.Midi);
                    // petik senar: segitiga + oktaf atas tipis, redam cepat (mirip gitar keroncong/gamelan lembut)
                    b.Tone(t, new ToneOpts { Freq = f, Wave = Wave.Triangle, Dur = Math.Min(1.4, dur * 1.2), Gain = 0.2 * ev.Vel, Attack = 0.006, Lp = def.Lpf });
                    b.Tone(t, new ToneOpts { Freq = f * 2, Wave = Wave.Sine, Dur = Math.Min(0.5, dur * 0.5), Gain = 0.05 * ev.Vel, Attack = 0.003 });
                    break;
                }
                case Voice.Bass:
                    b.Tone(t, new ToneOpts { Freq = Sfx.Hz(ev.Midi), Wave = Wave.Sine, Dur = dur, Gain = 0.3 * ev.Vel, Attack = 0.02 });
                    break;
                case Voice.Thump:
                    b.Tone(t, new ToneOpts { Freq = 130, To = 48, Dur = 0.16, Gain = 0.32 * ev.Vel, Attack = 0.003 });
                    break;
                case Voice.Tick:
                    b.Noise(t, new NoiseOpts { Dur = 0.03, Gain = 0.07 * ev.Vel, Type = FilterType.Bandpass, Freq = 2600, Q = 3 });
                    break;
                case Voice.Sparkle:
                    b.Tone(t, new ToneOpts { Freq = Sfx.Hz(ev.Midi), Wave = Wave.Sine, Dur = 1.6, Gain = 0.05 * ev.Vel, Attack = 0.004 });
                    b.Tone(t, new ToneOpts { Freq = Sfx.Hz(ev.Midi) * 2.76, Wave = Wave.Sine, Dur = 0.8, Gain = 0.02 * ev.Vel, Attack = 0.004 });
                    break;
            }
        }

        public static double LoopSeconds(MusicTheme theme, int bars = LoopBars)
        {
            return bars * 4 * 60.0 / Sequencer.Def(theme).Bpm;
        }

        /// <summary>
        /// Merender satu putaran musik yang bisa diulang tanpa putus: nada yang melewati ujung putaran
        /// disambung ke awalnya.
        /// </summary>
        public static float[] RenderLoop(MusicTheme theme, int seed, int bars = LoopBars)
        {
            var rnd = new Random(seed);
            var seq = new Sequencer(theme, rnd.NextDouble);
            double spb = 60.0 / seq.Settings.Bpm;
            var b = new SynthBuffer(SampleRate, LoopSeconds(theme, bars), true);
            for (int bar = 0; bar < bars; bar++)
            {
                double t0 = bar * 4 * spb;
                foreach (var ev in seq.Bar()) PlayNote(b, t0 + ev.Beat * spb, spb, ev, seq.Settings);
            }
            return b.Data;
        }
    }
}
