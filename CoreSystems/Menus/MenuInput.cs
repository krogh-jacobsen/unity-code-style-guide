using UnityEngine.InputSystem;

namespace UnityStarter.CoreSystems
{
    /// <summary>Reads the menu Cancel command: the assigned action when there is one, otherwise the Escape key.</summary>
    public static class MenuInput
    {
        /// <summary>Whether Cancel was pressed this frame.</summary>
        public static bool WasCancelPressed(InputActionReference cancelAction)
        {
            if (cancelAction != null && cancelAction.action != null)
            {
                return cancelAction.action.WasPressedThisFrame();
            }

            Keyboard keyboard = Keyboard.current;
            return keyboard != null && keyboard.escapeKey.wasPressedThisFrame;
        }

        /// <summary>Enables an assigned action so it reports presses; null is ignored.</summary>
        public static void Enable(InputActionReference cancelAction)
        {
            if (cancelAction != null && cancelAction.action != null)
            {
                cancelAction.action.Enable();
            }
        }
    }
}
