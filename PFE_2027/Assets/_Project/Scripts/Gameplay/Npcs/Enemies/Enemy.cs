

using UnityEngine;
using PFE.Core.ECS;
using PFE.Core.NPCs.Enemy;
using PFE.Gameplay.Entities;
using PFE.Gameplay.Npcs.Pilgrims;

namespace PFE.Gameplay.Npcs.Enemies
{
    public abstract class Enemy<TData> : Npc<TData, EnemyInstance> where TData : EnemyData
    {
        // The pilgrim is spawned first by the NpcGenerator: already in the manager here
        protected override EnemyInstance Create(TData data, NpcInstanceContext context)
        {
            context.npcManager.TryGetFirstInstance(out PilgrimInstance instance);
            return new EnemyInstance(data, instance);
        }

        public override void SetupEntity(TData data, EntityAddress address)
        {
            address.AddComponent<HealthComponent>(new(data.MaxHealth));
            address.AddComponent<EnemyTagComponent>(new());
            
            AddSpecificComponent(data, address);
        }

        protected virtual void AddSpecificComponent(TData data, EntityAddress address){}

        public override void Dying(TData data)
        {
            // the runtime handles destruction through the instance's OnDeath event
            Debug.Log($"[Enemy] '{data.Name}' died.");
        }
    }
}
