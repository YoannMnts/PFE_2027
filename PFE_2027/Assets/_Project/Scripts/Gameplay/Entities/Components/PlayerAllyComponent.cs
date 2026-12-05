using PFE.Core.ECS;
using PFE.Core.NPCs;



namespace PFE.Gameplay.Entities
{
    public struct PlayerAllyComponent : IEntityComponent
    {
        public readonly bool isPlayerAlly;
        public PlayerAllyComponent(bool isPlayerAlly)
        {
            this.isPlayerAlly = isPlayerAlly;
        }
    }
}