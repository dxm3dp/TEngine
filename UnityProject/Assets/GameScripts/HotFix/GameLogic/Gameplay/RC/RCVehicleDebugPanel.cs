using UnityEngine;

namespace RC
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody), typeof(RCVehicleInput), typeof(RCFrontSteering))]
    public sealed class RCVehicleDebugPanel : MonoBehaviour
    {
        private const float MinSlipSpeed = 0.03f;

        [SerializeField] private bool showDebugPanel = true;

        private Rigidbody body;
        private RCVehicleInput input;
        private RCFrontSteering steering;
        private float speed;
        private float? frontAngle;
        private float? bodySlip;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            input = GetComponent<RCVehicleInput>();
            steering = GetComponent<RCFrontSteering>();
        }

        private void LateUpdate()
        {
            if (!showDebugPanel)
                return;

            Vector3 velocity = body.velocity;
            speed = new Vector2(velocity.x, velocity.z).magnitude;
            frontAngle = steering.isActiveAndEnabled ? steering.ActualSteerAngle : (float?)null;
            bodySlip = CalculateBodySlipAngle(body.rotation * Vector3.forward, velocity);
        }

        private static float? CalculateBodySlipAngle(Vector3 forward, Vector3 velocity)
        {
            forward = Vector3.ProjectOnPlane(forward, Vector3.up);
            velocity = Vector3.ProjectOnPlane(velocity, Vector3.up);

            if (velocity.sqrMagnitude <= MinSlipSpeed * MinSlipSpeed || forward.sqrMagnitude < 0.000001f)
                return null;

            // Positive when the direction of travel is to the right of the car's nose.
            return Vector3.SignedAngle(forward, velocity, Vector3.up);
        }

        private static string FormatAngle(float? angle)
        {
            return angle.HasValue ? $"{angle.Value:+0.0;-0.0;0.0}°" : "—";
        }

        private void OnGUI()
        {
            if (!showDebugPanel)
                return;

            GUILayout.BeginArea(new Rect(12f, 12f, 265f, 220f), GUI.skin.box);
            GUILayout.Label($"Input: {input.DeviceStatus}");
            GUILayout.Label($"Drive Y: {input.DriveAxis:F2}");
            GUILayout.Label($"Steer: {input.Current.Steer:F2}");
            GUILayout.Label($"Throttle: {input.Current.Throttle:F2}");
            GUILayout.Label($"Brake: {input.Current.Brake:F2}");
            GUILayout.Space(6f);
            GUILayout.Label($"Speed: {speed:F2} m/s");
            GUILayout.Label($"Front Angle: {FormatAngle(frontAngle)}");
            GUILayout.Label($"Body Slip: {FormatAngle(bodySlip)}");
            GUILayout.EndArea();
        }
    }
}
