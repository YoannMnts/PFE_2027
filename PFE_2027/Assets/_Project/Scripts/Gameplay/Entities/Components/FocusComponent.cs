using CustomECS;
using UnityEngine;

namespace PFE.Gameplay.Entities
{
    // Lock-on of its entity. The body writes requests (input), FocusSystem consumes them and picks the target.
    public struct FocusComponent : IEntityComponent
    {
        // Settings, from PlayerData
        public readonly float radius;
        public readonly float angleWeight;      // cost = angle part * angleWeight + distance part * distanceWeight
        public readonly float distanceWeight;

        public Entity Target { get; private set; }
        public bool IsLocked => Target.IsValid;

        // Requests, cleared by FocusSystem every frame
        public bool ToggleRequested { get; private set; }
        public Vector3 SwitchDirection { get; private set; }   // zero = no switch asked

        public FocusComponent(float radius, float angleWeight, float distanceWeight)
        {
            this.radius = radius;
            this.angleWeight = angleWeight;
            this.distanceWeight = distanceWeight;
            Target = Entity.None;
            ToggleRequested = false;
            SwitchDirection = Vector3.zero;
        }

        public void RequestToggle() => ToggleRequested = true;
        public void RequestSwitch(Vector3 direction) => SwitchDirection = direction;

        public void SetTarget(Entity target) => Target = target;

        public void ClearRequests()
        {
            ToggleRequested = false;
            SwitchDirection = Vector3.zero;
        }
    }
}
