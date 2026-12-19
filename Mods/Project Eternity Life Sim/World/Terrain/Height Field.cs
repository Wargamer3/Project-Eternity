using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class HeightField
    {
        public int SamplesX;
        public int SamplesZ;
        public float Spacing;
        public int Revision;
        // Grass samples the height and material fields directly. Border normal welds only affect the draw mesh.
        public int SurfaceRevision { get; private set; }
        public TerrainExcavation Excavation;
        public float[] Heights;
        public Vector4[] Blends;
        public HeightVertex[] DrawVertices;
        public int[] DrawIndices;
        public Vector3[] PhysicsVertices;
        public int[] PhysicsIndices;

        public const float StandClearance = 4f;
        public float MinimumHeight { get; private set; }
        public float MaximumHeight { get; private set; }

        public static HeightField Create(float Size, float Spacing, float Height)
        {
            int Samples = Math.Max(2, (int)Math.Round(Size / Spacing) + 1);
            HeightField Field = new HeightField();
            Field.SamplesX = Samples;
            Field.SamplesZ = Samples;
            Field.Spacing = Spacing;
            int Count = Samples * Samples;
            Field.Heights = new float[Count];
            Field.Blends = new Vector4[Count];
            for (int H = 0; H < Count; H++)
            {
                Field.Heights[H] = Height;
                Field.Blends[H] = new Vector4(1f, 0f, 0f, 0f);
            }

            Field.Rebuild();
            return Field;
        }

        public int Index(int X, int Z)
        {
            return Z * SamplesX + X;
        }

        public bool Inside(int X, int Z)
        {
            return X >= 0 && Z >= 0 && X < SamplesX && Z < SamplesZ;
        }

        public float At(int X, int Z)
        {
            return Heights[Index(X, Z)];
        }

        public bool Sample(float LocalX, float LocalY, out float Height, out float SlopeX, out float SlopeY)
        {
            Height = 0f;
            SlopeX = 0f;
            SlopeY = 0f;
            if (Heights == null || Spacing <= 0.01f || SamplesX < 2 || SamplesZ < 2)
            {
                return false;
            }

            float GX = LocalX / Spacing;
            float GY = LocalY / Spacing;
            if (!(GX >= 0f && GY >= 0f && GX <= SamplesX - 1 && GY <= SamplesZ - 1))
            {
                return false;
            }

            int X0 = Math.Min((int)Math.Floor(GX), SamplesX - 2);
            int Y0 = Math.Min((int)Math.Floor(GY), SamplesZ - 2);
            int X1 = X0 + 1;
            int Y1 = Y0 + 1;
            float TX = GX - X0;
            float TY = GY - Y0;
            float H00 = At(X0, Y0);
            float H10 = At(X1, Y0);
            float H01 = At(X0, Y1);
            float H11 = At(X1, Y1);
            // Match the B-C diagonal used by Rebuild for both drawing and collision.
            if (TX + TY <= 1f)
            {
                Height = H00 + (H10 - H00) * TX + (H01 - H00) * TY;
                SlopeX = (H10 - H00) / Spacing;
                SlopeY = (H01 - H00) / Spacing;
            }
            else
            {
                Height = H11 + (H01 - H11) * (1f - TX) + (H10 - H11) * (1f - TY);
                SlopeX = (H11 - H01) / Spacing;
                SlopeY = (H11 - H10) / Spacing;
            }
            return true;
        }

        public Vector4 ReadBlend(float LocalX, float LocalY)
        {
            Vector4 Grass = new Vector4(1f, 0f, 0f, 0f);
            if (Blends == null || Spacing <= 0.01f)
            {
                return Grass;
            }

            float GX = LocalX / Spacing;
            float GY = LocalY / Spacing;
            int X0 = (int)Math.Floor(GX);
            int Y0 = (int)Math.Floor(GY);
            if (!Inside(X0, Y0))
            {
                return Grass;
            }

            int X1 = Math.Min(SamplesX - 1, X0 + 1);
            int Y1 = Math.Min(SamplesZ - 1, Y0 + 1);
            float TX = MathHelper.Clamp(GX - X0, 0f, 1f);
            float TY = MathHelper.Clamp(GY - Y0, 0f, 1f);
            Vector4 Left = Vector4.Lerp(Blends[Index(X0, Y0)], Blends[Index(X1, Y0)], TX);
            Vector4 Right = Vector4.Lerp(Blends[Index(X0, Y1)], Blends[Index(X1, Y1)], TX);
            return Vector4.Lerp(Left, Right, TY);
        }

        public static float Feet(MapInfo Here, float LocalX, float LocalY)
        {
            if (Here == null || Here.Heights == null)
            {
                return 0f;
            }

            float Ground;
            float SlopeX;
            float SlopeY;
            if (!Here.Heights.SampleGround(LocalX, LocalY, float.PositiveInfinity, out Ground, out SlopeX, out SlopeY))
            {
                return 0f;
            }

            return Ground;
        }

        // The ground under Ceiling. A dug column can hold a cave floor below the surface, so a point in the cave finds the cave floor
        // instead of the surface above it. Without ground under Ceiling, the surface stands in.
        public static float FeetBelow(MapInfo Here, float LocalX, float LocalY, float Ceiling)
        {
            if (Here == null || Here.Heights == null)
            {
                return 0f;
            }

            float Ground;
            float SlopeX;
            float SlopeY;
            if (!Here.Heights.SampleGround(LocalX, LocalY, Ceiling, out Ground, out SlopeX, out SlopeY))
            {
                return Feet(Here, LocalX, LocalY);
            }

            return Ground;
        }

        public static float View(MapInfo Here, float LocalX, float LocalY, int Floor)
        {
            float Story = BuildFloor.Surface(Floor);
            if (Floor > 0)
            {
                return Story;
            }

            if (Here != null && Here.Heights != null)
            {
                return Feet(Here, LocalX, LocalY);
            }
            else
            {
                return Story;
            }
        }

        public static float Stand(MapInfo Here, float LocalX, float LocalY)
        {
            float Ground = Feet(Here, LocalX, LocalY);
            float Surface = View(Here, LocalX, LocalY, 0);
            if (Surface > Ground)
            {
                Ground = Surface;
            }

            return Ground + StandClearance;
        }

        internal HeightField CopySamples()
        {
            HeightField Copy = new HeightField();
            Copy.SamplesX = SamplesX;
            Copy.SamplesZ = SamplesZ;
            Copy.Spacing = Spacing;
            Copy.Revision = Revision;
            Copy.SurfaceRevision = SurfaceRevision;
            Copy.Heights = (float[])Heights.Clone();
            Copy.Blends = (Vector4[])Blends.Clone();
            return Copy;
        }

        // Rebuilds the mesh and tells the grass, water and roads standing on the ground that it changed.
        public void Rebuild()
        {
            BuildMesh(false);
            SurfaceRevision++;
        }

        // A brush stroke rebuilds the ground this way at every stamp: the dug cells whose corners the stamp left as they were keep their
        // walls and shading, and what stands on the ground waits. The stroke calls Rebuild once it ends.
        public void RebuildStamped()
        {
            BuildMesh(true);
        }

        void BuildMesh(bool KeepsUnstampedCuts)
        {
            Revision++;
            MinimumHeight = 0f;
            MaximumHeight = 0f;
            if (Heights == null || SamplesX < 2 || SamplesZ < 2)
            {
                DrawVertices = Array.Empty<HeightVertex>();
                DrawIndices = Array.Empty<int>();
                PhysicsVertices = Array.Empty<Vector3>();
                PhysicsIndices = Array.Empty<int>();
                return;
            }

            int Count = SamplesX * SamplesZ;
            MinimumHeight = float.MaxValue;
            MaximumHeight = float.MinValue;
            Vector3[] ArrayNormals = new Vector3[Count];
            for (int Z = 0; Z < SamplesZ; Z++)
            {
                for (int X = 0; X < SamplesX; X++)
                {
                    int Left = Math.Max(0, X - 1);
                    int Right = Math.Min(SamplesX - 1, X + 1);
                    int Down = Math.Max(0, Z - 1);
                    int Up = Math.Min(SamplesZ - 1, Z + 1);
                    // Use the actual sample separation at outer edges. Clamping
                    // a neighbor while retaining a two-sample span halves slopes.
                    Vector3 Normal = new Vector3((At(Left, Z) - At(Right, Z)) / ((Right - Left) * Spacing), 1f, (At(X, Down) - At(X, Up)) / ((Up - Down) * Spacing));
                    if (Normal.LengthSquared() < 0.0001f)
                    {
                        Normal = Vector3.Up;
                    }
                    else
                    {
                        Normal.Normalize();
                    }

                    ArrayNormals[Index(X, Z)] = Normal;
                }
            }

            DrawVertices = new HeightVertex[Count];
            PhysicsVertices = new Vector3[Count];
            for (int Z = 0; Z < SamplesZ; Z++)
            {
                for (int X = 0; X < SamplesX; X++)
                {
                    int AtIndex = Index(X, Z);
                    Vector3 Position = new Vector3(X * Spacing, Heights[AtIndex], Z * Spacing);
                    MinimumHeight = Math.Min(MinimumHeight, Position.Y);
                    MaximumHeight = Math.Max(MaximumHeight, Position.Y);
                    PhysicsVertices[AtIndex] = Position;
                    DrawVertices[AtIndex] = new HeightVertex(Position, ArrayNormals[AtIndex], Blends[AtIndex]);
                }
            }

            int QuadsX = SamplesX - 1;
            int QuadsZ = SamplesZ - 1;
            DrawIndices = new int[QuadsX * QuadsZ * 6];
            int Write = 0;
            for (int Z = 0; Z < QuadsZ; Z++)
            {
                for (int X = 0; X < QuadsX; X++)
                {
                    int A = Index(X, Z);
                    int B = Index(X + 1, Z);
                    int C = Index(X, Z + 1);
                    int D = Index(X + 1, Z + 1);
                    DrawIndices[Write++] = A;
                    DrawIndices[Write++] = C;
                    DrawIndices[Write++] = B;
                    DrawIndices[Write++] = B;
                    DrawIndices[Write++] = C;
                    DrawIndices[Write++] = D;
                }
            }

            PhysicsIndices = DrawIndices;
            if (Excavation != null && Excavation.ListCuts.Count > 0)
            {
                Excavation.Rebuild(this, KeepsUnstampedCuts);
                foreach (Vector3 PhysicsVertex in PhysicsVertices)
                {
                    MinimumHeight = Math.Min(MinimumHeight, PhysicsVertex.Y);
                    MaximumHeight = Math.Max(MaximumHeight, PhysicsVertex.Y);
                }
            }
        }

        public bool SampleGround(float X, float Z, float Ceiling, out float Height, out float SlopeX, out float SlopeZ)
        {
            if (Excavation == null || !Excavation.Affects(X, Z, X, Z))
            {
                return Sample(X, Z, out Height, out SlopeX, out SlopeZ);
            }
            Height = float.NegativeInfinity;
            SlopeX = 0;
            SlopeZ = 0;
            bool Found = false;
            int First;
            int Count;
            Excavation.GetTriangleRange(this, X, Z, out First, out Count);
            for (int P = First; P < First + Count; P += 3)
            {
                Vector3 A = PhysicsVertices[PhysicsIndices[P]];
                Vector3 B = PhysicsVertices[PhysicsIndices[P + 1]];
                Vector3 C = PhysicsVertices[PhysicsIndices[P + 2]];
                Vector3 Normal = Vector3.Cross(B - A, C - A);
                if (Normal.Y <= 0.000001f)
                {
                    continue;
                }
                float Determinant = (B.Z - C.Z) * (A.X - C.X) + (C.X - B.X) * (A.Z - C.Z);
                float U = ((B.Z - C.Z) * (X - C.X) + (C.X - B.X) * (Z - C.Z)) / Determinant;
                float V = ((C.Z - A.Z) * (X - C.X) + (A.X - C.X) * (Z - C.Z)) / Determinant;
                if (U < -0.00001f || V < -0.00001f || U + V > 1.00001f)
                {
                    continue;
                }
                float Candidate = A.Y * U + B.Y * V + C.Y * (1 - U - V);
                if (Candidate <= Ceiling && Candidate > Height)
                {
                    Found = true;
                    Height = Candidate;
                    SlopeX = -Normal.X / Normal.Y;
                    SlopeZ = -Normal.Z / Normal.Y;
                }
            }
            return Found;
        }

        public void CopyEdge(HeightField Neighbor, int Side)
        {
            if (Neighbor == null || SamplesX != Neighbor.SamplesX || SamplesZ != Neighbor.SamplesZ)
            {
                return;
            }

            if (Side == 0)
            {
                for (int Z = 0; Z < SamplesZ; Z++)
                {
                    int From = Index(SamplesX - 1, Z);
                    int To = Neighbor.Index(0, Z);
                    Neighbor.Heights[To] = Heights[From];
                    Neighbor.Blends[To] = Blends[From];
                }
            }
            else if (Side == 1)
            {
                for (int Z = 0; Z < SamplesZ; Z++)
                {
                    int From = Index(0, Z);
                    int To = Neighbor.Index(Neighbor.SamplesX - 1, Z);
                    Neighbor.Heights[To] = Heights[From];
                    Neighbor.Blends[To] = Blends[From];
                }
            }
            else if (Side == 2)
            {
                for (int X = 0; X < SamplesX; X++)
                {
                    int From = Index(X, SamplesZ - 1);
                    int To = Neighbor.Index(X, 0);
                    Neighbor.Heights[To] = Heights[From];
                    Neighbor.Blends[To] = Blends[From];
                }
            }
            else if (Side == 3)
            {
                for (int X = 0; X < SamplesX; X++)
                {
                    int From = Index(X, 0);
                    int To = Neighbor.Index(X, Neighbor.SamplesZ - 1);
                    Neighbor.Heights[To] = Heights[From];
                    Neighbor.Blends[To] = Blends[From];
                }
            }
        }

        public void Raise(float LocalX, float LocalY, float Radius, float Amount)
        {
            Stamp(LocalX, LocalY, Radius, delegate (int Index, float Weight)
            {
                Heights[Index] += Amount * Weight;
            });
        }

        public void Smooth(float LocalX, float LocalY, float Radius)
        {
            if (Heights == null)
            {
                return;
            }

            float[] ArrayCopy = (float[])Heights.Clone();
            int MinX;
            int MaxX;
            int MinZ;
            int MaxZ;
            Window(LocalX, LocalY, Radius, out MinX, out MaxX, out MinZ, out MaxZ);
            for (int Z = MinZ; Z <= MaxZ; Z++)
            {
                for (int X = MinX; X <= MaxX; X++)
                {
                    float DX = X * Spacing - LocalX;
                    float DY = Z * Spacing - LocalY;
                    float Distance = (float)Math.Sqrt(DX * DX + DY * DY);
                    if (Distance > Radius)
                    {
                        continue;
                    }

                    float Sum = 0f;
                    int Count = 0;
                    for (int N = Z - 1; N <= Z + 1; N++)
                    {
                        for (int I = X - 1; I <= X + 1; I++)
                        {
                            if (!Inside(I, N))
                            {
                                continue;
                            }

                            Sum += ArrayCopy[Index(I, N)];
                            Count++;
                        }
                    }

                    if (Count > 0)
                    {
                        float Weight = 1f - Distance / Radius;
                        int AtIndex = Index(X, Z);
                        Heights[AtIndex] = ArrayCopy[AtIndex] + (Sum / Count - ArrayCopy[AtIndex]) * Weight;
                    }
                }
            }
        }

        public void Flatten(float LocalX, float LocalY, float Radius)
        {
            float Height;
            float SlopeX;
            float SlopeY;
            if (!Sample(LocalX, LocalY, out Height, out SlopeX, out SlopeY))
            {
                return;
            }

            Flatten(LocalX, LocalY, Radius, Height);
        }

        internal void Flatten(float LocalX, float LocalY, float Radius, float Height)
        {
            Stamp(LocalX, LocalY, Radius, delegate (int Index, float Weight)
            {
                Heights[Index] += (Height - Heights[Index]) * Weight;
            });
        }

        public void LevelPad(float OriginX, float OriginY, float WorldMinX, float WorldMinY, float WorldMaxX, float WorldMaxY, float Height, float Blend)
        {
            LevelPad(OriginX, OriginY, WorldMinX, WorldMinY, WorldMaxX, WorldMaxY, Height, Blend, null);
        }

        public void LevelPad(float OriginX, float OriginY, float WorldMinX, float WorldMinY, float WorldMaxX, float WorldMaxY, float Height, float Blend, Func<double, double, float> SignedDistance)
        {
            if (Heights == null || Spacing <= 0.01f)
            {
                return;
            }

            float[] ArrayCopy = (float[])Heights.Clone();
            float Skirt;
            if (Blend > 0f)
            {
                Skirt = Blend;
            }
            else
            {
                Skirt = 0f;
            }
            for (int Z = 0; Z < SamplesZ; Z++)
            {
                for (int X = 0; X < SamplesX; X++)
                {
                    float WorldX = OriginX + X * Spacing;
                    float WorldY = OriginY + Z * Spacing;
                    float Dist;
                    if (SignedDistance != null)
                    {
                        Dist = Math.Max(0f, SignedDistance(WorldX, WorldY));
                    }
                    else
                    {
                        float DX = 0f;
                        if (WorldX < WorldMinX)
                        {
                            DX = WorldMinX - WorldX;
                        }
                        else if (WorldX > WorldMaxX)
                        {
                            DX = WorldX - WorldMaxX;
                        }

                        float DY = 0f;
                        if (WorldY < WorldMinY)
                        {
                            DY = WorldMinY - WorldY;
                        }
                        else if (WorldY > WorldMaxY)
                        {
                            DY = WorldY - WorldMaxY;
                        }

                        Dist = (float)Math.Sqrt(DX * DX + DY * DY);
                    }

                    if (Dist >= Skirt && Skirt > 0f)
                    {
                        continue;
                    }

                    float Along;
                    if (Skirt <= 0.01f)
                    {
                        Along = 0f;
                    }
                    else
                    {
                        Along = Dist / Skirt;
                    }
                    float Fade = Along * Along * (3f - 2f * Along);
                    int At = Index(X, Z);
                    Heights[At] = ArrayCopy[At] + (Height - ArrayCopy[At]) * (1f - Fade);
                }
            }
        }

        public void Paint(float LocalX, float LocalY, float Radius, Vector4 Channel)
        {
            Stamp(LocalX, LocalY, Radius, delegate (int Index, float Weight)
            {
                Vector4 Current = Blends[Index];
                Blends[Index] = new Vector4(Current.X + (Channel.X - Current.X) * Weight, Current.Y + (Channel.Y - Current.Y) * Weight, Current.Z + (Channel.Z - Current.Z) * Weight, Current.W + (Channel.W - Current.W) * Weight);
            });
        }

        public bool TouchesEdge(float LocalX, float LocalY, float Radius, out bool East, out bool West, out bool North, out bool South)
        {
            float SpanX = (SamplesX - 1) * Spacing;
            float SpanZ = (SamplesZ - 1) * Spacing;
            East = LocalX + Radius >= SpanX;
            West = LocalX - Radius <= 0f;
            North = LocalY + Radius >= SpanZ;
            South = LocalY - Radius <= 0f;
            return East || West || North || South;
        }

        void Stamp(float LocalX, float LocalY, float Radius, Action<int, float> Apply)
        {
            if (Heights == null || Radius <= 0.01f)
            {
                return;
            }

            int MinX;
            int MaxX;
            int MinZ;
            int MaxZ;
            Window(LocalX, LocalY, Radius, out MinX, out MaxX, out MinZ, out MaxZ);
            for (int Z = MinZ; Z <= MaxZ; Z++)
            {
                for (int X = MinX; X <= MaxX; X++)
                {
                    float DX = X * Spacing - LocalX;
                    float DY = Z * Spacing - LocalY;
                    float Distance = (float)Math.Sqrt(DX * DX + DY * DY);
                    if (Distance > Radius)
                    {
                        continue;
                    }

                    Apply(Index(X, Z), 1f - Distance / Radius);
                }
            }
        }

        public void Weld(HeightField Beside, int Side)
        {
            if (Beside == null || DrawVertices == null || Beside.DrawVertices == null)
            {
                return;
            }

            if (SamplesX != Beside.SamplesX || SamplesZ != Beside.SamplesZ || SamplesX < 3 || SamplesZ < 3)
            {
                return;
            }

            if (Side == 0)
            {
                int X = SamplesX - 1;
                for (int Z = 0; Z < SamplesZ; Z++)
                {
                    float SlopeX = (Beside.At(1, Z) - At(X - 1, Z)) / (Spacing * 2f);
                    WriteSlopeX(X, Z, SlopeX);
                    Beside.WriteSlopeX(0, Z, SlopeX);
                }
            }
            else if (Side == 1)
            {
                for (int Z = 0; Z < SamplesZ; Z++)
                {
                    float SlopeX = (At(1, Z) - Beside.At(Beside.SamplesX - 2, Z)) / (Spacing * 2f);
                    WriteSlopeX(0, Z, SlopeX);
                    Beside.WriteSlopeX(Beside.SamplesX - 1, Z, SlopeX);
                }
            }
            else if (Side == 2)
            {
                int Z = SamplesZ - 1;
                for (int X = 0; X < SamplesX; X++)
                {
                    float SlopeZ = (Beside.At(X, 1) - At(X, Z - 1)) / (Spacing * 2f);
                    WriteSlopeZ(X, Z, SlopeZ);
                    Beside.WriteSlopeZ(X, 0, SlopeZ);
                }
            }
            else if (Side == 3)
            {
                for (int X = 0; X < SamplesX; X++)
                {
                    float SlopeZ = (At(X, 1) - Beside.At(X, Beside.SamplesZ - 2)) / (Spacing * 2f);
                    WriteSlopeZ(X, 0, SlopeZ);
                    Beside.WriteSlopeZ(X, Beside.SamplesZ - 1, SlopeZ);
                }
            }
        }

        // Welding one axis must preserve the other: at a four-chunk corner,
        // the perpendicular slope may already include its neighboring sample.
        void WriteSlopeX(int X, int Z, float SlopeX)
        {
            Vector3 Normal = DrawVertices[Index(X, Z)].Normal;
            if (Math.Abs(Normal.X / Normal.Y + SlopeX) <= 0.000001f)
            {
                return;
            }
            WriteNormal(X, Z, Vector3.Normalize(new Vector3(-SlopeX, 1f, Normal.Z / Normal.Y)));
        }

        void WriteSlopeZ(int X, int Z, float SlopeZ)
        {
            Vector3 Normal = DrawVertices[Index(X, Z)].Normal;
            if (Math.Abs(Normal.Z / Normal.Y + SlopeZ) <= 0.000001f)
            {
                return;
            }
            WriteNormal(X, Z, Vector3.Normalize(new Vector3(Normal.X / Normal.Y, 1f, -SlopeZ)));
        }

        void WriteNormal(int X, int Z, Vector3 Normal)
        {
            int AtIndex = Index(X, Z);
            HeightVertex Vertex = DrawVertices[AtIndex];
            if (Vertex.Normal == Normal)
            {
                return;
            }
            Vertex.Normal = Normal;
            DrawVertices[AtIndex] = Vertex;
            Revision++;
        }

        internal void Window(float LocalX, float LocalY, float Radius, out int MinX, out int MaxX, out int MinZ, out int MaxZ)
        {
            MinX = Math.Max(0, (int)Math.Floor((LocalX - Radius) / Spacing));
            MaxX = Math.Min(SamplesX - 1, (int)Math.Ceiling((LocalX + Radius) / Spacing));
            MinZ = Math.Max(0, (int)Math.Floor((LocalY - Radius) / Spacing));
            MaxZ = Math.Min(SamplesZ - 1, (int)Math.Ceiling((LocalY + Radius) / Spacing));
        }
    }

    public struct HeightVertex : IVertexType
    {
        public Vector3 Position;
        public Vector3 Normal;
        public Vector4 Blend;
        public float Wet;
        public float Shade;
        public float Open;
        // How much of the sky the rock over a dug place hides: 0 on open ground, near 1 deep in a tunnel. TerrainExcavation sets it.
        public float UnderRock;

        public static readonly VertexDeclaration Declaration;

        VertexDeclaration IVertexType.VertexDeclaration
        {
            get
            {
                return Declaration;
            }
        }

        static HeightVertex()
        {
            Declaration = new VertexDeclaration(new VertexElement(0, VertexElementFormat.Vector3, VertexElementUsage.Position, 0), new VertexElement(12, VertexElementFormat.Vector3, VertexElementUsage.Normal, 0), new VertexElement(24, VertexElementFormat.Vector4,
                VertexElementUsage.TextureCoordinate, 0), new VertexElement(40, VertexElementFormat.Single, VertexElementUsage.TextureCoordinate, 1), new VertexElement(44, VertexElementFormat.Single, VertexElementUsage.TextureCoordinate, 2), new VertexElement(48, VertexElementFormat.Single,
                VertexElementUsage.TextureCoordinate, 3), new VertexElement(52, VertexElementFormat.Single, VertexElementUsage.TextureCoordinate, 4));
        }


        public HeightVertex(Vector3 Position, Vector3 Normal, Vector4 Blend)
        {
            this.Position = Position;
            this.Normal = Normal;
            this.Blend = Blend;
            Wet = 0f;
            Shade = 1f;
            Open = 1f;
            UnderRock = 0f;
        }
    }
}
