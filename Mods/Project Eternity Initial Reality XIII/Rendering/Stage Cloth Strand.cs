using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text.Json.Nodes;

namespace ProjectEternity.GameScreens.InitialRealityXIIIScreen
{
    /// <summary>
    /// A chain or a net of points that hangs from a character, moved as the game does, thirty steps a second: a lock of hair, a side of a coat.
    /// </summary>
    public sealed class StageClothStrand
    {
        // Under this distance two points are at the same place.
        private const float SamePlace = 1e-5f;
        // What an obstacle held back lets go of a little on each step.
        private const float LetsGo = 0.3f;
        // How many points beside another one turn its joint at the most.
        private const int LargestBesideCount = 4;

        private readonly bool IsNet;
        private readonly float Weight;
        private readonly float Spring;
        // How much of the speed is lost on each step.
        private readonly float Brake;
        // How far the points can go from each other, in lengths of their link.
        private readonly float Stretch;
        // What multiplies the speed to the sides while a point speeds up.
        private readonly float Sideways;
        // No limit at 0.
        private readonly float Fastest;
        private readonly bool IsLimited;
        private readonly bool HasSprings;
        // Being held by its links doesn't change the speed of a point.
        private readonly bool KeepsSpeed;
        private readonly float PairSpring;
        private readonly StageClothPoint[] ArrayPoint;
        private readonly StageClothLink[] ArrayLink;
        // The order the lengths of the links are kept in: the extra ones first.
        private readonly int[] ArrayLimitedLinkIndex;
        private readonly StageClothObstacle[] ArrayObstacle;
        // The points and the links that each obstacle stops.
        private readonly int[][] ArrayObstaclePointIndex;
        private readonly int[][] ArrayObstacleLinkIndex;
        private readonly List<StageClothForce> ListForce;
        private readonly List<StageClothPull> ListPull;
        private readonly List<StageClothBone> ListBone;
        // Two by two, the points that a spring keeps apart.
        private readonly int[] ArrayPairPointIndex;
        private readonly float[] ArrayPairLength;
        // The joint that holds each point, and where; -1 for a point that moves.
        private readonly int[] ArrayHoldingJointIndex;
        private readonly Vector3[] ArrayHeldOffset;

        private readonly Vector3[] ArrayPlace;
        private readonly Vector3[] ArrayFormerPlace;
        private readonly Vector3[] ArraySpeed;
        private readonly Vector3[] ArrayPush;
        // How free each point is after what it touched, 1 when nothing holds it back.
        private readonly float[] ArrayFreedom;
        // The middle of each link and how far around it anything can touch it, while the obstacles stop them.
        private readonly Vector3[] ArrayLinkMiddle;
        private readonly float[] ArrayLinkReach;
        private readonly int[][] ArrayPointLinkIndex;

        public StageClothStrand(JsonNode Settings, StageJointTree Tree)
        {
            IsNet = Settings["IsNet"] != null;
            Weight = StageClothesSettings.GetNumber(Settings, "Weight");
            Spring = StageClothesSettings.GetNumber(Settings, "Spring");
            Brake = StageClothesSettings.GetNumber(Settings, "Brake");
            Stretch = StageClothesSettings.GetNumber(Settings, "Stretch");
            Sideways = StageClothesSettings.GetNumber(Settings, "Sideways");
            Fastest = StageClothesSettings.GetNumber(Settings, "Fastest");
            IsLimited = Settings["IsLimited"] != null;
            HasSprings = Settings["HasSprings"] != null;
            KeepsSpeed = Settings["KeepsSpeed"] != null;
            PairSpring = StageClothesSettings.GetNumber(Settings, "PairSpring");
            ListForce = new List<StageClothForce>();
            ListPull = new List<StageClothPull>();
            ListBone = new List<StageClothBone>();

            JsonArray ListPointSettings = Settings["Points"].AsArray();
            ArrayPoint = new StageClothPoint[ListPointSettings.Count];
            ArrayPlace = new Vector3[ArrayPoint.Length];
            ArrayFormerPlace = new Vector3[ArrayPoint.Length];
            ArraySpeed = new Vector3[ArrayPoint.Length];
            ArrayPush = new Vector3[ArrayPoint.Length];
            ArrayFreedom = new float[ArrayPoint.Length];
            ArrayHeldOffset = new Vector3[ArrayPoint.Length];
            ArrayHoldingJointIndex = new int[ArrayPoint.Length];
            Array.Fill(ArrayHoldingJointIndex, -1);
            JsonArray ListLinkSettings = Settings["Links"].AsArray();
            ArrayLink = new StageClothLink[ListLinkSettings.Count];
            for (int L = 0; L < ArrayLink.Length; L++)
            {
                ArrayLink[L] = new StageClothLink(ListLinkSettings[L]);
            }

            ArrayLinkMiddle = new Vector3[ArrayLink.Length];
            ArrayLinkReach = new float[ArrayLink.Length];
            ArrayPointLinkIndex = GetPointLinks();
            ArrayLimitedLinkIndex = GetLimitedLinks();
            List<StageClothObstacle> ListObstacle = new List<StageClothObstacle>();
            List<int[]> ListObstaclePoint = new List<int[]>();
            List<int[]> ListObstacleLink = new List<int[]>();
            List<int> ListStoppedPoint = new List<int>();
            for (int P = 0; P < ArrayPoint.Length; P++)
            {
                JsonNode PointSettings = ListPointSettings[P];
                ArrayPoint[P] = new StageClothPoint(PointSettings, Tree);
                if (!ArrayPoint[P].IsAlone)
                {
                    ListStoppedPoint.Add(P);
                }

                AddObstacles(PointSettings["Obstacles"], Tree, new int[] { P }, GetArrivingLinks(P), ListObstacle, ListObstaclePoint, ListObstacleLink);
                if (PointSettings["Forces"] != null)
                {
                    foreach (JsonNode ForceSettings in PointSettings["Forces"].AsArray())
                    {
                        ListForce.Add(new StageClothForce(ForceSettings, P, Tree));
                    }
                }
            }

            AddObstacles(Settings["Obstacles"], Tree, ListStoppedPoint.ToArray(), GetStoppedLinks(), ListObstacle, ListObstaclePoint, ListObstacleLink);
            ArrayObstacle = ListObstacle.ToArray();
            ArrayObstaclePointIndex = ListObstaclePoint.ToArray();
            ArrayObstacleLinkIndex = ListObstacleLink.ToArray();
            foreach (StageClothLink BoneLink in ArrayLink)
            {
                if (BoneLink.TurnsJoint)
                {
                    ListBone.Add(new StageClothBone(ArrayPoint[BoneLink.StartIndex], ArrayPoint[BoneLink.EndIndex], BoneLink.EndIndex, GetPointsBeside(BoneLink.EndIndex), Tree));
                }
            }

            ArrayPairPointIndex = new int[0];
            if (Settings["Pairs"] != null)
            {
                JsonArray ListPairPoint = Settings["Pairs"].AsArray();
                ArrayPairPointIndex = new int[ListPairPoint.Count];
                for (int P = 0; P < ArrayPairPointIndex.Length; P++)
                {
                    ArrayPairPointIndex[P] = ListPairPoint[P].GetValue<int>();
                }
            }

            ArrayPairLength = new float[ArrayPairPointIndex.Length / 2];
        }

        private static void AddObstacles(JsonNode ObstacleSettings, StageJointTree Tree, int[] ArrayStoppedPoint, int[] ArrayStoppedLink, List<StageClothObstacle> ListObstacle,
            List<int[]> ListObstaclePoint, List<int[]> ListObstacleLink)
        {
            if (ObstacleSettings == null)
            {
                return;
            }

            foreach (JsonNode OneSettings in ObstacleSettings.AsArray())
            {
                StageClothObstacle Obstacle = new StageClothObstacle(OneSettings, Tree);
                ListObstacle.Add(Obstacle);
                ListObstaclePoint.Add(ArrayStoppedPoint);
                if (Obstacle.HasReach)
                {
                    ListObstacleLink.Add(ArrayStoppedLink);
                }
                else
                {
                    ListObstacleLink.Add(new int[0]);
                }
            }
        }

        // The links at each point.
        private int[][] GetPointLinks()
        {
            int[][] ArrayFoundLink = new int[ArrayPoint.Length][];
            for (int P = 0; P < ArrayFoundLink.Length; P++)
            {
                List<int> ListPointLink = new List<int>();
                for (int L = 0; L < ArrayLink.Length; L++)
                {
                    if (ArrayLink[L].StartIndex == P || ArrayLink[L].EndIndex == P)
                    {
                        ListPointLink.Add(L);
                    }
                }

                ArrayFoundLink[P] = ListPointLink.ToArray();
            }

            return ArrayFoundLink;
        }

        private int[] GetLimitedLinks()
        {
            List<int> ListExtraLink = new List<int>();
            List<int> ListBoneLink = new List<int>();
            for (int L = 0; L < ArrayLink.Length; L++)
            {
                if (ArrayLink[L].IsExtra)
                {
                    ListExtraLink.Add(L);
                }
                else
                {
                    ListBoneLink.Add(L);
                }
            }

            ListExtraLink.AddRange(ListBoneLink);
            return ListExtraLink.ToArray();
        }

        // The obstacles of a point also stop the bone that arrives at it; only the points of a chain meet anything.
        private int[] GetArrivingLinks(int PointIndex)
        {
            if (IsNet)
            {
                for (int L = 0; L < ArrayLink.Length; L++)
                {
                    if (!ArrayLink[L].IsExtra && ArrayLink[L].EndIndex == PointIndex)
                    {
                        return new int[] { L };
                    }
                }
            }

            return new int[0];
        }

        private int[] GetStoppedLinks()
        {
            List<int> ListStoppedLink = new List<int>();
            if (IsNet)
            {
                foreach (int LinkIndex in ArrayLimitedLinkIndex)
                {
                    if (ArrayLink[LinkIndex].StopsAtObstacles)
                    {
                        ListStoppedLink.Add(LinkIndex);
                    }
                }
            }

            return ListStoppedLink.ToArray();
        }

        private List<int> GetPointsBeside(int PointIndex)
        {
            List<int> ListBesideIndex = new List<int>();
            foreach (StageClothLink WideLink in ArrayLink)
            {
                if (WideLink.IsExtra && WideLink.IsWide && ListBesideIndex.Count < LargestBesideCount)
                {
                    if (WideLink.StartIndex == PointIndex)
                    {
                        ListBesideIndex.Add(WideLink.EndIndex);
                    }
                    else if (WideLink.EndIndex == PointIndex)
                    {
                        ListBesideIndex.Add(WideLink.StartIndex);
                    }
                }
            }

            return ListBesideIndex;
        }

        /// <summary>
        /// Keeps a point on a joint.
        /// </summary>
        public void HoldPoint(int PointIndex, int JointIndex, Vector3 Offset)
        {
            ArrayHoldingJointIndex[PointIndex] = JointIndex;
            ArrayHeldOffset[PointIndex] = Offset;
        }

        public void AddPull(StageClothPull Pull)
        {
            ListPull.Add(Pull);
        }

        public void AddTurnedJoints(List<int> ListJointIndex)
        {
            foreach (StageClothBone Bone in ListBone)
            {
                ListJointIndex.Add(Bone.JointIndex);
            }
        }

        public Vector3 GetFormerPlace(int PointIndex)
        {
            return ArrayFormerPlace[PointIndex];
        }

        public void AddPush(int PointIndex, Vector3 Push)
        {
            ArrayPush[PointIndex] += Push;
        }

        /// <summary>
        /// Puts every point where the character has it, at rest.
        /// </summary>
        public void Start(StageJointPose Pose, StageJointPose RestPose, StageJointTree Tree)
        {
            for (int P = 0; P < ArrayPoint.Length; P++)
            {
                ArrayPlace[P] = ArrayPoint[P].GetPlace(Pose);
                ArrayFormerPlace[P] = ArrayPlace[P];
                ArraySpeed[P] = Vector3.Zero;
                ArrayPush[P] = Vector3.Zero;
                ArrayFreedom[P] = 1;
            }

            foreach (StageClothLink Link in ArrayLink)
            {
                Link.Start(Vector3.Distance(ArrayPlace[Link.StartIndex], ArrayPlace[Link.EndIndex]));
            }

            for (int P = 0; P < ArrayPairLength.Length; P++)
            {
                ArrayPairLength[P] = Vector3.Distance(ArrayPlace[ArrayPairPointIndex[P * 2]], ArrayPlace[ArrayPairPointIndex[P * 2 + 1]]);
            }

            foreach (StageClothPull Pull in ListPull)
            {
                Pull.Follow(Pose);
            }

            foreach (StageClothBone Bone in ListBone)
            {
                Bone.Start(ArrayPoint, Pose, RestPose, Tree);
            }
        }

        /// <summary>
        /// Calculates one step, and turns the joints toward their points.
        /// </summary>
        public void Move(StageJointPose Pose)
        {
            // Turning the joints at the end of the step moves some of the obstacles: all of them are taken as they are at its start.
            foreach (StageClothObstacle Obstacle in ArrayObstacle)
            {
                Obstacle.Follow(Pose);
            }

            AddPushes(Pose);
            for (int P = 0; P < ArrayPoint.Length; P++)
            {
                if (ArrayHoldingJointIndex[P] < 0)
                {
                    ArrayPlace[P] += ArrayPush[P] * ArrayFreedom[P];
                }

                ArrayPush[P] = Vector3.Zero;
                if (IsNet)
                {
                    ArrayFreedom[P] = 1;
                }
            }

            KeepHeldPoints(Pose);
            LimitLinks();
            for (int P = 0; P < ArrayPoint.Length; P++)
            {
                ArraySpeed[P] = GetSlowedSpeed(P);
            }

            MeetObstacles();
            if (IsNet)
            {
                KeepHeldPoints(Pose);
                LimitLinks();
            }

            for (int P = 0; P < ArrayPoint.Length; P++)
            {
                ArrayFormerPlace[P] = ArrayPlace[P];
                ArrayFreedom[P] = MathF.Min(1, ArrayFreedom[P] + LetsGo);
            }

            foreach (StageClothBone Bone in ListBone)
            {
                Bone.Aim(Pose, ArrayPlace);
            }
        }

        private void AddPushes(StageJointPose Pose)
        {
            for (int P = 0; P < ArrayPoint.Length; P++)
            {
                ArrayPush[P] += ArraySpeed[P] - new Vector3(0, Weight * ArrayPoint[P].Weight, 0);
            }

            foreach (StageClothForce Force in ListForce)
            {
                ArrayPush[Force.PointIndex] += Force.GetPush(Pose);
            }

            for (int P = 0; P < ArrayPairLength.Length; P++)
            {
                PushApart(ArrayPairPointIndex[P * 2], ArrayPairPointIndex[P * 2 + 1], ArrayPairLength[P], PairSpring);
            }

            if (HasSprings)
            {
                foreach (StageClothLink Link in ArrayLink)
                {
                    PushApart(Link.StartIndex, Link.EndIndex, Link.Length, Spring);
                }
            }

            foreach (StageClothPull Pull in ListPull)
            {
                ArrayPush[Pull.PointIndex] += GetSpringPush(ArrayFormerPlace[Pull.PointIndex] - Pull.Place, Pull.Length, Pull.Strength);
                Pull.Follow(Pose);
            }
        }

        private void PushApart(int StartIndex, int EndIndex, float Length, float Strength)
        {
            Vector3 Push = GetSpringPush(ArrayFormerPlace[StartIndex] - ArrayFormerPlace[EndIndex], Length, Strength);
            ArrayPush[StartIndex] += Push;
            ArrayPush[EndIndex] -= Push;
        }

        /// <summary>
        /// The push of a spring on what is at the end of a way: further when the way is too short, back when it is too long.
        /// </summary>
        public static Vector3 GetSpringPush(Vector3 Way, float RestLength, float Strength)
        {
            float WayLength = Way.Length();
            if (WayLength <= SamePlace)
            {
                return Vector3.Zero;
            }

            return Way * ((RestLength - WayLength) * Strength / WayLength);
        }

        private void KeepHeldPoints(StageJointPose Pose)
        {
            for (int P = 0; P < ArrayPoint.Length; P++)
            {
                if (ArrayHoldingJointIndex[P] >= 0)
                {
                    ArrayPlace[P] = Pose.GetSpot(ArrayHoldingJointIndex[P], ArrayHeldOffset[P]);
                }
            }
        }

        // No link gets longer than its length.
        private void LimitLinks()
        {
            if (!IsLimited)
            {
                return;
            }

            foreach (int LinkIndex in ArrayLimitedLinkIndex)
            {
                StageClothLink Link = ArrayLink[LinkIndex];
                Vector3 Way = ArrayPlace[Link.EndIndex] - ArrayPlace[Link.StartIndex];
                float WayLength = Way.Length();
                float LongestLength = MathF.Max(Link.Length * Stretch, SamePlace);
                if (Link.IsFree || WayLength <= LongestLength)
                {
                    continue;
                }

                // A bone only brings its end back, an extra link brings both of its points.
                bool MovesStart = Link.IsExtra && ArrayHoldingJointIndex[Link.StartIndex] < 0;
                bool MovesEnd = ArrayHoldingJointIndex[Link.EndIndex] < 0;
                Vector3 WayBack = Way * ((WayLength - LongestLength) / WayLength);
                if (MovesStart && MovesEnd)
                {
                    WayBack /= 2;
                }

                if (MovesStart)
                {
                    MoveBack(Link.StartIndex, WayBack);
                }

                if (MovesEnd)
                {
                    MoveBack(Link.EndIndex, -WayBack);
                }
            }
        }

        private void MoveBack(int PointIndex, Vector3 WayBack)
        {
            ArrayPlace[PointIndex] += WayBack;
            if (!KeepsSpeed)
            {
                ArraySpeed[PointIndex] += WayBack;
            }
        }

        private Vector3 GetSlowedSpeed(int PointIndex)
        {
            Vector3 Speed = ArrayPlace[PointIndex] - ArrayFormerPlace[PointIndex] + ArraySpeed[PointIndex];
            bool IsFaster = Speed.LengthSquared() > ArraySpeed[PointIndex].LengthSquared();
            Speed *= 0.5f * (1 - Brake);
            if (IsFaster)
            {
                Speed *= new Vector3(Sideways, 1, Sideways);
            }

            if (Fastest > 0)
            {
                float SpeedLength = Speed.Length();
                if (SpeedLength > Fastest)
                {
                    Speed *= Fastest / SpeedLength;
                }
            }

            return Speed;
        }

        private void MeetObstacles()
        {
            if (IsNet)
            {
                for (int L = 0; L < ArrayLink.Length; L++)
                {
                    MeasureLink(L);
                }

                for (int O = 0; O < ArrayObstacle.Length; O++)
                {
                    if (ArrayObstacleLinkIndex[O].Length > 0)
                    {
                        StopLinks(ArrayObstacle[O], ArrayObstacleLinkIndex[O]);
                    }
                }
            }

            for (int O = 0; O < ArrayObstacle.Length; O++)
            {
                StopPoints(ArrayObstacle[O], ArrayObstaclePointIndex[O]);
            }
        }

        private void MeasureLink(int LinkIndex)
        {
            StageClothLink Link = ArrayLink[LinkIndex];
            Vector3 StartPlace = ArrayPlace[Link.StartIndex];
            Vector3 Way = ArrayPlace[Link.EndIndex] - StartPlace;
            ArrayLinkMiddle[LinkIndex] = StartPlace + Way / 2;
            ArrayLinkReach[LinkIndex] = Way.Length() / 2 + Link.Thickness;
        }

        private void StopLinks(StageClothObstacle Obstacle, int[] ArrayStoppedLinkIndex)
        {
            Vector3 Middle = Obstacle.Middle;
            float Reach = Obstacle.Reach;
            foreach (int LinkIndex in ArrayStoppedLinkIndex)
            {
                // Most of the links are far from the obstacle.
                Vector3 LinkMiddle = ArrayLinkMiddle[LinkIndex];
                float X = LinkMiddle.X - Middle.X;
                float Y = LinkMiddle.Y - Middle.Y;
                float Z = LinkMiddle.Z - Middle.Z;
                float LargestDistance = Reach + ArrayLinkReach[LinkIndex];
                if (X * X + Y * Y + Z * Z >= LargestDistance * LargestDistance)
                {
                    continue;
                }

                StageClothLink Link = ArrayLink[LinkIndex];
                Vector3 WayOut = Obstacle.GetLinkWayOut(ArrayPlace[Link.StartIndex], ArrayPlace[Link.EndIndex], Link.Thickness, !Link.IsExtra);
                if (WayOut == Vector3.Zero)
                {
                    continue;
                }

                // A bone moves its end, the others move as a whole.
                if (Link.IsExtra)
                {
                    MoveOut(Link.StartIndex, WayOut, Obstacle);
                    MeasureLinks(Link.StartIndex);
                }

                MoveOut(Link.EndIndex, WayOut, Obstacle);
                MeasureLinks(Link.EndIndex);
            }
        }

        private void MeasureLinks(int PointIndex)
        {
            foreach (int LinkIndex in ArrayPointLinkIndex[PointIndex])
            {
                MeasureLink(LinkIndex);
            }
        }

        private void StopPoints(StageClothObstacle Obstacle, int[] ArrayStoppedPointIndex)
        {
            Vector3 Middle = Obstacle.Middle;
            float Reach = Obstacle.Reach;
            bool HasReach = Obstacle.HasReach;
            bool IsSlice = Obstacle.IsSlice();
            foreach (int PointIndex in ArrayStoppedPointIndex)
            {
                Vector3 Place = ArrayPlace[PointIndex];
                if (IsSlice)
                {
                    ArrayPlace[PointIndex] = Obstacle.GetPlaceOnSlice(Place);
                    continue;
                }

                float Radius = ArrayPoint[PointIndex].Radius;
                if (HasReach)
                {
                    float X = Place.X - Middle.X;
                    float Y = Place.Y - Middle.Y;
                    float Z = Place.Z - Middle.Z;
                    float LargestDistance = Reach + Radius;
                    if (X * X + Y * Y + Z * Z >= LargestDistance * LargestDistance)
                    {
                        continue;
                    }
                }

                Vector3 WayOut = Obstacle.GetWayOut(Place, Radius);
                if (WayOut != Vector3.Zero)
                {
                    MoveOut(PointIndex, WayOut, Obstacle);
                }
            }
        }

        private void MoveOut(int PointIndex, Vector3 WayOut, StageClothObstacle Obstacle)
        {
            if (Obstacle.IsSoft)
            {
                ArrayPlace[PointIndex] += WayOut * Obstacle.Bounce;
            }
            else
            {
                ArrayPlace[PointIndex] += WayOut;
                ArraySpeed[PointIndex] += WayOut * Obstacle.Bounce;
            }

            ArrayFreedom[PointIndex] = 1 - Obstacle.Grip;
        }
    }
}
