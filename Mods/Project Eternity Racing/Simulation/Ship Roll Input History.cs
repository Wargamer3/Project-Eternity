using System;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// When the roll input was last centered and last tapped to each side, from the native input history.
    /// A tap is a full roll reached within TapTime of a centered input. Two taps to the same side within the trigger time start a barrel roll.
    /// Holding a full roll does not count as more taps.
    /// </summary>
    public class ShipRollInputHistory
    {
        private const float TapTime = 0.1f;
        private const float FullRoll = 0.95f;
        private const float CenteredRoll = 0.5f;

        private float LastCenteredTime;
        private float LastLeftTapTime;
        private float LastRightTapTime;

        public ShipRollInputHistory()
        {
            LastCenteredTime = 0f;
            LastLeftTapTime = 0f;
            LastRightTapTime = 0f;
        }

        /// <summary>
        /// Records the roll input at Time and gives the barrel roll it starts, or Normal.
        /// </summary>
        public ShipSimulation.ShipSimulationStates GetTriggeredState(float RollAmount, float Time, float TriggerTime)
        {
            ShipSimulation.ShipSimulationStates TriggeredState = ShipSimulation.ShipSimulationStates.Normal;

            if (RollAmount < -FullRoll)
            {
                if (Time - LastCenteredTime < TapTime)
                {
                    if (Time - LastLeftTapTime < TriggerTime)
                    {
                        TriggeredState = ShipSimulation.ShipSimulationStates.BarrelLeft;
                    }

                    LastLeftTapTime = Time;
                    LastCenteredTime = Time - TapTime;
                }
            }
            else if (MathF.Abs(RollAmount) < CenteredRoll)
            {
                LastCenteredTime = Time;
            }
            else if (RollAmount > FullRoll)
            {
                if (Time - LastCenteredTime < TapTime)
                {
                    if (Time - LastRightTapTime < TriggerTime)
                    {
                        TriggeredState = ShipSimulation.ShipSimulationStates.BarrelRight;
                    }

                    LastRightTapTime = Time;
                    LastCenteredTime = Time - TapTime;
                }
            }

            return TriggeredState;
        }
    }
}
