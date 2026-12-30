using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// What stands in the way in a building, in the space of the world, kept until the building changes.
    /// </summary>
    public sealed class PathStructure
    {
        public readonly Structure Building;
        public readonly BoundingBox Bounds;
        public readonly List<BoxVolume> ListSolid;
        private readonly int Revision;
        private readonly int PieceCount;
        // Of the pieces the ground of the chunks under the building is made with: the floors, the stairs, the roads, the ladders and the walls beside them.
        private readonly int GroundStamp;
        // The pieces were let go since they were read, too far from the players. What is known of them stays true until they come back, and they are read again then.
        private bool WasUnloaded;

        public PathStructure(Structure Building)
            : this(Building, null, null)
        {
        }

        // The building for someone these pieces don't stop. Either can be null.
        public PathStructure(Structure Building, PlacedPiece IgnoredPiece, FurnitureItem OmittedObstacle)
        {
            this.Building = Building;
            Bounds = Building.Bounds;
            Revision = Building.Revision;
            PieceCount = Building.Count;
            GroundStamp = GetGroundStamp(Building);
            ListSolid = new List<BoxVolume>();
            StructureWorld.Solids(Building.Furniture, Building.Buildings, Building.Origin, ListSolid, IgnoredPiece, OmittedObstacle);
        }

        public void AddShapesTo(List<PathShape> ListShape)
        {
            foreach (BoxVolume Solid in ListSolid)
            {
                ListShape.Add(new PathShape(Solid, Vector3.Zero));
            }
        }

        // Whether the ground read with the earlier building is still that of this one.
        public bool HasGroundOf(PathStructure EarlierStructure)
        {
            return !EarlierStructure.WasUnloaded && EarlierStructure.GroundStamp == GroundStamp;
        }

        private static int GetGroundStamp(Structure Building)
        {
            HashCode Hash = new HashCode();
            Hash.Add(Building.Origin);
            foreach (BuildingItem Piece in Building.Buildings)
            {
                AddPiece(ref Hash, Piece);
                Hash.Add(Piece.Kind);
            }

            foreach (FurnitureItem Piece in Building.Furniture)
            {
                if (Piece.Interaction == BuiltLadder.Name)
                {
                    AddPiece(ref Hash, Piece);
                }
            }

            return Hash.ToHashCode();
        }

        private static void AddPiece(ref HashCode Hash, PlacedPiece Piece)
        {
            Hash.Add(Piece.Position);
            Hash.Add(Piece.Width);
            Hash.Add(Piece.Length);
            Hash.Add(Piece.Height);
            Hash.Add(Piece.Angle);
            Hash.Add(Piece.Model);
        }

        public void NoteUnloaded()
        {
            WasUnloaded = true;
        }

        public bool HasChanged()
        {
            return Building.PiecesLoaded && (WasUnloaded || Building.Revision != Revision || Building.Count != PieceCount);
        }
    }
}
