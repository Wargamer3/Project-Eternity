using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Pieces the player named together, such as "Tavern chairs", with the chunk each was selected in.
    sealed class SceneSelectionSet
    {
        public string Name;
        public readonly Dictionary<PlacedPiece, MapInfo> DicChunkByPiece;

        public SceneSelectionSet(string Name)
        {
            this.Name = Name;
            DicChunkByPiece = new Dictionary<PlacedPiece, MapInfo>();
        }

        public void Add(SceneGroup Group)
        {
            foreach (KeyValuePair<PlacedPiece, MapInfo> Entry in Group.DicSelected)
            {
                DicChunkByPiece[Entry.Key] = Entry.Value;
            }
        }

        public void Remove(SceneGroup Group)
        {
            foreach (PlacedPiece Selected in Group.DicSelected.Keys)
            {
                DicChunkByPiece.Remove(Selected);
            }
        }

        // Forgets the pieces that were deleted or whose chunk or building was unloaded. Returns how many were forgotten.
        public int RemoveMissing()
        {
            List<PlacedPiece> ListMissing = new List<PlacedPiece>();
            foreach (KeyValuePair<PlacedPiece, MapInfo> Entry in DicChunkByPiece)
            {
                if (!PieceTransformEdit.Present(Entry.Value, Entry.Key))
                {
                    ListMissing.Add(Entry.Key);
                }
            }
            foreach (PlacedPiece Missing in ListMissing)
            {
                DicChunkByPiece.Remove(Missing);
            }
            return ListMissing.Count;
        }
    }
}
