using CustomECS;
using PFE.Gameplay.CrossRoadGameModes;



namespace PFE.Gameplay.Entities
{
    public interface IRuntimeEntity
    {
        public EntityAddress Address { get; }
        public void SetActive();
        void Bind(CrossRoadGameModeContext context, EntityAddress address);
        void Unbind();
    }
}