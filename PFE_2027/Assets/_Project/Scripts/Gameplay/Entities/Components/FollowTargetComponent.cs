using CustomECS;
using Helteix.ChanneledProperties;
using Helteix.ChanneledProperties.Priorities;

namespace PFE.Gameplay.Scripts.Components
{
    public readonly struct FollowTargetComponent : IEntityComponent
    {
        private readonly Priority<Entity> targetPriority;

        public FollowTargetComponent(Entity target)
        {
            targetPriority = new Priority<Entity>(target);
        }

        public bool TryGetTarget(out Entity target)
        {
            if (!targetPriority.Value.IsValid)
            {
                target = Entity.None;
                return false;
            }
            
            target = targetPriority.Value;
            return true;
        }

        public void AssignTarget(ChannelKey key, Entity entity, PriorityTags priority = PriorityTags.Default)
        {
            if (targetPriority.HasChannel(key))
            {
                targetPriority.Write(key, entity);
                return;
            }
            
            targetPriority.AddPriority(key, priority, entity);
        }
    }
}