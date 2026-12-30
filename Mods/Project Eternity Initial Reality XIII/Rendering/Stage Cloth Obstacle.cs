using System;
using System.Numerics;
using System.Text.Json.Nodes;

namespace ProjectEternity.GameScreens.InitialRealityXIIIScreen
{
    /// <summary>
    /// What the points of a cloth can't go through: a ball, a stick, a plane or a triangle that goes with the joints of the character. A slice is a plane the points stay on.
    /// </summary>
    public sealed class StageClothObstacle
    {
        private const int BallKind = 1;
        private const int CylinderKind = 3;
        private const int PlaneKind = 7;
        private const int SliceKind = 8;
        private const int StickKind = 11;
        private const int TriangleKind = 12;
        // Planes and triangles push a little further than the way out.
        private const float FlatPush = 1.05f;
        private const float SamePlace = 1e-5f;
        // How far a link is pushed when it goes right through the middle.
        private const float MiddlePush = 0.1f;

        private readonly int Kind;
        private readonly int JointIndex;
        private readonly Vector3 Place;
        // The way of a cylinder, or the one a plane pushes to.
        private readonly Vector3 JointWay;
        private readonly int[] ArrayCornerJointIndex;
        private readonly Vector3[] ArrayCornerPlace;
        private readonly float Radius;
        private readonly float Length;
        // The points stay inside the ball instead of outside.
        private readonly bool IsInside;
        // Where it is on the step being calculated: its place or its first end, then the way to its other end or the one it pushes to.
        private Vector3 ShownPlace;
        private Vector3 ShownWay;
        // How much a point that touches it is held back on the next step.
        public readonly float Grip;
        // How much of the way out goes in the speed of the point; or how much of that way is done, for a soft one.
        public readonly float Bounce;
        public readonly bool IsSoft;
        // A ball or a stick that keeps the points outside: nothing touches it further than its reach.
        public readonly bool HasReach;
        // The middle of a ball or of a stick, and how far around it anything can touch it.
        public Vector3 Middle { get; private set; }
        public float Reach { get; private set; }

        public StageClothObstacle(JsonNode Settings, StageJointTree Tree)
        {
            Kind = StageClothesSettings.GetWhole(Settings, "Kind");
            JointIndex = Tree.GetClothesIndex(StageClothesSettings.GetText(Settings, "Joint"));
            Place = StageClothesSettings.GetPlace(Settings, "Place");
            if (Settings["Way"] != null)
            {
                JointWay = StageClothesSettings.GetPlace(Settings, "Way");
            }

            ArrayCornerJointIndex = new int[0];
            ArrayCornerPlace = new Vector3[0];
            if (Settings["Corners"] != null)
            {
                JsonArray ListCorner = Settings["Corners"].AsArray();
                ArrayCornerJointIndex = new int[ListCorner.Count];
                ArrayCornerPlace = new Vector3[ListCorner.Count];
                for (int C = 0; C < ArrayCornerPlace.Length; C++)
                {
                    ArrayCornerJointIndex[C] = Tree.GetClothesIndex(StageClothesSettings.GetText(ListCorner[C], "Joint"));
                    ArrayCornerPlace[C] = StageClothesSettings.GetPlace(ListCorner[C], "Place");
                }
            }

            Radius = StageClothesSettings.GetNumber(Settings, "Radius");
            Length = StageClothesSettings.GetNumber(Settings, "Length");
            Grip = StageClothesSettings.GetNumber(Settings, "Grip");
            Bounce = StageClothesSettings.GetNumber(Settings, "Bounce");
            IsSoft = Settings["IsSoft"] != null;
            IsInside = Settings["IsInside"] != null;
            HasReach = (Kind == BallKind || Kind == CylinderKind || Kind == StickKind) && !IsInside;
        }

        /// <summary>
        /// Goes where the joints are now.
        /// </summary>
        public void Follow(StageJointPose Pose)
        {
            switch (Kind)
            {
                case StickKind:
                    ShownPlace = Pose.GetSpot(ArrayCornerJointIndex[0], ArrayCornerPlace[0]);
                    ShownWay = Pose.GetSpot(ArrayCornerJointIndex[1], ArrayCornerPlace[1]) - ShownPlace;
                    break;

                case TriangleKind:
                    ShownPlace = Pose.GetSpot(ArrayCornerJointIndex[0], ArrayCornerPlace[0]);
                    Vector3 FirstSide = Pose.GetSpot(ArrayCornerJointIndex[2], ArrayCornerPlace[2]) - ShownPlace;
                    Vector3 SecondSide = Pose.GetSpot(ArrayCornerJointIndex[1], ArrayCornerPlace[1]) - ShownPlace;
                    ShownWay = Vector3.Normalize(Vector3.Cross(FirstSide, SecondSide));
                    break;

                case CylinderKind:
                    // The game makes a stick of it, with round ends.
                    ShownWay = Vector3.Transform(JointWay, Pose.GetModelTurn(JointIndex)) * Length;
                    ShownPlace = Pose.GetSpot(JointIndex, Place) - ShownWay / 2;
                    break;

                case BallKind:
                    ShownPlace = Pose.GetSpot(JointIndex, Place);
                    break;

                default:
                    ShownPlace = Pose.GetSpot(JointIndex, Place);
                    ShownWay = Vector3.Transform(JointWay, Pose.GetModelTurn(JointIndex));
                    break;
            }

            if (HasReach)
            {
                Middle = ShownPlace + ShownWay / 2;
                Reach = Radius + ShownWay.Length() / 2;
            }
        }

        /// <summary>
        /// Whether it only keeps the points on its plane.
        /// </summary>
        public bool IsSlice()
        {
            return Kind == SliceKind;
        }

        public Vector3 GetPlaceOnSlice(Vector3 PointPlace)
        {
            return PointPlace - ShownWay * Vector3.Dot(PointPlace - ShownPlace, ShownWay);
        }

        /// <summary>
        /// The way out of the obstacle for a point that is in it; none for a point that doesn't touch it.
        /// </summary>
        public Vector3 GetWayOut(Vector3 PointPlace, float PointRadius)
        {
            if (Kind == PlaneKind || Kind == TriangleKind)
            {
                float Height = Vector3.Dot(PointPlace - ShownPlace, ShownWay) - PointRadius;
                if (Height >= 0)
                {
                    return Vector3.Zero;
                }

                return ShownWay * (-FlatPush * Height);
            }

            Vector3 Center = ShownPlace;
            if (Kind != BallKind)
            {
                Center = GetNearestPlace(PointPlace, ShownPlace, ShownWay);
            }

            Vector3 FromCenter = PointPlace - Center;
            float Distance = MathF.Max(FromCenter.Length(), SamePlace);
            if (IsInside)
            {
                float LargestDistance = Radius - PointRadius;
                if (Distance <= LargestDistance)
                {
                    return Vector3.Zero;
                }

                return FromCenter * ((LargestDistance - Distance) / Distance);
            }

            float SmallestDistance = Radius + PointRadius;
            if (Distance >= SmallestDistance)
            {
                return Vector3.Zero;
            }

            return FromCenter * ((SmallestDistance - Distance) / Distance);
        }

        /// <summary>
        /// The way out for a link between two points; none for one that doesn't touch the obstacle. A link that turns a joint only moves its end: it stays when only its start touches.
        /// </summary>
        public Vector3 GetLinkWayOut(Vector3 StartPlace, Vector3 EndPlace, float Thickness, bool TurnsJoint)
        {
            Vector3 LinkWay = EndPlace - StartPlace;
            Vector3 Center = ShownPlace;
            Vector3 Touching = GetNearestPlace(Center, StartPlace, LinkWay);
            if (Kind != BallKind)
            {
                Touching = GetNearestPlace(GetNearestPlace(StartPlace + LinkWay * GetNearestShare(StartPlace, LinkWay), ShownPlace, ShownWay), StartPlace, LinkWay);
                Center = GetNearestPlace(Touching, ShownPlace, ShownWay);
            }

            Vector3 FromCenter = Touching - Center;
            float Distance = FromCenter.Length();
            float SmallestDistance = Radius + Thickness;
            if (Distance >= SmallestDistance || (TurnsJoint && Vector3.DistanceSquared(Touching, StartPlace) < 1e-18f))
            {
                return Vector3.Zero;
            }

            if (Distance == 0)
            {
                FromCenter = new Vector3(0, MiddlePush, 0);
                Distance = MiddlePush;
            }

            return FromCenter * ((SmallestDistance - Distance) / Distance);
        }

        // How far along a link the stick is the nearest to it, both seen as lines without an end.
        private float GetNearestShare(Vector3 StartPlace, Vector3 LinkWay)
        {
            Vector3 FromStick = StartPlace - ShownPlace;
            float LinkSquare = LinkWay.LengthSquared() + 1e-12f;
            float StickSquare = ShownWay.LengthSquared() + 1e-12f;
            float Crossed = Vector3.Dot(LinkWay, ShownWay);
            float Spread = LinkSquare * StickSquare - Crossed * Crossed;
            // Side by side, any place is as near as the others.
            if (Spread <= 1e-9f * LinkSquare * StickSquare)
            {
                return 0.5f;
            }

            return Math.Clamp((Crossed * Vector3.Dot(ShownWay, FromStick) - StickSquare * Vector3.Dot(LinkWay, FromStick)) / Spread, 0, 1);
        }

        private static Vector3 GetNearestPlace(Vector3 Place, Vector3 LineStart, Vector3 LineWay)
        {
            return LineStart + LineWay * Math.Clamp(Vector3.Dot(Place - LineStart, LineWay) / (LineWay.LengthSquared() + 1e-12f), 0, 1);
        }
    }
}
