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

        /// <summary>
        /// The district of the town the part comes with, none for a part of the map itself.
        /// </summary>
        public readonly string DistrictName;

        /// <summary>
        /// PARTS_GROUP: the parts a fixed camera hides together, such as the wall it looks through.
        /// </summary>
        public string GroupName;
        public Vector3 Position;
        public Vector3 Rotation;
        public Vector3 Scale;

        public GridMapPlacedPart(string Name, bool IsShown)
        {
            this.IsShown = IsShown;
            this.Name = Name;
            TemplateName = Name;
            DistrictName = string.Empty;
            GroupName = string.Empty;
            Position = Vector3.Zero;
            Rotation = Vector3.Zero;
            Scale = Vector3.One;
        }

        /// <summary>
        /// The same place under another name, such as a part of a district of the town.
        /// </summary>
        public GridMapPlacedPart(GridMapPlacedPart Source, string Name, string TemplateName, string DistrictName)
        {
            this.DistrictName = DistrictName;
            this.Name = Name;
            this.TemplateName = TemplateName;
            IsShown = Source.IsShown;
            GroupName = Source.GroupName;
            Position = Source.Position;
            Rotation = Source.Rotation;
            Scale = Source.Scale;
        }

        public Matrix GetWorld()
        {
            return Matrix.CreateScale(Scale) * Matrix.CreateRotationX(Rotation.X) * Matrix.CreateRotationY(Rotation.Y) * Matrix.CreateRotationZ(Rotation.Z)
                * Matrix.CreateTranslation(Position);
        }
    }
}
