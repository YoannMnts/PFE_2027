using PFE.Core.ECS;
using PFE.Gameplay.Scripts.Components;

namespace PFE.Gameplay.Entities
{
    public class FollowSplineSystem : ISystem
    {
        public void OnUpdate(World world, float deltaTime)
        {
            var query = EntityQuery.Base.WithAll<FollowSplineComponent>();
            foreach (var address in world.Query(query))
            {
                if(address.TryGetComponent(out FollowSplineComponent followSpline))
                    followSpline.Tick();
            }
        }
    }
}