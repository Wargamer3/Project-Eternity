using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The steps of a body without a human skeleton. Its walk follows the ground it crosses: it hurries with the creature, and slows down as it starts and stops.
    public static class CreatureSteps
    {
        // The ground the clips cross in a second, in units of the model. Tools/Life Sim/Creature Bodies gives every creature the same.
        private const float WalkSpeed = 26f;
        private const float RunSpeed = 40f;
        private const float SprintSpeed = 60f;
        private const float SlowestPace = .5f;
        private const float FastestPace = 2f;

        // GroundSpeed: in units of the model a second.
        public static void FollowGround(LifeSimModel Body, double PreviousSeconds, double Seconds, float GroundSpeed)
        {
            float ClipSpeed = GetClipSpeed(Body.ActiveAnimationName);
            if (ClipSpeed <= 0f)
            {
                return;
            }

            float Pace = Math.Clamp(GroundSpeed / ClipSpeed, SlowestPace, FastestPace);
            double Duration = Body.AnimationDuration(Body.ActiveAnimationName);
            Body.SetAnimationSeconds((PreviousSeconds + Seconds * Pace) % Duration);
        }

        public static bool CrossesGround(string ClipName)
        {
            return GetClipSpeed(ClipName) > 0f;
        }

        // 0 for a clip that crosses no ground.
        private static float GetClipSpeed(string ClipName)
        {
            switch (ClipName)
            {
                case "Locomotion Walk":
                    return WalkSpeed;

                case "Locomotion Run":
                    return RunSpeed;

                case "Locomotion Sprint":
                    return SprintSpeed;

                default:
                    return 0f;
            }
        }
    }
}
