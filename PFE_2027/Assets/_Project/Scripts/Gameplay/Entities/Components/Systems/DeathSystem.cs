using CustomECS;

namespace PFE.Gameplay.Entities
{
    [UpdateSystem]
    public struct DeathSystem : ISystem
    {
        public void OnUpdate(in WorldState worldState, float deltaTime)
        {
            var query = EntityQuery.Base.WithAll<HealthComponent>().Without<DeadEntityTagComponent>();

            foreach (var address in worldState.world.Query(query))
            {
                if(!address.TryGetComponent<HealthComponent>(out var healthComponent))
                    continue;
                
                if(healthComponent.Current > 0)
                    continue;
                
                address.AddComponent(new DeadEntityTagComponent());
                
                worldState.RegisterEvent(address.entity, new DeathEvent());
            }
        }
    }
}