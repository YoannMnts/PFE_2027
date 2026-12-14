using System;
using CustomECS;

namespace PFE.Gameplay.Entities
{
    public struct InteractableTagComponent : IEntityComponent
    {
        private Action onInteract;

        public void SetInteraction(Action onInteract)
        {
            this.onInteract = onInteract;
        }
        
        public void Invoke() => onInteract?.Invoke();
    }
}