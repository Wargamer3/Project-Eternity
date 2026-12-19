using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// An OBJ_ANIME line under a SKY line of a town map's mapinfo.cfg that turns one of the sky's frames (property 0, mode 0: ObjAnimePlay's
    /// linear rotation): the sky layer (0 to 4), the frame, its first turn and what it adds each frame, in degrees. Such as East Harbor's
    /// "sky" turning 0.005 degrees a frame about Y and its clouds "sora1" and "sora2" twice and four times as fast.
    /// </summary>
    public class DungeonSkyTurn
    {
        public readonly int SkyIndex;
        public readonly string FrameName;
        public readonly Vector3 Start;
        public readonly Vector3 Step;

        public DungeonSkyTurn(int SkyIndex, string FrameName, Vector3 Start, Vector3 Step)
        {
            this.SkyIndex = SkyIndex;
            this.FrameName = FrameName;
            this.Start = Start;
            this.Step = Step;
        }

        /// <summary>
        /// The frame's turn in radians after that many frames.
        /// </summary>
        public Vector3 GetTurn(float Frames)
        {
            return (Start + Step * Frames) * (MathHelper.Pi / 180f);
        }
    }
}
