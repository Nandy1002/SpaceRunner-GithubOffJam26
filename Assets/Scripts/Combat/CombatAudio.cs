using UnityEngine;

namespace SpaceRunner.Combat
{
    // Procedural warning sounds, generated once at runtime. They are audio telegraphs:
    // a rising charge hum, a lock beep pattern, the beam crack and the pursuer wind-up.
    // Replace any of them by assigning a clip on the enemy prefab.
    public static class CombatAudio
    {
        private const int Rate = 44100;
        private static AudioClip charge, lockOn, fire, windUp, hit;

        public static AudioClip Charge => charge ??= Make("Laser Charge", 0.9f, (t, n) =>
        {
            float f = Mathf.Lerp(160, 620, n * n);
            return (Saw(t * f) * 0.55f + Mathf.Sin(t * f * 2 * Mathf.PI * 2) * 0.25f) * Mathf.Lerp(0.25f, 0.8f, n) * (0.85f + 0.15f * Mathf.Sin(t * 60));
        });
        public static AudioClip LockOn => lockOn ??= Make("Laser Lock", 0.3f, (t, n) =>
        {
            bool on = Mathf.Repeat(t, 0.1f) < 0.06f;
            return on ? Square(t * 1500) * 0.5f : 0;
        });
        public static AudioClip Fire => fire ??= Make("Laser Fire", 0.32f, (t, n) =>
        {
            float f = Mathf.Lerp(2400, 140, Mathf.Sqrt(n));
            return (Saw(t * f) * 0.6f + Noise() * 0.4f) * Mathf.Pow(1 - n, 2);
        });
        public static AudioClip WindUp => windUp ??= Make("Pursuer Wind Up", 0.35f, (t, n) =>
        {
            float f = Mathf.Lerp(70, 190, n);
            return (Square(t * f) * 0.45f + Noise() * 0.15f) * Mathf.Lerp(0.4f, 1, n);
        });
        public static AudioClip Hit => hit ??= Make("Player Hit", 0.22f, (t, n) =>
            (Noise() * 0.6f + Mathf.Sin(t * 110 * 2 * Mathf.PI) * 0.6f) * Mathf.Pow(1 - n, 3));

        public static float Volume => Audio.GameAudio.Instance != null ? Audio.GameAudio.Instance.EffectsVolume : 0.7f;

        public static AudioSource CreateSource(Transform parent, float maxDistance)
        {
            var go = new GameObject("Warning Audio");
            go.transform.SetParent(parent, false);
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 1;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 6;
            source.maxDistance = maxDistance;
            source.dopplerLevel = 0;
            return source;
        }

        public static void Play(AudioSource source, AudioClip clip, float volume = 1)
        {
            if (source == null || clip == null) return;
            source.Stop();
            source.clip = clip;
            source.volume = volume * Volume;
            source.Play();
        }

        private static float Saw(float phase) => 2 * (phase - Mathf.Floor(phase + 0.5f));
        private static float Square(float phase) => Mathf.Repeat(phase, 1) < 0.5f ? 1 : -1;
        private static uint seed = 22222;
        private static float Noise() { seed = seed * 1664525 + 1013904223; return (seed >> 8) / 8388608f - 1; }

        private static AudioClip Make(string name, float seconds, System.Func<float, float, float> sample)
        {
            int count = Mathf.CeilToInt(seconds * Rate);
            var data = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)Rate, n = i / (float)count;
                float fade = Mathf.Min(1, i / 220f) * Mathf.Min(1, (count - i) / 220f);
                data[i] = Mathf.Clamp(sample(t, n) * fade, -1, 1) * 0.8f;
            }
            var clip = AudioClip.Create(name, count, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
