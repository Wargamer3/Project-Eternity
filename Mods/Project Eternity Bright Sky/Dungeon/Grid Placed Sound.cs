using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A sound source of a part placed on the floor.
    /// </summary>
    public class GridPlacedSound
    {
        public const string RiverPartName = "river";
        private const int RiverSoundKind = 6;
        private const float RiverNear = 10f;
        private const float RiverFar = 2000f;

        public readonly int SoundKind;
        public readonly float Near;
        public readonly float Far;
        public readonly Vector3 Position;

        /// <summary>
        /// The part the sound comes from, empty for one of the map itself.
        /// </summary>
        public readonly string PartName;

        /// <summary>
        /// Whether the sound is only as loud as its nearest source, as a river's is.
        /// </summary>
        public readonly bool IsNearestHeard;

        public GridPlacedSound(GridMapSound Sound, Matrix PartWorld, string PartName)
        {
            this.PartName = PartName;
            IsNearestHeard = false;
            SoundKind = Sound.SoundKind;
            Near = Sound.Near;
            Far = Sound.Far;
            Position = Vector3.Transform(Sound.Position, PartWorld);
        }

        /// <summary>
        /// CEditMap::GetSeSrcVolPan: a cell of the river.
        /// </summary>
        public GridPlacedSound(Vector3 Position)
        {
            this.Position = Position;
            PartName = RiverPartName;
            IsNearestHeard = true;
            SoundKind = RiverSoundKind;
            Near = RiverNear;
            Far = RiverFar;
        }
    }
}
