using System;

namespace HardWinterCamp.Simulation
{
    /// <summary>Player audio preferences stored in PlayerPrefs, separate from run saves.</summary>
    public sealed class AudioSettingsState
    {
        public float MasterVolume = 0.75f;
        public float MusicVolume = 0.55f;
        public float SfxVolume = 0.75f;
        public bool Muted = false;

        public void Clamp()
        {
            MasterVolume = Clamp01(MasterVolume);
            MusicVolume = Clamp01(MusicVolume);
            SfxVolume = Clamp01(SfxVolume);
        }

        public float EffectiveMusicGain()
        {
            if (Muted) return 0f;
            return Clamp01(MasterVolume) * Clamp01(MusicVolume);
        }

        public float EffectiveSfxGain()
        {
            if (Muted) return 0f;
            return Clamp01(MasterVolume) * Clamp01(SfxVolume);
        }

        public AudioSettingsState Clone()
        {
            return new AudioSettingsState
            {
                MasterVolume = MasterVolume,
                MusicVolume = MusicVolume,
                SfxVolume = SfxVolume,
                Muted = Muted
            };
        }

        static float Clamp01(float v)
        {
            if (float.IsNaN(v) || v < 0f) return 0f;
            if (v > 1f) return 1f;
            return v;
        }
    }

    public struct AmbientMixTarget
    {
        public float WindGain;
        public float WindPitch;
        public float FireGain;
        public float MusicGain;
    }

    /// <summary>Pure ambience mix rules driven by camp state, weather, and screen.</summary>
    public static class CampAudioModel
    {
        public static AmbientMixTarget ComputeMix(GameState state, bool onMenu, bool inColdOpen)
        {
            var mix = new AmbientMixTarget();
            if (inColdOpen)
            {
                mix.WindGain = 0.46f;
                mix.WindPitch = 1.06f;
                mix.FireGain = 0f;
                mix.MusicGain = 0.42f;
                return mix;
            }

            if (onMenu || state == null)
            {
                mix.WindGain = 0.22f;
                mix.WindPitch = 0.92f;
                mix.FireGain = 0.20f;
                mix.MusicGain = 0.38f;
                return mix;
            }

            bool storm = state.TodayStorm ||
                         (state.Phase == DayPhase.AwaitingEvent && state.PendingEvent == EventKind.Storm);
            int act = state.Act < 1 ? 1 : state.Act;
            float coldFactor = state.Warmth < 45 ? (45f - state.Warmth) / 45f : 0f;

            float wind = 0.16f + (act - 1) * 0.07f + coldFactor * 0.16f + (storm ? 0.36f : 0f);
            mix.WindGain = Clamp(wind, 0.12f, 0.85f);
            mix.WindPitch = Clamp(0.88f + (act - 1) * 0.04f + coldFactor * 0.08f + (storm ? 0.16f : 0f), 0.85f, 1.22f);

            if (state.Warmth <= 0)
            {
                mix.FireGain = 0f;
            }
            else
            {
                float wNorm = Clamp(state.Warmth / 100f, 0f, 1f);
                mix.FireGain = 0.08f + 0.50f * wNorm;
            }

            bool reflective = state.PendingJournal || state.PendingChapter > 0 ||
                              state.Phase == DayPhase.Won || state.Phase == DayPhase.Lost;
            mix.MusicGain = reflective ? 0.36f : (storm ? 0.20f : 0.28f);
            return mix;
        }

        static float Clamp(float v, float lo, float hi)
        {
            return v < lo ? lo : (v > hi ? hi : v);
        }
    }

    /// <summary>
    /// Procedural mono PCM audio synthesis (22,050 Hz). Original waveforms generated in code;
    /// used both by Unity runtime AudioClips and WAV sample export.
    /// </summary>
    public static class AudioSynth
    {
        public const int SampleRate = 22050;
        const double TwoPi = Math.PI * 2.0;

        public static float[] GenerateWindLoop(float seconds = 6f, int seed = 101)
        {
            int n = Math.Max(SampleRate, (int)(SampleRate * seconds));
            var rng = new Random(seed);
            var raw = new float[n];
            double lp1 = 0.0;
            double lp2 = 0.0;
            double bp = 0.0;

            for (int i = 0; i < n; i++)
            {
                double t = (double)i / n;
                double white = rng.NextDouble() * 2.0 - 1.0;
                // Gentle gust LFO that completes an exact integer number of cycles for seamless looping.
                double gust = 0.62 + 0.24 * Math.Sin(TwoPi * t) + 0.14 * Math.Cos(TwoPi * 2.0 * t + 0.7);
                double cutoff = 0.045 + 0.045 * gust;
                lp1 += cutoff * (white - lp1);
                lp2 += (cutoff * 0.65) * (lp1 - lp2);
                double whistle = (lp1 - lp2) * 0.55;
                bp += 0.09 * (whistle - bp);
                raw[i] = (float)((lp2 * 1.45 + bp * 0.75) * gust);
            }

            CrossfadeLoop(raw, (int)(SampleRate * 0.35f));
            NormalizePeak(raw, 0.52f);
            return raw;
        }

        public static float[] GenerateFireLoop(float seconds = 5f, int seed = 202)
        {
            int n = Math.Max(SampleRate, (int)(SampleRate * seconds));
            var rng = new Random(seed);
            var raw = new float[n];
            double rumble = 0.0;

            // Warm low hearth bed
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / n;
                double white = rng.NextDouble() * 2.0 - 1.0;
                rumble += 0.032 * (white - rumble);
                double flicker = 0.75 + 0.25 * Math.Sin(TwoPi * 3.0 * t + 0.4);
                raw[i] = (float)(rumble * 0.85 * flicker);
            }

            // Soft wood crackles and tiny ember pops
            int popCount = Math.Max(12, (int)(seconds * 7));
            for (int p = 0; p < popCount; p++)
            {
                int start = rng.Next(0, n);
                double amp = 0.14 + rng.NextDouble() * 0.34;
                double decay = 0.004 + rng.NextDouble() * 0.014;
                double freq = 950.0 + rng.NextDouble() * 1900.0;
                int len = (int)(SampleRate * 0.045);
                for (int k = 0; k < len; k++)
                {
                    double dt = (double)k / SampleRate;
                    double env = Math.Exp(-dt / decay);
                    double click = (Math.Sin(TwoPi * freq * dt) * 0.6 + (rng.NextDouble() * 2.0 - 1.0) * 0.4) * env * amp;
                    int idx = (start + k) % n;
                    raw[idx] += (float)click;
                }
            }

            CrossfadeLoop(raw, (int)(SampleRate * 0.25f));
            NormalizePeak(raw, 0.58f);
            return raw;
        }

        public static float[] GenerateMusicLoop(float seconds = 16f)
        {
            int n = Math.Max(SampleRate * 4, (int)(SampleRate * seconds));
            var buf = new float[n];

            // Four slow winter chords in D minor / Dorian (4 seconds each):
            // Dm (D3, A3, F4), C6 (C3, G3, E4), Bbmaj7 (Bb2, F3, D4), Am7 (A2, E3, C4)
            double[][] chords =
            {
                new[] { 146.83, 220.00, 349.23 },
                new[] { 130.81, 196.00, 329.63 },
                new[] { 116.54, 174.61, 293.66 },
                new[] { 110.00, 164.81, 261.63 }
            };

            double barSec = seconds / chords.Length;
            for (int c = 0; c < chords.Length; c++)
            {
                double startSec = c * barSec;
                double[] notes = chords[c];
                for (int k = 0; k < notes.Length; k++)
                {
                    AddPadTone(buf, notes[k], startSec, barSec + 0.6, 0.11);
                }
            }

            // Sparse felt-bell / winter piano melody notes
            double[][] melody =
            {
                new[] { 0.8, 587.33, 2.4, 0.14 },  // D5
                new[] { 2.6, 523.25, 2.0, 0.11 },  // C5
                new[] { 4.8, 440.00, 2.6, 0.13 },  // A4
                new[] { 8.4, 349.23, 2.6, 0.13 },  // F4
                new[] { 10.6, 440.00, 2.2, 0.11 }, // A4
                new[] { 12.8, 392.00, 2.8, 0.12 }  // G4
            };
            for (int i = 0; i < melody.Length; i++)
            {
                double t0 = melody[i][0] * (seconds / 16.0);
                double freq = melody[i][1];
                double dur = melody[i][2];
                double amp = melody[i][3];
                AddPluckTone(buf, freq, t0, dur, amp);
            }

            NormalizePeak(buf, 0.48f);
            return buf;
        }

        public static float[] GenerateUiClick()
        {
            int n = (int)(SampleRate * 0.045f);
            var buf = new float[n];
            var rng = new Random(303);
            double phase = 0.0;
            for (int i = 0; i < n; i++)
            {
                double dt = (double)i / SampleRate;
                double freq = 520.0 - 260.0 * (dt / 0.045);
                phase += TwoPi * freq / SampleRate;
                double attack = dt < 0.002 ? dt / 0.002 : 1.0;
                double env = attack * Math.Exp(-dt / 0.011);
                double noise = (rng.NextDouble() * 2.0 - 1.0) * 0.15;
                buf[i] = (float)((Math.Sin(phase) * 0.85 + noise) * env);
            }
            NormalizePeak(buf, 0.45f);
            return buf;
        }

        public static float[] GenerateStoryChime()
        {
            int n = (int)(SampleRate * 1.6f);
            var buf = new float[n];
            // Warm resonant fifth (D3 + A3) with gentle F4 overtone
            double[] freqs = { 146.83, 220.00, 349.23, 440.00 };
            double[] amps = { 0.36, 0.28, 0.16, 0.08 };
            double[] decays = { 0.62, 0.54, 0.42, 0.32 };

            for (int i = 0; i < n; i++)
            {
                double dt = (double)i / SampleRate;
                double attack = dt < 0.035 ? dt / 0.035 : 1.0;
                double sum = 0.0;
                for (int k = 0; k < freqs.Length; k++)
                {
                    sum += Math.Sin(TwoPi * freqs[k] * dt) * amps[k] * Math.Exp(-dt / decays[k]);
                }
                buf[i] = (float)(sum * attack);
            }
            NormalizePeak(buf, 0.55f);
            return buf;
        }

        /// <summary>Soft rising three-note figure (F4, A4, C5) for a newly unlocked ending.</summary>
        public static float[] GenerateEndingUnlock()
        {
            int n = (int)(SampleRate * 2.2f);
            var buf = new float[n];
            double[] freqs = { 349.23, 440.00, 523.25 };
            double[] starts = { 0.0, 0.28, 0.56 };
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double sum = 0.0;
                for (int k = 0; k < freqs.Length; k++)
                {
                    double dt = t - starts[k];
                    if (dt < 0.0) continue;
                    double attack = dt < 0.02 ? dt / 0.02 : 1.0;
                    double env = attack * Math.Exp(-dt / 0.55);
                    sum += (Math.Sin(TwoPi * freqs[k] * dt) + 0.18 * Math.Sin(TwoPi * freqs[k] * 2.0 * dt)) * env;
                }
                buf[i] = (float)sum;
            }
            NormalizePeak(buf, 0.34f);
            return buf;
        }

        /// <summary>Muffled heartbeat: pairs of soft low thumps, for the morning farewell after a loss.</summary>
        public static float[] GenerateLossTone()
        {
            int n = (int)(SampleRate * 3.2f);
            var buf = new float[n];
            double[] beats = { 0.05, 0.38, 1.05, 1.38, 2.05, 2.38 };
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double sum = 0.0;
                for (int b = 0; b < beats.Length; b++)
                {
                    double dt = t - beats[b];
                    if (dt < 0.0 || dt > 0.6) continue;
                    double attack = dt < 0.012 ? dt / 0.012 : 1.0;
                    double env = attack * Math.Exp(-dt / 0.09);
                    double fade = b >= 4 ? 0.7 : 1.0;
                    // Low fundamentals only, so the thump sounds muffled rather than sharp.
                    sum += (Math.Sin(TwoPi * 52.0 * dt) + 0.35 * Math.Sin(TwoPi * 78.0 * dt)) * env * fade;
                }
                // A faint low drone underneath.
                double drone = 0.10 * Math.Sin(TwoPi * 65.41 * t) * Math.Min(1.0, t / 0.6) * Math.Min(1.0, (3.2 - t) / 0.8);
                buf[i] = (float)(sum * 0.8 + drone);
            }
            NormalizePeak(buf, 0.36f);
            return buf;
        }

        /// <summary>Renders an 18-second preview mix (wind, fire crackle, winter pad, and one chime).</summary>
        public static float[] GenerateAmbientPreview(float seconds = 18f)
        {
            int n = (int)(SampleRate * seconds);
            var outBuf = new float[n];
            float[] wind = GenerateWindLoop(6f, 101);
            float[] fire = GenerateFireLoop(5f, 202);
            float[] music = GenerateMusicLoop(16f);
            float[] chime = GenerateStoryChime();

            int chimeStart = (int)(SampleRate * 9.5f);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                // Fade in 1.2s, fade out 1.5s
                double fadeIn = t < 1.2 ? t / 1.2 : 1.0;
                double fadeOut = t > seconds - 1.5 ? Math.Max(0.0, (seconds - t) / 1.5) : 1.0;
                double env = fadeIn * fadeOut;

                float s = wind[i % wind.Length] * 0.38f +
                          fire[i % fire.Length] * 0.44f +
                          music[i % music.Length] * 0.42f;
                int ci = i - chimeStart;
                if (ci >= 0 && ci < chime.Length)
                {
                    s += chime[ci] * 0.36f;
                }
                outBuf[i] = (float)(s * env);
            }
            NormalizePeak(outBuf, 0.78f);
            return outBuf;
        }

        public static byte[] EncodeWav16(float[] samples, int sampleRate = SampleRate)
        {
            int dataBytes = samples.Length * 2;
            var wav = new byte[44 + dataBytes];
            WriteAscii(wav, 0, "RIFF");
            WriteInt32(wav, 4, 36 + dataBytes);
            WriteAscii(wav, 8, "WAVE");
            WriteAscii(wav, 12, "fmt ");
            WriteInt32(wav, 16, 16);
            WriteInt16(wav, 20, 1); // PCM
            WriteInt16(wav, 22, 1); // mono
            WriteInt32(wav, 24, sampleRate);
            WriteInt32(wav, 28, sampleRate * 2);
            WriteInt16(wav, 32, 2);
            WriteInt16(wav, 34, 16);
            WriteAscii(wav, 36, "data");
            WriteInt32(wav, 40, dataBytes);

            int offset = 44;
            for (int i = 0; i < samples.Length; i++)
            {
                float clamped = samples[i];
                if (float.IsNaN(clamped)) clamped = 0f;
                if (clamped > 1f) clamped = 1f;
                if (clamped < -1f) clamped = -1f;
                short pcm = (short)Math.Round(clamped * 32767f);
                wav[offset++] = (byte)(pcm & 0xFF);
                wav[offset++] = (byte)((pcm >> 8) & 0xFF);
            }
            return wav;
        }

        static void AddPadTone(float[] buf, double freq, double startSec, double durSec, double amp)
        {
            int n = buf.Length;
            int start = (int)(startSec * SampleRate);
            int len = (int)(durSec * SampleRate);
            for (int k = 0; k < len; k++)
            {
                double u = (double)k / len;
                // Smooth raised-cosine fade in/out
                double env = Math.Sin(Math.PI * u);
                env = env * env;
                double dt = (double)k / SampleRate;
                double tone = Math.Sin(TwoPi * freq * dt) * 0.78 +
                              Math.Sin(TwoPi * (freq * 1.003) * dt) * 0.14 +
                              Math.Sin(TwoPi * (freq * 2.0) * dt) * 0.08;
                int idx = (start + k) % n;
                buf[idx] += (float)(tone * env * amp);
            }
        }

        static void AddPluckTone(float[] buf, double freq, double startSec, double durSec, double amp)
        {
            int n = buf.Length;
            int start = (int)(startSec * SampleRate);
            int len = (int)(durSec * SampleRate);
            for (int k = 0; k < len; k++)
            {
                double dt = (double)k / SampleRate;
                double attack = dt < 0.012 ? dt / 0.012 : 1.0;
                double env = attack * Math.Exp(-dt / (durSec * 0.34));
                double tone = Math.Sin(TwoPi * freq * dt) * 0.86 +
                              Math.Sin(TwoPi * (freq * 2.0) * dt) * 0.10 +
                              Math.Sin(TwoPi * (freq * 3.0) * dt) * 0.04;
                int idx = (start + k) % n;
                buf[idx] += (float)(tone * env * amp);
            }
        }

        static void CrossfadeLoop(float[] buf, int fadeSamples)
        {
            int n = buf.Length;
            if (fadeSamples <= 0 || fadeSamples * 2 >= n) return;
            for (int i = 0; i < fadeSamples; i++)
            {
                float u = (float)i / fadeSamples;
                // Blend start and end smoothly so wrap-around has no click
                int endIdx = n - fadeSamples + i;
                float blended = buf[i] * u + buf[endIdx] * (1f - u);
                buf[i] = blended;
            }
        }

        static void NormalizePeak(float[] buf, float targetPeak)
        {
            float peak = 0f;
            for (int i = 0; i < buf.Length; i++)
            {
                float a = Math.Abs(buf[i]);
                if (a > peak) peak = a;
            }
            if (peak <= 1e-6f) return;
            float scale = targetPeak / peak;
            for (int i = 0; i < buf.Length; i++)
            {
                buf[i] *= scale;
            }
        }

        static void WriteAscii(byte[] dst, int offset, string text)
        {
            for (int i = 0; i < text.Length; i++) dst[offset + i] = (byte)text[i];
        }

        static void WriteInt32(byte[] dst, int offset, int v)
        {
            dst[offset] = (byte)(v & 0xFF);
            dst[offset + 1] = (byte)((v >> 8) & 0xFF);
            dst[offset + 2] = (byte)((v >> 16) & 0xFF);
            dst[offset + 3] = (byte)((v >> 24) & 0xFF);
        }

        static void WriteInt16(byte[] dst, int offset, short v)
        {
            dst[offset] = (byte)(v & 0xFF);
            dst[offset + 1] = (byte)((v >> 8) & 0xFF);
        }
    }
}
