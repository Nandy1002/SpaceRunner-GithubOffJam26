using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SpaceRunner.Campaign
{
    // Menu rows: a caution-yellow edge appears on hover or keyboard selection instead of an arrow.
    public sealed class PlacardRowEdge : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        [SerializeField] private Graphic edge;
        private bool pointer, selected;
        private void OnEnable() { pointer = selected = false; Refresh(); }
        public void OnPointerEnter(PointerEventData _) { pointer = true; Refresh(); }
        public void OnPointerExit(PointerEventData _) { pointer = false; Refresh(); }
        public void OnSelect(BaseEventData _) { selected = true; Refresh(); }
        public void OnDeselect(BaseEventData _) { selected = false; Refresh(); }
        private void Refresh() { if (edge != null) edge.enabled = pointer || selected; }
    }
}
