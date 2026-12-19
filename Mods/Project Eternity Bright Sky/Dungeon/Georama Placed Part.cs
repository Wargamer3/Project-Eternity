using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A part standing on a town's grid (CMapParts in CEditGround::parts): its plot, the cells it covers (its plot's), the part drawn (a road
    /// cell's piece follows its neighbours), its quarter turns from -1 to 2 (rot_y) and its place, the centre of its cells. A road re-tiled
    /// or a part moved is replaced by a new one, so that the screen sees what changed.
    /// </summary>
    public class GeoramaPlacedPart
    {
        public readonly int Plot;
        public readonly GeoramaMapInfo.PartSubtypes Subtype;
        public readonly GeoramaShape Shape;
        public readonly DungeonScenePart DrawnPart;
        public readonly int Turn;
        public readonly Vector3 Position;
        public readonly int AreaIndex;

        /// <summary>
        /// The river piece it shows (CMapParts::handle of a river part: RIVER 0 to 5 by its neighbours, 6 a bridge), NoPiece for other parts.
        /// </summary>
        public readonly int Piece;
        public const int NoPiece = -1;

        public GeoramaPlacedPart(int Plot, GeoramaMapInfo.PartSubtypes Subtype, GeoramaShape Shape, DungeonScenePart DrawnPart, int Turn, Vector3 Position,
            int AreaIndex)
            : this(Plot, Subtype, Shape, DrawnPart, Turn, Position, AreaIndex, NoPiece)
        {
        }

        public GeoramaPlacedPart(int Plot, GeoramaMapInfo.PartSubtypes Subtype, GeoramaShape Shape, DungeonScenePart DrawnPart, int Turn, Vector3 Position,
            int AreaIndex, int Piece)
        {
            this.Piece = Piece;
            this.Plot = Plot;
            this.Subtype = Subtype;
            this.Shape = Shape;
            this.DrawnPart = DrawnPart;
            this.Turn = Turn;
            this.Position = Position;
            this.AreaIndex = AreaIndex;
        }

        public int Width
        {
            get
            {
                return Shape.GetTurnedWidth(Turn);
            }
        }

        public int Height
        {
            get
            {
                return Shape.GetTurnedHeight(Turn);
            }
        }

        public int GetCell(int X, int Y)
        {
            return Shape.GetCell(X, Y, Turn);
        }

        /// <summary>
        /// The quarter turns as an angle (CMapParts::SetRotY: 0.5 pi a turn).
        /// </summary>
        public static float GetTurnAngle(int Turn)
        {
            return MathHelper.PiOver2 * Turn;
        }

        /// <summary>
        /// Its model's world: turned about Y, then moved to its place, as the cfg's GROUND lines are.
        /// </summary>
        public Matrix GetWorld()
        {
            return Matrix.CreateRotationY(GetTurnAngle(Turn)) * Matrix.CreateTranslation(Position);
        }

        /// <summary>
        /// The same part elsewhere or drawn as another piece.
        /// </summary>
        public GeoramaPlacedPart Moved(DungeonScenePart NewDrawnPart, int NewTurn, Vector3 NewPosition)
        {
            return new GeoramaPlacedPart(Plot, Subtype, Shape, NewDrawnPart, NewTurn, NewPosition, AreaIndex, Piece);
        }

        /// <summary>
        /// A river cell re-tiled (CEditGround::SetRiverParts): the piece its neighbours call for, turned; same plot and place.
        /// </summary>
        public GeoramaPlacedPart MovedPiece(DungeonScenePart NewDrawnPart, int NewPiece, int NewTurn)
        {
            return new GeoramaPlacedPart(Plot, Subtype, Shape, NewDrawnPart, NewTurn, Position, AreaIndex, NewPiece);
        }
    }
}
