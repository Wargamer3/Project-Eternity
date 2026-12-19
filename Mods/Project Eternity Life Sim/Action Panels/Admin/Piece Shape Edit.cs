using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Swaps the look of placed pieces between two states: model, size, swatch, paint and price. Add each piece before changing it,
    // change the pieces, then add the edit to the history. Positions held by seats, doors and playtests stay with the live pieces.
    sealed class PieceShapeEdit : WorldEdit
    {
        readonly List<PlacedPiece> ListPieces;
        readonly List<MapInfo> ListChunks;
        readonly List<PlacedPiece> ListKept;

        public PieceShapeEdit(string Label)
            : base(Label)
        {
            ListPieces = new List<PlacedPiece>();
            ListChunks = new List<MapInfo>();
            ListKept = new List<PlacedPiece>();
        }

        public int Count
        {
            get
            {
                return ListPieces.Count;
            }
        }

        // Keeps the piece's look before the change.
        public void Add(PlacedPiece Piece, MapInfo Chunk)
        {
            ListPieces.Add(Piece);
            ListChunks.Add(Chunk);
            ListKept.Add(CatalogLayout.Clone(Piece));
        }

        // Saves the chunks and buildings of the changed pieces.
        public void QueueSaves()
        {
            HashSet<MapInfo> SetChunks = new HashSet<MapInfo>();
            HashSet<Structure> SetHouses = new HashSet<Structure>();
            for (int P = 0; P < ListPieces.Count; P++)
            {
                PlacedPiece ChangedPiece = ListPieces[P];
                if (ChangedPiece.Structure != null && SetHouses.Add(ChangedPiece.Structure))
                {
                    WorldStream.QueueWildStructureSave(ChangedPiece.Structure);
                }
                if (SetChunks.Add(ListChunks[P]))
                {
                    WorldStream.QueueChunkSave(ListChunks[P]);
                }
            }
            foreach (MapInfo ChangedChunk in SetChunks)
            {
                BuildingZones.Refresh(ChangedChunk);
            }
        }

        internal override bool Switch()
        {
            for (int P = 0; P < ListPieces.Count; P++)
            {
                if (!PieceTransformEdit.Present(ListChunks[P], ListPieces[P]))
                {
                    return false;
                }
            }
            for (int P = 0; P < ListPieces.Count; P++)
            {
                PlacedPiece LivePiece = ListPieces[P];
                PlacedPiece Current = CatalogLayout.Clone(LivePiece);
                LivePiece.ReleaseUsers();
                CatalogLayout.SetShape(LivePiece, ListKept[P]);
                ListKept[P] = Current;
            }
            QueueSaves();
            return true;
        }
    }
}
