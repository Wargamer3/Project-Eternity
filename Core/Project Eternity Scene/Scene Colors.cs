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
        // The color tables and how much of each is seen: two while one takes the place of the other. An empty path is none.
        public string FirstTable = string.Empty;
        public float FirstShare;
        public string SecondTable = string.Empty;
        public float SecondShare;

        public bool ChangeNothing()
        {
            return Brightness == 1 && Contrast == 1 && Saturation == 1 && DarkTint == Vector3.One && LightTint == Vector3.One && FirstShare == 0 && SecondShare == 0;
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
            FirstShare *= 1 - Progress;
            SecondShare *= 1 - Progress;
            if (ColorCue.TablePath.Length > 0)
            {
                AddTable(ColorCue.TablePath, ColorCue.TableStrength * Progress);
            }
        }

        private void AddTable(string TablePath, float Share)
        {
            if (TablePath == FirstTable)
            {
                FirstShare += Share;
            }
            else if (TablePath == SecondTable)
            {
                SecondShare += Share;
            }
            else if (FirstShare <= SecondShare)
            {
                FirstTable = TablePath;
                FirstShare = Share;
            }
            else
            {
                SecondTable = TablePath;
                SecondShare = Share;
            }
        }
    }
}
