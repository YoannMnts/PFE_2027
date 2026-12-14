using CustomECS;

namespace PFE.Gameplay.Entities
{
    public struct InteractLauncherComponent : IEntityComponent
    {
        public readonly float interactRadius;
        public Entity Target { get; private set; }
        public bool InteractRequest { get; private set; }
        public InteractLauncherComponent(float interactRadius)
        {
            this.interactRadius = interactRadius;
            Target = Entity.None;
            InteractRequest = false;
        }

        public void SetTarget(Entity target) => Target = target;
        public void RequestInteract() => InteractRequest = true;
        public void ClearRequest() => InteractRequest = false;
    }
}