using PFE.Core.ECS;
using PFE.Gameplay.CrossRoadGameModes;



namespace PFE.Gameplay.Entities
{
    public interface IRuntimeEntity
    {
        public EntityAddress Address { get; }
        void Connect(CrossRoadGameModeContext context, EntityAddress address);
        void Disconnect();
    }
}