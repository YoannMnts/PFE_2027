using PFE.Gameplay.Scripts.Components;
using UnityEngine;
using CustomECS;
using PFE.Core.Characters;
using PFE.Gameplay.Entities;
using PFE.Gameplay.Scripts.NPCs;

namespace PFE.Gameplay.Npcs
{
    // Default behaviour shared by every NPC (stateless: the state lives in the instance)
    // TInstance is known at compile time here, so the behaviour is the one plugging the instance
    // into its IRuntimeNpc<TInstance>, without any cast
    public abstract class Npc<TData> : Character<TData>
        where TData : NpcData
    {
        public override void SetupEntity(TData data, EntitySetupContext context)
        {
            base.SetupEntity(data, context);
            
            var address = context.address;
            address.AddComponent(new NpcTagComponent(data));
            address.AddComponent<PlayerAllyComponent>(new(data.IsPlayerAlly));
        }
    }
}
