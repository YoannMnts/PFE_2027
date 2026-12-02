using PFE.Core.ECS;
using PFE.Core.NPCs.Pilgrims;
using PFE.Gameplay.Entities;
using PFE.Gameplay.Scripts.NPCs;
using UnityEngine;

namespace PFE.Gameplay.Npcs.Pilgrims
{
    // Stateless pilgrim behaviour, its state (position...) lives in PilgrimInstance
    public partial class Pilgrim : Npc<PilgrimData>
    {
        public override void SetupEntity(PilgrimData data, EntitySetupContext context)
        {
            base.SetupEntity(data, context);

            var address = context.address;
            address.AddComponent<PilgrimTagComponent>(new(data));
            address.AddComponent<HealthComponent>(new(data.MaxHealth));
            address.AddComponent<PlayerAllyComponent>(new(data));
            address.AddComponent(new AIMovementComponent());
        }

        public override Vector3 RedirectTargetPosition(PilgrimData data, EntityAddress address, Vector3 goal)
        {
            return goal;
        }
    }
}
