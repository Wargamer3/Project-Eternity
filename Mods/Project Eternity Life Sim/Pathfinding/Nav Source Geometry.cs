using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public enum NavArea { Ground = 1, Slope = 2, Crouch = 3, Crawl = 4, ShallowWater = 5, DeepWater = 6, DirtRoad = 7, GravelRoad = 8, PavedRoad = 9, }

    public static class NavMeshLimits
    {
        public const float MaxWalkableSlope = 45f;
        public const float AgentMaxClimb = 16f;
        public const float StandingHeight = PhysicsManager.CharacterLength;
        public const float CrouchHeight = 28f;
        public const float CrawlHeight = 12f;
        public const float AgentRadius = 4f;
        public const float CellSize = 4f;
        public const float CellHeight = 2f;
    }

    public class NavTriangle
    {
        public Vector3 A;
        public Vector3 B;
        public Vector3 C;
        public NavArea Area;

        public NavTriangle(Vector3 A, Vector3 B, Vector3 C, NavArea Area)
        {
            this.A = A;
            this.B = B;
            this.C = C;
            this.Area = Area;
        }

        public bool IsSame(NavTriangle Other)
        {
            return this == Other || (A == Other.A && B == Other.B && C == Other.C && Area == Other.Area);
        }

        // Seen from above.
        public bool LiesOutside(Vector2 Lowest, Vector2 Highest)
        {
            return (A.X < Lowest.X && B.X < Lowest.X && C.X < Lowest.X) || (A.X > Highest.X && B.X > Highest.X && C.X > Highest.X)
                || (A.Y < Lowest.Y && B.Y < Lowest.Y && C.Y < Lowest.Y) || (A.Y > Highest.Y && B.Y > Highest.Y && C.Y > Highest.Y);
        }

        // The four triangles between its corners and the middles of its sides.
        public List<NavTriangle> CreateQuarters()
        {
            Vector3 MiddleAB = (A + B) / 2f;
            Vector3 MiddleBC = (B + C) / 2f;
            Vector3 MiddleCA = (C + A) / 2f;
            List<NavTriangle> ListQuarter = new List<NavTriangle>();
            ListQuarter.Add(new NavTriangle(A, MiddleAB, MiddleCA, Area));
            ListQuarter.Add(new NavTriangle(MiddleAB, B, MiddleBC, Area));
            ListQuarter.Add(new NavTriangle(MiddleCA, MiddleBC, C, Area));
            ListQuarter.Add(new NavTriangle(MiddleAB, MiddleBC, MiddleCA, Area));
            return ListQuarter;
        }
    }

    public class NavCut
    {
        public const float DefaultRadius = 12f;

        public Vector3 Center;
        public float Radius;
        // A cut under a low ceiling, as the steps of a stair a spell laid down: it removes the ground under the footprint, whose bottom is the ceiling, too close to it
        // for a creature to stand: walkable ground left under it would split the stair from the ground. The circle is unused then.
        public bool IsUnderCeiling;
        public BoxVolume Ceiling;
        // An area a zone keeps the walker out of, as hazards it believes in. The circle is unused then. Null for another cut.
        public SpellDamageArea BarredArea;

        public NavCut CreateCopy()
        {
            NavCut Copy = new NavCut();
            Copy.Center = Center;
            Copy.Radius = Radius;
            Copy.IsUnderCeiling = IsUnderCeiling;
            Copy.Ceiling = Ceiling;
            Copy.BarredArea = BarredArea;
            return Copy;
        }

        // True when the cut removes the ground triangle: a circle or a barred area, the triangle whose center is in it; a ceiling, the triangle that reaches under it anywhere.
        // Ask SplitsGround first: a wide triangle has its center far from most of what it covers.
        public bool Removes(NavTriangle Triangle)
        {
            Vector3 TriangleCenter = (Triangle.A + Triangle.B + Triangle.C) / 3f;
            if (BarredArea != null)
            {
                return BarredArea.Contains(TriangleCenter);
            }

            if (IsUnderCeiling)
            {
                return IsUnderCeilingPoint(TriangleCenter) || IsUnderCeilingPoint(Triangle.A) || IsUnderCeilingPoint(Triangle.B) || IsUnderCeilingPoint(Triangle.C);
            }

            return IsInCircle(TriangleCenter);
        }

        // True when the edge of the circle or of the barred area can pass through the ground triangle, and the triangle is still coarser than the mesh.
        public bool SplitsGround(NavTriangle Triangle)
        {
            if (IsUnderCeiling)
            {
                return false;
            }

            Vector3 Lowest = Vector3.Min(Vector3.Min(Triangle.A, Triangle.B), Triangle.C);
            Vector3 Highest = Vector3.Max(Vector3.Max(Triangle.A, Triangle.B), Triangle.C);
            if (Highest.X - Lowest.X <= NavMeshLimits.CellSize && Highest.Y - Lowest.Y <= NavMeshLimits.CellSize)
            {
                return false;
            }

            if (BarredArea == null)
            {
                Vector3 NearestPoint = Vector3.Clamp(Center, Lowest, Highest);
                return IsInCircle(NearestPoint) && (!IsInCircle(Triangle.A) || !IsInCircle(Triangle.B) || !IsInCircle(Triangle.C));
            }

            Vector3 Reach = new Vector3(BarredArea.Size + BarredArea.HalfWidth);
            Vector3 AreaLowest = BarredArea.Origin - Reach;
            Vector3 AreaHighest = BarredArea.Origin + Reach;
            if (Highest.X < AreaLowest.X || Highest.Y < AreaLowest.Y || Highest.Z < AreaLowest.Z || Lowest.X > AreaHighest.X || Lowest.Y > AreaHighest.Y || Lowest.Z > AreaHighest.Z)
            {
                return false;
            }

            return !BarredArea.Contains(Triangle.A) || !BarredArea.Contains(Triangle.B) || !BarredArea.Contains(Triangle.C);
        }

        // Seen from above.
        public bool IsInCircle(Vector3 Point)
        {
            float CutRadius = Radius;
            if (CutRadius <= 0f)
            {
                CutRadius = DefaultRadius;
            }

            float DX = Point.X - Center.X;
            float DY = Point.Y - Center.Y;
            return DX * DX + DY * DY <= CutRadius * CutRadius;
        }

        private bool IsUnderCeilingPoint(Vector3 Point)
        {
            float Room = Ceiling.Position.Z - Point.Z;
            return Ceiling.FootprintContains(Point.X, Point.Y) && Room >= 0f && Room < NavMeshLimits.StandingHeight;
        }
    }

    public class NavOffMeshLink
    {
        public Traversal Kind;
        public Vector3 Start;
        public Vector3 End;

        public NavOffMeshLink(Traversal Kind, Vector3 Start, Vector3 End)
        {
            this.Kind = Kind;
            this.Start = Start;
            this.End = End;
        }
    }

    public class NavSourceGeometry
    {
        public List<NavTriangle> Triangles;
        public List<NavOffMeshLink> Links;
        public List<BoxVolume> Blockers;
        internal readonly List<TreeTrunk> Trunks;

        public NavSourceGeometry()
        {
            Triangles = new List<NavTriangle>();
            Links = new List<NavOffMeshLink>();
            Blockers = new List<BoxVolume>();
            Trunks = new List<TreeTrunk>();
        }
    }
}
