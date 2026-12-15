using CustomECS;
using Helteix.ChanneledProperties;
using PFE.Core.Characters;

namespace PFE.Gameplay.Scripts.Components
{
    public readonly struct NpcTagComponent : IEntityComponent
    {
        public readonly NpcData npcData;
        public readonly ChannelKey key;

        public NpcTagComponent(NpcData npcData)
        {
            this.npcData = npcData;
            key = ChannelKey.GetUniqueChannelKey();
        }
    }
}