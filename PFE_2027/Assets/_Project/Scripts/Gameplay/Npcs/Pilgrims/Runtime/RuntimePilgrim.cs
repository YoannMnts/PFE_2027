using System;
using Helteix.Tools.Phases;
using CustomECS;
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
        IPhaseListener<CampPhase>
    {
        [SerializeField, BoxGroup("Debugs")]
        private bool isCameraOnPilgrim = true;
        
        [SerializeField, BoxGroup("Debugs")]
        private CinemachineCamera targetCamera;
        
        [SerializeField, BoxGroup("References")]
        private CinemachineTargetGroup targetGroup;

        private Action interaction;
        private CrossRoadGameModeContext gameModeContext;
        
        private CampPhase campPhase;
        private ProtectPilgrimPhase protectPhase;
        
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
            this.Register<CampPhase>();
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            this.Unregister<ProtectPilgrimPhase>();
            this.Unregister<CampPhase>();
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
            //TODO faire le launch de competence
        }
        
        //----------------------- CAMPFIRE ---------------------------
        
        private void CampInteraction()
        {
            if (campPhase.dialogueArea == null)
            {
                return;
            }
            
            campPhase.SetResult(true);
            
            if(campPhase.dialogueArea.TryGet(out IAreaContainer container))
                container.LaunchPhase(campPhase.dialogueArea, gameModeContext).LogExceptionsAndForget();
        }
        
        //--------------------------------------------------

        public void OnPhaseBegin(ProtectPilgrimPhase phase)
        {
            interaction = BattleInteraction;
            protectPhase =  phase;
        }


        public void OnPhaseEnd(ProtectPilgrimPhase phase)
        {
            Debug.Log($"ProtectPhase is finish");
        }

        public void OnPhaseBegin(CampPhase phase)
        {

            interaction = CampInteraction;
            campPhase = phase;
        }

        public void OnPhaseEnd(CampPhase phase)
        {
        }
    }
}
