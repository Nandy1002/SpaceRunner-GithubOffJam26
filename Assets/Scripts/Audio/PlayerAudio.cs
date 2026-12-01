using UnityEngine;

namespace SpaceRunner.Audio
{
    public sealed class PlayerAudio : MonoBehaviour
    {
        private GameSession session;
        private FirstPersonController player;
        private PlayerState state;
        private Rigidbody body;
        private AudioSource feet, effects;
        private Vector3 gravity;
        public void Initialize(GameSession run, FirstPersonController controller)
        {
            session = run; player = controller;
            state = GetComponent<PlayerState>(); body = GetComponent<Rigidbody>();
            feet = gameObject.AddComponent<AudioSource>();
            feet.playOnAwake = false; feet.loop = true;
            effects = gameObject.AddComponent<AudioSource>(); effects.playOnAwake = false;
            gravity = Physics.gravity;
            session.RunChanged += ResetSound;
        }
        private void ResetSound(bool _) { gravity = Physics.gravity; feet.Stop(); effects.Stop(); }
        private void Update()
        {
            var audio = GameAudio.Instance;
            if (session == null || audio == null) return;
            if (!session.CanControlPlayer) { feet.Pause(); gravity = Physics.gravity; return; }
            if (Vector3.Angle(gravity, Physics.gravity) > 1) effects.PlayOneShot(audio.gravitySwitch, audio.EffectsVolume);
            gravity = Physics.gravity;
            var mode = state.GetCurrentState();
            float speed = Vector3.ProjectOnPlane(body.linearVelocity, player.GetGravityUp()).magnitude;
            bool moving = speed > 1.2f && (mode == PlayerStateEnum.Walk || mode == PlayerStateEnum.Run || mode == PlayerStateEnum.WallRun || mode == PlayerStateEnum.Crouch);
            feet.volume = audio.EffectsVolume * .48f;
            feet.pitch = Mathf.Lerp(.85f, 1.22f, Mathf.InverseLerp(4, 18, speed));
            if (moving)
            {
                feet.clip = audio.footsteps;
                if (!feet.isPlaying) { feet.UnPause(); if (!feet.isPlaying) feet.Play(); }
            }
            else feet.Stop();
        }
        private void OnDestroy() { if (session != null) session.RunChanged -= ResetSound; }
    }
}
