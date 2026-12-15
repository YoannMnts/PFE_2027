using CustomECS;
using UnityEngine;

namespace PFE.Gameplay.Entities
{
    [UpdateSystem]
    public struct InteractSystem : ISystem
    {
        //launcher => celui qui lance
        private static readonly EntityQuery InteractLauncherQuery = EntityQuery.Base
            .WithAll<PositionComponent>()
            .WithAll<InteractLauncherComponent>();
        
        //cible => celui qui est interactible
        private static readonly EntityQuery InteractableQuery = EntityQuery.Base
            .WithAll<PositionComponent>()
            .WithAll<InteractableTagComponent>();

        public void OnUpdate(in WorldState worldState, float deltaTime)
        {
            var world = worldState.world;
            
            foreach (var launcherAddress in world.Query(InteractLauncherQuery))
            {
                if(!launcherAddress.TryGetComponentRef<InteractLauncherComponent>(out var interactLauncherRef)
                   || !launcherAddress.TryGetComponent<PositionComponent>(out var launcherPosition))
                   continue;
                
                ref var interactLauncher = ref interactLauncherRef.GetValue();
                
                Entity nearestEntity = Entity.None;
                float nearestSqrDistance = interactLauncher.interactRadius * interactLauncher.interactRadius;
                
                foreach (var interactableAddress in world.Query(InteractableQuery, true))
                {
                    if(!interactableAddress.TryGetComponent<PositionComponent>(out var interactablePosition))
                        continue;

                    var sqrDistance = (interactablePosition.CurrentPosition - launcherPosition.CurrentPosition).sqrMagnitude;
                    
                    if(sqrDistance > nearestSqrDistance)
                        continue;
                    
                    nearestSqrDistance = sqrDistance;
                    nearestEntity = interactableAddress.entity;
                }
                
                interactLauncher.SetTarget(nearestEntity);
                
                if(interactLauncher.InteractRequest && nearestEntity.IsValid)
                    worldState.RegisterEvent(nearestEntity, new InteractedEvent());
                
                interactLauncher.ClearRequest();    
            }
        }
    }
}