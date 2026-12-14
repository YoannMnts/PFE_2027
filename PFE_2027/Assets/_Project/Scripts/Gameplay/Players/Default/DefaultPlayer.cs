using System;
using CustomECS;
using Helteix.ChanneledProperties.Priorities;
using PFE.Core.Characters.Players;
using UnityEngine;

namespace PFE.Gameplay.Players.Default
{
    public class DefaultPlayer : IPlayer
    {
        public PlayerData Data { get; private set; }
        public Inventory Inventory { get;  private set; }
        public float CurrentHealth { get; private set; }
        public float MaxHealth => Data != null ? Data.MaxHealth : 0f;
        public Priority<bool> ShowUI { get; private set; }
        public Entity Puppet { get; private set; }

        public DefaultPlayer(PlayerData data)
        {
            if (data == null)
                Debug.LogError("[DefaultPlayer] Created without PlayerData: assign one in the Game Metrics settings.");

            Data = data;
            Inventory = new Inventory();
            CurrentHealth = MaxHealth;
            ShowUI = new Priority<bool>(false);
        }
        
        public void SetPuppet(Entity puppet) => Puppet = puppet;
        
        public void SetHealth(float amount)
        {
            CurrentHealth = Mathf.Clamp(amount, 0f, MaxHealth);
        }
    }
}