using UnityEngine;

public enum GameplayAudioCue
{
    Swing,
    Hit,
    HeavyHit,
    Elimination,
    Pickup,
    ZoneWarning,
    Victory,
    Defeat
}

public sealed class GameAudioManager : MonoBehaviour
{
    private const int SampleRate = 22050;

    private AudioSource musicSource;
    private AudioSource effectsSource;
    private AudioClip musicClip;
    private AudioClip[] cueClips;

    public static GameAudioManager Create(Transform parent)
    {
        GameObject audioObject = new GameObject("Gameplay Audio");
        audioObject.transform.SetParent(parent, false);
        GameAudioManager manager = audioObject.AddComponent<GameAudioManager>();
        manager.Initialize();
        return manager;
    }

    public void Play(GameplayAudioCue cue)
    {
        int index = (int)cue;
        if (effectsSource != null && cueClips != null && index >= 0 && index < cueClips.Length)
        {
            effectsSource.PlayOneShot(cueClips[index]);
        }
    }

    private void Initialize()
    {
        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.playOnAwake = false;
        musicSource.loop = true;
        musicSource.spatialBlend = 0f;
        musicSource.volume = 0.25f;
        musicClip = CreateMatchMusic();
        musicSource.clip = musicClip;
        musicSource.Play();

        effectsSource = gameObject.AddComponent<AudioSource>();
        effectsSource.playOnAwake = false;
        effectsSource.spatialBlend = 0f;
        effectsSource.volume = 0.65f;
        cueClips = new[]
        {
            CreateCue("Melee Swing", 180f, 85f, 0.13f, 0.12f),
            CreateCue("Impact", 300f, 145f, 0.16f, 0.17f),
            CreateCue("Heavy Impact", 125f, 48f, 0.3f, 0.22f),
            CreateCue("Elimination", 480f, 720f, 0.32f, 0.18f),
            CreateCue("Pickup", 620f, 980f, 0.24f, 0.14f),
            CreateCue("Zone Warning", 270f, 205f, 0.42f, 0.2f),
            CreateCue("Victory", 440f, 880f, 0.68f, 0.2f),
            CreateCue("Defeat", 240f, 82f, 0.64f, 0.2f)
        };
    }

    private void OnDestroy()
    {
        if (musicClip != null)
        {
            Destroy(musicClip);
        }

        if (cueClips == null)
        {
            return;
        }

        for (int i = 0; i < cueClips.Length; i++)
        {
            if (cueClips[i] != null)
            {
                Destroy(cueClips[i]);
            }
        }
    }

    private static AudioClip CreateCue(string name, float startFrequency, float endFrequency, float duration, float volume)
    {
        int sampleCount = Mathf.CeilToInt(SampleRate * duration);
        float[] samples = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            float time = (float)i / SampleRate;
            float progress = time / duration;
            float phase = 2f * Mathf.PI *
                          (startFrequency * time +
                           (endFrequency - startFrequency) * time * time / (2f * duration));
            float envelope = (1f - progress) * (1f - progress) * Mathf.Min(1f, progress * 24f);
            samples[i] = (Mathf.Sin(phase) + Mathf.Sin(phase * 2f) * 0.18f) * envelope * volume;
        }

        AudioClip clip = AudioClip.Create(name, sampleCount, 1, SampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private static AudioClip CreateMatchMusic()
    {
        const float duration = 12f;
        int sampleCount = Mathf.CeilToInt(SampleRate * duration);
        float[] samples = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            float time = (float)i / SampleRate;
            float swell = 0.68f + 0.32f * Mathf.Sin(2f * Mathf.PI * time / duration);
            float lowDrone = Mathf.Sin(2f * Mathf.PI * 55f * time) * 0.48f;
            float midDrone = Mathf.Sin(2f * Mathf.PI * 82.5f * time) * 0.28f;
            float highDrone = Mathf.Sin(2f * Mathf.PI * 110f * time) * 0.16f;
            float pulse = Mathf.Sin(2f * Mathf.PI * 1.25f * time) * 0.08f;
            samples[i] = (lowDrone + midDrone + highDrone + pulse) * swell * 0.18f;
        }

        AudioClip clip = AudioClip.Create("Original Tactical Match Music", sampleCount, 1, SampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}
