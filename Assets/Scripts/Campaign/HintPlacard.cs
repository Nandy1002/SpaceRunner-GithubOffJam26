using UnityEngine;
using UnityEngine.UI;

namespace SpaceRunner.Campaign
{
    // Top-of-screen hint placard: drops in, shows a key tile and one sentence, then lifts away.
    public sealed class HintPlacard : MonoBehaviour
    {
        [SerializeField] private RectTransform panel;
        [SerializeField] private Image tile, progress;
        [SerializeField] private Text key, hold, title, body, code;
        [SerializeField] private Color caution = new(.949f, .761f, .188f), danger = new(.784f, .224f, .169f);
        [SerializeField] private Color darkInk = new(.086f, .11f, .129f), lightInk = Color.white;
        private float shown, duration, restY;
        private bool active;
        public bool IsShowing => active;
        public string CurrentTitle => active ? title.text : null;

        private void Awake() { restY = panel.anchoredPosition.y; panel.gameObject.SetActive(false); }

        public void Show(string keyLabel, bool holdKey, string heading, string sentence, string placardCode, bool isDanger, float seconds = 7f)
        {
            key.text = keyLabel;
            key.fontSize = keyLabel.Length > 3 ? 40 : 62;
            hold.text = holdKey ? "Hold" : "";
            hold.gameObject.SetActive(holdKey);
            title.text = heading; body.text = sentence; code.text = placardCode;
            tile.color = isDanger ? danger : caution;
            key.color = hold.color = isDanger ? lightInk : darkInk;
            if (key.transform.parent.TryGetComponent<Image>(out var cap)) cap.color = isDanger ? lightInk : darkInk;
            duration = seconds; shown = 0; active = true;
            panel.gameObject.SetActive(true);
        }

        public void Hide() => shown = Mathf.Max(shown, duration);

        private void Update()
        {
            if (!active) return;
            shown += Time.deltaTime;
            float drop = Mathf.Clamp01(shown / .22f), lift = Mathf.Clamp01((shown - duration) / .25f);
            float y = Mathf.Lerp(restY + 260, restY, 1 - Mathf.Pow(1 - drop, 3)) + Mathf.Lerp(0, 260, lift * lift);
            panel.anchoredPosition = new Vector2(panel.anchoredPosition.x, y);
            progress.fillAmount = 1 - Mathf.Clamp01(shown / duration);
            if (lift >= 1) { active = false; panel.gameObject.SetActive(false); }
        }
    }
}
