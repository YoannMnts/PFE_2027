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
        
        public void SetFocusTarget(bool focusTarget) => onFocusTarget?.Invoke(focusTarget);
    }
}