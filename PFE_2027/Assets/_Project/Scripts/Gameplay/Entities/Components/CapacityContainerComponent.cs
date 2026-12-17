using System;
using CustomECS;
using PFE.Core.Characters.Pilgrims;
using PFE.Core.Fight.Competences;
using PFE.Gameplay.CrossRoadGameModes;
using PFE.Utilities.Timers;
using UnityEngine;

namespace PFE.Gameplay.Entities
{
    public struct CapacityContainerComponent : IEntityComponent
    {
        private CompetenceData[] competenceData;
        private CompetenceData currentCompetenceData;

        public Timer Timer {  get; private set; }
        public bool CapacityRequest { get; private set; }

        private Action<CompetenceData> onCompetenceLaunch;


        public CapacityContainerComponent(CompetenceData[] competenceData)
        {
            this.competenceData = competenceData;
            currentCompetenceData = null;
            Timer = null;
            CapacityRequest = false;
            onCompetenceLaunch = null;
            
            SetCurrentCompetence(competenceData[0]);
        }

        public void SetCapacityAction(Action<CompetenceData> onCapacityEvent)
        {
            this.onCompetenceLaunch = onCapacityEvent;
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

        //méthode pour le COFFRE
        public void SetCurrentCompetence(in CompetenceData newCompetence)
        {
            currentCompetenceData = newCompetence;
            Timer = new Timer(currentCompetenceData.ChargeDuration);
        }
        
        public void Invoke()
        {
            if (!TryGetCurrentCompetence(out CompetenceData competence))
            {
                Debug.Log($"[CCC] the capacity was not found");
                return;
            }
            Debug.Log($"[CCC] the capacity was found");

            onCompetenceLaunch?.Invoke(competence);
        }

        public void RequestCapacity() => CapacityRequest = Timer.IsFinish;
        public void ClearRequest() => CapacityRequest = false;
        
    }
}