using System;
namespace EcoSphere
{
    public enum SetupTutorialTarget { RequiredSlots, OwnedSpheres, Begin }
    [Serializable]
    public sealed class SetupTutorialStep
    {
        public string message;
        [UnityEngine.Tooltip("Wording on touch screens, when the controls differ. Empty: the message suits both.")] public string touchMessage;
        // The message for this device (InputModes.Pick).
        public string Message => InputModes.Pick(message, touchMessage);
        public SetupTutorialTarget target;
        public bool waitForFullLoadout;
    }
    [Serializable]
    public sealed class SetupTutorialProgress
    {
        public string worldId;
        public int step;
    }
}
