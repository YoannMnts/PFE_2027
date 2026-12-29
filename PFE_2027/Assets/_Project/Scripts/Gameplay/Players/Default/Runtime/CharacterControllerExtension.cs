
using UnityEngine;
using UnityEngine.InputSystem;

namespace PFE.Gameplay.Players.Default
{
    public class CharacterControllerExtension : MonoBehaviour
    {
        private RuntimeDefaultPlayer runtimePlayer;

        private void Awake()
        {
            runtimePlayer = GetComponentInParent<RuntimeDefaultPlayer>();
        }

        public void PerformAttack(InputAction.CallbackContext context)
        {
            if (!context.performed)
                return;
            
            runtimePlayer.PlayAttack();
        }

        public void PerformCompetence(InputAction.CallbackContext context)
        {
            if (!context.performed)
                return;

            Debug.Log($"[CCE] input capacity pressed");

            runtimePlayer.Player.LaunchCompetence();
        }

        public void PerformDash(InputAction.CallbackContext context)
        {
            if (context.performed)
            {
                runtimePlayer.StartCharging();
            }

            if (context.canceled)
            {
                runtimePlayer.Dash();
            }
        }

        public void PerformInteract(InputAction.CallbackContext context)
        {
            if (!context.performed)
                return;
            
            runtimePlayer.Player.Interact();
        }

        public void PerformFocus(InputAction.CallbackContext context)
        {
            if(!context.performed)
                return;
            
            runtimePlayer.Player.Focus();
        }

        public void PerformSwitchFocus(InputAction.CallbackContext context)
        {
            // Canceled = stick back to the center (value (0, 0)): needed to re-arm the switch
            if (!context.performed && !context.canceled)
                return;
            
            runtimePlayer.SwitchFocus(context.ReadValue<Vector2>());
        }
    }
}
