using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The known ground and buildings with the changes of one route, and which tiles they change.
    /// </summary>
    public sealed class PathChangedGround
    {
        public readonly PathOwnChanges Changes;
        public readonly List<PathChunkGround> ListGround;
        public readonly List<PathStructure> ListStructure;
        // What is different on each tile, by its key.
        public readonly Dictionary<long, List<PathShape>> DicDifferenceByTile;

        public PathChangedGround(PathOwnChanges Changes, ICollection<PathChunkGround> ListKnownGround, ICollection<PathStructure> ListKnownStructure)
        {
            this.Changes = Changes;
            ListGround = new List<PathChunkGround>();
            ListStructure = new List<PathStructure>();
            DicDifferenceByTile = new Dictionary<long, List<PathShape>>();
            foreach (PathChunkGround KnownGround in ListKnownGround)
            {
                AddGround(KnownGround);
            }

            foreach (PathStructure KnownStructure in ListKnownStructure)
            {
                AddStructure(KnownStructure);
            }

            foreach (NavTriangle Surface in Changes.ListSurface)
            {
                NoteDifference(new PathShape(Surface, Vector3.Zero));
            }

            foreach (NavOffMeshLink Link in Changes.ListLink)
            {
                // Only the tiles at its ends know about it.
                PathShape LinkShape = new PathShape(Link, Vector3.Zero);
                NoteDifference(LinkShape, new PathShape(new NavOffMeshLink(Link.Kind, Link.Start, Link.Start), Vector3.Zero));
                NoteDifference(LinkShape, new PathShape(new NavOffMeshLink(Link.Kind, Link.End, Link.End), Vector3.Zero));
            }

            foreach (BoxVolume Solid in Changes.ListSolid)
            {
                NoteDifference(new PathShape(Solid, Vector3.Zero));
            }
        }

        public static bool OnlyLosesGround(List<PathShape> ListDifference)
        {
            foreach (PathShape DifferentShape in ListDifference)
            {
                if (!DifferentShape.IsCut())
                {
                    return false;
                }
            }

            return true;
        }

        private void AddGround(PathChunkGround KnownGround)
        {
            PathChunkGround ChangedGround = KnownGround;
            if (KnownGround.HasLoosePiece(Changes.IgnoredPiece) || KnownGround.HasLoosePiece(Changes.OmittedObstacle))
            {
                ChangedGround = KnownGround.CreateWithout(Changes.IgnoredPiece, Changes.OmittedObstacle);
                List<PathShape> ListEarlierShape = new List<PathShape>();
                KnownGround.AddShapesApartFrom(ChangedGround, ListEarlierShape);
                List<PathShape> ListLaterShape = new List<PathShape>();
                ChangedGround.AddShapesApartFrom(KnownGround, ListLaterShape);
                NoteDifferences(ListEarlierShape, ListLaterShape);
            }

            ListGround.Add(ChangedGround);
            foreach (NavCut Cut in Changes.ListCut)
            {
                PathShape CutShape = new PathShape(Cut, Changes.Shift);
                if (KnownGround.IsNear(CutShape))
                {
                    AddCut(KnownGround, Cut, CutShape);
                }
            }
        }

        private void AddCut(PathChunkGround KnownGround, NavCut Cut, PathShape CutShape)
        {
            if (!Cut.IsUnderCeiling)
            {
                // The ground is cut along its edge: nothing changes past it.
                NoteDifference(CutShape);
                return;
            }

            List<NavCut> ListOneCut = new List<NavCut>();
            ListOneCut.Add(Cut);
            Vector2 Lowest = CutShape.Lowest - new Vector2(KnownGround.Shift.X, KnownGround.Shift.Y);
            Vector2 Highest = CutShape.Highest - new Vector2(KnownGround.Shift.X, KnownGround.Shift.Y);
            foreach (NavTriangle Triangle in KnownGround.Ground.Triangles)
            {
                if (Triangle.LiesOutside(Lowest, Highest))
                {
                    continue;
                }

                NavTriangle WorldTriangle = new NavTriangle(Triangle.A + KnownGround.Shift, Triangle.B + KnownGround.Shift, Triangle.C + KnownGround.Shift, Triangle.Area);
                if (Changes.Cuts(WorldTriangle, ListOneCut))
                {
                    NoteDifference(CutShape, new PathShape(WorldTriangle, Vector3.Zero));
                }
            }
        }

        private void AddStructure(PathStructure KnownStructure)
        {
            PathStructure ChangedStructure = KnownStructure;
            if (IsPartOf(Changes.IgnoredPiece, KnownStructure.Building) || IsPartOf(Changes.OmittedObstacle, KnownStructure.Building))
            {
                ChangedStructure = new PathStructure(KnownStructure.Building, Changes.IgnoredPiece, Changes.OmittedObstacle);
                List<PathShape> ListEarlierShape = new List<PathShape>();
                KnownStructure.AddShapesTo(ListEarlierShape);
                List<PathShape> ListLaterShape = new List<PathShape>();
                ChangedStructure.AddShapesTo(ListLaterShape);
                NoteDifferences(ListEarlierShape, ListLaterShape);
            }

            ListStructure.Add(ChangedStructure);
        }

        private static bool IsPartOf(PlacedPiece Piece, Structure Building)
        {
            return Piece != null && Piece.Structure == Building;
        }

        private void NoteDifferences(List<PathShape> ListEarlierShape, List<PathShape> ListLaterShape)
        {
            foreach (PathShape DifferentShape in PathShape.GetDifferences(ListEarlierShape, ListLaterShape))
            {
                NoteDifference(DifferentShape);
            }
        }

        private void NoteDifference(PathShape DifferentShape)
        {
            NoteDifference(DifferentShape, DifferentShape);
        }

        // Where is the shape around which the tiles are different.
        private void NoteDifference(PathShape DifferentShape, PathShape Where)
        {
            float Reach = PathTileSource.GetReach();
            int LastX = PathTile.GetIndex(Where.Highest.X + Reach);
            int LastY = PathTile.GetIndex(Where.Highest.Y + Reach);
            for (int X = PathTile.GetIndex(Where.Lowest.X - Reach); X <= LastX; X++)
            {
                for (int Y = PathTile.GetIndex(Where.Lowest.Y - Reach); Y <= LastY; Y++)
                {
                    long Key = PathTile.GetKey(X, Y);
                    List<PathShape> ListDifference;
                    if (!DicDifferenceByTile.TryGetValue(Key, out ListDifference))
                    {
                        ListDifference = new List<PathShape>();
                        DicDifferenceByTile.Add(Key, ListDifference);
                    }

                    // A cut that takes several triangles away is one difference.
                    if (!ListDifference.Contains(DifferentShape))
                    {
                        ListDifference.Add(DifferentShape);
                    }
                }
            }
        }
    }
}
