using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A GROUND line of a town map's mapinfo.cfg (PlaceMapObject): the scene part it names, its place and its turn, the cfg's degrees in
    /// radians as PlaceMapObject keeps them. Such as East Harbor's pier (s0902), moved to -1310, -14, 750 and turned a quarter.
    /// </summary>
    public class DungeonGroundPlace
    {
        public readonly string Name;
        public readonly Vector3 Position;
        public readonly Vector3 Rotation;

        public DungeonGroundPlace(string Name, Vector3 Position, Vector3 Rotation)
        {
            this.Name = Name;
            this.Position = Position;
            this.Rotation = Rotation;
        }

        /// <summary>
        /// The part's world: turned about X, then Y, then Z, then moved to its place.
        /// </summary>
        public Matrix GetWorld()
        {
            return Matrix.CreateRotationX(Rotation.X) * Matrix.CreateRotationY(Rotation.Y) * Matrix.CreateRotationZ(Rotation.Z) * Matrix.CreateTranslation(Position);
        }
    }
}
