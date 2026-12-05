using UnityEngine;

public static class ProceduralGunAudio
{
    public static AudioClip CreateShot(string name, bool heavy)
    {
        const int sampleRate = 22050;
        float duration = heavy ? 0.32f : 0.2f;
        int sampleCount = Mathf.CeilToInt(sampleRate * duration);
        float[] samples = new float[sampleCount];
        System.Random random = new System.Random(name.GetHashCode());
        float lowTone = heavy ? 54f : 92f;

        for (int i = 0; i < samples.Length; i++)
        {
            float time = (float)i / sampleRate;
            float envelope = Mathf.Exp(-time * (heavy ? 17f : 24f));
            float noise = (float)(random.NextDouble() * 2.0 - 1.0);
            float report = Mathf.Sin(2f * Mathf.PI * lowTone * time) * 0.68f +
                           Mathf.Sin(2f * Mathf.PI * lowTone * 2.9f * time) * 0.24f +
                           noise * Mathf.Exp(-time * 52f) * 0.35f;
            samples[i] = report * envelope * 0.72f;
        }

        AudioClip clip = AudioClip.Create(name, sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    public static AudioClip CreateReload()
    {
        const int sampleRate = 22050;
        const float duration = 0.24f;
        int sampleCount = Mathf.CeilToInt(sampleRate * duration);
        float[] samples = new float[sampleCount];
        for (int i = 0; i < samples.Length; i++)
        {
            float time = (float)i / sampleRate;
            float click = Mathf.Sin(2f * Mathf.PI * (360f + 900f * time) * time);
            float envelope = Mathf.Exp(-time * 25f) * (1f - Mathf.Clamp01(Mathf.Abs(time - 0.12f) * 12f));
            samples[i] = click * envelope * 0.22f;
        }

        AudioClip clip = AudioClip.Create("Tactical Reload Click", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}
