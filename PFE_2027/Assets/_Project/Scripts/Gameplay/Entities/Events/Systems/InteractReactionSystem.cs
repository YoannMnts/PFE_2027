using System.Collections.Generic;
using CustomECS;
using UnityEngine.Pool;

namespace PFE.Gameplay.Entities
{
    [UpdateSystem(WorldUpdateStage.EventReactions)]
    public struct InteractReactionSystem : ISystem
    {
        public void OnUpdate(in WorldState worldState, float deltaTime)
        {
            var world = worldState.world;

            using (ListPool<InteractableTagComponent>.Get(out var interacted))
            {
                foreach (var address in world.Query(worldState.GetEventQuery<InteractedEvent>()))
                {
                    if (address.TryGetComponent<InteractableTagComponent>(out var interactable))
                        interacted.Add(interactable);
                }

                foreach (var interactable in interacted)
                    interactable.Invoke();
            }
        }
    }
}