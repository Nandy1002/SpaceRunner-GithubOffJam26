using UnityEngine;

namespace SpaceRunner.Campaign
{
    // Attach to the saved MainMenu station only; no geometry or global state is created here.
    [DisallowMultipleComponent]
    public sealed class StationFrontEndMotion : MonoBehaviour
    {
        [Header("Orbital rings")]
        [SerializeField] private Transform[] rotatingTransforms = new Transform[0];
        [SerializeField] private Vector3 localRotationAxis = Vector3.up;
        [SerializeField] private float speedDegrees = .8f;

        [Header("Optional subtle lamp breathing")]
        [SerializeField] private Light[] breathingLights = new Light[0];
        [SerializeField, Range(0, .1f)] private float breathingAmount = .025f;
        [SerializeField, Min(1)] private float breathingPeriod = 8;

        private Transform[] ringTargets;
        private Quaternion[] originalRotations;
        private Light[] lampTargets;
        private float[] originalIntensities;
        private float angle;
        private float lampPhase;

        private void OnEnable()
        {
            // Capture once, so reopening Home never treats an animated pose as its new origin.
            if (originalRotations == null)
            {
                ringTargets = rotatingTransforms != null ? (Transform[])rotatingTransforms.Clone() : new Transform[0];
                originalRotations = new Quaternion[ringTargets.Length];
                for (int i = 0; i < ringTargets.Length; i++)
                    originalRotations[i] = ringTargets[i] != null ? ringTargets[i].localRotation : Quaternion.identity;
                lampTargets = breathingLights != null ? (Light[])breathingLights.Clone() : new Light[0];
                originalIntensities = new float[lampTargets.Length];
                for (int i = 0; i < lampTargets.Length; i++)
                    originalIntensities[i] = lampTargets[i] != null ? lampTargets[i].intensity : 0;
            }
            angle = 0;
            lampPhase = 0;
            RestoreOriginals();
        }

        private void Update()
        {
            float delta = Time.unscaledDeltaTime;
            angle = Mathf.Repeat(angle + speedDegrees * delta, 360);
            Vector3 axis = localRotationAxis.sqrMagnitude > .0001f ? localRotationAxis.normalized : Vector3.up;
            Quaternion spin = Quaternion.AngleAxis(angle, axis);
            for (int i = 0; i < ringTargets.Length; i++)
                if (ringTargets[i] != null) ringTargets[i].localRotation = originalRotations[i] * spin;

            if (lampTargets.Length == 0) return;
            lampPhase = Mathf.Repeat(lampPhase + delta * Mathf.PI * 2 / Mathf.Max(1, breathingPeriod), Mathf.PI * 2);
            float multiplier = 1 + Mathf.Sin(lampPhase) * Mathf.Clamp(breathingAmount, 0, .1f);
            for (int i = 0; i < lampTargets.Length; i++)
                if (lampTargets[i] != null) lampTargets[i].intensity = originalIntensities[i] * multiplier;
        }

        private void OnDisable() => RestoreOriginals();

        private void RestoreOriginals()
        {
            if (originalRotations == null) return;
            for (int i = 0; i < ringTargets.Length; i++)
                if (ringTargets[i] != null) ringTargets[i].localRotation = originalRotations[i];
            for (int i = 0; i < lampTargets.Length; i++)
                if (lampTargets[i] != null) lampTargets[i].intensity = originalIntensities[i];
        }
    }
}
