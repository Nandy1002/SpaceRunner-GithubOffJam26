using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace SpaceRunner.Combat
{
    public enum PursuerPhase { Chasing, WindingUp, Lunging, Recovering }

    // Maintenance pursuer. Chases fast enough to cut corners on a walking player and, once
    // close with a clear line, winds up (red glow) and lunges. Contact is lethal. Only a
    // sprinting player outruns it; jumps and gravity changes leave its NavMesh behind.
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class MeleeEnemy : EnemyActor
    {
        [SerializeField, Min(0.1f)] private float moveSpeed = 9f;
        [SerializeField, Min(0.1f)] private float acceleration = 40f;
        [SerializeField, Min(0.05f)] private float repathInterval = 0.1f;
        [SerializeField, Min(0.1f)] private float targetProjectionDistance = 5;
        [SerializeField, Tooltip("Seconds of player velocity the chase aims ahead.")] private float chaseLead = 0.35f;
        [SerializeField, Min(1f), Tooltip("The pursuer wakes when the player comes this close, then keeps chasing.")] private float aggroRange = 30f;
        [Header("Lunge")]
        [SerializeField, Min(0.1f)] private float lungeRange = 7f;
        [SerializeField, Min(0.05f)] private float windUpTime = 0.35f;
        [SerializeField, Min(0.1f)] private float lungeSpeed = 26f;
        [SerializeField, Min(0.05f)] private float lungeDuration = 0.32f;
        [SerializeField, Min(0f)] private float recoverTime = 0.55f;
        [SerializeField] private Transform attackOrigin;
        [SerializeField] private LayerMask sightLayers = ~((1 << 2) | (1 << 5) | (1 << 30));
        [SerializeField, Tooltip("Optional; a procedural growl is used when empty.")] private AudioClip windUpClip;
        private static readonly List<MeleeEnemy> active = new();
        public static IReadOnlyList<MeleeEnemy> Active => active;
        private AudioSource sound;
        private NavMeshAgent agent;
        private Rigidbody targetBody;
        private Light glow;
        private float repathIn;
        private float phaseTime;
        private Vector3 lungeDirection;
        private bool aggro;

        public PursuerPhase Phase { get; private set; }
        public bool IsAggro => aggro;
        // HUD warning: rises during the wind-up, full while lunging.
        public float Threat => Phase == PursuerPhase.WindingUp ? Mathf.Clamp01(phaseTime / windUpTime) : Phase == PursuerPhase.Lunging ? 1 : 0;
        public Vector3 Position => AttackOriginPosition;
        private void OnEnable() { if (!active.Contains(this)) active.Add(this); }
        private void OnDisable() { active.Remove(this); }
        public float MoveSpeed => moveSpeed;

        private void Awake() { agent = GetComponent<NavMeshAgent>(); ApplyAgentSettings(); }
        public override void Initialize(GameSession session, CombatTarget target, Transform projectiles)
        {
            base.Initialize(session, target, projectiles);
            // Scene layout instances keep navigation disabled until the level's NavMesh exists.
            agent = GetComponent<NavMeshAgent>();
            ApplyAgentSettings();
            agent.enabled = true;
            targetBody = target != null ? target.GetComponentInParent<Rigidbody>() : null;
            if (glow == null)
            {
                var go = new GameObject("Lunge Warning Glow");
                go.transform.SetParent(attackOrigin != null ? attackOrigin : transform, false);
                if (attackOrigin == null) go.transform.localPosition = Vector3.up;
                glow = go.AddComponent<Light>();
                glow.type = LightType.Point; glow.color = new Color(1f, 0.12f, 0.05f);
                glow.range = 5; glow.intensity = 0; glow.shadows = LightShadows.None;
            }
            if (sound == null) sound = CombatAudio.CreateSource(transform, 35);
            Phase = PursuerPhase.Chasing; phaseTime = 0; aggro = false;
        }
        private void ApplyAgentSettings()
        {
            agent.speed = moveSpeed;
            agent.acceleration = acceleration;
            agent.angularSpeed = 720;
            agent.autoBraking = false;
        }
        private void Update()
        {
            if (!agent.enabled || !agent.isOnNavMesh) return;
            agent.isStopped = !CanAct;
            if (!CanAct) return;
            float dt = Time.deltaTime;
            if (!aggro)
            {
                Vector3 offset = Target.AimPosition - transform.position;
                aggro = offset.sqrMagnitude <= aggroRange * aggroRange && Mathf.Abs(offset.y) < 8f;
                if (!aggro) { agent.isStopped = true; return; }
            }
            phaseTime += dt;
            switch (Phase)
            {
                case PursuerPhase.Chasing:
                    Chase(dt);
                    if (CanStartLunge())
                    {
                        Phase = PursuerPhase.WindingUp; phaseTime = 0; agent.isStopped = true; agent.velocity = Vector3.zero;
                        CombatAudio.Play(sound, windUpClip != null ? windUpClip : CombatAudio.WindUp, 0.9f);
                    }
                    break;
                case PursuerPhase.WindingUp:
                    agent.isStopped = true;
                    Vector3 toTarget = Flat(Target.AimPosition - transform.position);
                    if (toTarget.sqrMagnitude > 0.01f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(toTarget), 720 * dt);
                    if (phaseTime >= windUpTime)
                    {
                        Vector3 predicted = Target.AimPosition + (targetBody != null ? Flat(targetBody.linearVelocity) * lungeDuration * 0.5f : Vector3.zero);
                        lungeDirection = Flat(predicted - transform.position).normalized;
                        if (lungeDirection == Vector3.zero) lungeDirection = transform.forward;
                        Phase = PursuerPhase.Lunging; phaseTime = 0;
                    }
                    break;
                case PursuerPhase.Lunging:
                    agent.isStopped = true;
                    agent.Move(lungeDirection * lungeSpeed * dt);
                    if (phaseTime >= lungeDuration) { Phase = PursuerPhase.Recovering; phaseTime = 0; }
                    break;
                case PursuerPhase.Recovering:
                    agent.isStopped = true;
                    if (phaseTime >= recoverTime) { Phase = PursuerPhase.Chasing; phaseTime = 0; repathIn = 0; }
                    break;
            }
            if (glow != null)
                glow.intensity = Phase == PursuerPhase.WindingUp ? Mathf.Lerp(2, 14, phaseTime / windUpTime) : Phase == PursuerPhase.Lunging ? 14 : 0;
        }
        private void Chase(float dt)
        {
            agent.isStopped = false;
            repathIn -= dt;
            if (repathIn > 0) return;
            repathIn = repathInterval;
            Vector3 goal = Target.AimPosition;
            if (targetBody != null) goal += Flat(targetBody.linearVelocity) * chaseLead;
            if (NavMesh.SamplePosition(goal, out var hit, targetProjectionDistance, agent.areaMask) ||
                NavMesh.SamplePosition(Target.AimPosition, out hit, targetProjectionDistance, agent.areaMask))
                agent.SetDestination(hit.position);
            else agent.ResetPath();
        }
        private bool CanStartLunge()
        {
            Vector3 origin = AttackOriginPosition;
            Vector3 delta = Target.AimPosition - origin;
            if (phaseTime < 0.4f || Flat(delta).magnitude > lungeRange || Mathf.Abs(delta.y) > 2.5f) return false;
            // The lunge travels on the NavMesh, so it needs a straight walkable line, not just sight.
            if (!NavMesh.SamplePosition(Target.AimPosition, out var ground, 3f, agent.areaMask)) return false;
            if (NavMesh.Raycast(agent.nextPosition, ground.position, out _, agent.areaMask)) return false;
            return ClearLine(origin, delta);
        }
        private Vector3 AttackOriginPosition => attackOrigin != null ? attackOrigin.position : transform.position + Vector3.up;
        private bool ClearLine(Vector3 origin, Vector3 delta)
        {
            foreach (var hit in Physics.RaycastAll(origin, delta.normalized, delta.magnitude, sightLayers, QueryTriggerInteraction.Ignore))
                if (!hit.transform.IsChildOf(transform) && !Target.Owns(hit.collider)) return false;
            return true;
        }
        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z);
        private void OnTriggerEnter(Collider other) => TryContact(other);
        private void OnTriggerStay(Collider other) => TryContact(other);
        private void TryContact(Collider other)
        {
            if (!CanAct || !Target.Owns(other)) return;
            Vector3 origin = AttackOriginPosition;
            // The contact volume must not kill a player standing on the other side of a thin wall.
            if (!ClearLine(origin, Target.AimPosition - origin)) return;
            Target.Health.Kill("Caught by a pursuer.");
        }
    }
}
