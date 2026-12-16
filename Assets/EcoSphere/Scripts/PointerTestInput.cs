using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace EcoSphere
{
    // For checks: real Input System mouse clicks on UI, after confirming the target is the topmost raycast hit there, and key presses.
    public static class PointerTestInput
    {
        public static Mouse PrepareMouse()
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            return Mouse.current ?? InputSystem.AddDevice<Mouse>();
        }

        public static IEnumerator ClickUI(Camera camera, Transform target, string label)
        {
            Canvas.ForceUpdateCanvases();
            return ClickAt(RectTransformUtility.WorldToScreenPoint(camera, target.position), target, label);
        }

        // Clicks the middle of a UI rect, wherever its pivot is (a button pinned by a corner, say).
        public static IEnumerator ClickCenter(Camera camera, RectTransform target, string label)
        {
            Canvas.ForceUpdateCanvases();
            var corners = new Vector3[4]; target.GetWorldCorners(corners);
            return ClickAt(RectTransformUtility.WorldToScreenPoint(camera, (corners[0] + corners[2]) * .5f), target, label);
        }

        static IEnumerator ClickAt(Vector2 point, Transform target, string label)
        {
            var mouse = PrepareMouse();
            var hits = new List<RaycastResult>(); EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = point }, hits);
            if (hits.Count == 0 || !hits[0].gameObject.transform.IsChildOf(target))
                throw new Exception(label + " is blocked from pointer input" + (hits.Count > 0 ? " by " + hits[0].gameObject.name : ""));
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point }); yield return null; yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point, buttons = 1 }); yield return null; yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point }); yield return null; yield return null;
        }

        // A real Input System key press and release, read by the UI input module as it reads a player's keyboard (Enter is Submit).
        public static IEnumerator PressKey(Key key)
        {
            PrepareMouse();
            var keyboard = Keyboard.current ?? InputSystem.AddDevice<Keyboard>();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key)); yield return null; yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return null; yield return null;
        }
    }
}
