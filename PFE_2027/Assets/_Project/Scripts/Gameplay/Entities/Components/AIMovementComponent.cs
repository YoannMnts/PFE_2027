using UnityEngine;
using PFE.Core.ECS;

namespace PFE.Gameplay.Entities
{
    public struct AIMovementComponent : IEntityComponent
    {
        // Where the NPC is, written by its runtime every frame (runtime -> logic)
        public Vector3 CurrentPosition { get; private set; }

        // Where the NPC wants to go, computed by a system (FollowSplineSystem, later FollowTargetSystem...)
        public Vector3 Goal { get; private set; }

        // Where the NPC actually goes, sent to its behavior graph. Equal to the goal until something redirects it
        public Vector3 TargetPosition { get; private set; }

        public void UpdateCurrentPosition(Vector3 position) => CurrentPosition = position;

        public void SetGoal(Vector3 goal)
        {
            Goal = goal;
            TargetPosition = goal;
        }
    }
}
