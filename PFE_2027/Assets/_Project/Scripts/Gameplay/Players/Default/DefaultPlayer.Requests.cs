using CustomECS;
using PFE.Gameplay.Entities;
using UnityEngine;

namespace PFE.Gameplay.Players.Default
{
    // What the player asks for: written on its puppet's components, the ECS systems answer.
    // Nothing happens without a puppet (before the first area)
    public partial class DefaultPlayer
    {
        private static readonly EntityQuery CapacityContainerQuery = EntityQuery.Base
            .WithAll<FeYnnTagComponent>()
            .WithAll<CapacityContainerComponent>();

        // One switch per flick: re-armed when the stick goes back to the center
        private bool canSwitchFocus = true;

        public void Interact()
        {
            if (Puppet.TryGetComponentRef<InteractLauncherComponent>(out var launcherRef))
                launcherRef.GetValue().RequestInteract();
        }

        // The competence is Fe-Ynn's, not the puppet's
        public void LaunchCompetence()
        {
            if (!Puppet.IsValid)
                return;

            foreach (var feYnn in Puppet.world.Query(CapacityContainerQuery))
            {
                if (feYnn.TryGetComponentRef<CapacityContainerComponent>(out var containerRef))
                    containerRef.GetValue().RequestCapacity();
            }
        }

        public void Focus()
        {
            if (Puppet.TryGetComponentRef<FocusComponent>(out var focusRef))
                focusRef.GetValue().RequestToggle();
        }

        // World direction, as long as the stick is pushed: zero when it is released
        public void SwitchFocus(Vector3 direction)
        {
            float magnitude = direction.magnitude;

            if (magnitude < Data.SwitchFocusReset)
            {
                canSwitchFocus = true;
                return;
            }

            if (!canSwitchFocus || magnitude < Data.SwitchFocusThreshold)
                return;

            if (!Puppet.TryGetComponentRef<FocusComponent>(out var focusRef) || !focusRef.GetValue().IsLocked)
                return;

            canSwitchFocus = false;
            focusRef.GetValue().RequestSwitch(direction);
        }
    }
}
