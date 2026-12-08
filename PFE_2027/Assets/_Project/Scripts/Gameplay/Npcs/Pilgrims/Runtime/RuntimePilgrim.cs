using System;
using Helteix.Tools.Phases;
using CustomECS;
using PFE.Core.Area;
using Sirenix.OdinInspector;
using Unity.Cinemachine;
using UnityEngine;
using PFE.Core.NPCs.Pilgrims;
using PFE.Core.Scripts.DataMapping;
using PFE.Gameplay.Areas;
using PFE.Gameplay.CrossRoadGameModes.Phases.Campfires.Dialogues;
using PFE.Gameplay.CrossRoadGameModes;
using PFE.Gameplay.CrossRoadGameModes.Phases.Battles;
using PFE.Gameplay.CrossRoadGameModes.Phases.Campfires;
using PFE.Gameplay.Entities;
using PFE.Gameplay.Interactions;
using PFE.Gameplay.Scripts.Components;

namespace PFE.Gameplay.Npcs.Pilgrims
{
    public class RuntimePilgrim : RuntimeNpc, IInteractable,
        IPhaseListener<ProtectPilgrimPhase>, 
        IPhaseListener<WaitForRestPhase>
    {
        [SerializeField, BoxGroup("Debugs")]
        private bool isCameraOnPilgrim = true;
        
        [SerializeField, BoxGroup("Debugs")]
        private CinemachineCamera targetCamera;
        
        [SerializeField, BoxGroup("References")]
        private CinemachineTargetGroup targetGroup;

        private Action interaction;
        private CrossRoadGameModeContext gameModeContext;
        
        private ProtectPilgrimPhase protectPhase;
        private IAreaData dialogueArea;

        //--------------------------------------------------
        
        protected override void OnSetup(CrossRoadGameModeContext context)
        {
            base.OnSetup(context);
            gameModeContext = context;
            
            if (!isCameraOnPilgrim)
                targetCamera.Priority.Value = -1;
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            this.Register<ProtectPilgrimPhase>();
            this.Register<WaitForRestPhase>();
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            this.Unregister<ProtectPilgrimPhase>();
            this.Unregister<WaitForRestPhase>();
        }
        
        //--------------------------------------------------

        public void AddMemberToCmGroup(Transform member, float weight = 0, float radius = 0)
        {
            targetGroup.AddMember(member, weight, radius);
        }
        public void RemoveMemberFromCmGroup(Transform member)
        {
            targetGroup.RemoveMember(member);
        }

        //--------------------------------------------------
        
        public void LaunchInteract()
        {
            interaction?.Invoke();
        }
        
        //----------------------- BATTLE ---------------------------
        
        private void BattleInteraction()
        {
            if(!Address.TryGetComponent<FollowSplineComponent>(out var followSpline))
                return;
            
            if(followSpline.Progression >= .98f)
                protectPhase.SetResult(true);
        }
        
        //----------------------- CAMPFIRE ---------------------------
        
        private void CampInteraction()
        {
            if (dialogueArea.TryGet(out IAreaContainer container))
                container.LaunchPhase(dialogueArea, gameModeContext).LogExceptionsAndForget();
            
        }
        
        //--------------------------------------------------

        public void OnPhaseBegin(ProtectPilgrimPhase phase)
        {
            interaction = BattleInteraction;
            protectPhase =  phase;
        }


        void IPhaseListener<ProtectPilgrimPhase>.OnPhaseEnd(ProtectPilgrimPhase phase)
        {
        }

        void IPhaseListener<WaitForRestPhase>.OnPhaseBegin(WaitForRestPhase phase)
        {

            interaction = CampInteraction;
            dialogueArea = phase.dialogueArea;
        }

        void IPhaseListener<WaitForRestPhase>.OnPhaseEnd(WaitForRestPhase phase)
        {
        }
    }
}
