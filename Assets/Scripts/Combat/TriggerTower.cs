using System.Collections.Generic;
using UnityEngine;

namespace SpaceRunner.Combat
{
    public enum LaserPhase { Idle, Tracking, Locked, Cooldown }

    // Security laser turret. It tracks the player with a thin aiming beam, then locks onto
    // where the player is heading and fires an instant beam. Changing direction, jumping or
    // dashing during the lock dodges the shot; solid cover blocks it.
    public sealed class TriggerTower : EnemyActor
    {
        [SerializeField, Min(0.1f)] private float attackRange = 40;
        [SerializeField, Min(0.05f), Tooltip("Recovery time after each shot.")] private float shotInterval = 0.9f;
        [SerializeField, Min(0.05f), Tooltip("Time the aiming beam must stay on the player before locking.")] private float chargeTime = 0.9f;
        [SerializeField, Min(0.05f), Tooltip("Telegraph between locking the aim and firing.")] private float lockTime = 0.3f;
        [SerializeField, Min(1)] private int damage = 34;
        [SerializeField, Range(0f, 1.5f), Tooltip("How much of the player's velocity the lock predicts.")] private float leadFactor = 0.8f;
        [SerializeField, Min(0.05f)] private float trackingTurnSpeed = 140f;
        [SerializeField] private Transform muzzle;
        [SerializeField] private Transform aimPivot;
        [SerializeField] private Material beamMaterial;
        [SerializeField] private LayerMask blockingLayers = (1 << 0) | (1 << 6) | (1 << 7);
        [SerializeField] private LayerMask hitLayers = ~((1 << 2) | (1 << 5) | (1 << 30));
        [Header("Audio (optional replacements; procedural clips are used when empty)")]
        [SerializeField] private AudioClip chargeClip;
        [SerializeField] private AudioClip lockClip;
        [SerializeField] private AudioClip fireClip;
        private static readonly List<TriggerTower> active = new();
        // Towers that are currently live, for the HUD threat indicator.
        public static IReadOnlyList<TriggerTower> Active => active;
        private AudioSource sound;
        private const float BeamRadius = 0.22f;
        private readonly RaycastHit[] hits = new RaycastHit[16];
        private LineRenderer beam;
        private Light glow;
        private Rigidbody targetBody;
        private Vector3 aimDirection = Vector3.forward;
        private Vector3 lockedDirection;
        private float phaseTime;
        private float flash;
        private Vector3 flashEnd;

        public float AttackRange => attackRange;
        public int Damage => damage;
        public LaserPhase Phase { get; private set; }
        public int ShotsFired { get; private set; }
        public float ChargeTime => chargeTime;
        public float LockTime => lockTime;
        public Vector3 AimDirection => aimDirection;
        public Vector3 Position => Origin;
        // 0..1 progress of the current warning: charge while tracking, 1 while locked.
        public float Threat => Phase == LaserPhase.Tracking ? Mathf.Clamp01(phaseTime / chargeTime) : Phase == LaserPhase.Locked ? 1 : 0;
        public bool IsTargetInRange => Target != null && (Target.AimPosition - Origin).sqrMagnitude <= attackRange * attackRange;
        private Vector3 Origin => muzzle != null ? muzzle.position : transform.position + Vector3.up * 2;

        public override void Initialize(GameSession session, CombatTarget target, Transform projectiles)
        {
            base.Initialize(session, target, projectiles);
            targetBody = target != null ? target.GetComponentInParent<Rigidbody>() : null;
            if (target != null) aimDirection = (target.AimPosition - Origin).normalized;
            EnsureVisuals();
            if (sound == null) sound = CombatAudio.CreateSource(muzzle != null ? muzzle : transform, attackRange + 15);
            SetPhase(LaserPhase.Idle);
        }

        private void Update()
        {
            if (!CanAct)
            {
                // Freeze while paused; hide the aiming beam when the run is over.
                if (Session == null || !Session.IsPlaying) { HideBeam(); if (sound != null) sound.Stop(); }
                return;
            }
            float dt = Time.deltaTime;
            phaseTime += dt;
            bool visible = HasLineOfSight();
            switch (Phase)
            {
                case LaserPhase.Idle:
                    if (visible) StartTracking();
                    break;
                case LaserPhase.Tracking:
                    if (!visible) { SetPhase(LaserPhase.Idle); if (sound != null) sound.Stop(); break; }
                    TurnToward(Target.AimPosition - Origin, dt);
                    if (phaseTime >= chargeTime) Lock();
                    break;
                case LaserPhase.Locked:
                    aimDirection = lockedDirection;
                    if (phaseTime >= lockTime) { FireNow(); SetPhase(LaserPhase.Cooldown); }
                    break;
                case LaserPhase.Cooldown:
                    if (visible) TurnToward(Target.AimPosition - Origin, dt * 0.5f);
                    if (phaseTime >= shotInterval) { if (visible) StartTracking(); else SetPhase(LaserPhase.Idle); }
                    break;
            }
            if (aimPivot != null && aimDirection != Vector3.zero) aimPivot.rotation = Quaternion.LookRotation(aimDirection);
            DrawBeam(dt);
        }

        // Fires one beam along the current aim. Returns true when it hit the player.
        public bool FireNow()
        {
            if (!CanAct) return false;
            ShotsFired++;
            Vector3 origin = Origin;
            Vector3 end = origin + aimDirection * attackRange;
            bool hitPlayer = false;
            int count = Physics.SphereCastNonAlloc(origin, BeamRadius, aimDirection, hits, attackRange, hitLayers, QueryTriggerInteraction.Ignore);
            float nearest = float.MaxValue;
            Collider first = null;
            for (int i = 0; i < count; i++)
            {
                var c = hits[i].collider;
                if (c == null || c.transform.IsChildOf(transform)) continue;
                bool isTarget = Target.Owns(c);
                bool blocks = isTarget || (blockingLayers.value & (1 << c.gameObject.layer)) != 0;
                if (!blocks || hits[i].distance >= nearest) continue;
                nearest = hits[i].distance; first = c;
            }
            if (first != null)
            {
                end = origin + aimDirection * nearest;
                if (Target.Owns(first)) { hitPlayer = true; Target.Health.TakeDamage(damage, "Hit by turret fire."); Target.ReportHit(origin); }
            }
            flash = 0.16f;
            flashEnd = end;
            CombatAudio.Play(sound, fireClip != null ? fireClip : CombatAudio.Fire, 1f);
            return hitPlayer;
        }

        private void Lock()
        {
            Vector3 predicted = Target.AimPosition;
            if (targetBody != null) predicted += targetBody.linearVelocity * (lockTime * leadFactor);
            lockedDirection = (predicted - Origin).normalized;
            aimDirection = lockedDirection;
            SetPhase(LaserPhase.Locked);
            CombatAudio.Play(sound, lockClip != null ? lockClip : CombatAudio.LockOn, 0.9f);
        }

        private void TurnToward(Vector3 direction, float dt)
        {
            if (direction.sqrMagnitude < 0.0001f) return;
            aimDirection = Vector3.RotateTowards(aimDirection, direction.normalized, trackingTurnSpeed * Mathf.Deg2Rad * dt, 0f).normalized;
        }

        private bool HasLineOfSight()
        {
            if (!IsTargetInRange) return false;
            Vector3 origin = Origin;
            Vector3 delta = Target.AimPosition - origin;
            int count = Physics.RaycastNonAlloc(origin, delta.normalized, hits, delta.magnitude, blockingLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var c = hits[i].collider;
                if (c != null && !c.transform.IsChildOf(transform) && !Target.Owns(c)) return false;
            }
            return true;
        }

        private void SetPhase(LaserPhase phase) { Phase = phase; phaseTime = 0; }
        private void StartTracking()
        {
            SetPhase(LaserPhase.Tracking);
            CombatAudio.Play(sound, chargeClip != null ? chargeClip : CombatAudio.Charge, 0.55f);
        }
        private void OnEnable() { if (!active.Contains(this)) active.Add(this); }
        private void OnDisable() { active.Remove(this); if (sound != null) sound.Stop(); }

        private void EnsureVisuals()
        {
            if (beam != null) return;
            var go = new GameObject("Laser Beam");
            go.transform.SetParent(transform, false);
            beam = go.AddComponent<LineRenderer>();
            beam.useWorldSpace = true;
            beam.positionCount = 2;
            beam.numCapVertices = 2;
            beam.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            beam.receiveShadows = false;
            beam.sharedMaterial = beamMaterial != null ? beamMaterial : FallbackMaterial();
            beam.enabled = false;
            var lightGo = new GameObject("Laser Charge Glow");
            lightGo.transform.SetParent(muzzle != null ? muzzle : transform, false);
            glow = lightGo.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = new Color(1f, 0.15f, 0.08f);
            glow.range = 6;
            glow.intensity = 0;
            glow.shadows = LightShadows.None;
        }

        private static Material fallback;
        private static Material FallbackMaterial()
        {
            if (fallback != null) return fallback;
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
            fallback = new Material(shader) { name = "Runtime Laser" };
            fallback.SetColor("_BaseColor", new Color(4f, 0.35f, 0.2f));
            fallback.color = new Color(4f, 0.35f, 0.2f);
            return fallback;
        }

        private void DrawBeam(float dt)
        {
            if (beam == null) return;
            Vector3 origin = Origin;
            if (flash > 0)
            {
                flash -= dt;
                float w = Mathf.Lerp(0.05f, 0.42f, flash / 0.16f);
                SetBeam(origin, flashEnd, w, new Color(1f, 0.85f, 0.75f));
                glow.intensity = 30;
                return;
            }
            switch (Phase)
            {
                case LaserPhase.Tracking:
                    float charge = Mathf.Clamp01(phaseTime / chargeTime);
                    SetBeam(origin, AimEnd(origin), Mathf.Lerp(0.015f, 0.05f, charge), new Color(1f, 0.12f, 0.08f, 0.5f + charge * 0.5f));
                    glow.intensity = charge * 8;
                    break;
                case LaserPhase.Locked:
                    bool blink = Mathf.Repeat(phaseTime, 0.08f) < 0.04f;
                    SetBeam(origin, AimEnd(origin), blink ? 0.09f : 0.05f, new Color(1f, 0.55f, 0.2f));
                    glow.intensity = blink ? 16 : 10;
                    break;
                default:
                    HideBeam();
                    break;
            }
        }

        private Vector3 AimEnd(Vector3 origin)
        {
            int count = Physics.RaycastNonAlloc(origin, aimDirection, hits, attackRange, blockingLayers, QueryTriggerInteraction.Ignore);
            float nearest = attackRange;
            for (int i = 0; i < count; i++)
                if (hits[i].collider != null && !hits[i].collider.transform.IsChildOf(transform) && hits[i].distance < nearest)
                    nearest = hits[i].distance;
            return origin + aimDirection * nearest;
        }

        private void SetBeam(Vector3 from, Vector3 to, float width, Color color)
        {
            beam.enabled = true;
            beam.SetPosition(0, from);
            beam.SetPosition(1, to);
            beam.startWidth = beam.endWidth = width;
            beam.startColor = beam.endColor = color;
        }

        private void HideBeam()
        {
            if (beam != null) beam.enabled = false;
            if (glow != null) glow.intensity = 0;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1, 0.2f, 0.1f);
            Gizmos.DrawWireSphere(transform.position, attackRange);
        }
    }
}
