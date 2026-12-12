using CustomECS;
using UnityEngine;

namespace PFE.Gameplay.Entities
{
    // Keeps its entity inside a horizontal circle around the pilgrim.
    // LeashSystem places the circle (Update), the body applies it to its movement (FixedUpdate).
    public struct LeashComponent : IEntityComponent
    {
        public readonly float radius;
        public readonly float pullBackSpeed;

        // False when there is no pilgrim in the World (campfire, dialogue): free movement
        public bool IsActive { get; private set; }
        public Vector3 Center { get; private set; }

        public LeashComponent(float radius, float pullBackSpeed)
        {
            this.radius = radius;
            this.pullBackSpeed = pullBackSpeed;
            IsActive = false;
            Center = Vector3.zero;
        }

        public void SetCenter(Vector3 center)
        {
            Center = center;
            IsActive = true;
        }

        public void Release() => IsActive = false;
    }
}
