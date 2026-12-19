using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Graphics.PackedVector;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Bakes a dungeon floor's candle light on the GPU, a few candles per frame so the floor never stalls.
    // Each candle gets six cube faces drawn from the floor's own models; LightVolumeFill adds that batch's light to the volume.
    // A quality bake instead hands the whole floor and every candle to LightVolumeTracer, for soft shadows and bounced light.
    // A Max bake then hands the cells' models and the candles to LightmapBaker for lightmaps of the models.
    public sealed class DungeonLightBaker : IDisposable
    {
        const int CandlesPerFrame = 4;
        const int LampColumns = 6;
        const float LampNear = 1f;

        static readonly Vector3 CandleColor;
        static readonly Vector3[] ArrayFaceAxis;
        static readonly Vector3[] ArrayFaceUp;

        readonly GraphicsDevice Device;
        readonly RenderTarget2D LampMaps;
        readonly LightVolumeFill Fill;
        readonly LightVolumeTracer Tracer;
        readonly LightmapBaker LightmapBaker;
        readonly Matrix LampProjection;
        readonly Matrix[] ArrayView;
        readonly Vector4[] ArrayLamp;
        // Every candle burns with CandleColor.
        readonly Vector3[] ArrayLampColor;
        readonly List<DungeonSconce> ListSconce;

        internal DungeonFloor BakingFloor;
        bool Quality;
        int Level;
        int LightmapPaths;
        bool VolumeTraced;
        Vector4[] ArrayCandle;
        Vector3[] ArrayCandleColor;
        Vector3 Origin;
        int SizeX;
        int SizeY;
        int SizeZ;
        int NextSconce;
        bool FirstBatch;
        Vector4[] ArrayResultLight;
        Vector4[] ArrayResultAim;

        static DungeonLightBaker()
        {
            CandleColor = new Vector3(1.15f, 0.58f, 0.22f);
            ArrayFaceAxis = new Vector3[] { Vector3.UnitX, -Vector3.UnitX, Vector3.UnitY, -Vector3.UnitY, Vector3.UnitZ, -Vector3.UnitZ };
            ArrayFaceUp = new Vector3[] { Vector3.UnitY, Vector3.UnitY, Vector3.UnitZ, Vector3.UnitZ, Vector3.UnitY, Vector3.UnitY };
        }

        public DungeonLightBaker(GraphicsDevice Device)
        {
            this.Device = Device;
            int TileSize = LightVolumeFill.TileSize;
            int LampRows = (CandlesPerFrame * 6 + LampColumns - 1) / LampColumns;
            LampMaps = new RenderTarget2D(Device, LampColumns * TileSize, LampRows * TileSize, false, SurfaceFormat.Single, DepthFormat.Depth24, 0, RenderTargetUsage.PreserveContents);
            Fill = new LightVolumeFill(Device, CandlesPerFrame * 6, CandlesPerFrame);
            Tracer = new LightVolumeTracer(Device, LifeSimRenderResources.Get(Device).Content);
            LightmapBaker = new LightmapBaker(Device);
            LampProjection = Matrix.CreatePerspectiveFieldOfView(MathHelper.PiOver2, 1f, LampNear, DungeonSconces.Reach);
            ArrayView = new Matrix[CandlesPerFrame * 6];
            ArrayLamp = new Vector4[CandlesPerFrame];
            ArrayLampColor = new Vector3[CandlesPerFrame];
            for (int C = 0; C < CandlesPerFrame; C++)
            {
                ArrayLampColor[C] = CandleColor;
            }

            ListSconce = new List<DungeonSconce>();
            ArrayResultLight = new Vector4[0];
            ArrayResultAim = new Vector4[0];
            ArrayCandle = new Vector4[0];
            ArrayCandleColor = new Vector3[0];
        }

        internal string Status()
        {
            if (Quality)
            {
                return TraceStatus();
            }
            return "Baking candles " + NextSconce + "/" + ListSconce.Count;
        }

        public bool IsBaking(DungeonFloor Floor)
        {
            return BakingFloor == Floor;
        }

        internal string TraceStatus()
        {
            if (VolumeTraced)
            {
                return "Lightmaps " + LightmapBaker.Progress().ToString("P0");
            }
            return Tracer.Status();
        }

        public bool IsQuality()
        {
            return Quality;
        }

        // Settings is null for the fast bake.
        public void Start(DungeonFloor Floor, LightTraceSettings Settings)
        {
            BakingFloor = Floor;
            Quality = Settings != null;
            Level = 0;
            LightmapPaths = 0;
            VolumeTraced = false;
            if (Quality)
            {
                Level = Settings.Level;
                LightmapPaths = Settings.LightmapPaths;
            }

            NextSconce = 0;
            FirstBatch = true;
            ListSconce.Clear();
            float Bottom = float.MaxValue;
            float Top = float.MinValue;
            foreach (DungeonCell ActiveCell in Floor.Cells)
            {
                if (ActiveCell == null || !ActiveCell.Walkable())
                {
                    continue;
                }

                float Ground = ActiveCell.Height * DungeonView.Rise;
                Bottom = Math.Min(Bottom, Ground - DungeonLightBake.Step);
                Top = Math.Max(Top, Ground + DungeonView.WallHeight + DungeonLightBake.Step);
                DungeonSconces.AddCellSconces(Floor, ActiveCell, ListSconce);
            }

            Origin = new Vector3(0f, Bottom, 0f);
            SizeX = Convert.ToInt32(MathF.Ceiling(Floor.Width * DungeonView.Cell / DungeonLightBake.Step));
            SizeZ = Convert.ToInt32(MathF.Ceiling(Floor.Height * DungeonView.Cell / DungeonLightBake.Step));
            SizeY = Convert.ToInt32(MathF.Ceiling((Top - Bottom) / DungeonLightBake.Step));
            if (Quality)
            {
                ArrayCandle = new Vector4[ListSconce.Count];
                ArrayCandleColor = new Vector3[ListSconce.Count];
                for (int C = 0; C < ArrayCandle.Length; C++)
                {
                    ArrayCandle[C] = new Vector4(ListSconce[C].Flame, DungeonSconces.Reach);
                    ArrayCandleColor[C] = CandleColor;
                }

                // Dungeon walls are whole cells, so the dungeon gets by with half the cells a structure uses.
                Tracer.Start(new DungeonTraceScene(Floor), Origin, DungeonLightBake.Step, SizeX, SizeY, SizeZ, DungeonLightBake.Step * 2f / Settings.CellsPerVoxel, ArrayCandle, ArrayCandleColor,
                    ArrayCandle.Length, 0f, 0f, Settings);
            }
        }

        // Bakes the next candles. Returns the floor's light once every candle is in, null before that.
        public DungeonLightBake Advance(CharacterShadow Shadows)
        {
            if (Quality)
            {
                if (!VolumeTraced)
                {
                    if (!Tracer.Advance())
                    {
                        return null;
                    }

                    ReadTracedVolume();
                    VolumeTraced = true;
                    if (LightmapPaths > 0)
                    {
                        StartLightmaps();
                        return null;
                    }

                    BakingFloor = null;
                    return CopyResult(null);
                }

                BakedLightmap Lightmap = LightmapBaker.Advance();
                if (Lightmap == null)
                {
                    return null;
                }

                BakingFloor = null;
                return CopyResult(Lightmap);
            }

            int CandleCount = Math.Min(CandlesPerFrame, ListSconce.Count - NextSconce);
            for (int C = 0; C < CandleCount; C++)
            {
                Vector3 Flame = ListSconce[NextSconce + C].Flame;
                ArrayLamp[C] = new Vector4(Flame, DungeonSconces.Reach);
                for (int F = 0; F < 6; F++)
                {
                    ArrayView[C * 6 + F] = Matrix.CreateLookAt(Flame, Flame + ArrayFaceAxis[F], ArrayFaceUp[F]) * LampProjection;
                }
            }

            RenderTargetBinding[] ArrayPrevious = Device.GetRenderTargets();
            Viewport PreviousViewport = Device.Viewport;
            Device.SetRenderTarget(LampMaps);
            Device.Clear(ClearOptions.Target | ClearOptions.DepthBuffer, Color.White, 1f, 0);
            Shadows.DrawSceneDepth(Device, Depth =>
            {
                DrawFaces(Depth, CandleCount);
            });
            Device.SetRenderTargets(ArrayPrevious);
            Device.Viewport = PreviousViewport;
            Fill.Fill(Origin, DungeonLightBake.Step, SizeX, SizeY, SizeZ, null, 0, 1, 0f, LampMaps, CandleCount, LampColumns, DungeonLightBake.Step, ArrayView, ArrayLamp, ArrayLampColor, LampProjection, !FirstBatch);
            FirstBatch = false;
            NextSconce += CandleCount;
            if (NextSconce < ListSconce.Count)
            {
                return null;
            }

            EnsureResult();
            Fill.Read(SizeX * SizeY * SizeZ, ArrayResultLight, ArrayResultAim);
            BakingFloor = null;
            return CopyResult(null);
        }

        void DrawFaces(Effect Depth, int CandleCount)
        {
            int TileSize = LightVolumeFill.TileSize;
            Device.BlendState = BlendState.Opaque;
            Device.DepthStencilState = DepthStencilState.Default;
            Device.RasterizerState = RasterizerState.CullNone;
            for (int T = 0; T < CandleCount * 6; T++)
            {
                Device.Viewport = new Viewport((T % LampColumns) * TileSize, (T / LampColumns) * TileSize, TileSize, TileSize);
                Vector4 Lamp = ArrayLamp[T / 6];
                PlacedBoxDraw.DungeonCellsDepth(Device, BakingFloor, Depth, ArrayView[T], new Vector3(Lamp.X, Lamp.Y, Lamp.Z), Lamp.W);
            }
        }

        void ReadTracedVolume()
        {
            int VoxelCount = SizeX * SizeY * SizeZ;
            EnsureResult();
            // Underground, the sun never bounces in; its part of the result is all zero.
            Vector4[] ArraySun = new Vector4[VoxelCount];
            Tracer.Read(ArrayResultLight, ArrayResultAim, ArraySun);
        }

        void EnsureResult()
        {
            int VoxelCount = SizeX * SizeY * SizeZ;
            if (ArrayResultLight.Length < VoxelCount)
            {
                ArrayResultLight = new Vector4[VoxelCount];
                ArrayResultAim = new Vector4[VoxelCount];
            }
        }

        // The candles light the lightmaps as they light the volume, with the floor's pieces as the only geometry.
        void StartLightmaps()
        {
            List<string> ListModelPath = new List<string>();
            List<Matrix> ListWorld = new List<Matrix>();
            List<bool> ListFixture = new List<bool>();
            PlacedBoxDraw.CopyDungeonLightmapPieces(BakingFloor, ListModelPath, ListWorld, ListFixture);
            LightmapBaker.Start(ListModelPath, ListWorld, ListFixture, new List<Vector3>(), new List<Vector3>(), new LightmapSurroundings(), ArrayCandle, ArrayCandleColor, ArrayCandle.Length, true,
                LightmapPaths);
        }

        DungeonLightBake CopyResult(BakedLightmap Lightmap)
        {
            int VoxelCount = SizeX * SizeY * SizeZ;
            DungeonLightBake Bake = new DungeonLightBake(Origin, SizeX, SizeY, SizeZ, Level, Lightmap);
            for (int V = 0; V < VoxelCount; V++)
            {
                Bake.ArrayLight[V] = new HalfVector4(ArrayResultLight[V]);
                Bake.ArrayAim[V] = new HalfVector4(ArrayResultAim[V]);
            }

            return Bake;
        }

        public void Dispose()
        {
            LampMaps.Dispose();
            Fill.Dispose();
            Tracer.Dispose();
            LightmapBaker.Dispose();
        }
    }

    // Every cell of the floor, for the quality bake's voxel slices.
    public class DungeonTraceScene : LightTraceScene
    {
        readonly DungeonFloor Floor;

        public DungeonTraceScene(DungeonFloor Floor)
        {
            this.Floor = Floor;
        }

        public override void DrawGeometry(GraphicsDevice Device, Effect Voxel, Matrix ViewProjection, bool FloorsOnly)
        {
            PlacedBoxDraw.DungeonFloorDepth(Device, Floor, Voxel, ViewProjection, FloorsOnly);
        }
    }
}
