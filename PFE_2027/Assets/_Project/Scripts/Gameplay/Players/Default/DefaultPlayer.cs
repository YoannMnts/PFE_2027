using CustomECS;
using Helteix.ChanneledProperties.Priorities;
using PFE.Core.Characters.Players;
using PFE.Utilities.Timers;
using UnityEngine;

namespace PFE.Gameplay.Players.Default
{
    // What the player is and decides, kept from one area to the next. Its body (animation, movement) is the RuntimeDefaultPlayer
    public partial class DefaultPlayer : IPlayer
    {
        public PlayerData Data { get; private set; }
        public Inventory Inventory { get;  private set; }
        public float CurrentHealth { get; private set; }
        public Priority<bool> ShowUI { get; private set; }
        public EntityAddress Puppet { get; private set; }

        public DefaultPlayer(PlayerData data)
        {
            if (data == null)
                Debug.LogError("[DefaultPlayer] Created without PlayerData: assign one in the Game Metrics settings.");

            Data = data;
            Inventory = new Inventory();
            CurrentHealth = data.MaxHealth;
            ShowUI = new Priority<bool>(false);

            // One single tick, the whole cooldown: nothing listens to its progress
            float cooldown = Data.DefaultDashCharge.Cooldown;
            dashCooldown = new Timer(cooldown, cooldown);
            dashCooldown.OnFinish += OnCooldownFinished;
            currentCharge = Data.MaxDashSequency;
        }
        
        public void SetPuppet(EntityAddress puppet) => Puppet = puppet;
        
        public void SetHealth(float amount)
        {
            CurrentHealth = Mathf.Clamp(amount, 0f, Data.MaxHealth);
        }
    }
}