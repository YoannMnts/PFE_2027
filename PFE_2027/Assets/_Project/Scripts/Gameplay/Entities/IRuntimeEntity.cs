using PFE.Core.ECS;
using PFE.Gameplay.CrossRoadGameModes;



namespace PFE.Gameplay.Entities
{
    public interface IRuntimeEntity
    {
        public EntityAddress Address { get; }
        public void SetActive();
        void Connect(CrossRoadGameModeContext context, EntityAddress address);
        void Disconnect();
    }
}