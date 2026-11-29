using PFE.Core.ECS;
using PFE.Core.NPCs;
using PFE.Core.NPCs.Pilgrims;



namespace PFE.Gameplay.Entities
{
    public struct PilgrimTagComponent : IEntityComponent
    {
        public readonly PilgrimData data;

        public PilgrimTagComponent(NpcData data)
        {
            if (data is PilgrimData pilgrimData)
            {
                this.data = pilgrimData;
                return;
            }
            
            this.data = null;
        }
    }
}