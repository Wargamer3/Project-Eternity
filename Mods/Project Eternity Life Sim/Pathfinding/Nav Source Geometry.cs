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

        // True when the cut removes the ground triangle: a circle, the triangle whose center is in it; a ceiling, the triangle that reaches under it anywhere.
        public bool Removes(NavTriangle Triangle)
        {
            Vector3 TriangleCenter = (Triangle.A + Triangle.B + Triangle.C) / 3f;
            if (IsUnderCeiling)
            {
                return IsUnderCeilingPoint(TriangleCenter) || IsUnderCeilingPoint(Triangle.A) || IsUnderCeilingPoint(Triangle.B) || IsUnderCeilingPoint(Triangle.C);
            }

            float CutRadius = Radius;
            if (CutRadius <= 0f)
            {
                CutRadius = DefaultRadius;
            }

            float DX = TriangleCenter.X - Center.X;
            float DY = TriangleCenter.Y - Center.Y;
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
