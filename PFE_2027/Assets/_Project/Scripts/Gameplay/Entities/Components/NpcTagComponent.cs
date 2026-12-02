using PFE.Core.ECS;
using PFE.Core.NPCs;

namespace PFE.Gameplay.Scripts.Components
{
    public readonly struct NpcTagComponent : IEntityComponent
    {
        public readonly NpcData npcData;

        public NpcTagComponent(NpcData npcData)
        {
            this.npcData = npcData;
        }
    }
}