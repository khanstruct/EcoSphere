using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace EcoSphere
{
    // For checks: real Input System mouse clicks on UI, after confirming the target is the topmost raycast hit there.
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
            var mouse = PrepareMouse();
            Canvas.ForceUpdateCanvases();
            Vector2 point = RectTransformUtility.WorldToScreenPoint(camera, target.position);
            var hits = new List<RaycastResult>(); EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = point }, hits);
            if (hits.Count == 0 || !hits[0].gameObject.transform.IsChildOf(target))
                throw new Exception(label + " is blocked from pointer input" + (hits.Count > 0 ? " by " + hits[0].gameObject.name : ""));
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point }); yield return null; yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point, buttons = 1 }); yield return null; yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point }); yield return null; yield return null;
        }
    }
}
