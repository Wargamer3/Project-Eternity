namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Controls held this frame. TurnAmount and RollAmount are positive toward the simulation's right (see ShipSimulationSpace).
    /// A positive PitchAmount pushes the nose down. The roll input both rolls the ship and pushes it sideways.
    /// </summary>
    public class ShipInput
    {
        public float ThrustAmount;
        public float BrakeAmount;
        public float TurnAmount;
        public float PitchAmount;
        public float RollAmount;

        public void Clear()
        {
            ThrustAmount = 0f;
            BrakeAmount = 0f;
            TurnAmount = 0f;
            PitchAmount = 0f;
            RollAmount = 0f;
        }
    }
}
