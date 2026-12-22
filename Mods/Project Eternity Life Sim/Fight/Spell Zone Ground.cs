using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The ground a spell acts on, as brambles that grow only where there are plants, or water that makes only stone slippery. The spell leaves other ground as it is.
    public sealed class SpellZoneGround
    {
        private readonly List<SurfaceKind> ListSurface;

        // Surfaces: the kinds of ground (SurfaceKind), separated by |.
        public SpellZoneGround(string Surfaces)
        {
            ListSurface = new List<SurfaceKind>();
            foreach (string SurfaceName in Surfaces.Split('|'))
            {
                SurfaceKind Surface;
                if (System.Enum.TryParse(SurfaceName, out Surface))
                {
                    ListSurface.Add(Surface);
                }
            }
        }

        public bool Covers(Vector3 Position, MapInfo Frame)
        {
            return ListSurface.Contains(GetSurface(Position, Frame));
        }

        // The ground under the position, in the frame of the map given. The floor of a built place is stone.
        public static SurfaceKind GetSurface(Vector3 Position, MapInfo Frame)
        {
            if (Frame == null || Frame.Heights == null)
            {
                return SurfaceKind.Rock;
            }

            Vector3 Shift = ChunkOrigin.Shift(Frame);
            GroundCover Cover = SurfaceData.At(Position.X + Shift.X, Position.Y + Shift.Z, Position.Z);
            return Cover.Kind;
        }
    }
}
