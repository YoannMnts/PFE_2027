

using UnityEngine;
using PFE.Core.ECS;
using PFE.Core.NPCs.Enemy;
using PFE.Gameplay.Entities;
using PFE.Gameplay.Scripts.Components;
using PFE.Gameplay.Scripts.NPCs;

namespace PFE.Gameplay.Npcs.Enemies
{
    public abstract class Enemy<TData> : Npc<TData> where TData : EnemyData
    {
        public override void SetupEntity(TData data, EntitySetupContext context)
        {
            base.SetupEntity(data, context);
            
            var address = context.address;
            address.AddComponent(new HealthComponent(data.MaxHealth));
            address.AddComponent(new FollowTargetComponent(Entity.None));
            address.AddComponent(new FocusableTagComponent(null));
            
            AddSpecificComponent(data, address);
        }

        protected virtual void AddSpecificComponent(TData data, EntityAddress address){} 
    }
}
