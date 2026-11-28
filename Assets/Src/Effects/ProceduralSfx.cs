using System;
using UnityEngine;

namespace Effects
{
    public static class Sfx
    {
        private const int SampleRate = 22050;

        private static AudioClip bellClip;
        private static AudioClip mistakeClip;
        private static AudioClip errorClip;

        public static void PlayBell()
        {
            if (bellClip == null)
            {
                bellClip = Build("Bell", 0.9f, (t, sample, rng) =>
                {
                    float env = Mathf.Exp(-t * 3.2f);
                    float wave = Mathf.Sin(2f * Mathf.PI * 880f * t)
                        + 0.55f * Mathf.Sin(2f * Mathf.PI * 1320f * t)
                        + 0.28f * Mathf.Sin(2f * Mathf.PI * 1760f * t)
                        + 0.18f * Mathf.Sin(2f * Mathf.PI * 2640f * t);
                    return wave * env * 0.28f;
                });
            }

            Play(bellClip, 0.45f);
        }

        public static void PlayMistake()
        {
            if (mistakeClip == null)
            {
                mistakeClip = Build("Mistake", 0.22f, (t, sample, rng) =>
                {
                    float env = Mathf.Exp(-t * 13f);
                    float frequency = Mathf.Lerp(240f, 150f, Mathf.Clamp01(t / 0.22f));
                    return Mathf.Sin(2f * Mathf.PI * frequency * t) * env * 0.35f;
                });
            }

            Play(mistakeClip, 0.4f);
        }

        public static void PlayError()
        {
            if (errorClip == null)
            {
                errorClip = Build("Error", 0.8f, (t, sample, rng) =>
                {
                    float env = Mathf.Exp(-t * 2.4f);
                    float frequency = Mathf.Lerp(330f, 110f, Mathf.Clamp01(t / 0.8f));
                    float wave = Mathf.Sin(2f * Mathf.PI * frequency * t)
                        + 0.3f * Mathf.Sin(2f * Mathf.PI * frequency * 0.5f * t);
                    return wave * env * 0.3f;
                });
            }

            Play(errorClip, 0.5f);
        }

        private static void Play(AudioClip clip, float volume)
        {
            if (clip == null) return;

            Vector3 position = Camera.main != null ? Camera.main.transform.position : Vector3.zero;
            AudioSource.PlayClipAtPoint(clip, position, volume);
        }

        private static AudioClip Build(string name, float dur, Func<float, int, System.Random, float> generator, int seed = 1234)
        {
            int sampleCount = Mathf.Max(1, Mathf.RoundToInt(dur * SampleRate));
            float[] data = new float[sampleCount];
            System.Random rng = new System.Random(seed);

            float peak = 0f;

            for (int i = 0; i < sampleCount; i++)
            {
                float t = i / (float)SampleRate;
                float value = generator(t, i, rng);
                data[i] = value;
                peak = Mathf.Max(peak, Mathf.Abs(value));
            }

            if (peak > 0.0001f)
            {
                float normalize = Mathf.Min(1f, 0.9f / peak);
                for (int i = 0; i < data.Length; i++) data[i] *= normalize;
            }

            AudioClip clip = AudioClip.Create(name, sampleCount, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
