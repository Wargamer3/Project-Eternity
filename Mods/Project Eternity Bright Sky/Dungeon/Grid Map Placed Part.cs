using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A part a finished map places itself (MAP_PARTS): its own name, the template it shows (PARTS_NAME) and where it stands. A map may place the same
    /// template more than once.
    /// </summary>
    public class GridMapPlacedPart
    {
        public readonly string Name;

        /// <summary>
        /// MAP_PARTS's second part: a hidden one waits for a script to show it.
        /// </summary>
        public readonly bool IsShown;
        public string TemplateName;
        public Vector3 Position;
        public Vector3 Rotation;
        public Vector3 Scale;

        public GridMapPlacedPart(string Name, bool IsShown)
        {
            this.IsShown = IsShown;
            this.Name = Name;
            TemplateName = Name;
            Position = Vector3.Zero;
            Rotation = Vector3.Zero;
            Scale = Vector3.One;
        }

        public Matrix GetWorld()
        {
            return Matrix.CreateScale(Scale) * Matrix.CreateRotationX(Rotation.X) * Matrix.CreateRotationY(Rotation.Y) * Matrix.CreateRotationZ(Rotation.Z)
                * Matrix.CreateTranslation(Position);
        }
    }
}
