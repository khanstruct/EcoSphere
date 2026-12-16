using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace EcoSphere
{
    public static class UIInput
    {
        public static EventSystem EnsureEventSystem()
        {
            var existing=Object.FindAnyObjectByType<EventSystem>();
            return existing ? existing : new GameObject("EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule)).GetComponent<EventSystem>();
        }

        // Enter in the field (or Done on a touchscreen keyboard) presses the button the way the UI's own Submit does, so its click
        // listeners, interactable check and press transition are the ones a pointer click runs.
        public static void SubmitPresses(TMP_InputField field, Button button)
        {
            field.onSubmit.AddListener(_ => ExecuteEvents.Execute(button.gameObject, new BaseEventData(EventSystem.current), ExecuteEvents.submitHandler));
        }
    }
}
