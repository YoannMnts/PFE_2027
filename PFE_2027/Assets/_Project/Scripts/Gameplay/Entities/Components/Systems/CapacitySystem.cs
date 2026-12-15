using CustomECS;

namespace PFE.Gameplay.Entities
{
    public struct CapacitySystem : ISystem
    {
        //launcher => celui qui lance
        private static readonly EntityQuery CapacityLauncherQuery = EntityQuery.Base
            .WithAll<PlayerTagComponent>();
        
        //cible => celui qui est interactible
        private static readonly EntityQuery CapacityContainerQuery = EntityQuery.Base
            .WithAll<FeYnnTagComponent>()
            .WithAll<CapacityContainerComponent>();
        
        
        public void OnUpdate(in WorldState worldState, float deltaTime)
        {
            var world = worldState.world;

            foreach (var launcherAddress in world.Query(CapacityLauncherQuery))
            {
                //douane de recheck
                if(!launcherAddress.TryGetComponentRef<PlayerTagComponent>(out var capacityLauncherRef))
                    continue;
                
                //LOGIC SUR LE PLAYER
                //is input is press && timer = 1

                Entity entity = capacityLauncherRef.entity;

                foreach (var containerAddress in world.Query(CapacityContainerQuery))
                {
                    if(!containerAddress.TryGetComponentRef<CapacityContainerComponent>(out var containerRef)
                           || !containerAddress.TryGetComponentRef<FeYnnTagComponent>(out var ownerCapacityRef))
                        continue;
                    
                    ref var capacityLauncher = ref containerRef.GetValue();
                    Entity pilgrim = containerAddress.entity;
                    
                    if(!capacityLauncher.CapacityRequest)
                        continue;
                    
                    capacityLauncher.Timer.Run();
                    worldState.RegisterEvent(pilgrim, new InteractedEvent());
                    capacityLauncher.ClearRequest();    
                }
            }
        }
    }
}