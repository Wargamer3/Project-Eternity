using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class Ocean
    {
        public const float Level = 8f;
        internal const float MaximumWaveDepthFraction = 0.25f;
        public static float HazeSpan = 1800f;
        const float FarStep = 40f;

        static Effect Effect;
        static VertexBuffer HorizonVertices;
        static IndexBuffer HorizonIndices;
        static int HorizonTriangles;
        static float HorizonHalf;
        static bool Failed;
        // Ocean.fx has room for this many regions with a sea of their own.
        public const int MostSeaRegions = 8;
        // Half the size of a region that covers the whole world.
        const float WorldReach = 1e8f;
        static readonly Vector4[] ArrayRegionOutline = new Vector4[MostSeaRegions];
        static readonly Vector4[] ArrayRegionEdge = new Vector4[MostSeaRegions];
        static readonly Vector4[] ArrayRegionShallow = new Vector4[MostSeaRegions];
        static readonly Vector4[] ArrayRegionMiddle = new Vector4[MostSeaRegions];
        static readonly Vector4[] ArrayRegionDeep = new Vector4[MostSeaRegions];

        // The world's sea colors, which the Environment tab's sea panel edits.
        static void BindColors(SeaColors Sea)
        {
            Effect.Parameters["SeaShallow"].SetValue(Sea.Shallow);
            Effect.Parameters["SeaMiddle"].SetValue(Sea.Middle);
            Effect.Parameters["SeaDeep"].SetValue(Sea.Deep);
            Effect.Parameters["SeaClarity"].SetValue(Sea.Clarity);
            BindRegions(WorldStream.Slot.Meadows.ListZone);
        }

        // The regions of the world with a sea of their own.
        static void BindRegions(List<MeadowZone> ListZone)
        {
            int RegionCount = 0;
            Vector2 Anchor = new Vector2(Convert.ToSingle(WorldAnchor.X), Convert.ToSingle(WorldAnchor.Z));
            for (int Z = 0; Z < ListZone.Count && RegionCount < MostSeaRegions; Z++)
            {
                MeadowZone SeaZone = ListZone[Z];
                if (SeaZone.Sea == null)
                {
                    continue;
                }

                Vector2 Middle = Vector2.Zero;
                Vector2 HalfSize = new Vector2(WorldReach);
                Vector2 Low;
                Vector2 High;
                if (SeaZone.GetBounds(out Low, out High))
                {
                    Middle = (Low + High) * 0.5f - Anchor;
                    HalfSize = (High - Low) * 0.5f;
                }

                float Round = 0f;
                if (SeaZone.Shape.ZoneShapeType == ZoneShape.ZoneShapeTypes.Oval)
                {
                    Round = 1f;
                }

                ArrayRegionOutline[RegionCount] = new Vector4(Middle, HalfSize.X, HalfSize.Y);
                ArrayRegionEdge[RegionCount] = new Vector4(SeaZone.EdgeWidth, Round, 0f, 0f);
                ArrayRegionShallow[RegionCount] = new Vector4(SeaZone.Sea.Shallow, SeaZone.Sea.Clarity);
                ArrayRegionMiddle[RegionCount] = new Vector4(SeaZone.Sea.Middle, 0f);
                ArrayRegionDeep[RegionCount] = new Vector4(SeaZone.Sea.Deep, 0f);
                RegionCount++;
            }

            Effect.Parameters["SeaRegionCount"].SetValue(RegionCount);
            if (RegionCount > 0)
            {
                Effect.Parameters["SeaRegionOutline"].SetValue(ArrayRegionOutline);
                Effect.Parameters["SeaRegionEdge"].SetValue(ArrayRegionEdge);
                Effect.Parameters["SeaRegionShallow"].SetValue(ArrayRegionShallow);
                Effect.Parameters["SeaRegionMiddle"].SetValue(ArrayRegionMiddle);
                Effect.Parameters["SeaRegionDeep"].SetValue(ArrayRegionDeep);
            }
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

        // The height of the sea at a world point over ground lying at TerrainHeight, with its waves and those of passing hulls as the ocean
        // draws them. The waves of TrailOwner itself are left out.
        public static float GetSurface(float WorldX, float WorldZ, float TerrainHeight, object TrailOwner)
        {
            float Limit = (Level - TerrainHeight) * MaximumWaveDepthFraction;
            Vector2 RestPlace;
            float Wave = OceanField.GetWave(WorldX, WorldZ, Limit, out RestPlace);
            float WakeHeight = WaterTrails.GetHullWave(RestPlace, TrailOwner);
            if (WakeHeight == 0f)
            {
                return Level + Wave;
            }

            return Level + Wave + WakeHeight * GetWakeShare(WakeHeight, Wave, Limit);
        }

        // The share of a hull's wave that stands on a wave of the given height, as WakeShare in Ocean.fx: together they stay within the depth's limit.
        static float GetWakeShare(float WakeHeight, float Wave, float Limit)
        {
            float Risen = Wave / Limit;
            float Room = Limit * Math.Max(0f, 1f - MathF.Sqrt(Risen * Risen + 0.04f));
            return Room / MathF.Sqrt(Room * Room + WakeHeight * WakeHeight + 0.0001f);
        }

        public static WaterShift Drift(Vector3 Feet, Vector3 Shift, HeightField Ground, float Dt, object TrailOwner, float BodyHeight = WaterPlace.SwimBody, float Density = WaterPlace.CharacterDensity)
        {
            WaterShift Moved = new WaterShift();
            Moved.Position = Feet;
            if (Ground == null || Dt <= 0f || BodyHeight <= 0.01f || Density < 0f)
            {
                return Moved;
            }
        
            float Terrain;
            float SlopeX;
            float SlopeY;
            if (!Ground.Sample(Feet.X, Feet.Y, out Terrain, out SlopeX, out SlopeY) || Terrain >= Level || Feet.Z + BodyHeight <= Terrain)
            {
                return Moved;
            }
        
            float Depth = Level - Terrain;
            float Limit = Depth * MaximumWaveDepthFraction;
            if (Feet.Z >= Level + Limit)
            {
                return Moved;
            }
            float Surface = GetSurface(Feet.X + Shift.X, Feet.Y + Shift.Z, Terrain, TrailOwner);
            if (Feet.Z >= Surface)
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
                if (Surface - Terrain < Draft)
                {
                    Target = Feet.Z;
                }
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
            if (Failed || Effect == null || Terrain == null)
            {
                return;
            }

            Vector3 Eye = Matrix.Invert(View).Translation;
            if (OceanField.Far == null)
            {
                return;
            }

            Effect.Parameters["WorldViewProj"].SetValue(View * Projection);
            Effect.Parameters["CoastalMesh"].SetValue(1f);
            Effect.CurrentTechnique = Effect.Techniques["Coast"];
            BindColors(WorldStream.Slot.Sea);
            Effect.Parameters["MaximumWaveDepthFraction"].SetValue(MaximumWaveDepthFraction);
            Effect.Parameters["Eye"].SetValue(Eye);
            Effect.Parameters["Sizes"].SetValue(OceanField.Sizes);
            WaterDraw.Warm(Device, null);
            BindPhase();
            Effect.Parameters["Disp0"].SetValue(OceanField.Far);
            Effect.Parameters["Disp1"].SetValue(OceanField.Mid);
            Effect.Parameters["Disp2"].SetValue(OceanField.Near);
            Effect.Parameters["SunDir"].SetValue(SkyDraw.SunDirection);
            Effect.Parameters["SunColor"].SetValue(SkyDraw.KeyTint);
            Effect.Parameters["MoonDir"].SetValue(SkyDraw.MoonDirection);
            Effect.Parameters["MoonShine"].SetValue(SkyDraw.MoonShine);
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

            Device.BlendState = BlendState.NonPremultiplied;
            Device.DepthStencilState = DepthStencilState.Default;
            Device.RasterizerState = RasterizerState.CullNone;
            Effect.Parameters["DepthBias"].SetValue(0f);
            WakeMap.Apply(Effect, new Vector2((float)WorldAnchor.X, (float)WorldAnchor.Z));
            bool HasSceneDepth = false;
            BoundingFrustum Sight = new BoundingFrustum(View * Projection);
            OceanReach.Update(Device, Terrain);
            foreach (MapInfo CoastalChunk in Terrain)
            {
                HeightField Ground = CoastalChunk.Heights;
                if (Ground == null || Ground.MinimumHeight >= Level || Ground.DrawIndices == null || Ground.DrawIndices.Length == 0)
                {
                    continue;
                }

                // Past the detail reach the far ground draws this chunk's ground, and the horizon sea its water, from the same heights.
                if (HeightDraw.IsLeftToFarGround(CoastalChunk, Eye, LandscapeView.HasHorizon()))
                {
                    continue;
                }
                Vector3 Origin = ChunkOrigin.Near(CoastalChunk);
                Origin.Y = Level;
                float Crest = (Level - Ground.MinimumHeight) * MaximumWaveDepthFraction;
                float Margin = Ground.Spacing + Crest;
                Vector3 Minimum = Origin - new Vector3(Margin, Crest, Margin);
                Vector3 Maximum = Origin + new Vector3((Ground.SamplesX - 1) * Ground.Spacing + Margin, Crest, (Ground.SamplesZ - 1) * Ground.Spacing + Margin);
                if (!Sight.Intersects(new BoundingBox(Minimum, Maximum)))
                {
                    continue;
                }
                Effect.Parameters["Origin"].SetValue(Origin);
                Effect.Parameters["MeshStep"].SetValue(Ground.Spacing);
                IndexBuffer SeaIndices = OceanReach.GetSeaIndices(CoastalChunk);
                if (SeaIndices == null)
                {
                    continue;
                }

                // The copy is made only when some of the sea is in view.
                if (!HasSceneDepth)
                {
                    BindSceneDepth(Device, View * Projection);
                    HasSceneDepth = true;
                }

                HeightDraw.DrawOceanBed(Device, CoastalChunk, Effect, SeaIndices);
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

            Effect.Parameters["CoastalMesh"].SetValue(0f);
            // The horizon's own projection does not fit the scene's depth, and nothing swims past the loaded chunks, whose own sea covers this one.
            Effect.Parameters["SceneDepthOn"].SetValue(0f);
            WakeMap.Clear(Effect);
            Effect.CurrentTechnique = Effect.Techniques["Ocean"];
            BindColors(WorldStream.Slot.Sea);
            LandscapeView.GetFarGround().BindSeaBed(Effect);
            Effect.Parameters["MaximumWaveDepthFraction"].SetValue(MaximumWaveDepthFraction);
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
            Effect.Parameters["SunColor"].SetValue(SkyDraw.KeyTint);
            Effect.Parameters["MoonDir"].SetValue(SkyDraw.MoonDirection);
            Effect.Parameters["MoonShine"].SetValue(SkyDraw.MoonShine);
            Effect.Parameters["FogColor"].SetValue(SkyDraw.FogColor);
            Effect.Parameters["DepthBias"].SetValue(0.01f);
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

            // The bed shows through its shallow water, as through that of the loaded chunks: opaque, it changed color along their edge.
            Device.BlendState = BlendState.NonPremultiplied;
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

        // Gives the sea the depth of what is already drawn, for the froth around what stands in the water.
        static void BindSceneDepth(GraphicsDevice Device, Matrix ViewProjection)
        {
            Texture2D SceneDepth = SceneShade.CopySurfaceDepth(Device);
            Effect.Parameters["SceneDepthOn"].SetValue(Convert.ToSingle(SceneDepth != null));
            Effect.Parameters["SceneDepth"].SetValue(SceneDepth);
            Effect.Parameters["HorizonBehind"].SetValue(Convert.ToSingle(SceneDepth != null && LandscapeView.HasHorizon() && !UndergroundView.IsInDungeon));
            Effect.Parameters["ScreenSize"].SetValue(new Vector2(Device.Viewport.Width, Device.Viewport.Height));
            Effect.Parameters["InverseViewProjection"].SetValue(Matrix.Invert(ViewProjection));
        }

        static void BindPhase()
        {
            Effect.Parameters["WaveSpread"].SetValue(OceanField.GetWaveSpread());
            Effect.Parameters["CrestFoam"].SetValue(OceanField.GetCrestFoam());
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
            LifeSimRenderResources.Get(Effect.GraphicsDevice).Shadows.Apply(Effect);
            Effect.Parameters["Zenith"].SetValue(SkyDraw.ZenithColor);
            Effect.Parameters["SkyLight"].SetValue(SkyDraw.SkyAmbient + SkyDraw.FillColor);
            Effect.Parameters["SunLight"].SetValue(SkyDraw.KeyColor);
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
