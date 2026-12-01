using UnityEngine;
using UnityEngine.InputSystem;

namespace EcoSphere
{
    // Whether touch is the player's primary input (phones, tablets). One place for layout and tutorial text to ask.
    public static class InputModes
    {
        // Checks force a mode; null follows the device.
        public static bool? Override;
        public static bool TouchPrimary => Override ?? (Application.isMobilePlatform || (Touchscreen.current != null && Mouse.current == null));
    }
}
