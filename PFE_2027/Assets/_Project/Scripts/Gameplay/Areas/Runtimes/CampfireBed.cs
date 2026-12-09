using Helteix.Tools.Phases.Listeners;
using PFE.Gameplay.CrossRoadGameModes.Phases.Campfires;
using PFE.Gameplay.Interactions;
using UnityEngine;

namespace PFE.Gameplay.Areas
{
    public class CampfireBed : MonoPhaseListener<WaitForRestPhase>, IInteractable
    {
        private WaitForRestPhase current;

        protected override void OnPhaseBegin(WaitForRestPhase phase)
        {
            base.OnPhaseBegin(phase);
            
            current = phase;
        }

        protected override void OnPhaseEnd(WaitForRestPhase phase)
        {
            base.OnPhaseEnd(phase);
            
            current = null;
        }

        public void LaunchInteract()
        {
            current?.SetResult(true);
        }
    }
}