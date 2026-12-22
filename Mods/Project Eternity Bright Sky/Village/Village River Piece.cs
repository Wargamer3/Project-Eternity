using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A corner of a river's cell: which of the river's pieces it is, how many quarters it turns and where it lies.
    /// </summary>
    public class VillageRiverPiece
    {
        public readonly int Shape;
        public readonly int Turn;
        public readonly Vector3 Position;

        public VillageRiverPiece(int Shape, int Turn, Vector3 Position)
        {
            this.Shape = Shape;
            this.Turn = Turn;
            this.Position = Position;
        }

        /// <summary>
        /// CEditMap::CreateGrid's four turns, which go against the parts' own.
        /// </summary>
        public int PartTurn
        {
            get
            {
                return VillagePlacedPart.LimitTurn(-Turn * VillagePlacedPart.QuarterTurn);
            }
        }

        public Matrix GetWorld()
        {
            return VillagePlacedPart.GetWorld(Position, PartTurn);
        }
    }
}
