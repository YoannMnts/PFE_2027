using PFE.Core.ECS;
using PFE.Core.NPCs.Pilgrims;
using PFE.Gameplay.Entities;

namespace PFE.Gameplay.Npcs.Pilgrims
{
    // Stateless pilgrim behaviour, its state (position...) lives in PilgrimInstance
    public partial class Pilgrim : Npc<PilgrimData, PilgrimInstance>
    {
        protected override PilgrimInstance Create(PilgrimData data, NpcInstanceContext context) 
            => new PilgrimInstance(data, context.splineContainer, context.crossRoadGameMode.Players);

        public override void SetupEntity(PilgrimData data, EntityAddress address)
        {
            address.AddComponent<PilgrimTagComponent>(new());
            address.AddComponent<HealthComponent>(new(data.MaxHealth));
            address.AddComponent<PlayerAllyComponent>(new());
        }
    }
}
