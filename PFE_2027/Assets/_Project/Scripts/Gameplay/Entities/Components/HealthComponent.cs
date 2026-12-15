using System;
using CustomECS;
using Helteix.ChanneledProperties;
using Helteix.ChanneledProperties.Formulas;
using UnityEngine;


namespace PFE.Gameplay.Entities
{
    public struct HealthComponent : IEntityComponent
    {
        public float Current { get; private set; }
        public readonly float max;
        private Action onDeath;
        
        public HealthComponent(float max)
        {
            this.max = max;
            Current = max;
            onDeath = null;
        }

        public void SetDeathAction(Action deathAction) => this.onDeath = deathAction;
        public void InvokeDeath() => onDeath?.Invoke();
        public void SetCurrent(float current) => Current = Mathf.Clamp(current, 0, max);

        public void AddOrRemove(float amount) => Current = Mathf.Clamp(Current + amount, 0f, max);
    }
}