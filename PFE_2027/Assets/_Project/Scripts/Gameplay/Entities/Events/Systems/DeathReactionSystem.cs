using CustomECS;
using UnityEngine.Pool;

namespace PFE.Gameplay.Entities
{
    [UpdateSystem(WorldUpdateStage.EventReactions)]
    public struct DeathReactionSystem : ISystem
    {
        public void OnUpdate(in WorldState worldState, float deltaTime)
        {
            var world = worldState.world;

            using (ListPool<HealthComponent>.Get(out var deadEntityHealth))
            {
                foreach (var deadEntity in world.Query(worldState.GetEventQuery<DeathEvent>()))
                {
                    if(!deadEntity.TryGetComponent<HealthComponent>(out var healthComponent))
                        continue;
                    
                    deadEntityHealth.Add(healthComponent);
                }

                foreach (var healthComponent in deadEntityHealth)
                {
                    healthComponent.InvokeDeath();
                }
            }
        }
    }
}