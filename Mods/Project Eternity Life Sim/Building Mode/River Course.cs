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
        // How far the gravel goes past the edge of the water, in units: on the left bank in X and on the right bank in Y, going down the river.
        public Vector2 Gravel;

        internal RiverPoint(Vector3 Position, bool Curved)
        {
            this.Position = Position;
            this.Curved = Curved;
            Gravel = Vector2.Zero;
        }

        public RiverPoint(Vector3 Position, bool Curved, Vector2 Gravel)
        {
            this.Position = Position;
            this.Curved = Curved;
            this.Gravel = Gravel;
        }
    }

    internal sealed class RiverCourse
    {
        // How long a step of the course is at the most, in units, and how much a curve turns in one, in radians.
        const float LongestStep = 96f;
        const float SharpestStep = .05f;

        internal readonly Guid Id;
        internal readonly List<RiverPoint> ListPoints;
        internal readonly List<Vector3> ListSamples;
        readonly List<int> ListLocalEnds;
        readonly List<int> ListReachBySample;
        // How far each sample lies from the start of the course, in units.
        readonly List<float> ListAlongBySample;
        // RiverPoint.Gravel at each sample.
        readonly List<Vector2> ListGravelBySample;
        // How far from the course its water and its gravel are looked for, in units. Radius for a river without gravel.
        public readonly float FarthestBank;
        // How far past the gravel the ground still knows how far it is from it. Wider than the space between the samples of a ground with a river.
        const float BankMargin = 128f;
        // The course's half width it was made for, and the size of the chunk it is cut to, or 0.
        internal readonly float Radius;
        readonly float ChunkSize;
        // For each cell of a grid over the chunk, the samples that end a stretch within FarthestBank of the cell. Null in a cell without one, and for a course
        // that isn't cut to a chunk.
        readonly List<int>[] ArrayEndsByCell;
        const int CellsAcross = 32;
        internal float LowLevel;
        internal float HighLevel;
        // The highest level of the stretches near the chunk it is cut to.
        internal float LocalHighLevel;
        internal Vector2 Minimum;
        internal Vector2 Maximum;

        internal RiverCourse(Guid Id, List<RiverPoint> Points, float ChunkSize, float Radius)
        {
            this.Id = Id;
            this.Radius = Radius;
            this.ChunkSize = ChunkSize;
            FarthestBank = Radius;
            foreach (RiverPoint Point in Points)
            {
                if (Point.Gravel != Vector2.Zero)
                {
                    FarthestBank = Math.Max(FarthestBank, Radius + Math.Max(Point.Gravel.X, Point.Gravel.Y) + BankMargin);
                }
            }

            if (ChunkSize > 0f)
            {
                ArrayEndsByCell = new List<int>[CellsAcross * CellsAcross];
            }

            ListPoints = Points;
            ListReachBySample = new List<int> { 0 };
            ListAlongBySample = new List<float> { 0f };
            ListGravelBySample = new List<Vector2>();
            ListSamples = new List<Vector3>();
            ListLocalEnds = new List<int>();
            Minimum = new Vector2(float.MaxValue);
            Maximum = new Vector2(float.MinValue);
            LocalHighLevel = float.MinValue;
            if (Points.Count == 0)
            {
                return;
            }
            LowLevel = Points[0].Position.Z;
            HighLevel = LowLevel;
            ListSamples.Add(Points[0].Position);
            ListGravelBySample.Add(Points[0].Gravel);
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
                float Step = LongestStep;
                float Turn = 0f;
                if (Points[P].Curved)
                {
                    Vector2 StartTangent = Tangent(P - 1);
                    Vector2 EndTangent = Tangent(P);
                    C += StartTangent * (Length / 3f);
                    D -= EndTangent * (Length / 3f);
                    Step = Math.Clamp(Radius * .6f, 4f, LongestStep);
                    // The curve turns from one tangent to the straight way across, then to the other.
                    Vector2 Across = Vector2.Normalize(To - From);
                    Turn = GetAngle(StartTangent, Across) + GetAngle(Across, EndTangent);
                }
                int Steps = Math.Max(1, Convert.ToInt32(MathF.Ceiling(Math.Max(Length / Step, Turn / SharpestStep))));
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
                    Vector2 Low = Vector2.Min(Horizontal(ListSamples[ListSamples.Count - 1]), Horizontal(Next)) - new Vector2(FarthestBank);
                    Vector2 High = Vector2.Max(Horizontal(ListSamples[ListSamples.Count - 1]), Horizontal(Next)) + new Vector2(FarthestBank);
                    if (ChunkSize <= 0f || (Low.X <= ChunkSize && Low.Y <= ChunkSize && High.X >= 0f && High.Y >= 0f))
                    {
                        ListLocalEnds.Add(ListSamples.Count);
                        LocalHighLevel = Math.Max(LocalHighLevel, Math.Max(ListSamples[ListSamples.Count - 1].Z, Next.Z));
                        AddToCells(ListSamples.Count, Low, High);
                        Minimum = Vector2.Min(Minimum, Low);
                        Maximum = Vector2.Max(Maximum, High);
                    }
                    ListReachBySample.Add(P);
                    ListAlongBySample.Add(ListAlongBySample[ListAlongBySample.Count - 1] + Vector2.Distance(Horizontal(ListSamples[ListSamples.Count - 1]), Horizontal(Next)));
                    ListGravelBySample.Add(Vector2.Lerp(Points[P - 1].Gravel, Points[P].Gravel, T));
                    ListSamples.Add(Next);
                }
            }
        }

        void AddToCells(int End, Vector2 Low, Vector2 High)
        {
            if (ArrayEndsByCell == null)
            {
                return;
            }

            int FirstColumn = GetCell(Low.X);
            int LastColumn = GetCell(High.X);
            int FirstRow = GetCell(Low.Y);
            int LastRow = GetCell(High.Y);
            for (int R = FirstRow; R <= LastRow; R++)
            {
                for (int C = FirstColumn; C <= LastColumn; C++)
                {
                    int Cell = R * CellsAcross + C;
                    if (ArrayEndsByCell[Cell] == null)
                    {
                        ArrayEndsByCell[Cell] = new List<int>();
                    }

                    ArrayEndsByCell[Cell].Add(End);
                }
            }
        }

        int GetCell(float Place)
        {
            return Math.Clamp(Convert.ToInt32(MathF.Floor(Place / ChunkSize * CellsAcross)), 0, CellsAcross - 1);
        }

        static float GetAngle(Vector2 First, Vector2 Second)
        {
            return MathF.Acos(Math.Clamp(Vector2.Dot(First, Second), -1f, 1f));
        }

        static Vector2 Horizontal(Vector3 Position)
        {
            return new Vector2(Position.X, Position.Y);
        }

        // The index of the point that ends the reach a sample is on.
        internal int GetReach(int Sample)
        {
            return ListReachBySample[Sample];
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
            // Within Radius, the stretches noted for the place's cell hold the closest one.
            if (IsInCells(Position))
            {
                List<int> ListEnds = ArrayEndsByCell[GetCell(Position.Y) * CellsAcross + GetCell(Position.X)];
                if (ListEnds != null)
                {
                    float Away = Distance(ListEnds, Position, out Level, out Direction, out Reach);
                    if (Away < Radius)
                    {
                        return Away;
                    }
                }
            }

            return Distance(ListLocalEnds, Position, out Level, out Direction, out Reach);
        }

        bool IsInCells(Vector2 Position)
        {
            return ArrayEndsByCell != null && Position.X >= 0f && Position.Y >= 0f && Position.X <= ChunkSize && Position.Y <= ChunkSize;
        }

        // Where a place lies along the course, from its start, and how far to its side, in units. The course must have a stretch near the place.
        public Vector2 GetPlaceAlong(Vector2 Position)
        {
            float Best = float.MaxValue;
            Vector2 Place = Vector2.Zero;
            foreach (int End in ListLocalEnds)
            {
                Vector2 A = Horizontal(ListSamples[End - 1]);
                Vector2 Span = Horizontal(ListSamples[End]) - A;
                float Length = Span.Length();
                if (Length < .001f)
                {
                    continue;
                }

                Vector2 Direction = Span / Length;
                Vector2 Offset = Position - A;
                float Along = MathHelper.Clamp(Vector2.Dot(Offset, Direction), 0f, Length);
                float Squared = (Offset - Along * Direction).LengthSquared();
                if (Squared < Best)
                {
                    Best = Squared;
                    float Side = 1f;
                    if (Direction.X * Offset.Y - Direction.Y * Offset.X < 0f)
                    {
                        Side = -1f;
                    }

                    Place = new Vector2(ListAlongBySample[End - 1] + Along, Side * MathF.Sqrt(Squared));
                }
            }

            return Place;
        }

        public bool HasGravel()
        {
            return FarthestBank > Radius;
        }

        // RiverPoint.Gravel at a sample.
        public Vector2 GetGravel(int Sample)
        {
            return ListGravelBySample[Sample];
        }

        // How far inside the gravel of its bank a place is, in units. Under 0 past the gravel, and HeightVertex.NoGravel where the bank has none.
        public float GetGravelInside(Vector2 Position)
        {
            List<int> ListEnds = ListLocalEnds;
            if (IsInCells(Position))
            {
                ListEnds = ArrayEndsByCell[GetCell(Position.Y) * CellsAcross + GetCell(Position.X)];
                if (ListEnds == null)
                {
                    return HeightVertex.NoGravel;
                }
            }

            float Best = float.MaxValue;
            float Width = 0f;
            foreach (int End in ListEnds)
            {
                Vector2 A = Horizontal(ListSamples[End - 1]);
                Vector2 Span = Horizontal(ListSamples[End]) - A;
                float LengthSquared = Span.LengthSquared();
                if (LengthSquared < .000001f)
                {
                    continue;
                }

                Vector2 Offset = Position - A;
                float Along = MathHelper.Clamp(Vector2.Dot(Offset, Span) / LengthSquared, 0f, 1f);
                float Squared = (Offset - Along * Span).LengthSquared();
                if (Squared < Best)
                {
                    Best = Squared;
                    Vector2 Gravel = Vector2.Lerp(ListGravelBySample[End - 1], ListGravelBySample[End], Along);
                    Width = Gravel.Y;
                    if (Span.X * Offset.Y - Span.Y * Offset.X < 0f)
                    {
                        Width = Gravel.X;
                    }
                }
            }

            if (Width <= 0f)
            {
                return HeightVertex.NoGravel;
            }

            return Radius + Width - MathF.Sqrt(Best);
        }

        // How long the course is, in units.
        public float GetLength()
        {
            return ListAlongBySample[ListAlongBySample.Count - 1];
        }

        // The distance to the course for a place within Radius of it. Farther than that, the answer is only sure to be more than Radius.
        internal float DistanceWithinRadius(Vector2 Position, out float Level)
        {
            return DistanceWithinRadius(Position, out Level, out _);
        }

        internal float DistanceWithinRadius(Vector2 Position, out float Level, out Vector2 Direction)
        {
            List<int> ListEnds = ListLocalEnds;
            if (IsInCells(Position))
            {
                ListEnds = ArrayEndsByCell[GetCell(Position.Y) * CellsAcross + GetCell(Position.X)];
                if (ListEnds == null)
                {
                    Level = 0f;
                    Direction = Vector2.Zero;
                    return float.MaxValue;
                }
            }

            return Distance(ListEnds, Position, out Level, out Direction, out _);
        }

        float Distance(List<int> ListEnds, Vector2 Position, out float Level, out Vector2 Direction, out int Reach)
        {
            Reach = 1;
            float Best = float.MaxValue;
            Level = 0f;
            Direction = Vector2.Zero;
            foreach (int End in ListEnds)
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
                ListMoved.Add(new RiverPoint(Point.Position + Offset, Point.Curved, Point.Gravel));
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
                Writer.Write(Point.Gravel.X);
                Writer.Write(Point.Gravel.Y);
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
                bool IsCurved = Reader.ReadBoolean();
                ListPoints.Add(new RiverPoint(Position, IsCurved, new Vector2(Reader.ReadSingle(), Reader.ReadSingle())));
            }
            return new RiverCourse(Id, ListPoints, ChunkSize, Radius);
        }
    }
}
