using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A named place of a map (FUNC_DATA "pos"), such as where a resident stands in a house.
    /// </summary>
    public class GridMapPoint
    {
        public readonly string Name;
        public readonly Vector3 Position;
        public readonly Vector3 Rotation;

        public GridMapPoint(string Name, Vector3 Position, Vector3 Rotation)
        {
            this.Name = Name;
            this.Position = Position;
            this.Rotation = Rotation;
        }
    }
}
