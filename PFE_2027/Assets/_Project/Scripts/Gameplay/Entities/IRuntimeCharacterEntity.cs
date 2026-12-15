using CustomECS;
using PFE.Gameplay.CrossRoadGameModes;



namespace PFE.Gameplay.Entities
{
    public interface IRuntimeCharacterEntity : IRuntimeEntity
    {
        public void SetActive();
        void Bind(CrossRoadGameModeContext context, EntityAddress address);
        void Unbind();
    }
}