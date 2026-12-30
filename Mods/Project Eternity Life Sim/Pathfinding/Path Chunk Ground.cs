using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// What can be walked on in a chunk, with its trees and the pieces that belong to no building, kept until something changes there.
    /// </summary>
    public sealed class PathChunkGround
    {
        public readonly MapInfo Chunk;
        // From the space of the chunk to that of the world.
        public readonly Vector3 Shift;
        public readonly Vector2 Span;
        public readonly NavSourceGeometry Ground;
        // The floors of a building that goes past the edge of the chunk go past it too.
        public readonly bool HasOverhang;
        private readonly int Stamp;
        // The land before anything stands on it, kept for the next reading as long as it stays the same.
        private readonly List<NavTriangle> ListLandTriangle;
        private readonly List<BoxVolume> ListFordBed;
        private readonly int LandStamp;
        // The first solids are those of the pieces that belong to no building. The trees and the bushes come after them.
        private readonly int LooseSolidCount;
        // Of the triangles, in the space of the world.
        private readonly Vector2 Lowest;
        private readonly Vector2 Highest;

        public PathChunkGround(MapInfo Chunk)
            : this(Chunk, null)
        {
        }

        // EarlierGround is what was known of the chunk until now, or null.
        public PathChunkGround(MapInfo Chunk, PathChunkGround EarlierGround)
        {
            this.Chunk = Chunk;
            Stamp = GetStamp(Chunk);
            LandStamp = GetLandStamp(Chunk);
            ListFordBed = RoadTravel.FordBeds(Chunk);
            if (EarlierGround != null && EarlierGround.LandStamp == LandStamp && HasSameFords(EarlierGround.ListFordBed))
            {
                ListLandTriangle = EarlierGround.ListLandTriangle;
            }
            else
            {
                ListLandTriangle = LocalPathQuery.CreateLand(Chunk, ListFordBed);
            }

            Shift = new Vector3(StructureWorld.OriginOf(Chunk), 0f);
            Span = PathWorld.GetSpan(Chunk);
            Ground = LocalPathQuery.CreateChunkGround(Chunk, ListLandTriangle);
            List<BoxVolume> ListLooseSolid = new List<BoxVolume>();
            StructureWorld.Solids(Chunk.LooseFurniture, Chunk.LooseBuildings, Vector2.Zero, ListLooseSolid);
            LooseSolidCount = ListLooseSolid.Count;
            Vector3 LowestCorner = Vector3.Zero;
            Vector3 HighestCorner = new Vector3(Span, 0f);
            foreach (NavTriangle Triangle in Ground.Triangles)
            {
                LowestCorner = Vector3.Min(LowestCorner, Vector3.Min(Vector3.Min(Triangle.A, Triangle.B), Triangle.C));
                HighestCorner = Vector3.Max(HighestCorner, Vector3.Max(Vector3.Max(Triangle.A, Triangle.B), Triangle.C));
            }

            HasOverhang = LowestCorner.X < -1f || LowestCorner.Y < -1f || HighestCorner.X > Span.X + 1f || HighestCorner.Y > Span.Y + 1f;
            Lowest = new Vector2(LowestCorner.X + Shift.X, LowestCorner.Y + Shift.Y);
            Highest = new Vector2(HighestCorner.X + Shift.X, HighestCorner.Y + Shift.Y);
        }

        // The same ground for someone these pieces don't stop. Either can be null.
        private PathChunkGround(PathChunkGround Known, PlacedPiece IgnoredPiece, FurnitureItem OmittedObstacle)
        {
            Chunk = Known.Chunk;
            Shift = Known.Shift;
            Span = Known.Span;
            HasOverhang = Known.HasOverhang;
            Lowest = Known.Lowest;
            Highest = Known.Highest;
            Stamp = Known.Stamp;
            ListLandTriangle = Known.ListLandTriangle;
            ListFordBed = Known.ListFordBed;
            LandStamp = Known.LandStamp;
            Ground = new NavSourceGeometry();
            Ground.Triangles.AddRange(Known.Ground.Triangles);
            Ground.Links.AddRange(Known.Ground.Links);
            Ground.Trunks.AddRange(Known.Ground.Trunks);
            StructureWorld.Solids(Chunk.LooseFurniture, Chunk.LooseBuildings, Vector2.Zero, Ground.Blockers, IgnoredPiece, OmittedObstacle);
            LooseSolidCount = Ground.Blockers.Count;
            Ground.Blockers.AddRange(Known.Ground.Blockers.GetRange(Known.LooseSolidCount, Known.Ground.Blockers.Count - Known.LooseSolidCount));
        }

        public PathChunkGround CreateWithout(PlacedPiece IgnoredPiece, FurnitureItem OmittedObstacle)
        {
            return new PathChunkGround(this, IgnoredPiece, OmittedObstacle);
        }

        public bool HasLoosePiece(PlacedPiece Piece)
        {
            if (Piece == null || Piece.Structure != null)
            {
                return false;
            }

            foreach (FurnitureItem LooseFurniture in Chunk.LooseFurniture)
            {
                if (LooseFurniture == Piece)
                {
                    return true;
                }
            }

            foreach (BuildingItem LooseBuilding in Chunk.LooseBuildings)
            {
                if (LooseBuilding == Piece)
                {
                    return true;
                }
            }

            return false;
        }

        public bool IsNear(PathShape Shape)
        {
            return HasOverhang || (Shape.Highest.X >= Shift.X && Shape.Lowest.X <= Shift.X + Span.X && Shape.Highest.Y >= Shift.Y && Shape.Lowest.Y <= Shift.Y + Span.Y);
        }

        // All but the triangles both readings have at the same place, as those of the land when only a building came or went. There can be thousands of them.
        public void AddShapesApartFrom(PathChunkGround OtherReading, List<PathShape> ListShape)
        {
            List<NavTriangle> ListOtherTriangle = OtherReading.Ground.Triangles;
            for (int T = 0; T < Ground.Triangles.Count; T++)
            {
                NavTriangle Triangle = Ground.Triangles[T];
                if (T >= ListOtherTriangle.Count || !Triangle.IsSame(ListOtherTriangle[T]))
                {
                    ListShape.Add(new PathShape(Triangle, Shift));
                }
            }

            AddPiecesTo(ListShape);
        }

        // What the ladders, the solids and the trees of the chunk take, and the land with them.
        public void GetWholeArea(out Vector2 LowestCorner, out Vector2 HighestCorner)
        {
            LowestCorner = Lowest;
            HighestCorner = Highest;
            List<PathShape> ListPiece = new List<PathShape>();
            AddPiecesTo(ListPiece);
            foreach (PathShape Piece in ListPiece)
            {
                LowestCorner = Vector2.Min(LowestCorner, Piece.Lowest);
                HighestCorner = Vector2.Max(HighestCorner, Piece.Highest);
            }
        }

        private void AddPiecesTo(List<PathShape> ListShape)
        {
            foreach (NavOffMeshLink Link in Ground.Links)
            {
                ListShape.Add(new PathShape(Link, Shift));
            }

            foreach (BoxVolume Solid in Ground.Blockers)
            {
                ListShape.Add(new PathShape(Solid, Shift));
            }

            foreach (TreeTrunk Trunk in Ground.Trunks)
            {
                ListShape.Add(new PathShape(GetWorldTrunk(Trunk)));
            }
        }

        internal TreeTrunk GetWorldTrunk(TreeTrunk Trunk)
        {
            return new TreeTrunk(Trunk.Collider, Trunk.Position + new Vector3(Shift.X, 0f, Shift.Y), Trunk.Scale);
        }

        public bool HasChanged()
        {
            return Stamp != GetStamp(Chunk);
        }

        private bool HasSameFords(List<BoxVolume> ListEarlierFordBed)
        {
            if (ListEarlierFordBed.Count != ListFordBed.Count)
            {
                return false;
            }

            for (int F = 0; F < ListFordBed.Count; F++)
            {
                if (!new PathShape(ListFordBed[F], Vector3.Zero).Equals(new PathShape(ListEarlierFordBed[F], Vector3.Zero)))
                {
                    return false;
                }
            }

            return true;
        }

        private static int GetLandStamp(MapInfo Chunk)
        {
            return HashCode.Combine(RuntimeHelpers.GetHashCode(Chunk.Heights), Chunk.Heights.ShapeRevision, Chunk.Water.Count);
        }

        private static int GetStamp(MapInfo Chunk)
        {
            HashCode Hash = new HashCode();
            Hash.Add(GetLandStamp(Chunk));
            if (Chunk.Scatter != null)
            {
                Hash.Add(RuntimeHelpers.GetHashCode(Chunk.Scatter));
                Hash.Add(Chunk.Scatter.Count);
            }

            foreach (FurnitureItem LooseFurniture in Chunk.LooseFurniture)
            {
                AddPiece(ref Hash, LooseFurniture);
                Hash.Add(LooseFurniture.Kind);
                Hash.Add(LooseFurniture.Open);
            }

            foreach (BuildingItem LooseBuilding in Chunk.LooseBuildings)
            {
                AddPiece(ref Hash, LooseBuilding);
                Hash.Add(LooseBuilding.Kind);
            }

            // A ford of a neighbor can reach into the water of this chunk.
            foreach (MapInfo Neighbor in Chunk.DicNeighbourByName.Values)
            {
                if (Neighbor != null)
                {
                    Hash.Add(Neighbor.LooseBuildings.Count);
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
    }
}
