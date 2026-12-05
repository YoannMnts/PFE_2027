using PFE.Core.ECS;
using PFE.Core.ECS.Attributes;
using PFE.Gameplay.Scripts.Components;

namespace PFE.Gameplay.Entities
{
    [UpdateIn(LoopType.LateUpdate)]
    public class FollowTargetSystem : ISystem
    {
        public void OnUpdate(World world, float deltaTime)
        {
            var moveEntityQuery = EntityQuery.Base.WithAll<FollowTargetComponent>().WithAll<AIMovementComponent>();
            
            foreach (var moveableAddress in world.Query(moveEntityQuery))
            {
                if(!moveableAddress.TryGetComponent<FollowTargetComponent>(out var followTarget))
                    continue;
                
                if(!moveableAddress.TryGetComponentRef<AIMovementComponent>(out var aiMovementRef))
                    continue;
                
                if(!followTarget.HasTarget)
                    continue;
                
                var targetAddress = new EntityAddress(world, followTarget.Target);
                
                if(!targetAddress.TryGetComponent<AIMovementComponent>(out var targetMovement))
                    continue;

                ref var aiMovement = ref aiMovementRef.GetValue();
                aiMovement.SetGoal(targetMovement.CurrentPosition);
            }
        }
    }
}