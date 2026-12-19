using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class PlatformRotation
    {
        public readonly BoardPlatform TurningPlatform;
        public readonly string RotationSoundPath;
        private readonly float StartYaw;
        private readonly float EndYaw;

        public PlatformRotation(BoardPlatform TurningPlatform, float StartYaw, float EndYaw, string RotationSoundPath)
        {
            this.TurningPlatform = TurningPlatform;
            this.StartYaw = StartYaw;
            this.EndYaw = EndYaw;
            this.RotationSoundPath = RotationSoundPath;
        }

        public void SetProgress(float Progress)
        {
            TurningPlatform.Platform.Yaw = MathHelper.Lerp(StartYaw, EndYaw, Progress);
        }

        public float GetTurnedYaw()
        {
            return TurningPlatform.Platform.Yaw - StartYaw;
        }
    }
}
