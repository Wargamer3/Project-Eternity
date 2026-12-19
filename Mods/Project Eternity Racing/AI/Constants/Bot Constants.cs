namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Racing bot tuning, in simulation units.
    /// </summary>
    public class BotConstants
    {
        /// <summary>
        /// Least fraction of a segment the destination moves ahead each frame.
        /// </summary>
        public readonly float LookAheadIncrement = 0.1f;
        /// <summary>
        /// Seconds of velocity used to see whether the ship stays on a straight.
        /// </summary>
        public readonly float VelocityLookAheadTime = 3f;
        public readonly float SpeedStraightAway = 15000f;
        /// <summary>
        /// Fraction of the inside half width the destination moves toward the inside of a turn.
        /// </summary>
        public readonly float TrackWidthAdjustment = 0.9f;
        /// <summary>
        /// Thrust change per second.
        /// </summary>
        public readonly float ThrustSmoother = 10f;
        public readonly float ThrustMax = 1f;
        /// <summary>
        /// Recorded errors kept by each controller. The native value is set by script and was not found, so this uses the maximum.
        /// </summary>
        public readonly int FlightControllerMemoryLength = FlightController.MaximumMemoryLength;
        /// <summary>
        /// Degrees of the flight cone around the nose, widened by the variance times the bot's combativeness.
        /// A targeted weapon's target must stay in the cone, and a brake boost charge needs the desired direction inside half of its cosine.
        /// </summary>
        public readonly float MinimumTargetingCone = 10f;
        public readonly float TargetingConeVariance = 10f;
        /// <summary>
        /// The cone of the bots in a vampire race, which hunt once they are vampires: 180 degrees, so it holds every direction.
        /// </summary>
        public readonly float HunterMinimumTargetingCone = 180f;
        public readonly float HunterTargetingConeVariance = 0f;
        /// <summary>
        /// Seconds without brake boost at the start, after a release, and after an aborted charge.
        /// </summary>
        public readonly float InitialDontBoostTime = 3f;
        public readonly float ReleaseDontBoostTime = 2f;
        public readonly float AbortDontBoostTime = 1f;
        /// <summary>
        /// Fraction of the brake boost charge before overheating that the bot aims for. A vehicle value in the native game.
        /// </summary>
        public readonly float BrakeBoostOverheatPercent = 0.6f;
        /// <summary>
        /// Share of the pitching and rolling torques a bot's ship uses to level itself in the air, instead of the vehicle's.
        /// </summary>
        public readonly float OrientationCompensationWeight = 1f;
        /// <summary>
        /// Height above the track's center line beyond which the bot pushes its nose down, by PitchPerHeightAboveTrack per unit above it.
        /// </summary>
        public readonly float PitchDownHeightAboveTrack = 1000f;
        public readonly float PitchPerHeightAboveTrack = 0.0001f;
        /// <summary>
        /// Clear distance ahead of the nose a bot needs before boosting with a rocket or an air blast.
        /// </summary>
        public readonly float RocketRequiredSpace = 10000f;
        public readonly float AirBlastRequiredSpace = 17000f;
        /// <summary>
        /// Pitch toward a destination above the ship while over ground. Unless the ship's up points away from it,
        /// the destination's climb pulls the nose up further.
        /// </summary>
        public readonly float ClimbPitch = -0.25f;
        public readonly float ClimbUpCosineThreshold = -0.087f;
        /// <summary>
        /// Pitch of a bot over a jump, nose down, which also keeps it from boosting.
        /// </summary>
        public readonly float JumpPitch = -0.5f;
    }
}
