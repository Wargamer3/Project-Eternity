using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The doors of the buildings around a character.
    public static class NearbyDoors
    {
        // The nearest one within the distance. Null for none.
        public static FurnitureItem FindNearest(PlayerCharacter Character, float DistanceFeet, bool IsSpellLocked, out MapInfo DoorChunk)
        {
            DoorChunk = Character.SharedMapContex.CurrentMapInfo;
            List<PieceGroup> ListGroup = new List<PieceGroup>();
            StructureWorld.Near(DoorChunk, PracticeMath.ToUnits(DistanceFeet), new List<Structure>(), ListGroup);
            FurnitureItem NearestLeaf = null;
            float NearestDistance = PracticeMath.ToUnits(DistanceFeet);
            foreach (PieceGroup ActiveGroup in ListGroup)
            {
                foreach (FurnitureItem Piece in ActiveGroup.Furniture)
                {
                    float Distance = Vector3.Distance(Piece.Position + ActiveGroup.Shift, Character.Position);
                    if (Piece.Kind == BoxKind.DoorLeaf && (Piece.SpellLock != null) == IsSpellLocked && Distance <= NearestDistance)
                    {
                        NearestLeaf = Piece;
                        NearestDistance = Distance;
                    }
                }
            }

            return NearestLeaf;
        }
    }
}
