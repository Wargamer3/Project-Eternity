using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>A turn of a board platform that the Map Change Switch plays, from the yaw it had to the yaw the map script asked for.</summary>
    public class PlatformRotation
    {
        public readonly BoardPlatform TurningPlatform;
        public readonly string RotationSoundPath;//Under Content, empty for no sound.
        private readonly float StartYaw;
        private readonly float EndYaw;

        public PlatformRotation(BoardPlatform TurningPlatform, float StartYaw, float EndYaw, string RotationSoundPath)
        {
            this.TurningPlatform = TurningPlatform;
            this.StartYaw = StartYaw;
            this.EndYaw = EndYaw;
            this.RotationSoundPath = RotationSoundPath;
        }

        /// <summary>The platform spawner places the platform for its new yaw on the next update, and the pieces on it follow.</summary>
        public void SetProgress(float Progress)
        {
            TurningPlatform.Platform.Yaw = MathHelper.Lerp(StartYaw, EndYaw, Progress);
        }

        /// <summary>The yaw the platform turned by since the turn started. The players standing on it turn by as much until the turn ends.</summary>
        public float GetTurnedYaw()
        {
            return TurningPlatform.Platform.Yaw - StartYaw;
        }
    }
}
