using CustomECS;
using Helteix.ChanneledProperties;


namespace PFE.Gameplay.Entities
{
    public struct PlayerTagComponent : IEntityComponent
    {
        public ChannelKey playerKey;
        
        public PlayerTagComponent(ChannelKey playerKey) => this.playerKey = playerKey;
    }
}