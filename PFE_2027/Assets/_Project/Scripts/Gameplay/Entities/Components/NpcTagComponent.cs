using CustomECS;
using PFE.Core.Characters;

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