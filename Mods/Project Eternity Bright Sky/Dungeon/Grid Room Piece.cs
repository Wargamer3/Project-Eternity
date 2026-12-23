using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A piece of a finished map's part in a script's hands (_EOH_SYNC_OBJ with a part and a piece): where the script put it, and whether it is there.
    /// </summary>
    public class GridRoomPiece
    {
        /// <summary>
        /// The part the piece moves inside of.
        /// </summary>
        public readonly GridRoomPart Part;
        public readonly GridMapPiece Piece;

        /// <summary>
        /// PIECE_TIME: the piece is there at the hour of the map.
        /// </summary>
        public bool IsInTime;
        public Vector3 Position;
        public Vector3 Rotation;
        public Vector3 Scale;
        public bool IsShown;

        /// <summary>
        /// How the floor holds the piece now, until GridFloor.PlaceRoomPiece places it again.
        /// </summary>
        public Matrix PlacedWorld;
        public bool IsPlacedShown;

        public GridRoomPiece(GridRoomPart Part, GridMapPiece Piece, bool IsInTime)
        {
            this.Part = Part;
            this.Piece = Piece;
            this.IsInTime = IsInTime;
            Position = Piece.Position;
            Rotation = Piece.Rotation;
            Scale = Piece.Scale;
            IsShown = Piece.IsShown;
            PlacedWorld = GetWorld();
            IsPlacedShown = IsDrawn;
        }

        public bool IsDrawn
        {
            get
            {
                return IsShown && IsInTime && Part.IsShown && !Part.IsInCameraWay;
            }
        }

        /// <summary>
        /// Whether the piece or its part moved, came or left since the floor last placed it.
        /// </summary>
        public bool IsChanged
        {
            get
            {
                return IsPlacedShown != IsDrawn || PlacedWorld != GetWorld();
            }
        }

        public Matrix GetWorld()
        {
            return Matrix.CreateScale(Scale) * Matrix.CreateRotationX(Rotation.X) * Matrix.CreateRotationY(Rotation.Y) * Matrix.CreateRotationZ(Rotation.Z)
                * Matrix.CreateTranslation(Position) * Part.GetWorld();
        }
    }
}
