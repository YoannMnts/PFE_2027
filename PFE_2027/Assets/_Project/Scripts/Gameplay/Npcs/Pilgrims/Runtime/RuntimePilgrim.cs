using System;
using Helteix.Tools.Phases;
using CustomECS;
using PFE.Core.Area;
using Sirenix.OdinInspector;
using Unity.Cinemachine;
using UnityEngine;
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
    public abstract class RuntimePilgrim : RuntimeNpc
    {
        [SerializeField, BoxGroup("Debugs")] 
        protected CinemachineCamera targetCamera;
        
        [SerializeField, BoxGroup("References")]
        protected CinemachineTargetGroup targetGroup;

        protected CrossRoadGameModeContext gameModeContext;

        //--------------------------------------------------

        public override void Bind(CrossRoadGameModeContext context, EntityAddress address)
        {
            base.Bind(context, address);
            gameModeContext = context;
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

        public abstract override void LaunchInteract();
    }
}
