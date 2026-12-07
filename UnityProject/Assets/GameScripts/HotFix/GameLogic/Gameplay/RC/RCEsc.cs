using System;

namespace RC
{
    public enum RCEscMode
    {
        Neutral,
        Forward,
        Brake,
        Reverse
    }

    public sealed class RCEsc
    {
        private enum ReverseState
        {
            None,
            Braking,
            Armed,
            Reversing
        }

        private ReverseState reverseState;

        public RCEscMode Mode { get; private set; }
        public float Amount { get; private set; }

        // driveAxis is signed and already deadzoned; the vehicle supplies isStopped.
        public void Step(float driveAxis, bool isStopped)
        {
            if (driveAxis > 0f)
            {
                Amount = Math.Min(driveAxis, 1f);
                if (reverseState == ReverseState.Reversing && !isStopped)
                {
                    Mode = RCEscMode.Brake;
                    return;
                }

                reverseState = ReverseState.None;
                Mode = RCEscMode.Forward;
                return;
            }

            if (driveAxis < 0f)
            {
                Amount = Math.Min(-driveAxis, 1f);
                if (reverseState == ReverseState.Reversing || (reverseState == ReverseState.Armed && isStopped))
                {
                    reverseState = ReverseState.Reversing;
                    Mode = RCEscMode.Reverse;
                }
                else
                {
                    reverseState = ReverseState.Braking;
                    Mode = RCEscMode.Brake;
                }
                return;
            }

            Mode = RCEscMode.Neutral;
            Amount = 0f;
            // Only a neutral sample at rest after braking can arm reverse.
            if (reverseState == ReverseState.Braking && isStopped)
                reverseState = ReverseState.Armed;
        }

        public void Reset()
        {
            reverseState = ReverseState.None;
            Mode = RCEscMode.Neutral;
            Amount = 0f;
        }
    }
}
