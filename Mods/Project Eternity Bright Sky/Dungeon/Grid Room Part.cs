using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A part of a finished map in a script's hands (_EOH_SYNC_OBJ with a part alone, or with one of its pieces): where the part stands, whether it is
    /// there, and the pieces it carries.
    /// </summary>
    public class GridRoomPart
    {
        public readonly string Name;
        public readonly List<GridRoomPiece> ListPiece;
        public Vector3 Position;
        public Vector3 Rotation;
        public Vector3 Scale;
        public bool IsShown;

        public GridRoomPart(GridMapPlacedPart PlacedPart)
        {
            Name = PlacedPart.Name;
            ListPiece = new List<GridRoomPiece>();
            Position = PlacedPart.Position;
            Rotation = PlacedPart.Rotation;
            Scale = PlacedPart.Scale;
            IsShown = PlacedPart.IsShown;
        }

        public Matrix GetWorld()
        {
            return Matrix.CreateScale(Scale) * Matrix.CreateRotationX(Rotation.X) * Matrix.CreateRotationY(Rotation.Y) * Matrix.CreateRotationZ(Rotation.Z)
                * Matrix.CreateTranslation(Position);
        }

        /// <summary>
        /// The piece of that name, or null when the part has none.
        /// </summary>
        public GridRoomPiece GetPiece(string PieceName)
        {
            foreach (GridRoomPiece ActivePiece in ListPiece)
            {
                if (ActivePiece.Piece.Name == PieceName)
                {
                    return ActivePiece;
                }
            }

            return null;
        }
    }
}
