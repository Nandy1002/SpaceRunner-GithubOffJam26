using UnityEngine;

namespace SpaceRunner.Campaign
{
    // Every hint is shown once, ever: across retries, restarts, sectors and sessions.
    // Settings can clear the memory so the tips show again.
    public static class HintMemory
    {
        private const string Key = "SpaceRunner.Hints.Seen";
        private static string Load() => PlayerPrefs.GetString(Key, "|");
        public static bool Seen(string id) => Load().Contains("|" + id + "|");
        public static void Mark(string id)
        {
            if (Seen(id)) return;
            PlayerPrefs.SetString(Key, Load() + id + "|");
            PlayerPrefs.Save();
        }
        public static void ResetAll() { PlayerPrefs.DeleteKey(Key); PlayerPrefs.Save(); }
    }
}
