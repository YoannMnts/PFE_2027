using PFE.Core.ECS;
using PFE.Gameplay.Scripts.Components;

namespace PFE.Gameplay.Entities
{
    public class PendingNpcSystem : ISystem
    {
        public void OnUpdate(World world, float deltaTime)
        {
            var query = EntityQuery.Base.WithAll<PendingNpcComponent>();
            foreach (var address in world.Query(query))
            {
                if(!address.TryGetComponent(out PendingNpcComponent component))
                    continue;
                
                //component.Tick();
            }
        }
    }
}