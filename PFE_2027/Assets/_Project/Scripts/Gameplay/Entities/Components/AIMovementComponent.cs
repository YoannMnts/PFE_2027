using PFE.Core.Scripts.DataMapping;
using UnityEngine;
using PFE.Core.ECS;
using PFE.Core.NPCs;
using PFE.Gameplay.Npcs;

namespace PFE.Gameplay.Entities
{
    public struct AIMovementComponent : IEntityComponent
    {
        public Vector3 TargetPosition { get; private set; }
        public Vector3 Goal { get; private set; }

        public void SetGoal(NpcData data, Vector3 goal)
        {
            Goal = goal;
            
            if(!data.TryGet<INpcContainer>(out var container))
            {
                TargetPosition = goal;
                return;
            }
            
            //TargetPosition = container.RedirectTargetPosition(data, this, goal);
        }
    }
}