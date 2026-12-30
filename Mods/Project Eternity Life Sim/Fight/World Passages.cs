using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The trees and the fires near a point of the world that a spell can go in by and come out of.
    public static class WorldPassages
    {
        // The nearest tree with a trunk one can step into, within the distance of the point in the chunk. False for none. Tree: in the frame of the chunk.
        public static bool FindTree(MapInfo Chunk, Vector2 LocalPoint, float DistanceUnits, out Vector3 Tree)
        {
            Tree = Vector3.Zero;
            if (Chunk == null || Chunk.Scatter == null)
            {
                return false;
            }

            bool IsFound = false;
            float NearestDistance = DistanceUnits;
            foreach (ScatterSpot Plant in Chunk.Scatter)
            {
                float Distance = Vector2.Distance(new Vector2(Plant.Position.X, Plant.Position.Y), LocalPoint);
                if (ForestScatter.CrownRadius(Plant) > 0f && Distance <= NearestDistance)
                {
                    IsFound = true;
                    NearestDistance = Distance;
                    Tree = Plant.Position;
                }
            }

            return IsFound;
        }

        // The nearest fire of a hearth, the same way. Fire: where one stands to use it.
        public static bool FindFire(MapInfo Chunk, Vector2 LocalPoint, float DistanceUnits, out Vector3 Fire)
        {
            Fire = Vector3.Zero;
            if (Chunk == null)
            {
                return false;
            }

            List<PieceGroup> ListGroup = new List<PieceGroup>();
            StructureWorld.Near(Chunk, DistanceUnits, new List<Structure>(), ListGroup);
            bool IsFound = false;
            float NearestDistance = DistanceUnits;
            foreach (PieceGroup ActiveGroup in ListGroup)
            {
                foreach (FurnitureItem Piece in ActiveGroup.Furniture)
                {
                    Vector3 Place = Piece.Position + ActiveGroup.Shift;
                    float Distance = Vector2.Distance(new Vector2(Place.X, Place.Y), LocalPoint);
                    if (Distance <= NearestDistance && HasFire(Piece))
                    {
                        IsFound = true;
                        NearestDistance = Distance;
                        Fire = Piece.Beside() + ActiveGroup.Shift;
                    }
                }
            }

            return IsFound;
        }

        private static bool HasFire(FurnitureItem Piece)
        {
            CatalogItem Card = BuildCatalog.Find(Piece.Interaction);
            return Card != null && !string.IsNullOrEmpty(Card.FireAnimation);
        }
    }
}
