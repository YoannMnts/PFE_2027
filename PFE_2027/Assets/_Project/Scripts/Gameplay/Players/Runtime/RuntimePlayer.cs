using System.Collections.Generic;
using CustomECS;
using UnityEngine;
using PFE.Gameplay.ConnectAnimations;
using PFE.Gameplay.CrossRoadGameModes;
using PFE.Gameplay.Entities;

namespace PFE.Gameplay.Players
{
    public abstract class RuntimePlayer : MonoBehaviour
    {
        public abstract void Disconnect();
    }

    public abstract class RuntimePlayer<T> : RuntimePlayer, IDamageable, IRuntimeCharacterEntity, IRuntimePlayer<T> 
        where T : class, IPlayer
    {
        protected static readonly List<RuntimePlayer<T>> RuntimeBattlePlayers = new();
        
        public T Player { get; private set; }
        public EntityAddress Address { get; private set; }
        
        public void Connect(T player)
        {
            if (Player != null)
                Disconnect();

            Player = player;
            OnConnected();
        }

        public sealed override void Disconnect()
        {
            if (Player != null)
            {
                Unbind();
                OnDisconnected();
                Player = null;
            }
        }
        
        public void Bind(CrossRoadGameModeContext context, EntityAddress address)
        {
            EntityAddress previous = Address;

            // Saves what the Player keeps (OnUnbound) while the old puppet still exists
            Unbind();

            // One puppet per area: the old one leaves the World once its state is saved
            if (previous.IsValid && previous.world.IsAlive(previous.entity))
                previous.world.DestroyEntity(previous.entity);

            Address = address;
            OnBound(context);
        }


        public void Unbind()
        {
            if(Address.world == null)
                return;

            OnUnbound();
            Address = EntityAddress.None;
        }

        protected abstract void OnConnected();
        protected virtual void OnBound(CrossRoadGameModeContext context){}
        
        protected abstract void OnDisconnected();
        protected virtual void OnUnbound(){}
        
        
        public void TakeDamage(EntityAddress source, int amount)
        {
            if (PlayerAllyComponent.AreAllies(source, Address))
                return;

            if(Address.TryGetComponentRef<HealthComponent>(out var healthComponentRef))
                healthComponentRef.GetValue().AddOrRemove(amount);
        }
        
        public static bool TryGetRuntimePlayerFor<TRuntimePlayer>(T player, out TRuntimePlayer runtimePlayer)
            where TRuntimePlayer : RuntimePlayer<T>
        {
            foreach (RuntimePlayer<T> runtimeBattlePlayer in RuntimeBattlePlayers)
                if (runtimeBattlePlayer.Player == player && runtimeBattlePlayer is TRuntimePlayer rtp)
                {
                    runtimePlayer = rtp;
                    return true;
                }

            runtimePlayer = null;
            return false;
        }

        //Only for Npc with PendingComponent
        public virtual void SetActive() {} 
    }
}
