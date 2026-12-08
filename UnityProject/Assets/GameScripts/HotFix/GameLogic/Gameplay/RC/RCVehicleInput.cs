using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace RC
{
    [DisallowMultipleComponent]
    public sealed class RCVehicleInput : MonoBehaviour
    {
        [SerializeField] private InputActionAsset drivingActions;
        [SerializeField] private bool showDebugPanel = true;
        [Tooltip("Seconds for a held keyboard drive key to reach full input.")]
        [SerializeField, Min(0.01f)] private float keyboardRampTime = 0.5f;

        private InputActionMap driving;
        private InputAction steerAction;
        private InputAction driveAxisAction;
        private InputDevice activeDevice;
        private bool hasFocus;
        private bool waitForDriveKeysReleased;

        public event Action InputCleared;
        public bool HasDevice => activeDevice != null;
        public RCDriveInput Current { get; private set; }
        public float DriveAxis => Current.Throttle - Current.Brake;

        private void OnEnable()
        {
            if (drivingActions == null)
            {
                Debug.LogError("Assign RCDriving to the driving actions field.", this);
                enabled = false;
                return;
            }

            driving = drivingActions.FindActionMap("Driving", true).Clone();
            steerAction = driving.FindAction("Steer", true);
            driveAxisAction = driving.FindAction("DriveAxis", true);
            hasFocus = Application.isFocused;
            InputSystem.onDeviceChange += OnDeviceChange;
        }

        private static InputDevice PreferredDevice()
        {
            if (IsAvailable(Gamepad.current))
                return Gamepad.current;
            foreach (var pad in Gamepad.all)
            {
                if (IsAvailable(pad))
                    return pad;
            }
            return IsAvailable(Keyboard.current) ? Keyboard.current : null;
        }

        private static bool IsAvailable(InputDevice device)
        {
            return device != null && device.added && device.enabled;
        }

        private void Update()
        {
            if (!hasFocus)
                return;

            InputDevice candidate = PreferredDevice();
            if (candidate != activeDevice)
            {
                ClearDevice();
                if (candidate != null)
                {
                    activeDevice = candidate;
                    driving.devices = new[] { candidate };
                    driving.Enable();
                }
            }

            if (activeDevice == null)
                return;

            float driveAxis = driveAxisAction.ReadValue<float>();
            if (activeDevice is Keyboard)
                driveAxis = ReadKeyboardDrive(driveAxis);
            Current = new RCDriveInput(steerAction.ReadValue<float>(), driveAxis);
        }

        private float ReadKeyboardDrive(float target)
        {
            // A composite reads zero for both "neither" and "both". Only a full release unlocks it.
            int pressed = 0;
            foreach (var control in driveAxisAction.controls)
            {
                if (control is ButtonControl button && button.isPressed)
                    pressed++;
            }

            if (pressed == 0)
                waitForDriveKeysReleased = false;
            else if (pressed > 1)
                waitForDriveKeysReleased = true;

            if (waitForDriveKeysReleased || target == 0f)
                return 0f;

            float previous = DriveAxis * target > 0f ? DriveAxis : 0f;
            return Mathf.MoveTowards(previous, target, Time.deltaTime / Mathf.Max(0.01f, keyboardRampTime));
        }

        private void OnDeviceChange(InputDevice device, InputDeviceChange change)
        {
            if (device == activeDevice && (change == InputDeviceChange.Disconnected ||
                change == InputDeviceChange.Removed || change == InputDeviceChange.Disabled))
                ClearDevice();
            else if (activeDevice is Keyboard && device is Gamepad && (change == InputDeviceChange.Added ||
                change == InputDeviceChange.Reconnected || change == InputDeviceChange.Enabled))
                ClearDevice();
        }

        private void OnApplicationFocus(bool focused)
        {
            hasFocus = focused;
            if (!focused)
                ClearDevice();
        }

        private void OnDisable()
        {
            InputSystem.onDeviceChange -= OnDeviceChange;
            ClearDevice();
            driving?.Dispose();
            driving = null;
        }

        private void ClearDevice()
        {
            driving?.Disable();
            activeDevice = null;
            Current = default;
            waitForDriveKeysReleased = true;
            InputCleared?.Invoke();
        }

        private void OnGUI()
        {
            if (!showDebugPanel)
                return;

            GUILayout.BeginArea(new Rect(12f, 12f, 265f, 150f), GUI.skin.box);
            string status = hasFocus ? (activeDevice?.displayName ?? "Disconnected") : "Unfocused";
            GUILayout.Label($"Input: {status}");
            GUILayout.Label($"Drive Y: {DriveAxis:F2}");
            GUILayout.Label($"Steer: {Current.Steer:F2}");
            GUILayout.Label($"Throttle: {Current.Throttle:F2}");
            GUILayout.Label($"Brake: {Current.Brake:F2}");
            GUILayout.EndArea();
        }
    }
}
