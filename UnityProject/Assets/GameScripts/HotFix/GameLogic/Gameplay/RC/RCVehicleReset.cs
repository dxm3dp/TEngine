using UnityEngine;

namespace RC
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody), typeof(RCVehicleInput))]
    public sealed class RCVehicleReset : MonoBehaviour
    {
        private const int WheelCount = 4;
        private const float RestSpeed = 0.03f;
        private const float RestAngularSpeed = 0.05f;
        private const float RestDuration = 0.10f;
        private const float SettleTimeout = 2f;

        private Rigidbody body;
        private RCVehicleInput input;
        private WheelCollider[] wheels;
        private readonly bool[] wheelWasEnabled = new bool[WheelCount];
        private Vector3 startPosition;
        private Quaternion startRotation;
        private bool hasRestHeight;
        private bool resetPending;
        private float restTime;
        private float settleTime;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            input = GetComponent<RCVehicleInput>();
            wheels = GetComponentsInChildren<WheelCollider>(true);
            startPosition = body.position;
            startRotation = body.rotation;

            if (wheels.Length != WheelCount)
            {
                Debug.LogError("RCVehicleReset requires four WheelColliders.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            if (!hasRestHeight)
                input.BeginReset();
        }

        private void Update()
        {
            if (!input.ResetPressed)
                return;

            input.BeginReset();
            resetPending = true;
        }

        private void FixedUpdate()
        {
            if (resetPending)
            {
                resetPending = false;
                RestoreVehicle();
                return;
            }

            if (input.IsResetting)
                UpdateSettling();
        }

        private void RestoreVehicle()
        {
            // Rebuild all wheel contacts together so the previous turn cannot kick the car on landing.
            for (int i = 0; i < wheels.Length; i++)
            {
                wheelWasEnabled[i] = wheels[i].enabled;
                wheels[i].enabled = false;
            }

            RestoreBody();
            ResetWheels();
            restTime = 0f;
            settleTime = 0f;
        }

        private void RestoreBody()
        {
            body.position = startPosition;
            body.rotation = startRotation;
            body.velocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.WakeUp();
        }

        private void ResetWheels()
        {
            for (int i = 0; i < wheels.Length; i++)
            {
                WheelCollider wheel = wheels[i];
                wheel.enabled = wheelWasEnabled[i];
                wheel.motorTorque = 0f;
                wheel.brakeTorque = 0f;
                wheel.steerAngle = 0f;
                wheel.rotationSpeed = 0f;
            }
        }

        private bool IsAtRest()
        {
            if (body.velocity.sqrMagnitude > RestSpeed * RestSpeed ||
                body.angularVelocity.sqrMagnitude > RestAngularSpeed * RestAngularSpeed)
                return false;

            foreach (WheelCollider wheel in wheels)
            {
                if (!wheel.isGrounded)
                    return false;
            }

            return true;
        }

        private void UpdateSettling()
        {
            settleTime += Time.fixedDeltaTime;
            restTime = IsAtRest() ? restTime + Time.fixedDeltaTime : 0f;

            if (restTime >= RestDuration || Mathf.Approximately(restTime, RestDuration))
            {
                // Keep the authored starting line and heading. Only the ride height comes from physics.
                if (!hasRestHeight)
                {
                    startPosition.y = body.position.y;
                    hasRestHeight = true;
                }

                input.EndReset();
            }
            else if (settleTime >= SettleTimeout)
            {
                Debug.LogWarning("RC vehicle did not settle within the reset timeout.", this);
                input.EndReset();
            }
        }

        private void OnDisable()
        {
            resetPending = false;
            restTime = 0f;
            settleTime = 0f;
            if (input != null && input.IsResetting)
                input.EndReset();
        }
    }
}
