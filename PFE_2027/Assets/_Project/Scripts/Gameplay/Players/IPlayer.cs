using System;
using CustomECS;
using Helteix.ChanneledProperties.Priorities;
using PFE.Core.Characters.Players;

namespace PFE.Gameplay.Players
{
    public interface IPlayer
    {
        public float CurrentHealth { get; }
        public Priority<bool> ShowUI { get; }
        public EntityAddress Puppet { get; }
        public PlayerData Data { get; }
        public void SetHealth(float amount);
        public void SetPuppet(EntityAddress puppet);
    }
}
