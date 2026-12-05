using PFE.Core.Curves;
using PFE.Core.ECS;
using PFE.Core.ECS.Attributes;
using UnityEngine;

namespace PFE.Gameplay.Entities
{
    // Update rather than FixedUpdate: the slide is applied every frame by the runtime (NavMeshAgent.Move)
    [UpdateIn(LoopType.Update)]
    public class KnockbackSystem : ISystem
    {
        public void OnUpdate(World world, float deltaTime)
        {
            var query = EntityQuery.Base.WithAll<KnockbackComponent>();
            foreach (var address in world.Query(query))
            {
                if (!address.TryGetComponentRef<KnockbackComponent>(out var knockbackRef))
                    continue;

                ref var knockback = ref knockbackRef.GetValue();

                if (knockback.IsFinished)
                {
                    // Over once the runtime applied its last displacement
                    if (!knockback.HasPendingDisplacement)
                        address.ScheduleRemoveComponent<KnockbackComponent>();
                    continue;
                }

                // Part of the curve covered this frame: the total always ends exactly on 'distance'
                float previous = knockback.Elapsed;
                float elapsed = Mathf.Min(previous + deltaTime, knockback.duration);
                float fraction = knockback.curve.EvaluateProgressDelta(previous, elapsed);
                knockback.Advance(elapsed, knockback.direction * (fraction * knockback.distance));
            }
        }
    }
}
