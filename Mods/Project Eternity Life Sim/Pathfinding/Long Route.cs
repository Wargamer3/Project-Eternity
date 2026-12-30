using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A walk too long to look at every place it can go: an outline first, then one leg after the other as the walker arrives, each found on the shared mesh.
    /// </summary>
    public static class LongRoute
    {
        // The ground is made ready farther than this around everyone who is awake.
        public const float LongestLeg = 32f * PracticeMath.UnitsPerMeter;
        // How many points of the outline a leg can stop short when the place it goes to can't be reached, as the inside of a garden.
        private const int ShorterLegCount = 6;

        // Empty when there is no way.
        public static List<PathSegment> Find(WideTrail Trail, Vector3 Start)
        {
            Trail.Route = GetOutline(Trail, Start, Trail.Home);
            return GetLeg(Trail, Start, Trail.Home);
        }

        // The next leg for a walker who comes near the end of the last one. Empty when it has to go on with what it has.
        public static List<PathSegment> Advance(WideTrail Trail, Vector3 Here, MapInfo Chunk)
        {
            if (Trail.Waiting(Here))
            {
                return new List<PathSegment>();
            }

            List<PathSegment> ListSegment = GetLeg(Trail, Here, Chunk);
            if (ListSegment.Count == 0)
            {
                // The outline was drawn from afar. The walker sees now what stands in the way.
                Trail.Route = GetOutline(Trail, Here, Chunk);
                Trail.Covered = 0;
                ListSegment = GetLeg(Trail, Here, Chunk);
            }

            if (ListSegment.Count == 0)
            {
                Trail.Hold(Here);
            }

            return ListSegment;
        }

        // In the space of the chunk.
        private static List<Vector3> GetOutline(WideTrail Trail, Vector3 Start, MapInfo Chunk)
        {
            Vector3 Shift = new Vector3(StructureWorld.OriginOf(Chunk), 0f);
            RoughRoute Outline = new RoughRoute(LocalPathQuery.GetMesh(Chunk).World, Chunk.Structures, Trail.RoadPreference);
            List<Vector3> ListPoint = Outline.GetPoints(Start + Shift, Trail.Goal + Shift);
            for (int P = 0; P < ListPoint.Count; P++)
            {
                ListPoint[P] -= Shift;
            }

            return ListPoint;
        }

        private static List<PathSegment> GetLeg(WideTrail Trail, Vector3 Here, MapInfo Chunk)
        {
            List<PathSegment> ListSegment = new List<PathSegment>();
            if (Trail.Route.Count == 0)
            {
                return ListSegment;
            }

            int Nearest = GetNearestPoint(Trail.Route, Here, Trail.Covered);
            int Farthest = GetFarthestPoint(Trail.Route, Here, Nearest);
            for (int P = Farthest; P > Nearest && P > Farthest - ShorterLegCount && ListSegment.Count == 0; P--)
            {
                ListSegment = LocalPathQuery.FindShort(Chunk, Here, Trail.Route[P], Trail.Body, Trail.Style, Trail.PreferOptionalLinks, Trail.Cuts, Trail.Links, Trail.IgnoredPiece, Trail.RoadPreference,
                    null, Trail.Surfaces);
                Trail.Covered = P;
            }

            if (ListSegment.Count > 0 && Trail.Covered < Trail.Route.Count - 1)
            {
                AddOutlineLeft(Trail, ListSegment);
            }

            return ListSegment;
        }

        // The point of the outline the walker is at, from the one the last leg went to.
        private static int GetNearestPoint(List<Vector3> ListPoint, Vector3 Here, int FirstPoint)
        {
            int Nearest = FirstPoint;
            for (int P = FirstPoint; P < ListPoint.Count; P++)
            {
                if (Vector3.DistanceSquared(ListPoint[P], Here) < Vector3.DistanceSquared(ListPoint[Nearest], Here))
                {
                    Nearest = P;
                }
            }

            return Nearest;
        }

        // The last point of the outline within one leg of the walker.
        private static int GetFarthestPoint(List<Vector3> ListPoint, Vector3 Here, int NearestPoint)
        {
            int Farthest = NearestPoint;
            for (int P = NearestPoint + 1; P < ListPoint.Count && Vector3.Distance(ListPoint[P], Here) <= LongestLeg; P++)
            {
                Farthest = P;
            }

            return Farthest;
        }

        // The rest of the outline counts in the length of the walk, and shows where it goes.
        private static void AddOutlineLeft(WideTrail Trail, List<PathSegment> ListSegment)
        {
            List<Vector3> ListLastPoint = ListSegment[ListSegment.Count - 1].Polyline;
            PathSegment OutlineLeft = new PathSegment();
            OutlineLeft.Coarse = true;
            OutlineLeft.Polyline.Add(ListLastPoint[ListLastPoint.Count - 1]);
            for (int P = Trail.Covered + 1; P < Trail.Route.Count; P++)
            {
                OutlineLeft.Polyline.Add(Trail.Route[P]);
            }

            ListSegment.Add(OutlineLeft);
            ListSegment[0].Trail = Trail;
        }
    }
}
