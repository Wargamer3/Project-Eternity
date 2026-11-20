using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class Ocean
    {
        public const float Level = 8f;
        public static float HazeSpan = 1800f;
        const int Cells = 128;
        const float Step = 8f;
        const int FarCells = 160;
        const float FarStep = 40f;

        static Effect Effect;
        static VertexBuffer Vertices;
        static IndexBuffer Indices;
        static VertexBuffer FarVertices;
        static IndexBuffer FarIndices;
        static VertexBuffer HorizonVertices;
        static IndexBuffer HorizonIndices;
        static int HorizonTriangles;
        static float HorizonHalf;
        static bool Failed;
        static readonly int[] Live;
        static readonly int[] FarLive;
        static readonly int[] NearSeen;
        static readonly int[] FarSeen;
        static int SeenToken;

        static Ocean()
        {
            Live = new int[Cells * Cells * 6];
            FarLive = new int[FarCells * FarCells * 6];
            NearSeen = new int[Cells * Cells];
            FarSeen = new int[FarCells * FarCells];
        }


        public static bool Covers(float TerrainHeight)
        {
            return TerrainHeight < Level - 0.2f;
        }

        public static bool Covers(HeightField Ground, float LocalX, float LocalY)
        {
            if (Ground == null)
            {
                return false;
            }

            float Height;
            float SlopeX;
            float SlopeY;
            return Ground.Sample(LocalX, LocalY, out Height, out SlopeX, out SlopeY) && Covers(Height);
        }

        public static float HeightAt(float WorldX, float WorldZ)
        {
            return OceanField.HeightAt(WorldX, WorldZ);
        }

        public static WaterShift Drift(Vector3 Feet, Vector3 Shift, HeightField Ground, float Dt, float BodyHeight = WaterPlace.SwimBody, float Density = WaterPlace.CharacterDensity)
        {
            WaterShift Moved = new WaterShift();
            Moved.Position = Feet;
            if (Ground == null || Dt <= 0f || BodyHeight <= 0.01f || Density < 0f)
            {
                return Moved;
            }
        
            float Surface = HeightAt(Feet.X + Shift.X, Feet.Y + Shift.Z);
            float Terrain;
            float SlopeX;
            float SlopeY;
            if (!Ground.Sample(Feet.X, Feet.Y, out Terrain, out SlopeX, out SlopeY) || Terrain >= Surface || Feet.Z >= Surface || Feet.Z + BodyHeight <= Terrain)
            {
                return Moved;
            }
        
            float Draft = Density * BodyHeight;
            float Target;
            if (Density >= 1f)
            {
                Target = Terrain;
            }
            else
            {
                Target = Surface - Draft;
            }
            if (Target < Terrain)
            {
                Target = Terrain;
            }
        
        
            Vector2 Flow = Climate.Now.Wind * 0.12f;
            float Submerged = MathHelper.Clamp((Surface - Feet.Z) / BodyHeight, 0f, 1f);
            if (Density < 1f)
            {
                Moved.Position.X += Flow.X * Submerged * Dt;
                Moved.Position.Y += Flow.Y * Submerged * Dt;
            }
        
            float Settle = 1f - (float)Math.Exp(-6f * Dt);
            Moved.Position.Z = Math.Max(Terrain, MathHelper.Lerp(Feet.Z, Target, Settle));
            Moved.InWater = true;
            Moved.Surface = Surface;
            Moved.Submerged = MathHelper.Clamp((Surface - Moved.Position.Z) / BodyHeight, 0f, 1f);
            return Moved;
        }

        // The wave textures are render targets. Filling them while the scene target is bound
        // discards the land and sky already drawn into it, then the water draws on top.
        public static void Prepare(GraphicsDevice Device)
        {
            if (Device == null)
            {
                return;
            }

            OceanField.Advance(Climate.Now.Wind, WaterDraw.Time);
            OceanField.Upload(Device);
        }

        public static void Draw(GraphicsDevice Device, Matrix View, Matrix Projection, IList<MapInfo> Terrain)
        {
            if (Device == null)
            {
                return;
            }

            Ensure(Device);
            if (Failed || Effect == null || Indices == null)
            {
                return;
            }

            Vector3 Eye = Matrix.Invert(View).Translation;
            float OriginX = (float)Math.Floor(Eye.X / Step) * Step;
            float OriginZ = (float)Math.Floor(Eye.Z / Step) * Step;
            int Drawn = Select(Terrain, OriginX, OriginZ, Cells, Step, Live, 0f);
            int FarDrawn = Select(Terrain, OriginX, OriginZ, FarCells, FarStep, FarLive, Cells * Step * 0.5f);
            if (Drawn < 3 && FarDrawn < 3)
            {
                return;
            }

            if (OceanField.Far == null)
            {
                return;
            }

            Effect.Parameters["WorldViewProj"].SetValue(View * Projection);
            Effect.Parameters["Origin"].SetValue(new Vector3(OriginX, Level, OriginZ));
            Effect.Parameters["Eye"].SetValue(Eye);
            Effect.Parameters["Sizes"].SetValue(OceanField.Sizes);
            WaterDraw.Warm(Device, null);
            BindPhase();
            Effect.Parameters["Disp0"].SetValue(OceanField.Far);
            Effect.Parameters["Disp1"].SetValue(OceanField.Mid);
            Effect.Parameters["Disp2"].SetValue(OceanField.Near);
            Effect.Parameters["SunDir"].SetValue(SkyDraw.SunDirection);
            Effect.Parameters["SunColor"].SetValue(SkyDraw.KeyColor);
            Effect.Parameters["FogColor"].SetValue(SkyDraw.FogColor);
            EffectParameter FogNear = Effect.Parameters["FogStart"];
            if (FogNear != null)
            {
                FogNear.SetValue(SkyDraw.FogStart);
            }

            EffectParameter FogFar = Effect.Parameters["FogSpan"];
            if (FogFar != null)
            {
                FogFar.SetValue(SkyDraw.FogSpan);
            }

            Device.BlendState = BlendState.Opaque;
            Device.DepthStencilState = DepthStencilState.Default;
            Device.RasterizerState = RasterizerState.CullNone;
            if (FarDrawn >= 3 && FarVertices != null)
            {
                FarIndices.SetData(FarLive, 0, FarDrawn);
                Effect.Parameters["MeshStep"].SetValue(FarStep);
                Effect.Parameters["DepthBias"].SetValue(0.00002f);
                Device.SetVertexBuffer(FarVertices);
                Device.Indices = FarIndices;
                foreach (EffectPass Pass in Effect.CurrentTechnique.Passes)
                {
                    Pass.Apply();
                    Device.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, 0, FarDrawn / 3);
                }
            }

            if (Drawn >= 3)
            {
                Indices.SetData(Live, 0, Drawn);
                Effect.Parameters["MeshStep"].SetValue(Step);
                Effect.Parameters["DepthBias"].SetValue(0f);
                Device.SetVertexBuffer(Vertices);
                Device.Indices = Indices;
                foreach (EffectPass Pass in Effect.CurrentTechnique.Passes)
                {
                    Pass.Apply();
                    Device.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, 0, Drawn / 3);
                }
            }
        }

        public static void DrawHorizon(GraphicsDevice Device, Matrix View, Matrix Projection, float Half)
        {
            if (Device == null || Half < 1000f)
            {
                return;
            }

            Ensure(Device);
            if (Failed || Effect == null || OceanField.Far == null)
            {
                return;
            }

            EnsureHorizon(Device, Half);
            if (HorizonVertices == null || HorizonTriangles < 1)
            {
                return;
            }

            Vector3 Eye = Matrix.Invert(View).Translation;
            Effect.Parameters["WorldViewProj"].SetValue(View * Projection);
            Effect.Parameters["Origin"].SetValue(new Vector3(Eye.X, Level, Eye.Z));
            Effect.Parameters["Eye"].SetValue(Eye);
            Effect.Parameters["Sizes"].SetValue(OceanField.Sizes);
            WaterDraw.Warm(Device, null);
            BindPhase();
            Effect.Parameters["MeshStep"].SetValue(Half * 2f / 64f);
            Effect.Parameters["Disp0"].SetValue(OceanField.Far);
            Effect.Parameters["Disp1"].SetValue(OceanField.Mid);
            Effect.Parameters["Disp2"].SetValue(OceanField.Near);
            Effect.Parameters["SunDir"].SetValue(SkyDraw.SunDirection);
            Effect.Parameters["SunColor"].SetValue(SkyDraw.KeyColor);
            Effect.Parameters["FogColor"].SetValue(SkyDraw.FogColor);
            Effect.Parameters["DepthBias"].SetValue(0.00002f);
            EffectParameter FogNear = Effect.Parameters["FogStart"];
            if (FogNear != null)
            {
                FogNear.SetValue(SkyDraw.FogStart);
            }

            EffectParameter FogFar = Effect.Parameters["FogSpan"];
            if (FogFar != null)
            {
                FogFar.SetValue(SkyDraw.FogSpan);
            }

            Device.BlendState = BlendState.Opaque;
            Device.DepthStencilState = DepthStencilState.Default;
            Device.RasterizerState = RasterizerState.CullNone;
            Device.SetVertexBuffer(HorizonVertices);
            Device.Indices = HorizonIndices;
            foreach (EffectPass Pass in Effect.CurrentTechnique.Passes)
            {
                Pass.Apply();
                Device.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, 0, HorizonTriangles);
            }
        }

        static void BindPhase()
        {
            SetPhase("Phase0", OceanField.Sizes.X);
            SetPhase("Phase1", OceanField.Sizes.Y);
            SetPhase("Phase2", OceanField.Sizes.Z);
            WaterDraw.ApplyMaterials(Effect);
            if (Effect.Parameters["WaterNormalPhase"] != null)
            {
                Effect.Parameters["WaterNormalPhase"].SetValue(new Vector2((float)(WorldAnchor.X % 50), (float)(WorldAnchor.Z % 50)));
            }
            if (Effect.Parameters["SurfaceTime"] != null)
            {
                Effect.Parameters["SurfaceTime"].SetValue(WaterDraw.Time);
            }
            WaterReflection.Apply(Effect);
            Effect.Parameters["Zenith"].SetValue(SkyDraw.ZenithColor);
            Effect.Parameters["HorizonStep"].SetValue(Math.Max(FarStep, HorizonHalf / 32f));
        }

        static void SetPhase(string Name, float Size)
        {
            Effect.Parameters[Name].SetValue(new Vector2((float)(WorldAnchor.X % Size), (float)(WorldAnchor.Z % Size)));
        }

        static void EnsureHorizon(GraphicsDevice Device, float Half)
        {
            if (HorizonVertices != null && Math.Abs(HorizonHalf - Half) < Half * 0.05f)
            {
                return;
            }

            if (HorizonVertices != null)
            {
                HorizonVertices.Dispose();
                HorizonIndices.Dispose();
            }

            const int Grid = 64;
            BuildGrid(Device, Grid, Half * 2f / Grid, out HorizonVertices, out HorizonIndices);
            int Row = Grid + 1;
            int[] ArrayTris = new int[Grid * Grid * 6];
            int At = 0;
            for (int Z = 0; Z < Grid; Z++)
            {
                for (int X = 0; X < Grid; X++)
                {
                    int A = Z * Row + X;
                    ArrayTris[At++] = A;
                    ArrayTris[At++] = A + Row;
                    ArrayTris[At++] = A + 1;
                    ArrayTris[At++] = A + 1;
                    ArrayTris[At++] = A + Row;
                    ArrayTris[At++] = A + Row + 1;
                }
            }

            HorizonIndices.SetData(ArrayTris);
            HorizonTriangles = Grid * Grid * 2;
            HorizonHalf = Half;
        }

        static int Select(IList<MapInfo> Terrain, float OriginX, float OriginZ, int Grid, float Cell, int[] Into, float Hole)
        {
            if (Terrain == null || Terrain.Count == 0)
            {
                return 0;
            }

            int[] ArraySeen;
            if (Grid == Cells)
            {
                ArraySeen = NearSeen;
            }
            else
            {
                ArraySeen = FarSeen;
            }
            SeenToken++;
            if (SeenToken == int.MaxValue)
            {
                Array.Clear(NearSeen, 0, NearSeen.Length);
                Array.Clear(FarSeen, 0, FarSeen.Length);
                SeenToken = 1;
            }

            float Half = Grid * Cell * 0.5f;
            float MinX = OriginX - Half;
            float MinZ = OriginZ - Half;
            int Row = Grid + 1;
            int At = 0;
            float Shore = Level + Math.Max(0.4f, OceanField.WaveReach);
            for (int T = 0; T < Terrain.Count; T++)
            {
                MapInfo Info = Terrain[T];
                if (Info == null || Info.Heights == null || !Dips(Info.Heights, Shore))
                {
                    continue;
                }

                Vector3 Shift = ChunkOrigin.Near(Info);
                float SpanX = (Info.Heights.SamplesX - 1) * Info.Heights.Spacing;
                float SpanZ = (Info.Heights.SamplesZ - 1) * Info.Heights.Spacing;
                int XStart = (int)Math.Floor((Shift.X - MinX) / Cell);
                int ZStart = (int)Math.Floor((Shift.Z - MinZ) / Cell);
                int XEnd = (int)Math.Ceiling((Shift.X + SpanX - MinX) / Cell);
                int ZEnd = (int)Math.Ceiling((Shift.Z + SpanZ - MinZ) / Cell);
                if (XStart < 0)
                {
                    XStart = 0;
                }

                if (ZStart < 0)
                {
                    ZStart = 0;
                }

                if (XEnd > Grid)
                {
                    XEnd = Grid;
                }

                if (ZEnd > Grid)
                {
                    ZEnd = Grid;
                }

                for (int Z = ZStart; Z < ZEnd; Z++)
                {
                    float Z0 = MinZ + Z * Cell;
                    float Z1 = Z0 + Cell;
                    int RowSeen = Z * Grid;
                    for (int X = XStart; X < XEnd; X++)
                    {
                        int Mark = RowSeen + X;
                        if (ArraySeen[Mark] == SeenToken)
                        {
                            continue;
                        }

                        float X0 = MinX + X * Cell;
                        float X1 = X0 + Cell;
                        if (Hole > 0f && X0 >= OriginX - Hole && X1 <= OriginX + Hole && Z0 >= OriginZ - Hole && Z1 <= OriginZ + Hole)
                        {
                            ArraySeen[Mark] = SeenToken;
                            continue;
                        }

                        if (!Wet(Info.Heights, Shift, X0, Z0, Shore) && !Wet(Info.Heights, Shift, X1, Z0, Shore) && !Wet(Info.Heights, Shift, X0, Z1, Shore)
                            && !Wet(Info.Heights, Shift, X1, Z1, Shore))
                        {
                            continue;
                        }

                        ArraySeen[Mark] = SeenToken;
                        int A = Z * Row + X;
                        Into[At++] = A;
                        Into[At++] = A + Row;
                        Into[At++] = A + 1;
                        Into[At++] = A + 1;
                        Into[At++] = A + Row;
                        Into[At++] = A + Row + 1;
                    }
                }
            }

            return At;
        }

        static bool Dips(HeightField Field, float Shore)
        {
            return Field.Heights != null && Field.MinimumHeight < Shore;
        }

        static bool Wet(HeightField Field, Vector3 Shift, float WorldX, float WorldZ, float Shore)
        {
            float Height;
            float SlopeX;
            float SlopeY;
            return Field.Sample(WorldX - Shift.X, WorldZ - Shift.Z, out Height, out SlopeX, out SlopeY) && Height < Shore;
        }

        public static void Warm(GraphicsDevice Device)
        {
            Ensure(Device);
        }

        static void Ensure(GraphicsDevice Device)
        {
            if (Effect != null || Failed)
            {
                return;
            }

            try
            {
                string PathName = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Content", "Life Sim", "Shaders", "Ocean.mgfx");
                if (!File.Exists(PathName))
                {
                    Failed = true;
                    return;
                }

                Effect = new Effect(Device, File.ReadAllBytes(PathName));
                BuildGrid(Device, Cells, Step, out Vertices, out Indices);
                BuildGrid(Device, FarCells, FarStep, out FarVertices, out FarIndices);
            }
            catch (Exception)
            {
                Failed = true;
            }
        }

        static void BuildGrid(GraphicsDevice Device, int Grid, float Cell, out VertexBuffer Buffer, out IndexBuffer Index)
        {
            int Count = (Grid + 1) * (Grid + 1);
            VertexPosition[] ArrayPoints = new VertexPosition[Count];
            float Half = Grid * Cell * 0.5f;
            int Write = 0;
            for (int Z = 0; Z <= Grid; Z++)
            {
                for (int X = 0; X <= Grid; X++)
                {
                    ArrayPoints[Write++] = new VertexPosition(new Vector3(X * Cell - Half, 0f, Z * Cell - Half));
                }
            }

            Buffer = new VertexBuffer(Device, VertexPosition.VertexDeclaration, ArrayPoints.Length, BufferUsage.WriteOnly);
            Buffer.SetData(ArrayPoints);
            Index = new IndexBuffer(Device, IndexElementSize.ThirtyTwoBits, Grid * Grid * 6, BufferUsage.WriteOnly);
        }
    }
}
