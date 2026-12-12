using CustomECS;
using PFE.Gameplay.Scripts.Components;

namespace PFE.Gameplay.Entities
{
    
    [UpdateSystem(order: 5)]
    public struct FollowTargetSystem : ISystem
    {
        public void OnUpdate(in WorldState worldState, float deltaTime)
        {
            var world = worldState.world;

            var moveEntityQuery = EntityQuery.Base
                .WithAll<FollowTargetComponent>()
                .WithAll<AIMovementComponent>();
            
            foreach (var address in world.Query(moveEntityQuery))
            {
                if(!address.TryGetComponent<FollowTargetComponent>(out var followTarget))
                    continue;
                
                if(!address.TryGetComponentRef<AIMovementComponent>(out var aiMovementRef))
                    continue;
                
                if(!followTarget.HasTarget)
                    continue;
                
                var targetAddress = new EntityAddress(world, followTarget.Target);
                
                if(!targetAddress.TryGetComponent<PositionComponent>(out var targetPosition))
                    continue;

                ref var aiMovement = ref aiMovementRef.GetValue();
                aiMovement.SetGoal(targetPosition.CurrentPosition);
            }
        }
    }
}