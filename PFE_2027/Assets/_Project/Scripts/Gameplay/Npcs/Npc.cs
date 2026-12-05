using PFE.Gameplay.Scripts.Components;
using UnityEngine;
using PFE.Core.ECS;
using PFE.Core.NPCs;
using PFE.Gameplay.Entities;
using PFE.Gameplay.Scripts.NPCs;

namespace PFE.Gameplay.Npcs
{
    // Default behaviour shared by every NPC (stateless: the state lives in the instance)
    // TInstance is known at compile time here, so the behaviour is the one plugging the instance
    // into its IRuntimeNpc<TInstance>, without any cast
    public abstract class Npc<TData> : INpc<TData>
        where TData : NpcData
    {
        public virtual void SetupEntity(TData data, EntitySetupContext context)
        {
            var address = context.address;
            address.AddComponent(new NpcTagComponent(data));
            address.AddComponent<PlayerAllyComponent>(new(data.IsPlayerAlly));

            // Only NPCs that can be pushed get a receiver: no PushbackData = never knocked back
            if (data.PushbackData != null)
                address.AddComponent(new KnockbackReceiverComponent(data.PushbackData));
        }
    }
}
