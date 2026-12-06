using UnityEngine;
using UnityEngine.InputSystem;

namespace RC
{
    [DisallowMultipleComponent]
    public sealed class RCGamepadInput : MonoBehaviour
    {
        [SerializeField] private InputActionAsset drivingActions;
        [SerializeField] private bool showDebugPanel = true;

        private InputActionMap driving;
        private InputAction steerAction;
        private InputAction driveAxisAction;
        private Gamepad gamepad;
        private bool hasFocus;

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

        private void Update()
        {
            if (!hasFocus)
                return;

            Gamepad candidate = Gamepad.current;
            if (candidate != null && (!candidate.added || !candidate.enabled))
                candidate = null;

            if (candidate != gamepad)
            {
                ClearDevice();
                if (candidate != null)
                {
                    gamepad = candidate;
                    driving.devices = new InputDevice[] { gamepad };
                    driving.Enable();
                }
            }

            if (gamepad != null)
                Current = new RCDriveInput(steerAction.ReadValue<float>(), driveAxisAction.ReadValue<float>());
        }

        private void OnDeviceChange(InputDevice device, InputDeviceChange change)
        {
            if (device == gamepad && (change == InputDeviceChange.Disconnected ||
                change == InputDeviceChange.Removed || change == InputDeviceChange.Disabled))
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
            gamepad = null;
            Current = default;
        }

        private void OnGUI()
        {
            if (!showDebugPanel)
                return;

            GUILayout.BeginArea(new Rect(12f, 12f, 265f, 150f), GUI.skin.box);
            string status = hasFocus ? (gamepad?.displayName ?? "Disconnected") : "Unfocused";
            GUILayout.Label($"Gamepad: {status}");
            GUILayout.Label($"Drive Y: {DriveAxis:F2}");
            GUILayout.Label($"Steer: {Current.Steer:F2}");
            GUILayout.Label($"Throttle: {Current.Throttle:F2}");
            GUILayout.Label($"Brake: {Current.Brake:F2}");
            GUILayout.EndArea();
        }
    }
}
