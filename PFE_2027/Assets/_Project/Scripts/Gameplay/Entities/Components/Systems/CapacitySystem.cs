using CustomECS;

namespace PFE.Gameplay.Entities
{
    [UpdateSystem]
    public struct CapacitySystem : ISystem
    {
        private static readonly EntityQuery CapacityContainerQuery = EntityQuery.Base
            .WithAll<CapacityContainerComponent>();
        
        public void OnUpdate(in WorldState worldState, float deltaTime)
        {
            var world = worldState.world;
            
            foreach (var owner in world.Query(CapacityContainerQuery))
            {
                if (!owner.TryGetComponentRef<CapacityContainerComponent>(out ComponentRef<CapacityContainerComponent> containerRef))
                    continue;
                
                ref var container = ref containerRef.GetValue();

                if (!owner.TryGetComponent(out FeYnnTagComponent feYnn))
                {
                    container.RequestCapacity();
                }
                
                if(!container.CapacityRequest)
                    continue;
                    
                container.Timer.Run();
                worldState.RegisterEvent(owner.entity, new CapacityEvent());
                container.ClearRequest();    
            }
        }
    }
}