using System;
using System.Collections.Generic;

namespace Runebound.Game
{
    /// <summary>
    /// Sound synthesis, audio only: every effect and both music loops are built from sine/triangle waves and filtered noise
    /// with simple envelopes, once at start-up on a worker thread (System.Math only, no Unity API), then reused. Soft, round
    /// timbres (bells, bubbles, "boop"s) to match the pastel look; nothing square or harsh. Mono, 22 050 Hz: the output mixer
    /// resamples, and the sounds have nothing above ~8 kHz anyway.
    /// </summary>
    public sealed partial class RuneAudio
    {
        public const int Rate = 22050;
        public const int SfxCount = 13;
        const float Peak = 0.8f;
        public const int MenuBpm = 84, MatchBpm = 112, MusicBars = 8;

        enum Wave { Sine, Triangle }

        static readonly float[] Bell = { 1f, 0.28f, 0.1f };
        static readonly float[] Warm = { 1f, 0.18f };

        /// <summary>All clips in Sfx order, then the menu and match loops.</summary>
        public static float[][] BakeAll()
        {
            var all = new float[SfxCount + 2][];
            BakeEffects().CopyTo(all, 0);
            BakeMusic().CopyTo(all, SfxCount);
            return all;
        }

        /// <summary>Music loops (menu, match): the slow part, baked on its own thread so effects are ready first.</summary>
        public static float[][] BakeMusic() => new[] { MenuLoop(), MatchLoop() };

        /// <summary>Effect clips in Sfx order (a few tens of ms).</summary>
        public static float[][] BakeEffects()
        {
            var all = new float[SfxCount][];
            all[(int)Sfx.ShotFree] = ShotFree();
            all[(int)Sfx.ShotRune] = ShotRune();
            all[(int)Sfx.Hit] = HitSound(false);
            all[(int)Sfx.HitRune] = HitSound(true);
            all[(int)Sfx.Kill] = Kill(false);
            all[(int)Sfx.BossKill] = Kill(true);
            all[(int)Sfx.Gate] = Gate();
            all[(int)Sfx.Win] = Win();
            all[(int)Sfx.Lose] = Lose();
            all[(int)Sfx.CheerSmall] = Cheer(false);
            all[(int)Sfx.CheerBig] = Cheer(true);
            all[(int)Sfx.Summon] = Summon();
            all[(int)Sfx.Wave] = WaveChime();
            return all;
        }

        // ---------------------------------------------------------------- effects

        static float[] ShotFree()
        {
            var b = Buffer(0.18);
            Note(b, 0, 0.12, 900, 480, 0.12, Wave.Triangle, 0.5f, 0.004, 0.1, 0.2f, 0.05);
            Note(b, 0, 0.08, 1800, 960, 0.08, Wave.Sine, 0.12f, 0.004, 0.07, 0f, 0.02);
            return Finish(b);
        }

        static float[] ShotRune()
        {
            var b = Buffer(0.42);
            double[] notes = { 84, 88, 91 }; // C6 E6 G6
            for (var i = 0; i < notes.Length; i++)
                Note(b, i * 0.05, 0.08, Midi(notes[i]), Midi(notes[i]), 0, Wave.Sine, 0.3f, 0.003, 0.06, 0.35f, 0.22, Bell);
            Note(b, 0, 0.1, 700, 1100, 0.1, Wave.Triangle, 0.18f, 0.004, 0.09, 0.1f, 0.04);
            return Finish(b);
        }

        static float[] HitSound(bool rune)
        {
            var b = Buffer(0.12);
            Note(b, 0, 0.07, rune ? 460 : 320, rune ? 240 : 170, 0.07, Wave.Sine, 0.6f, 0.002, 0.06, 0.15f, 0.04);
            Noise(b, 0, 0.012, 0.25f, 0.001, 0.004, 2500, 300, rune ? 11 : 7);
            if (rune) Note(b, 0.005, 0.04, 2093, 2093, 0, Wave.Sine, 0.1f, 0.002, 0.04, 0f, 0.03);
            return Finish(b);
        }

        static float[] Kill(bool boss)
        {
            var b = Buffer(boss ? 0.8 : 0.4);
            var low = boss ? 0.62 : 1;
            Note(b, 0, 0.08, 500 * low, 800 * low, 0.08, Wave.Sine, 0.45f, 0.004, 0.07, 0.3f, 0.04);
            Note(b, 0.08, 0.1, 750 * low, 1200 * low, 0.1, Wave.Sine, 0.45f, 0.004, 0.09, 0.3f, 0.08);
            Noise(b, 0, boss ? 0.45 : 0.25, 0.22f, 0.01, boss ? 0.14 : 0.07, 1400, 150, boss ? 23 : 19);
            if (boss)
            {
                double[] sparkle = { 91, 96, 100 }; // G6 C7 E7
                for (var i = 0; i < sparkle.Length; i++)
                    Note(b, 0.2 + i * 0.08, 0.06, Midi(sparkle[i]), Midi(sparkle[i]), 0, Wave.Sine, 0.2f, 0.003, 0.05, 0.4f, 0.25, Bell);
            }
            return Finish(b);
        }

        static float[] Gate()
        {
            var b = Buffer(0.34);
            Note(b, 0, 0.2, 170, 85, 0.2, Wave.Triangle, 0.6f, 0.004, 0.18, 0.25f, 0.1);
            Noise(b, 0, 0.12, 0.3f, 0.003, 0.04, 600, 60, 31);
            return Finish(b);
        }

        static float[] Win()
        {
            var b = Buffer(1.7);
            double[] up = { 72, 76, 79, 84 }; // C5 E5 G5 C6
            for (var i = 0; i < up.Length; i++)
                Note(b, i * 0.13, 0.1, Midi(up[i]), Midi(up[i]), 0, Wave.Triangle, 0.32f, 0.004, 0.08, 0.4f, 0.2, Warm);
            foreach (var n in new double[] { 84, 88, 91 })
                Note(b, 0.52, 0.5, Midi(n), Midi(n), 0, Wave.Sine, 0.22f, 0.01, 0.3, 0.5f, 0.6, Bell, 0.004f);
            return Finish(b);
        }

        static float[] Lose()
        {
            var b = Buffer(1.7);
            double[] down = { 67, 65, 63, 60 }; // G4 F4 Eb4 C4
            for (var i = 0; i < down.Length; i++)
            {
                var last = i == down.Length - 1;
                Note(b, i * 0.22, last ? 0.5 : 0.18, Midi(down[i]), Midi(down[i]) * (last ? 0.985 : 1), last ? 0.5 : 0, Wave.Triangle,
                    0.35f, 0.01, 0.12, 0.55f, last ? 0.4 : 0.12, Warm, last ? 0.012f : 0f);
            }
            return Finish(b);
        }

        /// <summary>A small crowd: band-passed murmur that swells, many high "woo"s gliding up, and claps for the big one.</summary>
        static float[] Cheer(bool big)
        {
            var length = big ? 2.2 : 0.9;
            var b = Buffer(length);
            var rng = new Random(big ? 401 : 307);
            Noise(b, 0, length * 0.55, 0.22f, length * 0.18, length * 0.2, 2400, 420, big ? 43 : 41);
            var voices = big ? 10 : 5;
            for (var i = 0; i < voices; i++)
            {
                var at = rng.NextDouble() * (big ? 0.5 : 0.2);
                var f = 380 + rng.NextDouble() * 360;
                var len = 0.22 + rng.NextDouble() * (big ? 0.55 : 0.25);
                Note(b, at, len, f, f * (1.3 + rng.NextDouble() * 0.25), len * 0.7, Wave.Triangle, 0.09f, 0.05, 0.1, 0.8f, 0.18, Warm, 0.025f);
            }
            if (big)
                for (var i = 0; i < 16; i++)
                    Noise(b, 0.15 + rng.NextDouble() * 1.4, 0.02, 0.18f, 0.001, 0.012, 3200, 900, 500 + i);
            return Finish(b);
        }

        static float[] Summon()
        {
            var b = Buffer(0.28);
            Note(b, 0, 0.16, 220, 330, 0.16, Wave.Triangle, 0.45f, 0.01, 0.12, 0.4f, 0.08, Warm, 0.03f);
            Note(b, 0.06, 0.08, 660, 660, 0, Wave.Sine, 0.12f, 0.005, 0.06, 0.2f, 0.08);
            return Finish(b);
        }

        static float[] WaveChime()
        {
            var b = Buffer(0.7);
            Note(b, 0, 0.12, Midi(81), Midi(81), 0, Wave.Sine, 0.3f, 0.004, 0.1, 0.4f, 0.3, Bell);   // A5
            Note(b, 0.14, 0.12, Midi(88), Midi(88), 0, Wave.Sine, 0.3f, 0.004, 0.1, 0.4f, 0.4, Bell); // E6
            return Finish(b);
        }

        // ---------------------------------------------------------------- music

        // Chords as MIDI roots with a major (true) or minor (false) triad.
        static readonly (int root, bool major)[] MenuChords = { (60, true), (57, false), (53, true), (55, true), (60, true), (57, false), (50, false), (55, true) };
        static readonly (int root, bool major)[] MatchChords = { (57, false), (53, true), (60, true), (55, true), (57, false), (53, true), (55, true), (55, true) };
        static readonly int[] Pentatonic = { 67, 69, 72, 74, 76, 79, 81, 84 }; // G4 .. C6, C major pentatonic

        public static int LoopSamples(int bpm) => (int)Math.Round(MusicBars * 4 * 60.0 * Rate / bpm);

        /// <summary>Calm loop: slow pad, bass on 1 and 3, a gentle bell melody.</summary>
        static float[] MenuLoop()
        {
            var b = new float[LoopSamples(MenuBpm)];
            var beat = 60.0 / MenuBpm;
            var rng = new Random(84);
            var index = 3;
            for (var bar = 0; bar < MusicBars; bar++)
            {
                var (root, major) = MenuChords[bar];
                var at = bar * 4 * beat;
                foreach (var n in Triad(root, major))
                    Note(b, at, 4 * beat, Midi(n), Midi(n), 0, Wave.Sine, 0.07f, 0.4, 0.4, 0.8f, 0.6, Warm, 0, true);
                for (var k = 0; k < 2; k++)
                    Note(b, at + k * 2 * beat, beat, Midi(root - 24), Midi(root - 24), 0, Wave.Sine, 0.28f, 0.01, 0.3, 0.5f, 0.25, Warm, 0, true);
                for (var k = 0; k < 4; k++)
                {
                    if (rng.NextDouble() < 0.25 && k != 0) continue; // a rest now and then
                    var eighths = rng.NextDouble() < 0.3;
                    for (var e = 0; e < (eighths ? 2 : 1); e++)
                    {
                        index = Step(index, rng, k == 0 && e == 0 ? Triad(root, major) : null);
                        var len = eighths ? beat * 0.45 : beat * 0.85;
                        Note(b, at + (k + e * 0.5) * beat, len, Midi(Pentatonic[index]), Midi(Pentatonic[index]), 0, Wave.Triangle, 0.13f, 0.01, 0.25, 0.35f, 0.2, Bell, 0, true);
                    }
                }
            }
            return Finish(b, true);
        }

        /// <summary>Livelier loop: soft kick, bouncing bass, offbeat ticks and a busier melody.</summary>
        static float[] MatchLoop()
        {
            var b = new float[LoopSamples(MatchBpm)];
            var beat = 60.0 / MatchBpm;
            var rng = new Random(112);
            var index = 2;
            for (var bar = 0; bar < MusicBars; bar++)
            {
                var (root, major) = MatchChords[bar];
                var at = bar * 4 * beat;
                foreach (var n in Triad(root, major))
                    Note(b, at, 4 * beat, Midi(n), Midi(n), 0, Wave.Sine, 0.045f, 0.2, 0.4, 0.7f, 0.4, Warm, 0, true);
                for (var k = 0; k < 8; k++)
                {
                    var bass = root - 24 + (k % 2 == 1 ? 12 : 0);
                    Note(b, at + k * beat * 0.5, beat * 0.35, Midi(bass), Midi(bass), 0, Wave.Triangle, 0.2f, 0.005, 0.15, 0.3f, 0.08, null, 0, true);
                    if (k % 2 == 1) Noise(b, at + k * beat * 0.5, 0.025, 0.06f, 0.001, 0.012, 6000, 2500, bar * 8 + k, true);
                }
                for (var k = 0; k < 4; k += 2)
                    Note(b, at + k * beat, 0.12, 120, 50, 0.12, Wave.Sine, 0.35f, 0.002, 0.12, 0f, 0.03, null, 0, true);
                for (var k = 0; k < 8; k++)
                {
                    if (rng.NextDouble() < 0.3 && k != 0) continue;
                    index = Step(index, rng, k == 0 ? Triad(root, major) : null);
                    Note(b, at + k * beat * 0.5, beat * 0.4, Midi(Pentatonic[index]), Midi(Pentatonic[index]), 0, Wave.Triangle, 0.12f, 0.005, 0.15, 0.35f, 0.12, Bell, 0, true);
                }
            }
            return Finish(b, true);
        }

        static int[] Triad(int root, bool major) => new[] { root, root + (major ? 4 : 3), root + 7 };

        /// <summary>Melody walks by small steps on the pentatonic scale; on the downbeat it lands on a chord tone.</summary>
        static int Step(int index, Random rng, int[] chord)
        {
            var next = Math.Max(0, Math.Min(Pentatonic.Length - 1, index + rng.Next(-2, 3)));
            if (chord == null) return next;
            var best = next;
            var bestDistance = int.MaxValue;
            for (var i = 0; i < Pentatonic.Length; i++)
            {
                var inChord = false;
                foreach (var n in chord) if (n % 12 == Pentatonic[i] % 12) inChord = true;
                if (!inChord) continue;
                var d = Math.Abs(i - next);
                if (d < bestDistance) { bestDistance = d; best = i; }
            }
            return best;
        }

        // ---------------------------------------------------------------- building blocks

        static double Midi(double note) => 440.0 * Math.Pow(2, (note - 69) / 12.0);

        static float[] Buffer(double seconds) => new float[(int)Math.Ceiling(seconds * Rate)];

        /// <summary>
        /// Adds a note: pitch glides exponentially f0 → f1 over glide seconds, envelope is attack, decay to sustain, hold
        /// until length, then a release to zero. partials weight the harmonics (null = pure wave). vibrato is a depth
        /// (fraction of pitch) at 6 Hz. wrap writes past the end back to the start, for seamless loops.
        /// </summary>
        static void Note(float[] b, double start, double length, double f0, double f1, double glide, Wave wave, float amp,
            double attack, double decay, float sustain, double release, float[] partials = null, float vibrato = 0, bool wrap = false)
        {
            var first = (int)Math.Round(start * Rate);
            var count = (int)Math.Ceiling((length + release) * Rate);
            var phase = 0.0; // in cycles, wrapped to 0..1
            var f = f0;
            var glideSamples = glide * Rate;
            var glideStep = glide > 0 ? Math.Pow(f1 / f0, 1 / glideSamples) : 1;
            var endLevel = Envelope(length, attack, decay, sustain);
            for (var i = 0; i < count; i++)
            {
                var t = (double)i / Rate;
                var index = first + i;
                if (wrap) index %= b.Length;
                else if (index >= b.Length) break;
                double env;
                if (t < length) env = Envelope(t, attack, decay, sustain);
                else { var r = 1 - (t - length) / release; env = endLevel * r * r; }
                if (i > 0 && i < glideSamples) f *= glideStep;
                var step = vibrato > 0 ? f * (1 + vibrato * Sine(6 * t)) : f;
                phase += step / Rate;
                phase -= Math.Floor(phase);
                double s;
                if (partials == null) s = Sample(wave, phase);
                else
                {
                    s = 0;
                    for (var k = 0; k < partials.Length; k++) s += partials[k] * Sample(wave, phase * (k + 1));
                }
                b[index] += (float)(s * env * amp);
            }
        }

        static double Envelope(double t, double attack, double decay, float sustain)
        {
            if (t < attack) return t / attack;
            if (t < attack + decay) return 1 - (1 - sustain) * (t - attack) / decay;
            return sustain;
        }

        /// <summary>One wave cycle at phase (in cycles). Harmonics pass phase * k, so wrap again here.</summary>
        static double Sample(Wave wave, double phase)
        {
            var x = phase - Math.Floor(phase);
            if (wave == Wave.Sine) return Sine(x);
            return 1 - 4 * Math.Abs(x - 0.5); // triangle, softer than square or saw
        }

        const int TableSize = 4096;
        static readonly float[] SineTable = BuildSineTable();

        static float[] BuildSineTable()
        {
            var table = new float[TableSize + 1];
            for (var i = 0; i <= TableSize; i++) table[i] = (float)Math.Sin(2 * Math.PI * i / TableSize);
            return table;
        }

        /// <summary>sin(2π·cycles) from a table with linear interpolation: several times faster than Math.Sin, error under 1e-6.</summary>
        static double Sine(double cycles)
        {
            var x = (cycles - Math.Floor(cycles)) * TableSize;
            var i = (int)x;
            var k = x - i;
            return SineTable[i] + (SineTable[i + 1] - SineTable[i]) * k;
        }

        /// <summary>Band-passed noise (two one-pole low-passes subtracted), linear attack then exponential decay with time constant tau.</summary>
        static void Noise(float[] b, double start, double length, float amp, double attack, double tau, double lowPassHz, double highPassHz, int seed, bool wrap = false)
        {
            var rng = new Random(seed);
            var first = (int)Math.Round(start * Rate);
            var tail = length + tau * 4;
            var count = (int)Math.Ceiling(tail * Rate);
            var aLow = 1 - Math.Exp(-2 * Math.PI * lowPassHz / Rate);
            var aHigh = 1 - Math.Exp(-2 * Math.PI * highPassHz / Rate);
            double low = 0, high = 0;
            for (var i = 0; i < count; i++)
            {
                var t = (double)i / Rate;
                var index = first + i;
                if (wrap) index %= b.Length;
                else if (index >= b.Length) break;
                var white = rng.NextDouble() * 2 - 1;
                low += aLow * (white - low);
                high += aHigh * (low - high);
                var env = t < attack ? t / attack : Math.Exp(-(t - attack) / tau);
                if (t > tail - 0.01) env *= Math.Max(0, (tail - t) / 0.01);
                b[index] += (float)((low - high) * 2.5 * env * amp);
            }
        }

        /// <summary>Normalizes to the shared peak; one-shot sounds also get 5 ms fades so they never start or stop with a click.</summary>
        static float[] Finish(float[] b, bool loop = false)
        {
            var peak = 0f;
            foreach (var v in b) peak = Math.Max(peak, Math.Abs(v));
            if (peak > 0)
                for (var i = 0; i < b.Length; i++) b[i] *= Peak / peak;
            if (!loop)
            {
                var fade = Math.Min(b.Length / 2, (int)(0.005 * Rate));
                for (var i = 0; i < fade; i++)
                {
                    var k = (float)i / fade;
                    b[i] *= k;
                    b[b.Length - 1 - i] *= k;
                }
            }
            return b;
        }

        // ---------------------------------------------------------------- self-check (EditMode tests call it by reflection)

        /// <summary>Null when every baked clip is sane: finite, audible, under the peak, clean ends, seamless loops, small memory.</summary>
        public static string CheckSounds()
        {
            var all = BakeAll();
            var errors = new List<string>();
            long samples = 0;
            for (var c = 0; c < all.Length; c++)
            {
                var b = all[c];
                var name = c < SfxCount ? ((Sfx)c).ToString() : c == SfxCount ? "MenuLoop" : "MatchLoop";
                if (b == null || b.Length == 0) { errors.Add(name + " is empty"); continue; }
                samples += b.Length;
                var peak = 0f;
                var maxStep = 0f;
                for (var i = 0; i < b.Length; i++)
                {
                    if (float.IsNaN(b[i]) || float.IsInfinity(b[i])) { errors.Add(name + " has NaN/Inf"); break; }
                    peak = Math.Max(peak, Math.Abs(b[i]));
                    if (i > 0) maxStep = Math.Max(maxStep, Math.Abs(b[i] - b[i - 1]));
                }
                if (peak > 0.9f || peak < 0.2f) errors.Add($"{name} peak {peak:F2} outside 0.2..0.9");
                if (c < SfxCount)
                {
                    if (Math.Abs(b[0]) > 0.02f || Math.Abs(b[b.Length - 1]) > 0.02f) errors.Add(name + " starts or ends with a click");
                    if (b.Length > 2.5 * Rate) errors.Add(name + " longer than 2.5 s");
                }
                else
                {
                    var bpm = c == SfxCount ? MenuBpm : MatchBpm;
                    if (b.Length != LoopSamples(bpm)) errors.Add(name + " is not a whole number of bars");
                    if (Math.Abs(b[0] - b[b.Length - 1]) > maxStep * 1.01f) errors.Add(name + " clicks at the loop seam");
                }
            }
            if (samples * 4 > 6L * 1024 * 1024) errors.Add($"clips use {samples * 4 / 1048576.0:F1} MB as float, over 6 MB");
            return errors.Count == 0 ? null : string.Join("; ", errors);
        }
    }
}
