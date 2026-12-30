using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// What a route changes on the ground for itself alone: the places the other fighters hold, a jump the walker knows, the door it is about to open, the bed it goes to.
    /// </summary>
    public sealed class PathOwnChanges
    {
        // From the space of the chunk the walker is in to that of the world.
        public readonly Vector3 Shift;
        // In the space of the chunk the walker is in.
        public readonly List<NavCut> ListCut;
        // In the space of the world.
        public readonly List<NavOffMeshLink> ListLink;
        public readonly List<NavTriangle> ListSurface;
        public readonly List<BoxVolume> ListSolid;
        // The pieces that don't stand in its way, or null.
        public readonly PlacedPiece IgnoredPiece;
        public readonly FurnitureItem OmittedObstacle;

        public PathOwnChanges(MapInfo Home, IList<NavCut> Cuts, IList<NavOffMeshLink> ExtraLinks, IList<NavTriangle> ExtraSurfaces, PlacedPiece IgnoredPiece, FurnitureItem OmittedObstacle,
            FurnitureItem OpeningDoor)
        {
            Shift = new Vector3(StructureWorld.OriginOf(Home), 0f);
            this.IgnoredPiece = IgnoredPiece;
            this.OmittedObstacle = OmittedObstacle;
            ListCut = new List<NavCut>();
            ListLink = new List<NavOffMeshLink>();
            ListSurface = new List<NavTriangle>();
            ListSolid = new List<BoxVolume>();
            if (Cuts != null)
            {
                ListCut.AddRange(Cuts);
            }

            if (ExtraLinks != null)
            {
                foreach (NavOffMeshLink Link in ExtraLinks)
                {
                    ListLink.Add(new NavOffMeshLink(Link.Kind, Link.Start + Shift, Link.End + Shift));
                }
            }

            if (ExtraSurfaces != null)
            {
                foreach (NavTriangle Surface in ExtraSurfaces)
                {
                    ListSurface.Add(new NavTriangle(Surface.A + Shift, Surface.B + Shift, Surface.C + Shift, Surface.Area));
                }
            }

            BuiltDoor.AddSwungSolid(OpeningDoor, Home, ListSolid);
            for (int S = 0; S < ListSolid.Count; S++)
            {
                BoxVolume WorldSolid = ListSolid[S];
                WorldSolid.Position += Shift;
                ListSolid[S] = WorldSolid;
            }
        }

        public bool IsEmpty()
        {
            return ListCut.Count == 0 && ListLink.Count == 0 && ListSurface.Count == 0 && ListSolid.Count == 0 && IgnoredPiece == null && OmittedObstacle == null;
        }

        // Adds what the cuts leave of the ground between Lowest and Highest. What the edge of a cut passes through is cut finer and finer, there only.
        public void AddUncutGround(NavTriangle WorldTriangle, Vector2 Lowest, Vector2 Highest, List<NavTriangle> ListGround)
        {
            if (!Cuts(WorldTriangle, ListCut))
            {
                ListGround.Add(WorldTriangle);
                return;
            }

            if (!LocalPathQuery.IsSplit(GetLocalTriangle(WorldTriangle), ListCut))
            {
                return;
            }

            foreach (NavTriangle Quarter in WorldTriangle.CreateQuarters())
            {
                if (!Quarter.LiesOutside(Lowest, Highest))
                {
                    AddUncutGround(Quarter, Lowest, Highest, ListGround);
                }
            }
        }

        // Whether some of the cuts of this route take all or a part of the ground away.
        public bool Cuts(NavTriangle WorldTriangle, List<NavCut> ListLookedCut)
        {
            return ListLookedCut.Count > 0 && LocalPathQuery.IsCut(GetLocalTriangle(WorldTriangle), ListLookedCut);
        }

        private NavTriangle GetLocalTriangle(NavTriangle WorldTriangle)
        {
            return new NavTriangle(WorldTriangle.A - Shift, WorldTriangle.B - Shift, WorldTriangle.C - Shift, WorldTriangle.Area);
        }
    }
}
