using CustomECS;
using Helteix.Tools.Phases.Listeners;
using UnityEngine;

namespace PFE.Gameplay.CrossRoadGameModes.Phases.Campfires.Inventories.UIs
{
    public class InventoryPhaseUI : MonoPhaseListener<InventoryPhase>
    {
        [SerializeField]
        private InventoryUIList inventoryUIList;
        
        
        
        protected override void OnPhaseBegin(InventoryPhase phase)
        {
            base.OnPhaseBegin(phase);
            inventoryUIList.Connect(phase.allCompetences);
        }

        
        
        protected override void OnPhaseEnd(InventoryPhase phase)
        {
            base.OnPhaseEnd(phase);
        }
    }
}