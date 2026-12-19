using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Scenery;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Makes the frame's post-process from the scenery's states as Fatal Inertia's FIPostProcessManager does for the camera's vehicle (0x82CDC5D0):
    /// the vehicle's speed in km/h over the threshold speed, kept between 0 and 1, blends the stationary state toward the racing one (0x82CD4CB0);
    /// while a vampire drains the vehicle, the vampire states are blended the same way and the drain's share blends the first blend toward that one
    /// (0x82CD4BC0). A vehicle that has finished counts as standing still. The scenery's own entry then multiplies the bloom and the scene tones (0x82CD42B0).
    /// The game's blend (0x82CD3350, 0x82CD34F0) takes the Z of each vector from the first state's X and leaves the near blur at 0: both are kept.
    /// </summary>
    public static class RacePostProcess
    {
        private const float KilometersPerHourPerSpeed = 0.036f;
        // The scenery's PE_post_process states and the speed in km/h at which the racing state is reached.
        private const string StationaryState = "stationary";
        private const string RacingState = "racing";
        private const string VampireStationaryState = "vampireStationary";
        private const string VampireRacingState = "vampireRacing";
        private const string ThresholdSpeedValue = "thresholdSpeed";

        /// <param name="Speed">The camera vehicle's speed in simulation units per second, 0 when it has finished.</param>
        /// <param name="DrainShare">How far the vampire drain blends toward the vampire states, read only while the vehicle is drained.</param>
        public static SceneryPostProcess GetFramePostProcess(SceneryPostProcessSettings Settings, float Speed, bool IsDrained, float DrainShare)
        {
            Dictionary<string, SceneryPostProcess> DicPostProcessByState = Settings.DicPostProcessByState;
            float SpeedShare = MathHelper.Clamp(Speed * KilometersPerHourPerSpeed / Settings.DicValueByName[ThresholdSpeedValue], 0f, 1f);
            SceneryPostProcess Frame = Blend(DicPostProcessByState[StationaryState], DicPostProcessByState[RacingState], SpeedShare);
            if (IsDrained)
            {
                Frame = Blend(Frame, Blend(DicPostProcessByState[VampireStationaryState], DicPostProcessByState[VampireRacingState], SpeedShare), DrainShare);
            }

            if (Settings.MapScale == null)
            {
                return Frame;
            }

            SceneryPostProcessScale MapScale = Settings.MapScale;
            return new SceneryPostProcess(Frame.BloomScale * MapScale.BloomScale, Frame.FalloffExponent, Frame.BlurKernelSize, Frame.MaxNearBlur, Frame.MaxFarBlur,
                Frame.FocusInnerRadius, Frame.FocusDistance, Frame.Shadows * MapScale.Shadows, Frame.HighLights * MapScale.HighLights, Frame.MidTones * MapScale.MidTones,
                Frame.Desaturation * MapScale.Desaturation);
        }

        private static SceneryPostProcess Blend(SceneryPostProcess From, SceneryPostProcess To, float Share)
        {
            return new SceneryPostProcess(MathHelper.Lerp(From.BloomScale, To.BloomScale, Share), MathHelper.Lerp(From.FalloffExponent, To.FalloffExponent, Share),
                MathHelper.Lerp(From.BlurKernelSize, To.BlurKernelSize, Share), 0f, MathHelper.Lerp(From.MaxFarBlur, To.MaxFarBlur, Share),
                MathHelper.Lerp(From.FocusInnerRadius, To.FocusInnerRadius, Share), MathHelper.Lerp(From.FocusDistance, To.FocusDistance, Share),
                BlendVector(From.Shadows, To.Shadows, Share), BlendVector(From.HighLights, To.HighLights, Share), BlendVector(From.MidTones, To.MidTones, Share),
                MathHelper.Lerp(From.Desaturation, To.Desaturation, Share));
        }

        private static Vector3 BlendVector(Vector3 From, Vector3 To, float Share)
        {
            return new Vector3(MathHelper.Lerp(From.X, To.X, Share), MathHelper.Lerp(From.Y, To.Y, Share), MathHelper.Lerp(From.X, To.Z, Share));
        }
    }
}
