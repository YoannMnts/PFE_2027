using Helteix.Tools.Phases;
using PFE.Gameplay.CrossRoadGameModes;
using PFE.Gameplay.CrossRoadGameModes.Phases.Battles;
using PFE.Gameplay.Scripts.Components;
using Sirenix.OdinInspector;
using UnityEngine;

namespace PFE.Gameplay.Npcs.Pilgrims
{
    public class DefaultRuntimePilgrim : RuntimePilgrim, IPhaseListener<ProtectPilgrimPhase>
    {
        private ProtectPilgrimPhase protectPhase;
        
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
        
        public override void LaunchInteract()
        {
            if(!Address.TryGetComponent<FollowSplineComponent>(out var followSpline))
                return;
            
            if(followSpline.Progression >= .98f)
                protectPhase.SetResult(true);
        }
        
        public void OnPhaseBegin(ProtectPilgrimPhase phase)
        {
            protectPhase =  phase;
        }

        void IPhaseListener<ProtectPilgrimPhase>.OnPhaseEnd(ProtectPilgrimPhase phase)
        {
        }
    }
}