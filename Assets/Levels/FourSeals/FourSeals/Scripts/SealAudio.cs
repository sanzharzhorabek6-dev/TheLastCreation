using UnityEngine;

namespace FourSeals
{
    /// <summary>Временные звуки, сгенерированные кодом (чтобы не нужны были файлы). Потом замените на свои.</summary>
    public static class SealAudio
    {
        static AudioClip success, fail;

        public static AudioClip Success
        {
            get
            {
                if (success == null)
                    success = Make("SealSuccess", 1.4f, t =>
                        (Mathf.Sin(2f * Mathf.PI * 220f * t) + 0.7f * Mathf.Sin(2f * Mathf.PI * 277f * t) + 0.5f * Mathf.Sin(2f * Mathf.PI * 330f * t))
                        * 0.18f * Mathf.Exp(-2.2f * t) * Mathf.Clamp01(t * 40f));
                return success;
            }
        }

        public static AudioClip Fail
        {
            get
            {
                if (fail == null)
                    fail = Make("SealFail", 0.4f, t =>
                        Mathf.Sign(Mathf.Sin(2f * Mathf.PI * 90f * t)) * 0.18f * Mathf.Exp(-7f * t) * Mathf.Clamp01(t * 80f));
                return fail;
            }
        }

        static AudioClip Make(string name, float duration, System.Func<float, float> sample)
        {
            const int rate = 44100;
            int n = Mathf.CeilToInt(rate * duration);
            float[] data = new float[n];
            for (int i = 0; i < n; i++) data[i] = sample(i / (float)rate);
            AudioClip clip = AudioClip.Create(name, n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
