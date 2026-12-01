using UnityEngine;
using UnityEngine.UI;

namespace SpaceRunner.Campaign
{
    // Shows a slider's value next to its label (percent for 0..1 ranges, two decimals otherwise).
    [RequireComponent(typeof(Slider))]
    public sealed class SliderValueLabel : MonoBehaviour
    {
        [SerializeField] private Text label;
        [SerializeField] private bool percent = true;
        private Slider slider;
        private void Awake() { slider = GetComponent<Slider>(); slider.onValueChanged.AddListener(Show); }
        private void OnEnable() { if (slider != null) Show(slider.value); }
        private void Update() { if (slider == null) slider = GetComponent<Slider>(); Show(slider.value); }
        private void Show(float value) { if (label != null) label.text = percent ? Mathf.RoundToInt(value * 100) + "%" : value.ToString("0.00"); }
    }
}
