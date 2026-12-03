using UnityEngine;

// Все звуки генерируются из синусов и шума во время выполнения, внешних аудиофайлов нет.
public sealed class ProceduralAudio : MonoBehaviour
{
    const int SampleRate = 32000;

    public static ProceduralAudio Instance { get; private set; }

    AudioSource ambientSource;
    AudioSource sfxSource;
    AudioClip clickClip;
    AudioClip hoverClip;

    void Awake()
    {
        Instance = this;

        ambientSource = gameObject.AddComponent<AudioSource>();
        ambientSource.clip = CreateAmbientLoop(10f);
        ambientSource.loop = true;
        ambientSource.volume = 0.6f;
        ambientSource.spatialBlend = 0f;
        ambientSource.playOnAwake = false;

        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.spatialBlend = 0f;
        sfxSource.playOnAwake = false;

        clickClip = CreateClick();
        hoverClip = CreateHover();
        ambientSource.Play();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void PlayClick()
    {
        sfxSource.PlayOneShot(clickClip, 0.9f);
    }

    public void PlayHover()
    {
        sfxSource.PlayOneShot(hoverClip, 0.35f);
    }

    // Бесшовный цикл: все синусы имеют целое число периодов за длительность клипа.
    static AudioClip CreateAmbientLoop(float duration)
    {
        int count = Mathf.RoundToInt(SampleRate * duration);
        var rng = new System.Random(42);
        var noise = new float[count];
        for (int i = 0; i < count; i++) noise[i] = (float)rng.NextDouble() * 2f - 1f;

        var wind = new float[count];
        float state = 0f;
        for (int pass = 0; pass < 2; pass++)
        {
            for (int i = 0; i < count; i++)
            {
                state += 0.012f * (noise[i] - state);
                if (pass == 1) wind[i] = state;
            }
        }
        float windPeak = 0.0001f;
        for (int i = 0; i < count; i++) windPeak = Mathf.Max(windPeak, Mathf.Abs(wind[i]));

        var data = new float[count];
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)SampleRate;
            float swell = 0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * 0.1f * t);
            float drone = 0.5f * Mathf.Sin(2f * Mathf.PI * 55f * t)
                        + 0.3f * Mathf.Sin(2f * Mathf.PI * 82.5f * t)
                        + 0.15f * Mathf.Sin(2f * Mathf.PI * 110f * t)
                        + 0.25f * Mathf.Sin(2f * Mathf.PI * 27.5f * t);
            float windMix = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 0.1f * t + 1.3f);
            data[i] = drone * swell * 0.12f + (wind[i] / windPeak) * 0.25f * windMix;
        }

        for (int d = 0; d < 12; d++)
        {
            int start = rng.Next(count);
            float freq = 1400f + (float)rng.NextDouble() * 1400f;
            float amp = 0.18f + (float)rng.NextDouble() * 0.15f;
            int length = SampleRate / 2;
            for (int k = 0; k < length; k++)
            {
                float tt = k / (float)SampleRate;
                float env = Mathf.Exp(-tt * 22f);
                int idx = (start + k) % count;
                data[idx] += Mathf.Sin(2f * Mathf.PI * freq * tt) * env * amp;
            }
        }

        Normalize(data, 0.45f);
        var clip = AudioClip.Create("AmbientDungeon", count, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    // Низкий удар с падением тона и коротким шумовым щелчком.
    static AudioClip CreateClick()
    {
        int count = Mathf.RoundToInt(SampleRate * 0.12f);
        var rng = new System.Random(7);
        var data = new float[count];
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)SampleRate;
            float phase = 2f * Mathf.PI * (320f * t + (900f / 14f) * (1f - Mathf.Exp(-14f * t)));
            float tone = Mathf.Sin(phase) * 0.8f;
            float noise = ((float)rng.NextDouble() * 2f - 1f) * 0.3f * Mathf.Exp(-t * 120f);
            data[i] = (tone + noise) * Mathf.Exp(-t * 38f) * 0.9f;
        }
        var clip = AudioClip.Create("UiClick", count, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    // Короткий высокий тик при наведении.
    static AudioClip CreateHover()
    {
        int count = Mathf.RoundToInt(SampleRate * 0.05f);
        var data = new float[count];
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)SampleRate;
            data[i] = Mathf.Sin(2f * Mathf.PI * 1800f * t) * Mathf.Exp(-t * 90f) * 0.4f;
        }
        var clip = AudioClip.Create("UiHover", count, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static void Normalize(float[] data, float target)
    {
        float peak = 0.0001f;
        for (int i = 0; i < data.Length; i++) peak = Mathf.Max(peak, Mathf.Abs(data[i]));
        float gain = target / peak;
        for (int i = 0; i < data.Length; i++) data[i] *= gain;
    }
}
