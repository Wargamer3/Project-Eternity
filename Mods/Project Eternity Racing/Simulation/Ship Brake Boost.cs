namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Thrust and brake held together charge the boost. Releasing the brake spends it as extra thrust.
    /// While the boost is spent, the time spent so far shakes off attached projectiles.
    /// </summary>
    public class ShipBrakeBoost
    {
        public float BrakeBoostTime;
        public bool IsCharging;
        public bool IsDischarging;
        /// <summary>
        /// Seconds the boost has been spent since the brake was released.
        /// </summary>
        public float BoostingTime;
        /// <summary>
        /// Seconds of spent boost a bot has not yet used to shake off attached projectiles.
        /// </summary>
        public float DetachTime;
        /// <summary>
        /// Projectiles a player's spent boost has yet to shake off: each frame of the original game adds one while the forward acceleration
        /// passes the threshold, and one more per detach step above it.
        /// </summary>
        public float PendingDetachCount;

        public void Clear()
        {
            BrakeBoostTime = 0f;
            IsCharging = false;
            IsDischarging = false;
            ClearBoostingTime();
        }

        public void ClearBoostingTime()
        {
            BoostingTime = 0f;
            DetachTime = 0f;
            PendingDetachCount = 0f;
        }
    }
}
