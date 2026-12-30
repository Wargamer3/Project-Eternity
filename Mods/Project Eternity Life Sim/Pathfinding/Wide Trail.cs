using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A long walk under way: its outline, and what each of its legs is looked for with. Everything is in the space of the chunk the walker is in.
    /// </summary>
    public sealed class WideTrail
    {
        public readonly TraversalCapabilities Body;
        public readonly RouteStyle Style;
        public readonly bool PreferOptionalLinks;
        // Above 0 for someone who likes the roads, under 0 for someone who avoids them.
        public readonly float RoadPreference;
        public readonly List<NavCut> Cuts;
        public readonly List<NavOffMeshLink> Links;
        // Walkable surfaces added for this route, as a bridge a spell laid down.
        public readonly List<NavTriangle> Surfaces;
        // The piece that doesn't stand in its way, or null.
        public readonly PlacedPiece IgnoredPiece;
        public MapInfo Home;
        public Vector3 Goal;
        // The outline, from the start of the walk to its goal.
        public List<Vector3> Route;
        // The point of the outline the last leg goes to.
        public int Covered;
        private bool Holding;
        private Vector3 HoldAt;

        public WideTrail(MapInfo Home, Vector3 Goal, TraversalCapabilities Body, RouteStyle Style, bool PreferOptionalLinks, float RoadPreference, IList<NavCut> Cuts, IList<NavOffMeshLink> Links,
            IList<NavTriangle> Surfaces, PlacedPiece IgnoredPiece)
        {
            this.Home = Home;
            this.Goal = Goal;
            this.Body = Body;
            this.Style = Style;
            this.PreferOptionalLinks = PreferOptionalLinks;
            this.RoadPreference = RoadPreference;
            this.IgnoredPiece = IgnoredPiece;
            this.Cuts = new List<NavCut>();
            this.Links = new List<NavOffMeshLink>();
            this.Surfaces = new List<NavTriangle>();
            Route = new List<Vector3>();
            if (Cuts != null)
            {
                foreach (NavCut Cut in Cuts)
                {
                    this.Cuts.Add(Cut.CreateCopy());
                }
            }

            if (Links != null)
            {
                foreach (NavOffMeshLink Link in Links)
                {
                    this.Links.Add(new NavOffMeshLink(Link.Kind, Link.Start, Link.End));
                }
            }

            if (Surfaces != null)
            {
                foreach (NavTriangle Surface in Surfaces)
                {
                    this.Surfaces.Add(new NavTriangle(Surface.A, Surface.B, Surface.C, Surface.Area));
                }
            }
        }

        // Whether the walker hasn't moved far enough since no leg could be found for it to be worth another look.
        public bool Waiting(Vector3 Here)
        {
            return Holding && Vector2.Distance(new Vector2(Here.X, Here.Y), new Vector2(HoldAt.X, HoldAt.Y)) < 64f;
        }

        public void Hold(Vector3 Here)
        {
            Holding = true;
            HoldAt = Here;
        }

        public void Rebase(MapInfo From, MapInfo To)
        {
            for (int R = 0; R < Route.Count; R++)
            {
                Route[R] = ChunkOrigin.Rebase(Route[R], From, To);
            }

            Goal = ChunkOrigin.Rebase(Goal, From, To);
            HoldAt = ChunkOrigin.Rebase(HoldAt, From, To);
            foreach (NavCut Cut in Cuts)
            {
                Cut.Center = ChunkOrigin.Rebase(Cut.Center, From, To);
                Cut.Ceiling.Position = ChunkOrigin.Rebase(Cut.Ceiling.Position, From, To);
                if (Cut.BarredArea != null)
                {
                    Cut.BarredArea = Cut.BarredArea.InFrame(To);
                }
            }

            foreach (NavOffMeshLink Link in Links)
            {
                Link.Start = ChunkOrigin.Rebase(Link.Start, From, To);
                Link.End = ChunkOrigin.Rebase(Link.End, From, To);
            }

            foreach (NavTriangle Surface in Surfaces)
            {
                Surface.A = ChunkOrigin.Rebase(Surface.A, From, To);
                Surface.B = ChunkOrigin.Rebase(Surface.B, From, To);
                Surface.C = ChunkOrigin.Rebase(Surface.C, From, To);
            }

            Home = To;
        }
    }
}
