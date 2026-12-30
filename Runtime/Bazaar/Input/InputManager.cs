using System;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Bazaar
{
    /// <summary>
    /// Tracks the most recently used input type and manages UI focus.
    /// </summary>
    public static class InputTypeTracker
    {
        private const float MouseMoveThreshold = 2f; // pixels
        private const float StickThreshold = 0.3f;   // 0 to 1

        private static VisualElement _lastFocused;

        /// <summary>
        /// The input type selected at startup or used by the most recent performed action.
        /// </summary>
        public static InputType CurrentInputType { get; private set; }

        /// <summary>
        /// Fired when the current input type changes.
        /// </summary>
        public static event Action<InputType> InputTypeChanged;

        /// <summary>
        /// Whether the current input type is a gamepad.
        /// </summary>
        public static bool IsUsingGamepad => CurrentInputType == InputType.Gamepad;

        /// <summary>
        /// Whether the current input type is a mouse and keyboard.
        /// </summary>
        public static bool IsUsingMouseKeyboard => CurrentInputType == InputType.MouseKeyboard;

        /// <summary>
        /// Whether the current input type is touch.
        /// </summary>
        public static bool IsUsingTouch => CurrentInputType == InputType.Touch;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            InputSystem.onActionChange -= OnActionChange;
            InputTypeChanged = null;
            _lastFocused = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            if (Application.isMobilePlatform)
                CurrentInputType = InputType.Touch;
            else if (Application.isConsolePlatform
                     || Gamepad.all.Count > 0 || Joystick.all.Count > 0)
                CurrentInputType = InputType.Gamepad;
            else
                CurrentInputType = InputType.MouseKeyboard;

            InputSystem.onActionChange += OnActionChange;
        }

        private static void OnActionChange(object obj, InputActionChange change)
        {
            if (change != InputActionChange.ActionPerformed)
                return;

            var control = ((InputAction)obj).activeControl;
            if (control == null || IsNoise(control))
                return;

            var inputType = GetInputType(control.device);

            // On-screen controls create virtual (non-native) devices.
            if (Application.isMobilePlatform && !control.device.native)
                inputType = InputType.Touch;

            if (!inputType.HasValue)
                return;

            bool changed = inputType.Value != CurrentInputType;
            if (changed)
            {
                CurrentInputType = inputType.Value;
                InputTypeChanged?.Invoke(CurrentInputType);
            }

            if (changed || CurrentInputType == InputType.Gamepad)
                UpdateFocus();
        }

        private static void UpdateFocus()
        {
            var document = UnityEngine.Object
                .FindObjectsByType<UIDocument>()
                .OrderByDescending(d => d.sortingOrder)
                .FirstOrDefault();

            var root = document != null ? document.rootVisualElement : null;
            if (root?.panel == null)
                return;

            var focused = root.focusController.focusedElement as VisualElement;

            if (CurrentInputType != InputType.Gamepad)
            {
                if (focused != null)
                {
                    _lastFocused = focused;
                    focused.Blur();
                }
            }
            else if (focused == null)
            {
                var target = _lastFocused != null && root.Contains(_lastFocused)
                    ? _lastFocused
                    : root.Q<Button>();
                target?.Focus();
            }
        }

        private static bool IsNoise(InputControl control)
        {
            if (control.device is Mouse mouse)
                return (control == mouse.position || control == mouse.delta)
                    && mouse.delta.ReadValue().sqrMagnitude
                       < MouseMoveThreshold * MouseMoveThreshold;

            if (control.device is Gamepad or Joystick)
            {
                float magnitude = control.EvaluateMagnitude(); // -1 if unknown
                return magnitude >= 0f && magnitude < StickThreshold;
            }

            return false;
        }

        private static InputType? GetInputType(InputDevice device)
        {
            if (device is Gamepad or Joystick)
                return InputType.Gamepad;
            if (device is Keyboard or Mouse or Pen)
                return InputType.MouseKeyboard;
            if (device is Touchscreen)
                return InputType.Touch;

            return null;
        }
    }
}