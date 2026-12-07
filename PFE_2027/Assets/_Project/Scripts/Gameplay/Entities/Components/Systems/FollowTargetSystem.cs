using PFE.Core.ECS;
using PFE.Core.ECS.Attributes;
using PFE.Gameplay.Scripts.Components;

namespace PFE.Gameplay.Entities
{
    
    [UpdateSystem(order: 5)]
    public struct FollowTargetSystem : ISystem
    {
        public void OnUpdate(in WorldState worldState, float deltaTime)
        {
            var world = worldState.world;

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