using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One PIECE of a Dark Cloud 2 PARTS template: a model of the map's .pcp packs placed inside the template.
    /// Its turn is in radians and builds T * Rz * Ry * Rx * S in the game's column-vector terms. PIECE_COL_TYPE 1 hides it from collision
    /// queries (CMapPiece::GetPoly), and PIECE_TIME shows it from its start hour up to its end hour, wrapping at midnight, or always when they match.
    /// </summary>
    public class GridMapPiece
    {
        public readonly string ModelName;
        public readonly bool IsShown;
        public string Name;
        public Vector3 Position;
        public Vector3 Rotation;
        public Vector3 Scale;
        public int CollisionType;
        public int StartHour;
        public int EndHour;

        /// <summary>
        /// PIECE_MATERIAL: the frames with a colour of the script's.
        /// </summary>
        public readonly List<GridPieceMaterial> ListMaterial;

        public Matrix Local
        {
            get
            {
                return Matrix.CreateScale(Scale) * Matrix.CreateRotationX(Rotation.X) * Matrix.CreateRotationY(Rotation.Y) * Matrix.CreateRotationZ(Rotation.Z)
                    * Matrix.CreateTranslation(Position);
            }
        }

        public GridMapPiece(string ModelName, bool IsShown)
        {
            this.ModelName = ModelName;
            this.IsShown = IsShown;
            Name = ModelName;
            Position = Vector3.Zero;
            Rotation = Vector3.Zero;
            Scale = Vector3.One;
            CollisionType = 0;
            StartHour = 0;
            EndHour = 0;
            ListMaterial = new List<GridPieceMaterial>();
        }

        public bool IsShownAt(float Hour)
        {
            return IsInHours(Hour, StartHour, EndHour);
        }

        /// <summary>
        /// CheckTime: from the start to the end, through midnight when the start comes after the end, always when they are the same.
        /// </summary>
        public static bool IsInHours(float Hour, float StartHour, float EndHour)
        {
            if (StartHour == EndHour)
            {
                return true;
            }

            if (StartHour < EndHour)
            {
                return Hour >= StartHour && Hour < EndHour;
            }

            return Hour >= StartHour || Hour < EndHour;
        }
    }
}
