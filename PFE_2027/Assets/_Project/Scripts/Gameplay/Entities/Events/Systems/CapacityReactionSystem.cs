using CustomECS;
using UnityEngine.Pool;

namespace PFE.Gameplay.Entities
{
    [UpdateSystem(WorldUpdateStage.EventReactions)]
    public struct CapacityReactionSystem : ISystem
    {
        public void OnUpdate(in WorldState worldState, float deltaTime)
        {
            var world = worldState.world;

            using (ListPool<CapacityContainerComponent>.Get(out var capacityOwners))
            {
                foreach (var address in world.Query(worldState.GetEventQuery<CapacityEvent>()))
                {
                    if (address.TryGetComponent<CapacityContainerComponent>(out var ownerCapacity))
                        capacityOwners.Add(ownerCapacity);
                }

                foreach (var owner in capacityOwners)
                {
                    owner.Invoke();
                }
            }        
        }
    }
}