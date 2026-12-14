using CustomECS;
using UnityEngine;

namespace PFE.Gameplay.Entities
{
    public struct AIMovementComponent : IEntityComponent
    {
        // Where the NPC wants to go, computed by a system (FollowSplineSystem, later FollowTargetSystem...)
        public Vector3 Goal { get; private set; }

        // Where the NPC actually goes, sent to its behavior graph. Equal to the goal until something redirects it
        public Vector3 TargetPosition { get; private set; }


        public void SetGoal(Vector3 goal)
        {
            Goal = goal;
            TargetPosition = goal;
        }
    }
}
