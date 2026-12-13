using UnityEngine;

/// <summary>
/// Generates simple museum sounds in code (no audio files needed).
/// Low sample rate keeps memory tiny on Quest.
/// </summary>
public static class ProceduralAudio
{
    const int Rate = 22050;

    // Calm looping hall ambience: deep drone + soft air noise.
    public static AudioClip Ambience(float seconds = 20f)
    {
        int n = (int)(Rate * seconds);
        float[] d = new float[n];
        float lp = 0f;
        var rng = new System.Random(7);
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            float lfo = 0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * 0.1f * t);
            float drone = Mathf.Sin(2f * Mathf.PI * 55f * t) * 0.5f
                        + Mathf.Sin(2f * Mathf.PI * 82.5f * t) * 0.25f
                        + Mathf.Sin(2f * Mathf.PI * 110f * t) * 0.12f;
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
            lp += (noise - lp) * 0.04f; // low-pass
            d[i] = (drone * lfo * 0.35f + lp * 0.5f) * 0.6f;
        }
        // fade the ends so the loop has no click
        int f = Rate / 4;
        for (int i = 0; i < f; i++)
        {
            float k = i / (float)f;
            d[i] *= k;
            d[n - 1 - i] *= k;
        }
        var clip = AudioClip.Create("MuseumAmbience", n, 1, Rate, false);
        clip.SetData(d, 0);
        return clip;
    }

    // Growly dinosaur roar. pitch < 1 = bigger animal.
    public static AudioClip Roar(float pitch = 1f, float seconds = 2f)
    {
        int n = (int)(Rate * seconds);
        float[] d = new float[n];
        var rng = new System.Random(13);
        float phase = 0f;
        float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            float u = t / seconds;
            float env = Mathf.Clamp01(u / 0.08f) * Mathf.Pow(1f - u, 1.4f);
            float freq = Mathf.Lerp(190f, 55f, u) * pitch;
            phase += freq / Rate;
            float saw = (phase % 1f) * 2f - 1f;
            float growl = 0.55f + 0.45f * Mathf.Sin(2f * Mathf.PI * 28f * t);
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
            lp += (noise - lp) * 0.25f;
            d[i] = (saw * 0.6f + lp * 0.5f) * growl * env * 0.8f;
        }
        var clip = AudioClip.Create("DinoRoar", n, 1, Rate, false);
        clip.SetData(d, 0);
        return clip;
    }
}
