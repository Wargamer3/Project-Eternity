using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// How the colors of the stage are changed at one moment.
    /// </summary>
    public sealed class SceneColors
    {
        public float Brightness = 1;
        public float Contrast = 1;
        public float Saturation = 1;
        // Colors the dark parts and the bright parts are multiplied by.
        public Vector3 DarkTint = Vector3.One;
        public Vector3 LightTint = Vector3.One;

        public bool ChangeNothing()
        {
            return Brightness == 1 && Contrast == 1 && Saturation == 1 && DarkTint == Vector3.One && LightTint == Vector3.One;
        }

        /// <summary>
        /// Goes toward the colors of a cue; a progress of 1 gives them exactly.
        /// </summary>
        public void BlendTo(SceneColorGrade ColorCue, float Progress)
        {
            Brightness = MathHelper.LerpPrecise(Brightness, ColorCue.Brightness, Progress);
            Contrast = MathHelper.LerpPrecise(Contrast, ColorCue.Contrast, Progress);
            Saturation = MathHelper.LerpPrecise(Saturation, ColorCue.Saturation, Progress);
            DarkTint = Vector3.LerpPrecise(DarkTint, CinematicScene.ReadVector(ColorCue.DarkTint, Vector3.One), Progress);
            LightTint = Vector3.LerpPrecise(LightTint, CinematicScene.ReadVector(ColorCue.LightTint, Vector3.One), Progress);
        }
    }
}
