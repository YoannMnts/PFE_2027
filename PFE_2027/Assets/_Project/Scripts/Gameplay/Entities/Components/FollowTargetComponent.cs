using PFE.Core.ECS;

namespace PFE.Gameplay.Scripts.Components
{
    public struct FollowTargetComponent : IEntityComponent
    {
        public Entity Target { get; private set; }
        public bool HasTarget => Target.IsValid;

        public FollowTargetComponent(Entity target)
        {
            Target = target;
        }

        public void AssignTarget(Entity newTarget)
        {
            if (!newTarget.IsValid)
                return;
            
            Target = newTarget;
        }
    }
}