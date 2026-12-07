using UnityEngine;

namespace RC
{
    public readonly struct RCDriveInput
    {
        public float Steer { get; }
        public float Throttle { get; }
        public float Brake { get; }

        public RCDriveInput(float steer, float driveAxis)
        {
            Steer = Mathf.Clamp(steer, -1f, 1f);
            float demand = Mathf.Clamp(driveAxis, -1f, 1f);
            Throttle = Mathf.Max(0f, demand);
            Brake = Mathf.Max(0f, -demand);
        }
    }
}
