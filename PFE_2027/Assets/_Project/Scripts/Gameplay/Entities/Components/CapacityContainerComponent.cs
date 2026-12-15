using CustomECS;
using PFE.Core.Characters.Pilgrims;
using PFE.Core.Fight.Competences;
using PFE.Gameplay.CrossRoadGameModes;
using PFE.Utilities.Timers;

namespace PFE.Gameplay.Entities
{
    public struct CapacityContainerComponent : IEntityComponent
    {
        private CompetenceData[] competenceData;
        private CompetenceData currentCompetenceData;

        public Timer Timer {  get; private set; }
        
        public bool CapacityRequest { get; private set; }


        public CapacityContainerComponent(CompetenceData[] competenceData)
        {
            this.competenceData = competenceData;
            currentCompetenceData = null;
            CapacityRequest = false;
            Timer = null;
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
            Timer = new Timer(currentCompetenceData.ChargeDuration);
        }
        
        
        public void RequestInteract() => CapacityRequest = Timer.IsFinish;
        public void ClearRequest() => CapacityRequest = false;
        
    }
}