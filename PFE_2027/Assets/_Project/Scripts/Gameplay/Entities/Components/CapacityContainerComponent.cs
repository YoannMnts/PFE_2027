using CustomECS;
using PFE.Core.Characters.Pilgrims;
using PFE.Core.Fight.Competences;
using PFE.Gameplay.CrossRoadGameModes;

namespace PFE.Gameplay.Entities
{
    public struct CapacityContainerComponent : IEntityComponent
    {
        public CompetenceData[] CompetenceData { get; private set; }
        private CompetenceData currentCompetenceData;

        public CapacityContainerComponent(CompetenceData[] competenceData)
        {
            CompetenceData = competenceData;
            currentCompetenceData = null;
        }

        public bool TryGetCurrentCompetence(out CompetenceData competenceData)
        {
            if (currentCompetenceData == null)
            {
                competenceData = null;
                return false;
            }
            
            competenceData = currentCompetenceData;
            return true;
        }

        //méthode pour le coffre et autres
        public void SetCurrentCompetence(in CompetenceData newCompetence)
        {
            currentCompetenceData = newCompetence;
        }
        
    }
}