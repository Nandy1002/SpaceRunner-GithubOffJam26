using UnityEngine;

namespace SpaceRunner.Audio
{
    // Saved sources and clips remain replaceable on the GameAudio prefab.
    public sealed class GameAudio : MonoBehaviour
    {
        public static GameAudio Instance { get; private set; }
        public AudioSource music;
        public AudioClip gravitySwitch, footsteps;
        public float MusicVolume => PlayerPrefs.GetFloat("SpaceRunner.Audio.Music", .55f);
        public float EffectsVolume => PlayerPrefs.GetFloat("SpaceRunner.Audio.Effects", .7f);
        public static void Ensure(GameAudio prefab) { if (Instance == null && prefab != null) Instantiate(prefab); }
        private void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            music.ignoreListenerPause = true;
            music.volume = MusicVolume;
            music.loop = true;
            music.Play();
        }
        public void SetMusic(float value)
        {
            PlayerPrefs.SetFloat("SpaceRunner.Audio.Music", Mathf.Clamp01(value));
            music.volume = MusicVolume;
        }
        public void SetEffects(float value) => PlayerPrefs.SetFloat("SpaceRunner.Audio.Effects", Mathf.Clamp01(value));
        private void OnDestroy() { if (Instance == this) Instance = null; }
    }
}
