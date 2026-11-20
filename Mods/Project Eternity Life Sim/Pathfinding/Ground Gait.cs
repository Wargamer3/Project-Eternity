using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class GroundGait
    {
        public static void Apply(List<PathSegment> Segments, bool Hurried, TraversalCapabilities Body)
        {
            if (Segments == null || Body == null)
            {
                return;
            }

            for (int S = 0; S < Segments.Count; S++)
            {
                PathSegment Segment = Segments[S];
                bool OpenGround = Segment.Surface == NavArea.Ground || Segment.Surface == NavArea.Slope || RoadTravel.Speed(Segment.Surface) > 1f;
                if (Segment.Kind == Traversal.Walk && OpenGround && Hurried && Body.CanRun)
                {
                    Segment.Kind = Traversal.Run;
                    Segment.RequiredPose = TraversalPoses.For(Traversal.Run);
                }
            }

            for (int S = Segments.Count - 2; S >= 0; S--)
            {
                if (Segments[S].Kind != Traversal.Run || Segments[S + 1].Kind != Traversal.Crouch)
                {
                    continue;
                }

                if (Body.CanSlide)
                {
                    SplitEntry(Segments, S + 1, Traversal.Slide);
                }
                else
                {
                    SplitTail(Segments, S, Traversal.Crouch);
                }
            }
        }

        private static void SplitEntry(List<PathSegment> Segments, int Index, Traversal Kind)
        {
            PathSegment Source = Segments[Index];
            float Budget = NavMeshLimits.CellSize * 2f;
            List<Vector3> ListPrefix = new List<Vector3>();
            List<Vector3> ListRest = new List<Vector3>();
            ListPrefix.Add(Source.Polyline[0]);
            float Covered = 0f;
            for (int P = 1; P < Source.Polyline.Count; P++)
            {
                Vector3 Previous = Source.Polyline[P - 1];
                Vector3 Point = Source.Polyline[P];
                float Edge = Vector3.Distance(Previous, Point);
                bool RoomAfter = P < Source.Polyline.Count - 1;
                if (RoomAfter && Covered + Edge >= Budget)
                {
                    float Need = Budget - Covered;
                    float Blend;
                    if (Edge < 0.001f)
                    {
                        Blend = 1f;
                    }
                    else
                    {
                        Blend = Need / Edge;
                    }
                    Vector3 At = Vector3.Lerp(Previous, Point, Blend);
                    ListPrefix.Add(At);
                    ListRest.Add(At);
                    for (int J = P; J < Source.Polyline.Count; J++)
                    {
                        ListRest.Add(Source.Polyline[J]);
                    }

                    break;
                }

                ListPrefix.Add(Point);
                Covered += Edge;
            }

            Source.Kind = Kind;
            Source.RequiredPose = TraversalPoses.For(Kind);
            if (ListRest.Count < 2)
            {
                return;
            }

            Source.Polyline = ListPrefix;
            PathSegment Remain = new PathSegment();
            Remain.Polyline = ListRest;
            Remain.Kind = Traversal.Crouch;
            Remain.RequiredPose = Pose.Crouch;
            Remain.Surface = Source.Surface;
            Segments.Insert(Index + 1, Remain);
        }

        private static void SplitTail(List<PathSegment> Segments, int Index, Traversal Kind)
        {
            PathSegment Source = Segments[Index];
            float Budget = NavMeshLimits.CellSize * 2f;
            float Total = 0f;
            for (int P = 1; P < Source.Polyline.Count; P++)
            {
                Total += Vector3.Distance(Source.Polyline[P - 1], Source.Polyline[P]);
            }

            if (Total <= Budget)
            {
                Source.Kind = Kind;
                Source.RequiredPose = TraversalPoses.For(Kind);
                return;
            }

            float Keep = Total - Budget;
            List<Vector3> ListHead = new List<Vector3>();
            List<Vector3> ListTail = new List<Vector3>();
            ListHead.Add(Source.Polyline[0]);
            float Covered = 0f;
            for (int P = 1; P < Source.Polyline.Count; P++)
            {
                Vector3 Previous = Source.Polyline[P - 1];
                Vector3 Point = Source.Polyline[P];
                float Edge = Vector3.Distance(Previous, Point);
                if (ListTail.Count == 0 && Covered + Edge >= Keep)
                {
                    float Need = Keep - Covered;
                    float Blend;
                    if (Edge < 0.001f)
                    {
                        Blend = 1f;
                    }
                    else
                    {
                        Blend = Need / Edge;
                    }
                    Vector3 At = Vector3.Lerp(Previous, Point, Blend);
                    ListHead.Add(At);
                    ListTail.Add(At);
                    ListTail.Add(Point);
                    for (int J = P + 1; J < Source.Polyline.Count; J++)
                    {
                        ListTail.Add(Source.Polyline[J]);
                    }

                    break;
                }

                ListHead.Add(Point);
                Covered += Edge;
            }

            if (ListHead.Count < 2 || ListTail.Count < 2)
            {
                Source.Kind = Kind;
                Source.RequiredPose = TraversalPoses.For(Kind);
                return;
            }

            Source.Polyline = ListHead;
            PathSegment Slow = new PathSegment();
            Slow.Polyline = ListTail;
            Slow.Kind = Kind;
            Slow.RequiredPose = TraversalPoses.For(Kind);
            Slow.Surface = Source.Surface;
            Segments.Insert(Index + 1, Slow);
        }
    }
}
