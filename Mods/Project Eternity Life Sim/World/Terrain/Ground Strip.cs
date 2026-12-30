using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Ground laid beside the height samples of a chunk, such as the grass that runs to the edge of a cliff. The ground draws it with itself, so it
    // has the same look at any distance and in any light. Nobody walks on it.
    public sealed class GroundStrip
    {
        // The rock is covered around one point out of this many.
        private const int CoveredStep = 16;

        // In the frame of the chunk, as the ground's own vertices.
        private readonly Vector3[] ArrayPosition;
        private readonly Vector3[] ArrayNormal;
        private readonly Vector4[] ArrayBlend;
        private readonly int[] ArrayIndex;
        // How far around the strip its cliff wall stands for the rock painted on the ground.
        private readonly float WallReach;

        internal GroundStrip(Vector3[] ArrayPosition, Vector3[] ArrayNormal, Vector4[] ArrayBlend, int[] ArrayIndex, float WallReach)
        {
            this.WallReach = WallReach;
            this.ArrayPosition = ArrayPosition;
            this.ArrayNormal = ArrayNormal;
            this.ArrayBlend = ArrayBlend;
            this.ArrayIndex = ArrayIndex;
        }

        // A strip that is not drawn.
        private GroundStrip(Vector3[] ArrayPosition, float WallReach)
            : this(ArrayPosition, new Vector3[ArrayPosition.Length], new Vector4[ArrayPosition.Length], Array.Empty<int>(), WallReach)
        {
        }

        internal GroundStrip(BinaryReader BR)
        {
            int PointCount = BR.ReadInt32();
            ArrayPosition = new Vector3[PointCount];
            ArrayNormal = new Vector3[PointCount];
            ArrayBlend = new Vector4[PointCount];
            for (int P = 0; P < PointCount; P++)
            {
                ArrayPosition[P] = new Vector3(BR.ReadSingle(), BR.ReadSingle(), BR.ReadSingle());
                ArrayNormal[P] = new Vector3(BR.ReadSingle(), BR.ReadSingle(), BR.ReadSingle());
                ArrayBlend[P] = new Vector4(BR.ReadSingle(), BR.ReadSingle(), BR.ReadSingle(), BR.ReadSingle());
            }

            WallReach = BR.ReadSingle();
            ArrayIndex = new int[BR.ReadInt32()];
            for (int I = 0; I < ArrayIndex.Length; I++)
            {
                ArrayIndex[I] = BR.ReadInt32();
            }
        }

        internal static List<GroundStrip> ReadList(BinaryReader BR)
        {
            int StripCount = BR.ReadInt32();
            List<GroundStrip> ListStrip = new List<GroundStrip>();
            for (int S = 0; S < StripCount; S++)
            {
                ListStrip.Add(new GroundStrip(BR));
            }

            return ListStrip;
        }

        internal static void WriteList(BinaryWriter BW, List<GroundStrip> ListStrip)
        {
            BW.Write(ListStrip.Count);
            foreach (GroundStrip Strip in ListStrip)
            {
                Strip.Write(BW);
            }
        }

        private void Write(BinaryWriter BW)
        {
            BW.Write(ArrayPosition.Length);
            for (int P = 0; P < ArrayPosition.Length; P++)
            {
                BW.Write(ArrayPosition[P].X);
                BW.Write(ArrayPosition[P].Y);
                BW.Write(ArrayPosition[P].Z);
                BW.Write(ArrayNormal[P].X);
                BW.Write(ArrayNormal[P].Y);
                BW.Write(ArrayNormal[P].Z);
                BW.Write(ArrayBlend[P].X);
                BW.Write(ArrayBlend[P].Y);
                BW.Write(ArrayBlend[P].Z);
                BW.Write(ArrayBlend[P].W);
            }

            BW.Write(WallReach);
            BW.Write(ArrayIndex.Length);
            foreach (int Index in ArrayIndex)
            {
                BW.Write(Index);
            }
        }

        // Whether it runs to the edge of a rock wall. The others are the banks of rivers.
        internal bool IsFromWall()
        {
            return WallReach > 0f;
        }

        // In the frame of the chunk.
        internal IReadOnlyList<Vector3> GetPlaces()
        {
            return ArrayPosition;
        }

        // The three corners of each of its faces, in the frame of the chunk.
        internal void AddFaceCorners(List<Vector3> ListCorner)
        {
            foreach (int Index in ArrayIndex)
            {
                ListCorner.Add(ArrayPosition[Index]);
            }
        }

        // False for the copy a ground keeps of a strip beside it.
        internal bool IsDrawn()
        {
            return ArrayIndex.Length > 0;
        }

        internal bool IsSameAs(GroundStrip Other)
        {
            return ArrayPosition.AsSpan().SequenceEqual(Other.ArrayPosition) && ArrayNormal.AsSpan().SequenceEqual(Other.ArrayNormal)
                && ArrayBlend.AsSpan().SequenceEqual(Other.ArrayBlend) && ArrayIndex.AsSpan().SequenceEqual(Other.ArrayIndex);
        }

        // Whether the wall comes to the ground of the chunk that many steps away.
        internal bool Reaches(int StepX, int StepZ, float ChunkSize)
        {
            foreach (Vector3 Position in ArrayPosition)
            {
                if (Position.X + WallReach >= StepX * ChunkSize && Position.X - WallReach <= (StepX + 1) * ChunkSize
                    && Position.Z + WallReach >= StepZ * ChunkSize && Position.Z - WallReach <= (StepZ + 1) * ChunkSize)
                {
                    return true;
                }
            }

            return false;
        }

        // The same strip for the ground of a chunk beside its own, which covers its rock but does not draw the strip a second time.
        internal GroundStrip CreateCover(Vector3 Shift)
        {
            List<Vector3> ListPosition = new List<Vector3>();
            for (int P = 0; P < ArrayPosition.Length; P += CoveredStep)
            {
                ListPosition.Add(ArrayPosition[P] + Shift);
            }

            return new GroundStrip(ListPosition.ToArray(), WallReach);
        }

        // Shows grass in place of the rock around the wall. The paint asked for the wall: what would still show of it are gray patches beside it.
        internal void CoverRock(HeightField Field, Vector4[] ArrayShownBlend)
        {
            int Step = CoveredStep;
            if (!IsDrawn())
            {
                Step = 1;
            }

            for (int P = 0; P < ArrayPosition.Length; P += Step)
            {
                Field.Window(ArrayPosition[P].X, ArrayPosition[P].Z, WallReach, out int MinX, out int MaxX, out int MinZ, out int MaxZ);
                for (int Z = MinZ; Z <= MaxZ; Z++)
                {
                    for (int X = MinX; X <= MaxX; X++)
                    {
                        int Sample = Field.Index(X, Z);
                        float AwayX = X * Field.Spacing - ArrayPosition[P].X;
                        float AwayZ = Z * Field.Spacing - ArrayPosition[P].Z;
                        if (ArrayShownBlend[Sample].Z > 0f && AwayX * AwayX + AwayZ * AwayZ <= WallReach * WallReach)
                        {
                            ArrayShownBlend[Sample].X += ArrayShownBlend[Sample].Z;
                            ArrayShownBlend[Sample].Z = 0f;
                        }
                    }
                }
            }
        }

        // Adds the strip after the vertices and the triangles of the ground.
        internal void AddTo(List<HeightVertex> ListVertex, List<int> ListIndex, Vector3 Shift)
        {
            if (!IsDrawn())
            {
                return;
            }

            int FirstVertex = ListVertex.Count;
            for (int P = 0; P < ArrayPosition.Length; P++)
            {
                ListVertex.Add(new HeightVertex(ArrayPosition[P] + Shift, ArrayNormal[P], ArrayBlend[P]));
            }

            foreach (int Index in ArrayIndex)
            {
                ListIndex.Add(FirstVertex + Index);
            }
        }
    }
}
