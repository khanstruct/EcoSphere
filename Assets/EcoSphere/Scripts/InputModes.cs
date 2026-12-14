using System;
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
        // The wording for this device: touch and mouse play differently (touch and drag to aim, release to fire; the mouse aims as it
        // moves and clicks to fire), so text about controls carries both. An empty touch wording means the text suits both.
        public static string Pick(string desktop, string touch) => TouchPrimary && !string.IsNullOrEmpty(touch) ? touch : desktop;
    }

    // Player-facing text written once per input mode (see InputModes.Pick).
    [Serializable]
    public struct InputText
    {
        [TextArea] public string desktop;
        [TextArea, Tooltip("Wording on touch screens. Empty: the desktop wording suits both.")] public string touch;
        public InputText(string desktop, string touch = null) { this.desktop = desktop; this.touch = touch; }
        public string Text => InputModes.Pick(desktop, touch);
        public override string ToString() => Text;
    }
}
