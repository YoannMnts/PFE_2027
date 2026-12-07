using System;
using PFE.Core.ECS;

namespace PFE.Gameplay.Entities
{
    public struct FocusableTagComponent : IEntityComponent
    {
        private Action<bool> onFocusTarget;

        public FocusableTagComponent(Action<bool> onFocusTarget)
        {
            this.onFocusTarget = onFocusTarget;
        }
        
        public void SetFocusAction(Action<bool> onFocusAction) => onFocusTarget = onFocusAction;
        
        public void Invoke(bool isActive) => onFocusTarget?.Invoke(isActive);
    }
}