using UnityEngine;

namespace RC
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RCVehicleInput), typeof(Rigidbody))]
    public sealed class RCRearWheelDrive : MonoBehaviour
    {
        private const float StopSpeed = 0.03f;
        private const float StopDuration = 0.10f;

        [SerializeField] private WheelCollider rearLeft;
        [SerializeField] private WheelCollider rearRight;
        // Torque limits in N·m per rear wheel.
        [SerializeField, Min(0f)] private float maxForwardTorque = 0.09f;
        [SerializeField, Min(0f)] private float maxReverseTorque = 0.045f;
        [SerializeField, Min(0f)] private float maxBrakeTorque = 0.09f;

        private readonly RCEsc esc = new RCEsc();
        private RCVehicleInput input;
        private Rigidbody body;
        private float stoppedTime;

        private void OnEnable()
        {
            input = GetComponent<RCVehicleInput>();
            body = GetComponent<Rigidbody>();
            if (input == null || body == null || rearLeft == null || rearRight == null || rearLeft == rearRight)
            {
                Debug.LogError("RCRearWheelDrive needs a Rigidbody, RCVehicleInput and two distinct rear WheelColliders.", this);
                enabled = false;
                return;
            }

            input.InputCleared += ResetDrive;
        }

        private void FixedUpdate()
        {
            if (!input.HasDevice)
                return;

            Vector3 velocity = body.velocity;
            float planarSpeedSquared = velocity.x * velocity.x + velocity.z * velocity.z;
            if (planarSpeedSquared <= StopSpeed * StopSpeed)
                stoppedTime = Mathf.Min(StopDuration, stoppedTime + Time.fixedDeltaTime);
            else
                stoppedTime = 0f;

            esc.Step(input.DriveAxis, Mathf.Approximately(stoppedTime, StopDuration));

            float motorTorque = 0f;
            float brakeTorque = 0f;
            switch (esc.Mode)
            {
                case RCEscMode.Forward:
                    motorTorque = maxForwardTorque * esc.Amount;
                    break;
                case RCEscMode.Reverse:
                    motorTorque = -maxReverseTorque * esc.Amount;
                    break;
                case RCEscMode.Brake:
                    brakeTorque = maxBrakeTorque * esc.Amount;
                    break;
            }

            SetWheelTorques(rearLeft, motorTorque, brakeTorque);
            SetWheelTorques(rearRight, motorTorque, brakeTorque);
        }

        private void OnDisable()
        {
            if (input != null)
                input.InputCleared -= ResetDrive;
            ResetDrive();
        }

        private void ResetDrive()
        {
            stoppedTime = 0f;
            esc.Reset();
            SetWheelTorques(rearLeft, 0f, 0f);
            SetWheelTorques(rearRight, 0f, 0f);
        }

        private static void SetWheelTorques(WheelCollider wheel, float motorTorque, float brakeTorque)
        {
            if (wheel == null)
                return;
            wheel.motorTorque = motorTorque;
            wheel.brakeTorque = brakeTorque;
        }
    }
}
