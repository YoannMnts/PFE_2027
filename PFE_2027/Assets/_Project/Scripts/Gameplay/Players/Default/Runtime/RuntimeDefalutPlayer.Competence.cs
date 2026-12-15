using CustomECS;
using PFE.Gameplay.Entities;

namespace PFE.Gameplay.Players.Default
{
    public partial class RuntimeDefaultPlayer
    {
        private static readonly EntityQuery CapacityContainerQuery = EntityQuery.Base
            .WithAll<FeYnnTagComponent>()
            .WithAll<CapacityContainerComponent>();
        
        
        public void LaunchCompetence()
        {
            foreach (var launcherAddress in World.Query(CapacityContainerQuery))
            {
                if(!launcherAddress.TryGetComponentRef<CapacityContainerComponent>(out var containerRef)
                   || !launcherAddress.TryGetComponentRef<FeYnnTagComponent>(out var ownerCapacityRef))
                    continue;

                var containerComponent = containerRef.GetValue();
                containerComponent.RequestInteract();
                
            }
            
            
            
            
        }
        
    }
}