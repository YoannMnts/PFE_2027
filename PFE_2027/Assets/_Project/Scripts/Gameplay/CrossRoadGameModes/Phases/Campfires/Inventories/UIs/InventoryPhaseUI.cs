using System;
using CustomECS;
using Helteix.Tools.Phases.Listeners;
using PFE.Utilities;
using UnityEngine;

namespace PFE.Gameplay.CrossRoadGameModes.Phases.Campfires.Inventories.UIs
{
    public class InventoryPhaseUI : MonoPhaseListener<InventoryPhase>
    {
        [SerializeField]
        private InventoryUIList inventoryUIList;
        
        [SerializeField]
        private CanvasGroup canvasGroup;

        private void Awake()
        {
            canvasGroup.Hide();
        }

        protected override void OnPhaseBegin(InventoryPhase phase)
        {
            base.OnPhaseBegin(phase);
            inventoryUIList.Connect(phase.allCompetences);
            canvasGroup.Show();
        }
        
        
        protected override void OnPhaseEnd(InventoryPhase phase)
        {
            base.OnPhaseEnd(phase);
            inventoryUIList.Disconnect();
            canvasGroup.Hide();
        }
    }
}