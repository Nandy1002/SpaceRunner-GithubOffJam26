using UnityEngine;

namespace SpaceRunner.Campaign
{
    // Trigger volume placed by the level authoring tools. The first time the player enters it,
    // the interface shows a hint placard. Replaces free-standing instruction text in the world.
    [RequireComponent(typeof(BoxCollider))]
    public sealed class HintZone : MonoBehaviour
    {
        public string key = "W";
        public bool hold;
        public string title = "Sprint";
        [TextArea] public string body = "Hold W until you hit full speed.";
        public string code = "TRN-03";
        public bool danger;
        [Min(1)] public float seconds = 7;
        public bool Triggered { get; private set; }

        private void Reset() { GetComponent<BoxCollider>().isTrigger = true; }

        private void OnTriggerEnter(Collider other)
        {
            if (Triggered || other.GetComponentInParent<FirstPersonController>() == null) return;
            if (HintMemory.Seen(title)) { Triggered = true; return; }
            var level = CampaignLevel.Active;
            if (level == null || level.Interface == null || level.Interface.hint == null || !level.Session.IsPlaying) return;
            Triggered = true;
            HintMemory.Mark(title);
            level.Interface.hint.Show(key, hold, title, body, code, danger, seconds);
        }
    }
}
