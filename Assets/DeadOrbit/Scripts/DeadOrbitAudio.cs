using System.Collections.Generic;
using UnityEngine;

namespace DeadOrbit
{
    public enum Sfx
    {
        Hum, DeadAir, Knock, DoubleKnock, TripleKnock, Creak, Heartbeat, Whisper, Alarm,
        Beep, Click, HatchHiss, Clank, PowerUp, Success, Fail, Spark, Flashlight, Static, Bump, Chime,
        Groan, Bang, Breath, Stinger,
        Shriek, Skitter, Rivet, Impact, Engine, Reentry, Key, Dread, Servo
    }

    /// <summary>
    /// Every sound of the game, synthesised in code (no audio files, no paid APIs).
    /// 22 kHz mono keeps memory tiny on Quest. Clips are generated once and cached.
    /// </summary>
    public static class DeadOrbitAudio
    {
        const int Rate = 22050;
        const float TwoPi = Mathf.PI * 2f;
        static readonly Dictionary<Sfx, AudioClip> Cache = new Dictionary<Sfx, AudioClip>();

        public static AudioClip Get(Sfx id)
        {
            AudioClip c;
            if (Cache.TryGetValue(id, out c) && c) return c;
            c = Generate(id);
            Cache[id] = c;
            return c;
        }

        static AudioClip Generate(Sfx id)
        {
            switch (id)
            {
                case Sfx.Hum: return Hum();
                case Sfx.DeadAir: return DeadAir();
                case Sfx.Knock: return Knock("DO_Knock", 1, 0f, 11);
                case Sfx.DoubleKnock: return Knock("DO_DoubleKnock", 2, 0.33f, 12);
                case Sfx.TripleKnock: return Knock("DO_TripleKnock", 3, 0.24f, 13);
                case Sfx.Creak: return Creak();
                case Sfx.Heartbeat: return Heartbeat();
                case Sfx.Whisper: return Whisper();
                case Sfx.Alarm: return Alarm();
                case Sfx.Beep: return Beep(1320f, 0.14f);
                case Sfx.Chime: return Chime();
                case Sfx.Click: return Click(false);
                case Sfx.Flashlight: return Click(true);
                case Sfx.HatchHiss: return HatchHiss();
                case Sfx.Clank: return Clank();
                case Sfx.PowerUp: return PowerUp();
                case Sfx.Success: return Success();
                case Sfx.Fail: return Fail();
                case Sfx.Spark: return Spark();
                case Sfx.Static: return StaticNoise();
                case Sfx.Bump: return Bump();
                case Sfx.Groan: return Groan();
                case Sfx.Bang: return Bang();
                case Sfx.Breath: return Breath();
                case Sfx.Stinger: return Stinger();
                case Sfx.Shriek: return Shriek();
                case Sfx.Skitter: return Skitter();
                case Sfx.Rivet: return Rivet();
                case Sfx.Impact: return Impact();
                case Sfx.Engine: return Engine();
                case Sfx.Reentry: return Reentry();
                case Sfx.Key: return Beep(940f, 0.07f);
                case Sfx.Dread: return Dread();
                case Sfx.Servo: return Servo();
            }
            return Beep(800f, 0.1f);
        }

        // ------------------------------------------------------------------ helpers
        static float Noise(System.Random r) { return (float)(r.NextDouble() * 2.0 - 1.0); }
        static float[] Buf(float seconds) { return new float[Mathf.CeilToInt(seconds * Rate)]; }

        static AudioClip Finish(string name, float[] d, float peak)
        {
            float max = 0.0001f;
            for (int i = 0; i < d.Length; i++) { float a = Mathf.Abs(d[i]); if (a > max) max = a; }
            float g = peak / max;
            for (int i = 0; i < d.Length; i++) d[i] *= g;
            var clip = AudioClip.Create(name, d.Length, 1, Rate, false);
            clip.SetData(d, 0);
            return clip;
        }

        /// <summary>raw holds n + fade samples; the tail is cross-faded into the head so the loop has no click.</summary>
        static AudioClip FinishLoop(string name, float[] raw, int n, float peak)
        {
            int fade = raw.Length - n;
            var d = new float[n];
            for (int i = 0; i < n; i++) d[i] = raw[i];
            for (int i = 0; i < fade; i++)
            {
                float t = i / (float)fade;
                d[i] = raw[i] * t + raw[n + i] * (1f - t);
            }
            return Finish(name, d, peak);
        }

        // ------------------------------------------------------------------ music
        static AudioClip Dread()
        {
            // horror score bed: a low dissonant cluster that swells and falls, a slow sub pulse like a heart
            // under the floor, and a thin high glass tone that bends out of tune
            int n = Rate * 24, fade = Rate * 2;
            var raw = new float[n + fade];
            var rng = new System.Random(21);
            float[] f = { 55f, 58.27f, 82.41f, 87.31f, 110f };
            float lp = 0f, air = 0f;
            for (int i = 0; i < raw.Length; i++)
            {
                float t = i / (float)Rate;
                float swell = 0.55f + 0.45f * Mathf.Sin(TwoPi * t / 24f - 1.2f);
                float c = 0f;
                for (int k = 0; k < f.Length; k++)
                {
                    float ph = TwoPi * f[k] * t + 0.4f * Mathf.Sin(TwoPi * (0.07f + k * 0.013f) * t);
                    // a little saw-like edge
                    c += (Mathf.Sin(ph) + 0.35f * Mathf.Sin(ph * 2f) + 0.15f * Mathf.Sin(ph * 3f)) / (1f + k * 0.4f);
                }
                lp += (c - lp) * 0.05f;
                float sub = Mathf.Sin(TwoPi * 36f * t) * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(TwoPi * t / 2f)), 12f) * 1.4f;
                float glassF = 1760f * (1f + 0.012f * Mathf.Sin(TwoPi * 0.11f * t));
                float glass = Mathf.Sin(TwoPi * glassF * t) * 0.05f * (0.5f + 0.5f * Mathf.Sin(TwoPi * t / 12f));
                air += (Noise(rng) - air) * 0.02f;
                raw[i] = lp * 0.5f * swell + sub + glass + air * 0.6f;
            }
            return FinishLoop("DO_Dread", raw, n, 0.8f);
        }

        // ------------------------------------------------------------------ ambience
        static AudioClip Hum()
        {
            // powered station: air handlers (filtered noise), a mains hum that slowly beats against itself
            int n = Rate * 12, fade = Rate;
            var raw = new float[n + fade];
            var rng = new System.Random(3);
            float b1 = 0f, b2 = 0f, b3 = 0f;
            var tension = new Reso(466f, 3f);
            for (int i = 0; i < raw.Length; i++)
            {
                float t = i / (float)Rate;
                float nz = Noise(rng);
                b1 += (nz - b1) * 0.09f;          // ~330 Hz low pass
                b2 += (b1 - b2) * 0.09f;
                b3 += (nz - b3) * 0.01f;          // deep rumble
                float fan = b2 * (0.75f + 0.25f * Mathf.Sin(TwoPi * 0.23f * t)) * 1.6f + b3 * 2.5f;
                float mains = Mathf.Sin(TwoPi * 60f * t) * 0.22f + Mathf.Sin(TwoPi * 120f * t) * 0.16f
                            + Mathf.Sin(TwoPi * 121.3f * t) * 0.12f + Mathf.Sin(TwoPi * 180f * t) * 0.05f;
                float ring = tension.Tick(nz * 0.02f) * (0.5f + 0.5f * Mathf.Sin(TwoPi * 0.05f * t));
                raw[i] = fan + mains + ring;
            }
            return FinishLoop("DO_Hum", raw, n, 0.75f);
        }

        static AudioClip DeadAir()
        {
            // no power: a beating sub drone, deep rumble swells, and inharmonic metal that sings on its own
            int n = Rate * 20, fade = Rate * 2;
            var raw = new float[n + fade];
            var rng = new System.Random(5);
            float r1 = 0f, r2 = 0f, hiss = 0f;
            float[] mf = { 311f, 467f, 733f, 1049f, 1391f };
            var metal = new Reso[mf.Length];
            for (int k = 0; k < mf.Length; k++) metal[k] = new Reso(mf[k], 1.2f + k * 0.4f);
            for (int i = 0; i < raw.Length; i++)
            {
                float t = i / (float)Rate;
                float swell = 0.55f + 0.45f * Mathf.Sin(TwoPi * 0.045f * t) * Mathf.Sin(TwoPi * 0.017f * t + 1.3f);
                float drone = Mathf.Sin(TwoPi * 36.7f * t) * 0.55f + Mathf.Sin(TwoPi * 37.5f * t) * 0.45f
                            + Mathf.Sin(TwoPi * 55.0f * t + 0.6f) * 0.25f + Mathf.Sin(TwoPi * 77.8f * t) * 0.12f;
                float nz = Noise(rng);
                r1 += (nz - r1) * 0.012f;
                r2 += (r1 - r2) * 0.012f;
                hiss += (nz - hiss) * 0.4f;
                float sing = 0f;
                for (int k = 0; k < metal.Length; k++)
                {
                    float lfo = Mathf.Max(0f, Mathf.Sin(TwoPi * (0.031f + 0.017f * k) * t + k * 1.7f));
                    sing += metal[k].Tick(nz * 0.03f) * lfo * lfo;
                }
                raw[i] = drone * swell * 0.55f + r2 * 9f * swell + sing * 1.4f + (nz - hiss) * 0.006f;
            }
            return FinishLoop("DO_DeadAir", raw, n, 0.75f);
        }

        static AudioClip Knock(string name, int count, float spacing, int seed)
        {
            // a fist on the outside of the hull: a dull thump, then the hull plate rings
            var d = Buf(1.8f + spacing * (count - 1));
            var rng = new System.Random(seed);
            float[] mf = { 143f, 231f, 318f, 457f, 662f, 919f };
            for (int k = 0; k < count; k++)
            {
                float t0 = k * spacing + (k > 0 ? (float)rng.NextDouble() * 0.05f : 0f);
                float amp = 1f - 0.1f * k;
                int s0 = (int)(t0 * Rate);
                var modes = new Reso[mf.Length];
                for (int m = 0; m < mf.Length; m++) modes[m] = new Reso(mf[m] * (0.97f + 0.06f * (float)rng.NextDouble()), 6f + m * 5f);
                float lp = 0f, lp2 = 0f;
                for (int j = 0; j < (int)(1.6f * Rate) && s0 + j < d.Length; j++)
                {
                    float t = j / (float)Rate;
                    float hit = j < 90 ? Noise(rng) * (1f - j / 90f) : 0f;
                    lp += (hit - lp) * 0.35f;
                    float body = Mathf.Sin(TwoPi * (52f * t + 18f * (1f - Mathf.Exp(-t * 18f)))) * Mathf.Exp(-t * 11f);
                    float ring = 0f;
                    for (int m = 0; m < modes.Length; m++) ring += modes[m].Tick(lp) * (1f - m * 0.12f);
                    float v = body * 1.1f + ring * 0.9f + lp * 0.4f;
                    lp2 += (v - lp2) * 0.45f;          // muffled: it comes through the hull
                    d[s0 + j] += amp * lp2;
                }
            }
            return Finish(name, d, 0.95f);
        }

        static AudioClip Creak()
        {
            // metal under stress: stick-slip friction pulses ringing through plate resonances
            const float len = 3.0f;
            var d = Buf(len);
            var rng = new System.Random(21);
            var r = new[] { new Reso(340f, 25f), new Reso(722f, 30f), new Reso(1153f, 40f), new Reso(1790f, 60f) };
            float next = 0f, wob = 0f, lp = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                wob += (Noise(rng) - wob) * 0.0006f;
                float env = Mathf.Pow(Mathf.Sin(Mathf.PI * t / len), 1.3f);
                float rate = 28f + 55f * Mathf.Abs(Mathf.Sin(TwoPi * 0.31f * t)) + 300f * Mathf.Abs(wob);
                float pulse = 0f;
                if (t >= next)
                {
                    pulse = 1f + 0.5f * Noise(rng);
                    next = t + 1f / rate * (0.85f + 0.3f * (float)rng.NextDouble());
                }
                float x = pulse * env;
                float v = r[0].Tick(x) * 1.0f + r[1].Tick(x) * 0.7f + r[2].Tick(x) * 0.45f + r[3].Tick(x) * 0.25f;
                lp += (v - lp) * 0.6f;
                d[i] = lp;
            }
            return Finish("DO_Creak", d, 0.8f);
        }

        static void Thump(float[] d, float t0, float amp, float f0)
        {
            int s0 = (int)(t0 * Rate);
            for (int j = 0; j < (int)(0.3f * Rate) && s0 + j < d.Length; j++)
            {
                float t = j / (float)Rate;
                d[s0 + j] += amp * Mathf.Sin(TwoPi * f0 * t) * Mathf.Exp(-t * 20f) * (1f - Mathf.Exp(-t * 400f));
            }
        }

        static AudioClip Heartbeat()
        {
            var d = Buf(0.9f); // exactly one beat cycle, so it loops naturally
            Thump(d, 0f, 1f, 52f);
            Thump(d, 0.3f, 0.75f, 46f);
            return Finish("DO_Heartbeat", d, 0.95f);
        }

        static AudioClip Whisper()
        {
            // whispered syllables: noise through moving vowel formants, plus a sibilant now and then
            const float len = 3.6f;
            var d = Buf(len);
            var rng = new System.Random(31);
            float[,] vowels = { { 750f, 1150f }, { 420f, 2000f }, { 480f, 820f }, { 300f, 2300f }, { 650f, 1600f } };
            var f1 = new Reso(600f, 120f);
            var f2 = new Reso(1500f, 160f);
            var sib = new Reso(5200f, 900f);
            int syl = 0;
            float sylStart = 0f, sylLen = 0.22f, lpo = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                if (t - sylStart > sylLen)
                {
                    sylStart = t;
                    sylLen = 0.12f + (float)rng.NextDouble() * 0.25f;
                    syl = rng.Next(vowels.GetLength(0));
                    f1.Set(vowels[syl, 0], 120f);
                    f2.Set(vowels[syl, 1], 160f);
                }
                float u = (t - sylStart) / sylLen;
                float senv = Mathf.Sin(Mathf.PI * Mathf.Clamp01(u));
                float nz = Noise(rng);
                float voice = f1.Tick(nz) * 0.9f + f2.Tick(nz) * 0.6f;
                float s = (syl == 3 && u < 0.4f) ? sib.Tick(nz) * 0.8f : 0f;
                float phrase = Mathf.Sin(Mathf.PI * t / len) * (0.6f + 0.4f * Mathf.Sin(TwoPi * 0.9f * t));
                float v = (voice * senv + s) * phrase;
                lpo += (v - lpo) * 0.7f;
                d[i] = lpo;
            }
            return Finish("DO_Whisper", d, 0.6f);
        }

        static AudioClip Alarm()
        {
            var d = Buf(0.8f);
            for (int k = 0; k < 2; k++)
            {
                int s0 = (int)(0.4f * k * Rate);
                int dur = (int)(0.22f * Rate);
                for (int j = 0; j < dur && s0 + j < d.Length; j++)
                {
                    float t = j / (float)Rate;
                    float env = Mathf.Clamp01(t / 0.005f) * Mathf.Clamp01((0.22f - t) / 0.02f);
                    d[s0 + j] = (Mathf.Sin(TwoPi * 880f * t) + 0.35f * Mathf.Sin(TwoPi * 2640f * t)) * env;
                }
            }
            return Finish("DO_Alarm", d, 0.6f);
        }

        static AudioClip Beep(float freq, float len)
        {
            var d = Buf(len);
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                float env = Mathf.Clamp01(t / 0.004f) * Mathf.Clamp01((len - t) / 0.02f);
                d[i] = Mathf.Sin(TwoPi * freq * t) * env;
            }
            return Finish("DO_Beep", d, 0.5f);
        }

        static AudioClip Chime()
        {
            var d = Buf(1.4f);
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                d[i] = (Mathf.Sin(TwoPi * 880f * t) + 0.3f * Mathf.Sin(TwoPi * 1760f * t)) * Mathf.Exp(-t * 3.2f);
            }
            return Finish("DO_Chime", d, 0.6f);
        }

        static AudioClip Click(bool flashlight)
        {
            var d = Buf(0.09f);
            var rng = new System.Random(flashlight ? 41 : 42);
            float lp = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                lp += (Noise(rng) - lp) * 0.5f;
                float tick = Mathf.Sin(TwoPi * (flashlight ? 2100f : 900f) * t) * Mathf.Exp(-t * 90f);
                d[i] = lp * Mathf.Exp(-t * 130f) + tick * 0.7f + Mathf.Sin(TwoPi * 90f * t) * Mathf.Exp(-t * 60f) * 0.5f;
            }
            return Finish(flashlight ? "DO_Flashlight" : "DO_Click", d, 0.7f);
        }

        static AudioClip HatchHiss()
        {
            var d = Buf(2.2f);
            var rng = new System.Random(51);
            float lp = 0f, lp2 = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                float nz = Noise(rng);
                lp += (nz - lp) * 0.6f;
                lp2 += (nz - lp2) * 0.08f;
                float hiss = (lp - lp2) * (1f - Mathf.Exp(-t * 40f)) * Mathf.Exp(-t * 1.6f);
                float thump = Mathf.Sin(TwoPi * 60f * t) * Mathf.Exp(-t * 12f) * 0.8f;
                d[i] = hiss + thump;
            }
            return Finish("DO_HatchHiss", d, 0.8f);
        }

        /// <summary>Window shutter motor: a geared whine that rises, runs and winds down, ending on a soft clunk.</summary>
        static AudioClip Servo()
        {
            var d = Buf(2.6f);
            var rng = new System.Random(71);
            float ph = 0f, ph2 = 0f, lp = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                float env = Mathf.Clamp01(t / 0.25f) * Mathf.Clamp01((2.25f - t) / 0.35f);
                float f = 210f + 90f * Mathf.Clamp01(t / 0.4f) - 60f * Mathf.Clamp01((t - 1.9f) / 0.35f);
                ph += TwoPi * f / Rate;
                ph2 += TwoPi * f * 3.02f / Rate;
                float gear = Mathf.Sign(Mathf.Sin(ph * 0.25f)) * 0.12f;                 // gear teeth buzz
                lp += (Noise(rng) - lp) * 0.05f;
                float v = (Mathf.Sin(ph) * 0.5f + Mathf.Sin(ph2) * 0.18f + gear + lp * 0.6f) * env;
                float tc = t - 2.3f;
                if (tc > 0f) v += Mathf.Sin(TwoPi * 95f * tc) * Mathf.Exp(-tc * 18f) * 0.9f;  // end stop
                d[i] = v;
            }
            return Finish("DO_Servo", d, 0.6f);
        }

        static AudioClip Clank()
        {
            var d = Buf(0.7f);
            var rng = new System.Random(61);
            float[,] modes = { { 165f, 1.0f, 10f }, { 283f, 0.7f, 14f }, { 441f, 0.55f, 18f }, { 672f, 0.4f, 26f } };
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                float v = 0f;
                for (int m = 0; m < 4; m++) v += Mathf.Sin(TwoPi * modes[m, 0] * t) * modes[m, 1] * Mathf.Exp(-t * modes[m, 2]);
                v += Noise(rng) * Mathf.Exp(-t * 200f) * 0.8f;
                d[i] = v;
            }
            return Finish("DO_Clank", d, 0.8f);
        }

        static AudioClip PowerUp()
        {
            const float len = 3.0f;
            var d = Buf(len);
            var rng = new System.Random(71);
            float ph = 0f, lp = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                float u = t / len;
                float freq = 35f + 180f * u * u;
                ph += freq / Rate;
                float saw = (ph % 1f) * 2f - 1f;
                lp += (Noise(rng) - lp) * 0.2f;
                float v = (Mathf.Sin(TwoPi * ph) * 0.6f + saw * 0.25f + lp * 0.35f) * Mathf.Pow(u, 1.3f);
                if (t > 2.6f) v += Mathf.Sin(TwoPi * 55f * (t - 2.6f)) * Mathf.Exp(-(t - 2.6f) * 10f) * 1.2f;
                d[i] = v;
            }
            return Finish("DO_PowerUp", d, 0.85f);
        }

        static AudioClip Success()
        {
            var d = Buf(1.4f);
            float[] notes = { 523.25f, 659.25f, 783.99f };
            for (int k = 0; k < 3; k++)
            {
                int s0 = (int)(k * 0.12f * Rate);
                for (int j = 0; j + s0 < d.Length; j++)
                {
                    float t = j / (float)Rate;
                    d[s0 + j] += Mathf.Sin(TwoPi * notes[k] * t) * Mathf.Exp(-t * 3.5f) * Mathf.Clamp01(t / 0.004f);
                }
            }
            return Finish("DO_Success", d, 0.6f);
        }

        static AudioClip Fail()
        {
            const float len = 1.2f;
            var d = Buf(len);
            float ph = 0f, lp = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                ph += Mathf.Lerp(110f, 70f, t / len) / Rate;
                float saw = (ph % 1f) * 2f - 1f;
                lp += (saw - lp) * 0.15f;
                d[i] = lp * (0.6f + 0.4f * Mathf.Sin(TwoPi * 11f * t)) * Mathf.Exp(-t * 1.4f);
            }
            return Finish("DO_Fail", d, 0.7f);
        }

        static AudioClip Spark()
        {
            var d = Buf(0.7f);
            var rng = new System.Random(81);
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                if (rng.NextDouble() < 0.012 * Mathf.Exp(-t * 3f))
                {
                    int len = rng.Next(20, 90);
                    float a = 0.4f + (float)rng.NextDouble() * 0.6f;
                    for (int j = 0; j < len && i + j < d.Length; j++)
                        d[i + j] += Noise(rng) * a * Mathf.Exp(-j / 14f);
                }
            }
            return Finish("DO_Spark", d, 0.6f);
        }

        static AudioClip StaticNoise()
        {
            const float len = 2.5f;
            var d = Buf(len);
            var rng = new System.Random(91);
            float lp1 = 0f, lp2 = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                float nz = Noise(rng);
                lp1 += (nz - lp1) * 0.55f;
                lp2 += (nz - lp2) * 0.08f;
                float band = lp1 - lp2;
                float crackle = rng.NextDouble() < 0.0015 ? Noise(rng) * 2f : 0f;
                d[i] = (band * 0.8f + crackle) * (0.6f + 0.4f * Mathf.Sin(TwoPi * 7f * t)) * Mathf.Sin(Mathf.PI * t / len);
            }
            return Finish("DO_Static", d, 0.5f);
        }

        static AudioClip Bump()
        {
            var d = Buf(0.25f);
            var rng = new System.Random(101);
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                d[i] = Mathf.Sin(TwoPi * 120f * t) * Mathf.Exp(-t * 25f) + Noise(rng) * Mathf.Exp(-t * 120f) * 0.5f;
            }
            return Finish("DO_Bump", d, 0.7f);
        }

        // ------------------------------------------------------------------ new horror layer
        static AudioClip Groan()
        {
            // the whole hull bending: a low gliding saw through a hull resonance, swelling in and out
            const float len = 5.5f;
            var d = Buf(len);
            var rng = new System.Random(111);
            var body = new Reso(180f, 18f);
            var body2 = new Reso(95f, 10f);
            float ph = 0f, lp = 0f, lp2 = 0f, wob = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                wob += (Noise(rng) - wob) * 0.0004f;
                float f = 42f + 14f * Mathf.Sin(TwoPi * 0.18f * t) + 60f * wob;
                ph += f / Rate;
                float saw = (ph % 1f) * 2f - 1f;
                float env = Mathf.Pow(Mathf.Sin(Mathf.PI * t / len), 2f);
                float x = saw * env;
                lp += (x - lp) * 0.08f;
                float v = lp * 1.2f + body.Tick(x) * 0.5f + body2.Tick(x) * 0.6f;
                lp2 += (v - lp2) * 0.25f;
                d[i] = lp2;
            }
            return Finish("DO_Groan", d, 0.9f);
        }

        static AudioClip Bang()
        {
            // something heavy hits the station far away
            const float len = 3.5f;
            var d = Buf(len);
            var rng = new System.Random(121);
            var rum = new[] { new Reso(61f, 4f), new Reso(97f, 5f), new Reso(173f, 7f), new Reso(251f, 9f) };
            float lp = 0f, lp2 = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                float hit = Noise(rng) * Mathf.Exp(-t * 30f);
                lp += (hit - lp) * 0.15f;
                float boom = Mathf.Sin(TwoPi * (34f * t + 12f * (1f - Mathf.Exp(-t * 6f)))) * Mathf.Exp(-t * 2.5f);
                float tail = 0f;
                for (int k = 0; k < rum.Length; k++) tail += rum[k].Tick(lp) * (1f - k * 0.2f);
                float v = boom * 1.3f + tail * 1.1f + lp * 0.5f;
                lp2 += (v - lp2) * 0.3f;
                d[i] = lp2;
            }
            return Finish("DO_Bang", d, 0.95f);
        }

        static AudioClip Breath()
        {
            // the player's own laboured breathing (loops), in through the teeth, out through the mouth
            const float len = 4.2f;
            var d = Buf(len);
            var rng = new System.Random(131);
            var mouth = new Reso(900f, 500f);
            var chest = new Reso(420f, 300f);
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                float nz = Noise(rng);
                float inEnv = t < 1.7f ? Mathf.Pow(Mathf.Sin(Mathf.PI * t / 1.7f), 1.5f) : 0f;
                float outT = t - 1.9f;
                float outEnv = (outT > 0f && outT < 2.0f) ? Mathf.Pow(Mathf.Sin(Mathf.PI * outT / 2.0f), 1.2f) : 0f;
                float inhale = mouth.Tick(nz) * inEnv * 0.8f + nz * inEnv * 0.05f;
                float exhale = chest.Tick(nz) * outEnv * 1.1f;
                d[i] = inhale + exhale;
            }
            return Finish("DO_Breath", d, 0.6f);
        }

        static AudioClip Stinger()
        {
            // the scare hit: a reversed noise swell and a dissonant cluster that slams into a boom
            const float len = 4.0f;
            const float hitAt = 1.4f;
            var d = Buf(len);
            var rng = new System.Random(141);
            float[] cluster = { 98f, 103.8f, 146.8f, 155.6f, 207.7f, 220f };
            var ph = new float[cluster.Length];
            float lp = 0f, sw = 0f;
            var plate = new[] { new Reso(231f, 3f), new Reso(377f, 4f), new Reso(611f, 6f) };
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                float nz = Noise(rng);
                float rise = t < hitAt ? Mathf.Pow(t / hitAt, 3f) : Mathf.Exp(-(t - hitAt) * 1.4f);
                float v = 0f;
                for (int k = 0; k < cluster.Length; k++)
                {
                    ph[k] += cluster[k] * (1f + 0.004f * Mathf.Sin(TwoPi * (5f + k) * t)) / Rate;
                    v += ((ph[k] % 1f) * 2f - 1f) * (k < 2 ? 0.9f : 0.5f);
                }
                lp += (v - lp) * (0.03f + 0.25f * rise);
                sw += (nz - sw) * 0.5f;
                float swell = t < hitAt ? (nz - sw) * Mathf.Pow(t / hitAt, 4f) * 0.8f : 0f;
                float boom = t >= hitAt ? Mathf.Sin(TwoPi * 40f * (t - hitAt)) * Mathf.Exp(-(t - hitAt) * 3f) * 1.6f : 0f;
                float hitN = t >= hitAt ? nz * Mathf.Exp(-(t - hitAt) * 25f) : 0f;
                float ring = 0f;
                for (int k = 0; k < plate.Length; k++) ring += plate[k].Tick(hitN);
                d[i] = lp * rise * 0.35f + swell + boom + ring * 0.8f;
            }
            return Finish("DO_Stinger", d, 0.98f);
        }

        // ------------------------------------------------------------------ monster, weapon, ending
        static AudioClip Shriek()
        {
            // the stalker: a choked, rasping cry that rises and breaks, through moving throat formants
            const float len = 2.2f;
            var d = Buf(len);
            var rng = new System.Random(151);
            var f1 = new Reso(700f, 120f); var f2 = new Reso(1500f, 200f); var f3 = new Reso(2900f, 300f);
            float ph = 0f, jit = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                jit += (Noise(rng) - jit) * 0.02f;
                float pitch = 180f + 520f * Mathf.Sin(Mathf.PI * Mathf.Min(1f, t / 1.4f)) + 120f * jit;
                ph += pitch / Rate;
                float buzz = (ph % 1f) * 2f - 1f;                       // vocal folds
                float rasp = Noise(rng) * (0.6f + 0.4f * Mathf.Sin(TwoPi * 31f * t));
                float src = buzz * 0.6f + rasp * 0.8f;
                f1.Set(600f + 500f * Mathf.Sin(TwoPi * 0.7f * t), 140f);
                f2.Set(1400f + 700f * Mathf.Sin(TwoPi * 1.1f * t + 1f), 220f);
                float env = Mathf.Min(1f, t * 12f) * Mathf.Exp(-Mathf.Max(0f, t - 1.2f) * 3f);
                d[i] = (f1.Tick(src) * 1.2f + f2.Tick(src) + f3.Tick(src) * 0.6f) * env;
            }
            return Finish("DO_Shriek", d, 0.95f);
        }

        static AudioClip Skitter()
        {
            // long fingers tapping on metal panels, moving fast
            const float len = 1.6f;
            var d = Buf(len);
            var rng = new System.Random(161);
            var plate = new[] { new Reso(1830f, 40f), new Reso(2710f, 60f), new Reso(990f, 30f) };
            float next = 0f, env = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                if (t >= next) { env = 0.6f + 0.4f * (float)rng.NextDouble(); next = t + 0.035f + 0.07f * (float)rng.NextDouble(); }
                env *= 0.985f;
                float x = Noise(rng) * env;
                float v = 0f;
                for (int k = 0; k < plate.Length; k++) v += plate[k].Tick(x);
                d[i] = (v + x * 0.2f) * Mathf.Sin(Mathf.PI * t / len);
            }
            return Finish("DO_Skitter", d, 0.7f);
        }

        static AudioClip Rivet()
        {
            // pneumatic rivet gun: a hard crack, a hiss of air and a metallic ring
            const float len = 0.6f;
            var d = Buf(len);
            var rng = new System.Random(171);
            var ring = new[] { new Reso(1240f, 25f), new Reso(2310f, 40f), new Reso(3770f, 60f) };
            float hp = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                float nz = Noise(rng);
                float crack = nz * Mathf.Exp(-t * 90f);
                float thump = Mathf.Sin(TwoPi * (150f * t - 60f * t * t)) * Mathf.Exp(-t * 30f);
                hp = nz - hp * 0.6f;
                float hiss = hp * Mathf.Exp(-t * 9f) * 0.15f;
                float r = 0f;
                for (int k = 0; k < ring.Length; k++) r += ring[k].Tick(crack);
                d[i] = crack * 0.7f + thump * 0.9f + hiss + r * 1.4f;
            }
            return Finish("DO_Rivet", d, 0.9f);
        }

        static AudioClip Impact()
        {
            // a rivet striking flesh: a wet thud and a short squeal
            const float len = 0.5f;
            var d = Buf(len);
            var rng = new System.Random(181);
            var wet = new Reso(310f, 90f);
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                float nz = Noise(rng);
                float thud = Mathf.Sin(TwoPi * 85f * t) * Mathf.Exp(-t * 18f);
                float splat = wet.Tick(nz) * Mathf.Exp(-t * 14f) * 2f;
                float squeal = Mathf.Sin(TwoPi * (900f * t + 400f * t * t)) * Mathf.Exp(-t * 10f) * 0.25f;
                d[i] = thud + splat + squeal;
            }
            return Finish("DO_Impact", d, 0.85f);
        }

        static AudioClip Engine()
        {
            // capsule engine burn, felt through the hull (loops)
            const float len = 6f;
            int fade = Rate / 2;
            var raw = new float[Mathf.CeilToInt(len * Rate) + fade];
            var rng = new System.Random(191);
            var hull = new[] { new Reso(48f, 6f), new Reso(73f, 8f), new Reso(130f, 14f) };
            float lp = 0f;
            for (int i = 0; i < raw.Length; i++)
            {
                float t = i / (float)Rate;
                float nz = Noise(rng);
                lp += (nz - lp) * 0.05f;
                float v = lp * 2f;
                for (int k = 0; k < hull.Length; k++) v += hull[k].Tick(nz) * 3f;
                v += Mathf.Sin(TwoPi * 31f * t) * 0.3f;
                raw[i] = v;
            }
            return FinishLoop("DO_Engine", raw, raw.Length - fade, 0.8f);
        }

        static AudioClip Reentry()
        {
            // plasma roar of re-entry: broadband, crackling, with a shaking low end (loops)
            const float len = 6f;
            int fade = Rate / 2;
            var raw = new float[Mathf.CeilToInt(len * Rate) + fade];
            var rng = new System.Random(201);
            float lp = 0f, lp2 = 0f, crackle = 0f;
            for (int i = 0; i < raw.Length; i++)
            {
                float t = i / (float)Rate;
                float nz = Noise(rng);
                lp += (nz - lp) * 0.3f;
                lp2 += (nz - lp2) * 0.02f;
                if (rng.NextDouble() < 0.002) crackle = 1f;
                crackle *= 0.995f;
                float shake = Mathf.Sin(TwoPi * 11f * t) * 0.5f + 0.5f;
                raw[i] = lp * 0.8f + lp2 * 3f * (0.6f + 0.4f * shake) + nz * crackle * 0.6f;
            }
            return FinishLoop("DO_Reentry", raw, raw.Length - fade, 0.85f);
        }

        /// <summary>Two-pole resonant band-pass (a ringing mode at freq Hz with bandwidth bw Hz).</summary>
        sealed class Reso
        {
            float a1, a2, y1, y2, g;
            public Reso(float freq, float bw) { Set(freq, bw); }
            public void Set(float freq, float bw)
            {
                float r = Mathf.Exp(-Mathf.PI * bw / Rate);
                a1 = 2f * r * Mathf.Cos(TwoPi * freq / Rate);
                a2 = r * r;
                g = 1f - r;
            }
            public float Tick(float x)
            {
                float y = g * x + a1 * y1 - a2 * y2;
                y2 = y1; y1 = y;
                return y;
            }
        }
    }
}
