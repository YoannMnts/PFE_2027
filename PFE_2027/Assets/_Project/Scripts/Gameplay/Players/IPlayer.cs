using System;
using CustomECS;
using Helteix.ChanneledProperties.Priorities;
using PFE.Core.Characters.Players;

namespace PFE.Gameplay.Players
{
    public interface IPlayer
    {
        public float CurrentHealth { get; }
        public float MaxHealth { get; }
        public Priority<bool> ShowUI { get; }
        public Entity Puppet { get; }
        public PlayerData Data { get; }
        public void SetHealth(float amount);
        public void SetPuppet(Entity entity);
    }
}
