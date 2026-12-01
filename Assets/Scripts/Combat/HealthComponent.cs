using System;
using SpaceRunner.Core;
using UnityEngine;

namespace SpaceRunner.Combat
{
    [DisallowMultipleComponent]
    public sealed class HealthComponent : MonoBehaviour
    {
        [SerializeField, Min(1)] private int maximumHealth = 100;
        private HealthState state;
        public int Maximum => State.Maximum;
        public int Current => State.Current;
        public bool IsDead => State.IsDead;
        public Func<bool> DamageAllowed { get; set; }
        // What last hurt or killed the player, as a short sentence for the results screen.
        public string LastCause { get; private set; }
        public event Action Changed;
        public event Action Died;
        private HealthState State
        {
            get { if (state == null) Initialize(maximumHealth); return state; }
        }
        public void Initialize(int maximum)
        {
            maximumHealth = Mathf.Max(1, maximum);
            state = new HealthState(maximumHealth);
            state.Changed += () => Changed?.Invoke();
            state.Died += () => Died?.Invoke();
            Changed?.Invoke();
        }
        public void TakeDamage(int amount, string cause = null)
        {
            if (DamageAllowed != null && !DamageAllowed()) return;
            if (cause != null) LastCause = cause;
            State.Damage(amount);
        }
        public void Kill(string cause = null)
        {
            if (DamageAllowed != null && !DamageAllowed()) return;
            if (cause != null) LastCause = cause;
            State.Kill();
        }
        public void ResetHealth() { LastCause = null; State.Reset(); }
    }
}
