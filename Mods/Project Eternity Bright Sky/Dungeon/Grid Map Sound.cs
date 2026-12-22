using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A sound source of a PARTS template (FUNC_SOUND_DATA): which of the map's sounds it makes, where in its part, and the distances it fades between.
    /// </summary>
    public class GridMapSound
    {
        public readonly int SoundKind;
        public readonly float Near;
        public readonly float Far;
        public Vector3 Position;

        public GridMapSound(int SoundKind, float Near, float Far)
        {
            this.SoundKind = SoundKind;
            this.Near = Near;
            this.Far = Far;
            Position = Vector3.Zero;
        }
    }
}
