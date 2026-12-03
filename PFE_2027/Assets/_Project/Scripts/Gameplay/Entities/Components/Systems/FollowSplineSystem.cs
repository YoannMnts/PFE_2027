using PFE.Core.ECS;
using PFE.Core.ECS.Attributes;
using PFE.Gameplay.Scripts.Components;

namespace PFE.Gameplay.Entities
{
    [UpdateIn(LoopType.FixedUpdate)]
    public class FollowSplineSystem : ISystem
    {
        public void OnUpdate(World world, float deltaTime)
        {
            var query = EntityQuery.Base.WithAll<FollowSplineComponent>();
            foreach (var address in world.Query(query))
            {
            }
        }
    }
}