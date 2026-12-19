namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A road tile, bridge part or prop the generator leaves outside lots, with its world origin. A save would store it alone in a
    // wild structure at that origin.
    public sealed class GeneratedWildPiece
    {
        public readonly BuildingItem Piece;
        public readonly double OriginX;
        public readonly double OriginY;
        // Road tiles sit on the ground under their origin. Other pieces keep their generated height.
        public readonly bool FollowsGround;

        public GeneratedWildPiece(BuildingItem Piece, double OriginX, double OriginY, bool FollowsGround)
        {
            this.Piece = Piece;
            this.OriginX = OriginX;
            this.OriginY = OriginY;
            this.FollowsGround = FollowsGround;
        }
    }
}
