using Helteix.ChanneledProperties;
using Helteix.ChanneledProperties.Priorities;
using UnityEngine;
using PFE.Gameplay.Entities;

namespace PFE.Gameplay.Players.Default
{
    // Input side of the focus: forwards the requests to the puppet's FocusComponent (FocusSystem picks the target),
    // then turns the mesh towards the target it chose
    public partial class RuntimeDefaultPlayer
    {
        private readonly ChannelKey focusChannel = ChannelKey.GetUniqueChannelKey();
        // One switch per flick: re-armed when the stick goes back to the center
        private bool canSwitchFocus = true;
        private bool isFacingFocus;

        public void Focus()
        {
            if (Address.TryGetComponentRef<FocusComponent>(out var focusRef))
                focusRef.GetValue().RequestToggle();
        }

        // Called with the right stick value, including (0, 0) when it is released
        public void SwitchFocus(Vector2 input)
        {
            var data = Player.Data;
            float magnitude = input.magnitude;

            if (magnitude < data.SwitchFocusReset)
            {
                canSwitchFocus = true;
                return;
            }

            if (!canSwitchFocus || magnitude < data.SwitchFocusThreshold)
                return;

            if (!Address.TryGetComponentRef<FocusComponent>(out var focusRef) || !focusRef.GetValue().IsLocked)
                return;

            canSwitchFocus = false;

            // Stick space (x, y) to world space (x, 0, z), turned like the view, as CharacterRun does for the movement
            Vector3 direction = Quaternion.Euler(0f, view.eulerAngles.y, 0f) * new Vector3(input.x, 0f, input.y);
            focusRef.GetValue().RequestSwitch(direction);
        }

        // LateUpdate: the mesh faces the target FocusSystem chose, over the move input
        private void UpdateFocus()
        {
            if (targetFacingDirection == null)
                return;

            if (TryGetFocusDirection(out Vector3 direction))
            {
                if (isFacingFocus)
                {
                    targetFacingDirection.Write(focusChannel, direction);
                }
                else
                {
                    targetFacingDirection.AddPriority(focusChannel, PriorityTags.Highest, direction);
                    isFacingFocus = true;
                }
            }
            else if (isFacingFocus)
            {
                targetFacingDirection.RemovePriority(focusChannel);
                isFacingFocus = false;
            }
        }

        private bool TryGetFocusDirection(out Vector3 direction)
        {
            direction = Vector3.zero;

            if (!Address.TryGetComponent<FocusComponent>(out var focus) || !focus.IsLocked)
                return false;

            if (!World.TryGetComponent<PositionComponent>(focus.Target, out var targetPosition))
                return false;

            direction = targetPosition.CurrentPosition - mesh.position;
            direction.y = 0f;
            return true;
        }
    }
}
