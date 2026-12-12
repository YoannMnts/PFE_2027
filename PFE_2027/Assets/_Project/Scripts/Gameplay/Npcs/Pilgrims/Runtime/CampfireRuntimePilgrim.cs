using Helteix.Tools.Phases;
using PFE.Core.Area;
using PFE.Core.Scripts.DataMapping;
using PFE.Gameplay.Areas;
using PFE.Gameplay.CrossRoadGameModes;
using PFE.Gameplay.CrossRoadGameModes.Phases.Campfires;
using PFE.Gameplay.Entities;
using Sirenix.OdinInspector;
using UnityEngine;

namespace PFE.Gameplay.Npcs.Pilgrims
{
    public class CampfireRuntimePilgrim : RuntimePilgrim, IPhaseListener<WaitForRestPhase>
    {
        [SerializeField, BoxGroup("Debugs")]
        private bool isCameraOnPilgrim = true;

        private IAreaData dialogueArea;
        
        protected override void OnEnable()
        {
            base.OnEnable();
            this.Register();
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            this.Unregister();
        }
        
        protected override void OnSetup(CrossRoadGameModeContext context)
        {
            base.OnSetup(context);

            Address.RemoveComponent<LeashCenterTag>();
            
            if (!isCameraOnPilgrim)
                targetCamera.Priority.Value = -1;
        }
        
        public override void LaunchInteract()
        {
            if (dialogueArea.TryGet(out IAreaContainer container))
                container.LaunchPhase(dialogueArea, gameModeContext).LogExceptionsAndForget();
        }
        
        void IPhaseListener<WaitForRestPhase>.OnPhaseBegin(WaitForRestPhase phase)
        {
            dialogueArea = phase.dialogueArea;
        }

        void IPhaseListener<WaitForRestPhase>.OnPhaseEnd(WaitForRestPhase phase)
        {
        }
    }
}