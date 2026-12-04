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
            var feYnnQuery = EntityQuery.Base.WithAll<FeYnnTagComponent>().WithAll<FollowSplineComponent>();

            foreach (var feYnn in world.Query(feYnnQuery))
            {
                if (!feYnn.TryGetComponent<FollowSplineComponent>(out var followSpline))
                    continue;
                
                foreach (var otherAddress in world.Query(query))
                {
                    if(!otherAddress.TryGetComponent(out PendingNpcComponent pending))
                        continue;

                    if (pending.progressionGoal <= followSpline.Progression)
                    {
                        world.ScheduleRemoveComponent<PendingNpcComponent>(otherAddress.entity);
                        otherAddress.Activate();
                        OnNpcActivate?.Invoke(otherAddress.entity);
                    }
                }
            }
        }
    }
}