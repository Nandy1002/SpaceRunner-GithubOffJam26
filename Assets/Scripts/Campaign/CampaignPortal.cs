using UnityEngine;

namespace SpaceRunner.Campaign
{
    [RequireComponent(typeof(BoxCollider))]
    public sealed class CampaignPortal : MonoBehaviour
    {
        public CampaignLevel level;
        [Tooltip("Zero-based order. The final portal completes the level.")]
        public int order;
        public bool isFinish;
        public Transform respawn;
        private void OnTriggerEnter(Collider other)
        {
            if (level != null && other.GetComponentInParent<FirstPersonController>() == level.Player)
                level.Reach(this);
        }
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = isFinish ? Color.green : Color.yellow;
            var box = GetComponent<BoxCollider>();
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(box.center, box.size);
        }
    }
}
