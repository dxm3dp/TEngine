using UnityEngine;

namespace RC
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RCVehicleInput))]
    public sealed class RCFrontSteering : MonoBehaviour
    {
        [SerializeField] private WheelCollider frontLeft;
        [SerializeField] private WheelCollider frontRight;
        [SerializeField] private Transform leftTireVisual;
        [SerializeField] private Transform rightTireVisual;
        [SerializeField, Range(0f, 90f)] private float maxSteerAngle = 30f;

        private RCVehicleInput input;
        private Quaternion leftRestRotation;
        private Quaternion rightRestRotation;

        public float ActualSteerAngle => (frontLeft.steerAngle + frontRight.steerAngle) * 0.5f;

        private void OnEnable()
        {
            if (frontLeft == null || frontRight == null || frontLeft == frontRight ||
                leftTireVisual == null || leftTireVisual.parent != frontLeft.transform ||
                rightTireVisual == null || rightTireVisual.parent != frontRight.transform)
            {
                Debug.LogError("Assign two distinct front WheelColliders and their direct child tire visuals.", this);
                enabled = false;
                return;
            }

            leftRestRotation = leftTireVisual.localRotation;
            rightRestRotation = rightTireVisual.localRotation;
            input = GetComponent<RCVehicleInput>();
            input.InputCleared += CenterWheels;
            CenterWheels();
        }

        private void FixedUpdate()
        {
            ApplyAngle(input.Current.Steer * maxSteerAngle);
        }

        private void OnDisable()
        {
            if (input == null)
                return;

            input.InputCleared -= CenterWheels;
            CenterWheels();
            input = null;
        }

        private void CenterWheels()
        {
            ApplyAngle(0f);
        }

        private void ApplyAngle(float angle)
        {
            Quaternion steeringRotation = Quaternion.AngleAxis(angle, Vector3.up);
            if (frontLeft != null)
                frontLeft.steerAngle = angle;
            if (frontRight != null)
                frontRight.steerAngle = angle;
            if (leftTireVisual != null)
                leftTireVisual.localRotation = steeringRotation * leftRestRotation;
            if (rightTireVisual != null)
                rightTireVisual.localRotation = steeringRotation * rightRestRotation;
        }
    }
}
