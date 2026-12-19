using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class BrushShapeEdit : WorldEdit
    {
        readonly MapInfo Chunk;
        readonly FurnitureItem Piece;
        List<ConvexBrush> ListBrushes;

        internal BrushShapeEdit(MapInfo Chunk, FurnitureItem Piece)
            : base("brush shape")
        {
            this.Chunk = Chunk;
            this.Piece = Piece;
            ListBrushes = new List<ConvexBrush>();
            foreach (ConvexBrush Brush in Piece.Brushes)
            {
                ListBrushes.Add(Brush.Clone());
            }
        }

        internal override bool Switch()
        {
            if (!PieceTransformEdit.Present(Chunk, Piece))
            {
                return false;
            }
            List<ConvexBrush> ListPrevious = Piece.Brushes;
            Piece.Brushes = ListBrushes;
            ListBrushes = ListPrevious;
            Piece.Moved();
            if (Piece.Structure != null)
            {
                WorldStream.QueueWildStructureSave(Piece.Structure);
            }
            WorldStream.QueueChunkSave(Chunk);
            return true;
        }
    }
}
