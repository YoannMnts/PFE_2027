using Helteix.ChanneledProperties;
using Helteix.ChanneledProperties.Priorities;
using UnityEngine;
using PFE.Gameplay.Entities;

namespace PFE.Gameplay.Players.Default
{
    // Body side of the focus: gives the stick to the Player in world space (the camera is here),
    // then turns the mesh towards the target FocusSystem chose
    public partial class RuntimeDefaultPlayer
    {
        private readonly ChannelKey focusChannel = ChannelKey.GetUniqueChannelKey();
        private bool isFacingFocus;

        // Called with the right stick value, including (0, 0) when it is released
        public void SwitchFocus(Vector2 input)
        {
            // A held stick is released when the inputs are disabled, after the disconnection
            if (Player == null)
                return;

            // Stick space (x, y) to world space (x, 0, z), turned like the view, as CharacterRun does for the movement
            Player.SwitchFocus(Quaternion.Euler(0f, view.eulerAngles.y, 0f) * new Vector3(input.x, 0f, input.y));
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
