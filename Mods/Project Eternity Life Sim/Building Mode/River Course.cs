using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal struct RiverPoint
    {
        internal Vector3 Position;
        internal bool Curved;

        internal RiverPoint(Vector3 Position, bool Curved)
        {
            this.Position = Position;
            this.Curved = Curved;
        }
    }

    internal sealed class RiverCourse
    {
        internal readonly Guid Id;
        internal readonly List<RiverPoint> ListPoints;
        internal readonly List<Vector3> ListSamples;
        readonly List<int> ListLocalEnds;
        readonly List<int> ListReachBySample;
        internal float LowLevel;
        internal float HighLevel;
        internal Vector2 Minimum;
        internal Vector2 Maximum;

        internal RiverCourse(Guid Id, List<RiverPoint> Points, float ChunkSize, float Radius)
        {
            this.Id = Id;
            ListPoints = Points;
            ListReachBySample = new List<int> { 0 };
            ListSamples = new List<Vector3>();
            ListLocalEnds = new List<int>();
            Minimum = new Vector2(float.MaxValue);
            Maximum = new Vector2(float.MinValue);
            if (Points.Count == 0)
            {
                return;
            }
            LowLevel = Points[0].Position.Z;
            HighLevel = LowLevel;
            ListSamples.Add(Points[0].Position);
            for (int P = 1; P < Points.Count; P++)
            {
                Vector3 A = Points[P - 1].Position;
                Vector3 B = Points[P].Position;
                LowLevel = Math.Min(LowLevel, B.Z);
                HighLevel = Math.Max(HighLevel, B.Z);
                Vector2 From = Horizontal(A);
                Vector2 To = Horizontal(B);
                float Length = Vector2.Distance(From, To);
                if (Length < .001f)
                {
                    continue;
                }
                Vector2 C = From;
                Vector2 D = To;
                float Step = 96f;
                if (Points[P].Curved)
                {
                    C += Tangent(P - 1) * (Length / 3f);
                    D -= Tangent(P) * (Length / 3f);
                    Step = Math.Clamp(Radius * .6f, 4f, 20f);
                }
                int Steps = Math.Max(1, Convert.ToInt32(MathF.Ceiling(Length / Step)));
                for (int S = 1; S <= Steps; S++)
                {
                    float T = S / Convert.ToSingle(Steps);
                    Vector3 Next = Vector3.Lerp(A, B, T);
                    if (Points[P].Curved && S < Steps)
                    {
                        float U = 1f - T;
                        Vector2 Position = U * U * U * From + 3f * U * T * (U * C + T * D) + T * T * T * To;
                        Next.X = Position.X;
                        Next.Y = Position.Y;
                    }
                    Vector2 Low = Vector2.Min(Horizontal(ListSamples[ListSamples.Count - 1]), Horizontal(Next)) - new Vector2(Radius);
                    Vector2 High = Vector2.Max(Horizontal(ListSamples[ListSamples.Count - 1]), Horizontal(Next)) + new Vector2(Radius);
                    if (ChunkSize <= 0f || (Low.X <= ChunkSize && Low.Y <= ChunkSize && High.X >= 0f && High.Y >= 0f))
                    {
                        ListLocalEnds.Add(ListSamples.Count);
                        Minimum = Vector2.Min(Minimum, Low);
                        Maximum = Vector2.Max(Maximum, High);
                    }
                    ListReachBySample.Add(P);
                    ListSamples.Add(Next);
                }
            }
        }

        static Vector2 Horizontal(Vector3 Position)
        {
            return new Vector2(Position.X, Position.Y);
        }

        internal int NearestReach(Vector2 Position)
        {
            Distance(Position, out _, out _, out int Reach);
            return Reach;
        }

        // The point halfway along a reach on the drawn curve. Reach is the index of the point that ends it.
        internal Vector3 GetReachMiddle(int Reach)
        {
            Vector3 A = ListPoints[Reach - 1].Position;
            Vector3 B = ListPoints[Reach].Position;
            Vector3 Middle = Vector3.Lerp(A, B, .5f);
            if (!ListPoints[Reach].Curved)
            {
                return Middle;
            }
            Vector2 From = Horizontal(A);
            Vector2 To = Horizontal(B);
            float Length = Vector2.Distance(From, To);
            Vector2 C = From + Tangent(Reach - 1) * (Length / 3f);
            Vector2 D = To - Tangent(Reach) * (Length / 3f);
            Vector2 Position = .125f * From + .375f * C + .375f * D + .125f * To;
            return new Vector3(Position, Middle.Z);
        }

        internal Vector2 Tangent(int Index)
        {
            Vector2 Here = Horizontal(ListPoints[Index].Position);
            Vector2 Before = Vector2.Zero;
            Vector2 After = Vector2.Zero;
            if (Index > 0)
            {
                Before = Here - Horizontal(ListPoints[Index - 1].Position);
                if (Before.LengthSquared() > .0001f)
                {
                    Before.Normalize();
                }
            }
            if (Index + 1 < ListPoints.Count)
            {
                After = Horizontal(ListPoints[Index + 1].Position) - Here;
                if (After.LengthSquared() > .0001f)
                {
                    After.Normalize();
                }
            }
            if (Index > 0 && !ListPoints[Index].Curved)
            {
                return Before;
            }
            if (Index + 1 < ListPoints.Count && !ListPoints[Index + 1].Curved)
            {
                return After;
            }
            Vector2 Direction = Before + After;
            if (Direction.LengthSquared() > .0001f)
            {
                Direction.Normalize();
            }
            return Direction;
        }

        internal float Distance(Vector2 Position, out float Level, out Vector2 Direction)
        {
            return Distance(Position, out Level, out Direction, out _);
        }

        float Distance(Vector2 Position, out float Level, out Vector2 Direction, out int Reach)
        {
            Reach = 1;
            float Best = float.MaxValue;
            Level = 0f;
            Direction = Vector2.Zero;
            foreach (int End in ListLocalEnds)
            {
                Vector3 A = ListSamples[End - 1];
                Vector3 B = ListSamples[End];
                Vector2 Span = Horizontal(B) - Horizontal(A);
                float LengthSquared = Span.LengthSquared();
                if (LengthSquared < .000001f)
                {
                    continue;
                }
                Vector2 Offset = Position - Horizontal(A);
                float Along = MathHelper.Clamp(Vector2.Dot(Offset, Span) / LengthSquared, 0f, 1f);
                float Squared = (Offset - Along * Span).LengthSquared();
                if (Squared < Best)
                {
                    Best = Squared;
                    Reach = ListReachBySample[End];
                    Level = MathHelper.Lerp(A.Z, B.Z, Along);
                    Direction = Span / MathF.Sqrt(LengthSquared);
                }
            }
            return MathF.Sqrt(Best);
        }

        internal List<RiverPoint> OffsetPoints(Vector3 Offset)
        {
            List<RiverPoint> ListMoved = new List<RiverPoint>(ListPoints.Count);
            foreach (RiverPoint Point in ListPoints)
            {
                ListMoved.Add(new RiverPoint(Point.Position + Offset, Point.Curved));
            }
            return ListMoved;
        }

        internal void Write(BinaryWriter Writer)
        {
            Writer.Write(Id.ToByteArray());
            Writer.Write(ListPoints.Count);
            foreach (RiverPoint Point in ListPoints)
            {
                Writer.Write(Point.Position.X);
                Writer.Write(Point.Position.Y);
                Writer.Write(Point.Position.Z);
                Writer.Write(Point.Curved);
            }
        }

        internal static RiverCourse Read(BinaryReader Reader, float ChunkSize, float Radius)
        {
            Guid Id = new Guid(Reader.ReadBytes(16));
            int Count = Reader.ReadInt32();
            List<RiverPoint> ListPoints = new List<RiverPoint>(Count);
            for (int P = 0; P < Count; P++)
            {
                Vector3 Position = new Vector3(Reader.ReadSingle(), Reader.ReadSingle(), Reader.ReadSingle());
                ListPoints.Add(new RiverPoint(Position, Reader.ReadBoolean()));
            }
            return new RiverCourse(Id, ListPoints, ChunkSize, Radius);
        }
    }
}
