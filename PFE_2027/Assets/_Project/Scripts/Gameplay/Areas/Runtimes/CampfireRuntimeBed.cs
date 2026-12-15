using Helteix.Tools.Phases;
using Helteix.Tools.Phases.Listeners;
using PFE.Gameplay.CrossRoadGameModes.Phases.Campfires;
using PFE.Gameplay.Interactions;
using UnityEngine;

namespace PFE.Gameplay.Areas
{
    public class CampfireRuntimeBed : RuntimeInteractableObject, IPhaseListener<WaitForRestPhase>
    {
        private WaitForRestPhase current;

        protected override void OnEnable()
        {
            base.OnEnable();
            this.Register<WaitForRestPhase>();
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            this.Unregister<WaitForRestPhase>();
        }

        void IPhaseListener<WaitForRestPhase>.OnPhaseBegin(WaitForRestPhase phase)
        {
            current = phase;
        }

        void IPhaseListener<WaitForRestPhase>.OnPhaseEnd(WaitForRestPhase phase)
        {
            current = null;
        }

        public override void LaunchInteract()
        {
            current?.SetResult(true);
        }
    }
}