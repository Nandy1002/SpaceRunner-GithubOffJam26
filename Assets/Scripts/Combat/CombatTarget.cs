using System;
using UnityEngine;

namespace SpaceRunner.Combat
{
    [DisallowMultipleComponent]
    public sealed class CombatTarget : MonoBehaviour
    {
        [SerializeField] private HealthComponent health;
        [SerializeField] private Collider hurtbox;
        [SerializeField] private Transform aimPoint;
        public HealthComponent Health => health;
        public Vector3 AimPosition => aimPoint != null ? aimPoint.position : hurtbox.bounds.center;
        // World position of the attacker, raised after damage is applied (HUD direction indicator).
        public event Action<Vector3> HitFrom;
        public void Initialize(HealthComponent targetHealth, Collider targetCollider)
        {
            health = targetHealth; hurtbox = targetCollider;
        }
        public bool Owns(Collider other) => other == hurtbox || other.GetComponentInParent<CombatTarget>() == this;
        public void ReportHit(Vector3 source) => HitFrom?.Invoke(source);
    }
}
