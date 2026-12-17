using CustomECS;
using PFE.Gameplay.Entities;
using UnityEngine;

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

                ref var containerComponent = ref containerRef.GetValue();
                containerComponent.RequestCapacity();
                Debug.Log($"[RuntimePlayerCompetence] the capacity is requested for {ownerCapacityRef.GetValue()} or {containerRef.GetValue()} owner");

            }
        }
        
    }
}