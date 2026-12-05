using System;
using PFE.Core.ECS;
using PFE.Core.ECS.Attributes;
using PFE.Gameplay.Scripts.Components;

namespace PFE.Gameplay.Entities
{
    [UpdateIn(LoopType.Update)]
    public class PendingNpcSystem : ISystem
    {
        public static event Action<Entity> OnNpcActivate;
        
        public void OnUpdate(World world, float deltaTime)
        {
            var query = EntityQuery.Base.WithAll<PendingNpcComponent>();
            var watchedEntityQuery = EntityQuery.Base.WithAll<FeYnnTagComponent>().WithAll<FollowSplineComponent>();
            
            foreach (var watchedEntity in world.Query(watchedEntityQuery))
            {
                if (!watchedEntity.TryGetComponent<FollowSplineComponent>(out var followSpline))
                    continue;
                
                foreach (var otherAddress in world.Query(query))
                {
                    if(!otherAddress.TryGetComponent(out PendingNpcComponent pending))
                        continue;

                    if (pending.progressionGoal <= followSpline.Progression)
                    {
                        otherAddress.ScheduleRemoveComponent<PendingNpcComponent>();
                        otherAddress.Activate();
                        OnNpcActivate?.Invoke(otherAddress.entity);
                    }
                }
            }
        }
    }
}