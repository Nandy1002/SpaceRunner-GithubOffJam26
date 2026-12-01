using System;
using UnityEngine;

namespace SpaceRunner.Campaign
{
    [Serializable]
    public sealed class CampaignStage
    {
        public string sceneName, title;
        [TextArea] public string description;
        public Sprite preview;
        [Header("Route facts (filled by the level authoring tools)")]
        public float routeLength;
        public int checkpoints, turrets, pursuers;
    }

    [CreateAssetMenu(menuName = "Space Runner/Campaign Catalog")]
    public sealed class CampaignCatalog : ScriptableObject
    {
        public CampaignStage[] stages = Array.Empty<CampaignStage>();
        public Sprite menuBackground;
        public CampaignUI interfacePrefab;
        public Audio.GameAudio audioPrefab;
        public string menuScene = "MainMenu";
    }

    public static class CampaignProgress
    {
        const string Prefix = "SpaceRunner.Campaign.v1.";
        public static bool IsUnlocked(int stage) => stage <= Mathf.Max(1, PlayerPrefs.GetInt(Prefix + "Unlocked", 1));
        public static int ContinueStage(int count) => Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "Continue", 0), 0, count - 1);
        public static float BestTime(int stage) => PlayerPrefs.GetFloat(Prefix + "Best." + stage, 0);
        public static void Complete(int stage, double seconds, int count)
        {
            if (stage < 0 || stage >= count) throw new ArgumentOutOfRangeException(nameof(stage));
            float time = (float)seconds;
            float best = BestTime(stage);
            if (best <= 0 || time < best) PlayerPrefs.SetFloat(Prefix + "Best." + stage, time);
            int next = Mathf.Min(stage + 1, count - 1);
            PlayerPrefs.SetInt(Prefix + "Unlocked", Mathf.Max(next, PlayerPrefs.GetInt(Prefix + "Unlocked", 1)));
            PlayerPrefs.SetInt(Prefix + "Continue", next);
            PlayerPrefs.Save();
        }
        public static string FormatTime(double seconds)
        {
            var time = TimeSpan.FromSeconds(seconds);
            return $"{(int)time.TotalMinutes:00}:{time.Seconds:00}.{time.Milliseconds / 10:00}";
        }
    }
}
