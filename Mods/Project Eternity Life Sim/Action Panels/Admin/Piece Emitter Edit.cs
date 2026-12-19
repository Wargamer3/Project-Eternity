namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Swaps a piece's light and sound settings between two states. Keep the settings before the change, change the piece, then add the
    // edit to the history.
    sealed class PieceEmitterEdit : WorldEdit
    {
        readonly MapInfo Chunk;
        readonly FurnitureItem Piece;
        readonly FurnitureItem Kept;

        public PieceEmitterEdit(MapInfo Chunk, FurnitureItem Piece)
            : base("light and sound")
        {
            this.Chunk = Chunk;
            this.Piece = Piece;
            Kept = new FurnitureItem();
            Kept.CopyEmitter(Piece);
        }

        // Saves the piece's chunk or building after a change.
        public static void QueueSave(MapInfo Chunk, FurnitureItem Piece)
        {
            Piece.Moved();
            if (Piece.Structure != null)
            {
                WorldStream.QueueWildStructureSave(Piece.Structure);
            }
            WorldStream.QueueChunkSave(Chunk);
        }

        internal override bool Switch()
        {
            if (!PieceTransformEdit.Present(Chunk, Piece))
            {
                return false;
            }
            FurnitureItem Current = new FurnitureItem();
            Current.CopyEmitter(Piece);
            Piece.CopyEmitter(Kept);
            Kept.CopyEmitter(Current);
            QueueSave(Chunk, Piece);
            return true;
        }
    }
}
