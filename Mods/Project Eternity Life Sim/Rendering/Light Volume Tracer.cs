using System;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the traced bakes draw into their voxel slices: a structure's pieces, or a dungeon floor's cells.
    // FloorsOnly is set for the horizontal slices, which upright pieces only touch with their edges; the other slices catch them.
    public abstract class LightTraceScene
    {
        public abstract void DrawGeometry(GraphicsDevice Device, Effect Voxel, Matrix ViewProjection, bool FloorsOnly);
    }

    // The traced light bakes. The scene's models are drawn into slices along X, Y, and Z, which LightTrace.hlsl turns into a grid of
    // cells with their albedo. Rays traced through that grid then give soft lamp shadows, sky light, the light the sun bounces in at four
    // hours of the day, and the bounces LightTraceSettings asks for. A final gather fills the same light volume the fast bake fills,
    // plus the sun's bounce. The work is cut into small steps, one per frame, so the game keeps running and no single dispatch runs
    // long enough for the driver to reset the device. Steps shrink as the settings ask for more rays.
    public sealed class LightVolumeTracer : IDisposable
    {
        // The cbuffer of LightTrace.hlsl. Its counts are uint there, with the same bytes as these ints.
        [StructLayout(LayoutKind.Sequential)]
        struct TraceFrame
        {
            public Vector3 GridOrigin;
            public float CellSize;
            public int GridX;
            public int GridY;
            public int GridZ;
            public int Start;
            public Vector3 VolumeOrigin;
            public float VolumeStep;
            public int SizeX;
            public int SizeY;
            public int SizeZ;
            public int LampCount;
            public int ColumnsX;
            public int ColumnsY;
            public int ColumnsZ;
            public int Seed;
            public float LampRadius;
            public float GroundShare;
            public int Count;
            public float SkyShare;
            public int BulbSamples;
            public int SurfaceRays;
            public int GatherRays;
            // 1 when the volume also takes the light that comes straight from the lamps.
            public float StraightLight;
            public Vector4 SunDirection0;
            public Vector4 SunDirection1;
            public Vector4 SunDirection2;
            public Vector4 SunDirection3;
        }

        enum Stages { Slices, Grid, Direct, Bounce, Gather, Done, }

        // Slices are drawn until this much time has gone by in a frame. A dungeon floor's slice draws every cell it crosses.
        const double SliceMillisecondsPerFrame = 8d;
        // Rays cast by a pass's first step, across all the items of a step. Later steps grow or shrink it to stay between the two times below.
        // A gather item casts all its rays in one thread, so a gather step takes over 20 ms however few items it has; fewer than
        // SmallestChunk items would only leave the GPU idle.
        const int SurfaceRaysPerDispatch = 65536 * 32;
        const int GatherRaysPerDispatch = 8192 * 1024;
        const double SlowDispatchMilliseconds = 33d;
        const double FastDispatchMilliseconds = 16d;
        const int SmallestChunk = 4096;
        const int MaxAtlasWidth = 4096;
        // About 100 bytes of buffers per cell. A structure that would need more cells gets larger ones.
        const int MaxCells = 2 * 1024 * 1024;
        // A bulb is a small sphere, so its shadows have a soft edge.
        const float LampRadius = 4f;

        readonly GraphicsDevice Device;
        readonly Effect VoxelEffect;
        readonly ComputeShader GridShader;
        readonly ComputeShader DirectShader;
        readonly ComputeShader BounceShader;
        readonly ComputeShader GatherShader;
        readonly ComputeBuffer Constants;
        readonly TraceFrame[] ArrayFrame;
        readonly Vector4[] ArraySync;

        LightTraceScene Scene;
        Vector3 Origin;
        float VolumeStep;
        int SizeX;
        int SizeY;
        int SizeZ;
        float CellSize;
        int GridX;
        int GridY;
        int GridZ;
        int ColumnsX;
        int ColumnsY;
        int ColumnsZ;
        int LampCount;
        float SkyShare;
        float GroundShare;
        bool HoldsStraightLight;
        LightTraceSettings Settings;
        RenderTarget2D SlicesX;
        RenderTarget2D SlicesY;
        RenderTarget2D SlicesZ;
        ComputeBuffer Cells;
        ComputeBuffer Lamps;
        ComputeBuffer Direct;
        ComputeBuffer RadiosityA;
        ComputeBuffer RadiosityB;
        ComputeBuffer Light;
        ComputeBuffer Aim;
        // The share of each voxel's sky light that comes back from the walls.
        ComputeBuffer SkyReturned;
        ComputeBuffer DirectSun;
        ComputeBuffer SunA;
        ComputeBuffer SunB;
        ComputeBuffer Sun;
        Stages Stage;
        int NextItem;
        int ChunkItems;
        int BounceIndex;

        public LightVolumeTracer(GraphicsDevice Device, ContentManager Content)
        {
            this.Device = Device;
            VoxelEffect = new Effect(Device, File.ReadAllBytes(Path.Combine(Content.RootDirectory, "Life Sim", "Shaders", "VoxelAlbedo.mgfx")));
            GridShader = new ComputeShader(Device, ShaderBytes("LightTraceGrid.cso"));
            DirectShader = new ComputeShader(Device, ShaderBytes("LightTraceDirect.cso"));
            BounceShader = new ComputeShader(Device, ShaderBytes("LightTraceBounce.cso"));
            GatherShader = new ComputeShader(Device, ShaderBytes("LightTraceGather.cso"));
            Constants = new ComputeBuffer(Device, ComputeBufferKind.Constant, 1, Marshal.SizeOf(typeof(TraceFrame)));
            ArrayFrame = new TraceFrame[1];
            ArraySync = new Vector4[1];
            Stage = Stages.Done;
        }

        public bool IsTracing()
        {
            return Stage != Stages.Done;
        }

        // The rays a trace of a structure's volume casts: every cell sends its surface rays once for the direct light and once per bounce,
        // and a bulb sample toward each lamp; every voxel sends its gather rays and the same bulb samples. Empty cells end early, so this
        // only sizes a trace against others; HouseLightAtlas turns it into seconds with the speed it measures.
        public static double EstimateRays(int VoxelCount, int LampCount, LightTraceSettings Settings)
        {
            double CellsPerVoxel = Convert.ToDouble(Settings.CellsPerVoxel);
            double CellCount = Math.Min(VoxelCount * CellsPerVoxel * CellsPerVoxel * CellsPerVoxel, Convert.ToDouble(MaxCells));
            double LampRays = Convert.ToDouble(LampCount) * Settings.BulbSamples;
            double CellRays = CellCount * (Convert.ToDouble(Settings.SurfaceRays) * (1 + Settings.Bounces) + LampRays);
            return CellRays + VoxelCount * (Settings.GatherRays + LampRays);
        }

        // The volume is the one the fast bake fills: Origin, VolumeStep, and the voxel counts. Cells are the finer grid the rays march.
        // ArrayLamp holds each lamp's position and reach, ArrayLampColor its color times its intensity. SkyShare and GroundShare are what a ray leaving the grid brings back above and
        // below the horizon: 1 and 0.3 for a house in the open, 0 and 0 underground.
        public void Start(LightTraceScene Scene, Vector3 Origin, float VolumeStep, int SizeX, int SizeY, int SizeZ, float CellSize, Vector4[] ArrayLamp, Vector3[] ArrayLampColor,
            int LampCount, float SkyShare, float GroundShare, bool HoldsStraightLight, LightTraceSettings Settings)
        {
            ReleaseJob();
            this.Scene = Scene;
            this.Origin = Origin;
            this.VolumeStep = VolumeStep;
            this.SizeX = SizeX;
            this.SizeY = SizeY;
            this.SizeZ = SizeZ;
            this.CellSize = CellSize;
            this.LampCount = LampCount;
            this.SkyShare = SkyShare;
            this.GroundShare = GroundShare;
            this.HoldsStraightLight = HoldsStraightLight;
            this.Settings = Settings;
            float Cells3 = SizeX * SizeY * SizeZ * VolumeStep * VolumeStep * VolumeStep / (CellSize * CellSize * CellSize);
            if (Cells3 > MaxCells)
            {
                this.CellSize = CellSize * MathF.Pow(Cells3 / MaxCells, 1f / 3f);
            }

            GridX = Convert.ToInt32(MathF.Ceiling(SizeX * VolumeStep / this.CellSize));
            GridY = Convert.ToInt32(MathF.Ceiling(SizeY * VolumeStep / this.CellSize));
            GridZ = Convert.ToInt32(MathF.Ceiling(SizeZ * VolumeStep / this.CellSize));
            ColumnsX = Math.Max(1, MaxAtlasWidth / GridZ);
            ColumnsY = Math.Max(1, MaxAtlasWidth / GridX);
            ColumnsZ = Math.Max(1, MaxAtlasWidth / GridX);
            SlicesX = SliceAtlas(GridX, ColumnsX, GridZ, GridY);
            SlicesY = SliceAtlas(GridY, ColumnsY, GridX, GridZ);
            SlicesZ = SliceAtlas(GridZ, ColumnsZ, GridX, GridY);
            int CellCount = GridX * GridY * GridZ;
            int VoxelCount = SizeX * SizeY * SizeZ;
            Cells = new ComputeBuffer(Device, ComputeBufferKind.Structured, CellCount, 16);
            Direct = new ComputeBuffer(Device, ComputeBufferKind.Structured, CellCount, 16);
            RadiosityA = new ComputeBuffer(Device, ComputeBufferKind.Structured, CellCount, 16);
            RadiosityB = new ComputeBuffer(Device, ComputeBufferKind.Structured, CellCount, 16);
            Light = new ComputeBuffer(Device, ComputeBufferKind.Structured, VoxelCount, 16);
            Aim = new ComputeBuffer(Device, ComputeBufferKind.Structured, VoxelCount, 16);
            SkyReturned = new ComputeBuffer(Device, ComputeBufferKind.Structured, VoxelCount, 4);
            DirectSun = new ComputeBuffer(Device, ComputeBufferKind.Structured, CellCount, 16);
            SunA = new ComputeBuffer(Device, ComputeBufferKind.Structured, CellCount, 16);
            SunB = new ComputeBuffer(Device, ComputeBufferKind.Structured, CellCount, 16);
            Sun = new ComputeBuffer(Device, ComputeBufferKind.Structured, VoxelCount, 16);
            Lamps = BakedLampBuffer.Create(Device, LampCount);
            BakedLampBuffer.Upload(Lamps, ArrayLamp, ArrayLampColor, LampCount);

            RenderTargetBinding[] ArrayPrevious = Device.GetRenderTargets();
            Viewport PreviousViewport = Device.Viewport;
            foreach (RenderTarget2D Atlas in new RenderTarget2D[] { SlicesX, SlicesY, SlicesZ })
            {
                Device.SetRenderTarget(Atlas);
                Device.Clear(ClearOptions.Target | ClearOptions.DepthBuffer, Color.Transparent, 1f, 0);
            }

            Device.SetRenderTargets(ArrayPrevious);
            Device.Viewport = PreviousViewport;
            Stage = Stages.Slices;
            NextItem = 0;
            BounceIndex = 0;
        }

        RenderTarget2D SliceAtlas(int SliceCount, int Columns, int TileWidth, int TileHeight)
        {
            int Rows = (SliceCount + Columns - 1) / Columns;
            return new RenderTarget2D(Device, Math.Min(SliceCount, Columns) * TileWidth, Rows * TileHeight, false, SurfaceFormat.Color, DepthFormat.Depth24, 0, RenderTargetUsage.PreserveContents);
        }

        // Runs the next step. Returns true once the volume is ready to read.
        internal string Status()
        {
            switch (Stage)
            {
                case Stages.Slices:
                    return "Mapping geometry " + NextItem + "/" + (GridX + GridY + GridZ);

                case Stages.Grid:
                    return "Building voxel grid";

                case Stages.Direct:
                    return "Direct light " + Percent(NextItem, GridX * GridY * GridZ);

                case Stages.Bounce:
                    return "Bounce " + (BounceIndex + 1) + "/" + Settings.Bounces + " " + Percent(NextItem, GridX * GridY * GridZ);

                case Stages.Gather:
                    return "Gathering light " + Percent(NextItem, SizeX * SizeY * SizeZ);

                default:
                    return "Finishing";
            }
        }

        static string Percent(int Done, int Total)
        {
            return (100d * Done / Math.Max(1, Total)).ToString("0") + "%";
        }

        public bool Advance()
        {
            switch (Stage)
            {
                case Stages.Slices:
                    DrawSlices();
                    break;

                case Stages.Grid:
                    ChunkItems = GridX * GridY * GridZ;
                    Run(GridShader, ChunkItems);
                    ChunkItems = SurfaceRaysPerDispatch / Settings.SurfaceRays;
                    Stage = Stages.Direct;
                    NextItem = 0;
                    break;

                case Stages.Direct:
                    if (Run(DirectShader, GridX * GridY * GridZ))
                    {
                        Stage = Stages.Bounce;
                    }
                    break;

                case Stages.Bounce:
                    if (Run(BounceShader, GridX * GridY * GridZ))
                    {
                        BounceIndex++;
                        if (BounceIndex >= Settings.Bounces)
                        {
                            ChunkItems = GatherRaysPerDispatch / Settings.GatherRays;
                            Stage = Stages.Gather;
                        }
                    }
                    break;

                case Stages.Gather:
                    if (Run(GatherShader, SizeX * SizeY * SizeZ))
                    {
                        Stage = Stages.Done;
                    }
                    break;
            }

            return Stage == Stages.Done;
        }

        // ArraySun gets the sun's bounce at each baked hour, in BakedSun's order.
        public void Read(Vector4[] ArrayLight, Vector4[] ArrayAim, Vector4[] ArraySun, float[] ArraySkyReturned)
        {
            int VoxelCount = SizeX * SizeY * SizeZ;
            Light.GetData(0, ArrayLight, 0, VoxelCount);
            Aim.GetData(0, ArrayAim, 0, VoxelCount);
            Sun.GetData(0, ArraySun, 0, VoxelCount);
            SkyReturned.GetData(0, ArraySkyReturned, 0, VoxelCount);
            ReleaseJob();
        }

        // The color the sky's light takes on the walls inside, at the brightness of white: what each cell in the shade sends back, together. Before Read.
        public Vector3 GetWallTint()
        {
            // Outside, the walls and the roof get more of the sky than this.
            const float MostSkyInside = 0.35f;
            int CellCount = GridX * GridY * GridZ;
            Vector4[] ArrayAlbedo = new Vector4[CellCount];
            Vector4[] ArraySent = new Vector4[CellCount];
            Cells.GetData(0, ArrayAlbedo, 0, CellCount);
            GetLastRadiosity().GetData(0, ArraySent, 0, CellCount);
            Vector3 Sum = Vector3.Zero;
            for (int C = 0; C < CellCount; C++)
            {
                Vector3 Albedo = new Vector3(ArrayAlbedo[C].X, ArrayAlbedo[C].Y, ArrayAlbedo[C].Z);
                float Reflected = GetLuminance(Albedo);
                if (Reflected > 0f && ArraySent[C].W < Reflected * MostSkyInside)
                {
                    Sum += Albedo * (ArraySent[C].W / Reflected);
                }
            }

            float Brightness = GetLuminance(Sum);
            if (Brightness <= 0f)
            {
                return Vector3.One;
            }

            return Sum / Brightness;
        }

        // As in LightTrace.hlsl.
        static float GetLuminance(Vector3 Color)
        {
            return Color.X * 0.299f + Color.Y * 0.587f + Color.Z * 0.114f;
        }

        ComputeBuffer GetLastRadiosity()
        {
            if (Settings.Bounces % 2 == 0)
            {
                return RadiosityB;
            }

            return RadiosityA;
        }

        void DrawSlices()
        {
            int SliceCount = GridX + GridY + GridZ;
            System.Diagnostics.Stopwatch SliceTime = System.Diagnostics.Stopwatch.StartNew();
            RenderTargetBinding[] ArrayPrevious = Device.GetRenderTargets();
            Viewport PreviousViewport = Device.Viewport;
            Device.BlendState = BlendState.Opaque;
            Device.DepthStencilState = DepthStencilState.Default;
            Device.RasterizerState = RasterizerState.CullNone;
            for (; NextItem < SliceCount && (SliceTime.Elapsed.TotalMilliseconds < SliceMillisecondsPerFrame || NextItem == 0); NextItem++)
            {
                Matrix ViewProjection;
                bool FloorsOnly = false;
                if (NextItem < GridX)
                {
                    Device.SetRenderTarget(SlicesX);
                    Device.Viewport = TileViewport(NextItem, ColumnsX, GridZ, GridY);
                    ViewProjection = SliceView(Vector3.UnitZ, Vector3.UnitY, Vector3.UnitX, GridZ, GridY, NextItem);
                }
                else if (NextItem < GridX + GridY)
                {
                    Device.SetRenderTarget(SlicesY);
                    FloorsOnly = true;
                    Device.Viewport = TileViewport(NextItem - GridX, ColumnsY, GridX, GridZ);
                    ViewProjection = SliceView(Vector3.UnitX, Vector3.UnitZ, Vector3.UnitY, GridX, GridZ, NextItem - GridX);
                }
                else
                {
                    Device.SetRenderTarget(SlicesZ);
                    Device.Viewport = TileViewport(NextItem - GridX - GridY, ColumnsZ, GridX, GridY);
                    ViewProjection = SliceView(Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ, GridX, GridY, NextItem - GridX - GridY);
                }

                Scene.DrawGeometry(Device, VoxelEffect, ViewProjection, FloorsOnly);
            }

            Device.SetRenderTargets(ArrayPrevious);
            Device.Viewport = PreviousViewport;
            if (NextItem >= SliceCount)
            {
                Stage = Stages.Grid;
            }
        }

        static Viewport TileViewport(int Slice, int Columns, int TileWidth, int TileHeight)
        {
            return new Viewport((Slice % Columns) * TileWidth, (Slice / Columns) * TileHeight, TileWidth, TileHeight);
        }

        // Maps one slab of cells along Depth onto a tile: Across becomes the tile's columns, Down its rows, and the slab's thickness the depth range.
        Matrix SliceView(Vector3 Across, Vector3 Down, Vector3 Depth, int AcrossCount, int DownCount, int Slice)
        {
            float AcrossScale = 2f / (AcrossCount * CellSize);
            float DownScale = 2f / (DownCount * CellSize);
            float DepthScale = 1f / CellSize;
            float SlabStart = Vector3.Dot(Depth, Origin) + Slice * CellSize;
            return new Matrix(
                Across.X * AcrossScale, -Down.X * DownScale, Depth.X * DepthScale, 0f,
                Across.Y * AcrossScale, -Down.Y * DownScale, Depth.Y * DepthScale, 0f,
                Across.Z * AcrossScale, -Down.Z * DownScale, Depth.Z * DepthScale, 0f,
                -Vector3.Dot(Across, Origin) * AcrossScale - 1f, Vector3.Dot(Down, Origin) * DownScale + 1f, -SlabStart * DepthScale, 1f);
        }

        // Dispatches the next ChunkItems of a pass over Total items and waits for them, so the GPU never queues more than a frame's work.
        // Returns true when the pass is complete.
        bool Run(ComputeShader Shader, int Total)
        {
            int Count = Math.Min(ChunkItems, Total - NextItem);
            TraceFrame Frame = new TraceFrame();
            Frame.GridOrigin = Origin;
            Frame.CellSize = CellSize;
            Frame.GridX = GridX;
            Frame.GridY = GridY;
            Frame.GridZ = GridZ;
            Frame.Start = NextItem;
            Frame.VolumeOrigin = Origin;
            Frame.VolumeStep = VolumeStep;
            Frame.SizeX = SizeX;
            Frame.SizeY = SizeY;
            Frame.SizeZ = SizeZ;
            Frame.LampCount = LampCount;
            Frame.ColumnsX = ColumnsX;
            Frame.ColumnsY = ColumnsY;
            Frame.ColumnsZ = ColumnsZ;
            Frame.Seed = NextItem * 31 + BounceIndex * 7919;
            Frame.LampRadius = LampRadius;
            Frame.GroundShare = GroundShare;
            Frame.Count = Count;
            Frame.SkyShare = SkyShare;
            Frame.BulbSamples = Settings.BulbSamples;
            Frame.SurfaceRays = Settings.SurfaceRays;
            Frame.GatherRays = Settings.GatherRays;
            Frame.StraightLight = Convert.ToSingle(HoldsStraightLight);
            Frame.SunDirection0 = new Vector4(BakedSun.KeyDirection(0), 0f);
            Frame.SunDirection1 = new Vector4(BakedSun.KeyDirection(1), 0f);
            Frame.SunDirection2 = new Vector4(BakedSun.KeyDirection(2), 0f);
            Frame.SunDirection3 = new Vector4(BakedSun.KeyDirection(3), 0f);
            ArrayFrame[0] = Frame;
            System.Diagnostics.Stopwatch DispatchTime = System.Diagnostics.Stopwatch.StartNew();
            Constants.SetData(ArrayFrame);
            Device.SetComputeShader(Shader);
            Device.SetComputeConstantBuffer(0, Constants);
            ComputeBuffer Written = Cells;
            if (Stage == Stages.Grid)
            {
                Device.SetComputeTexture(0, SlicesX);
                Device.SetComputeTexture(1, SlicesY);
                Device.SetComputeTexture(2, SlicesZ);
                Device.SetComputeUnorderedAccess(0, Cells);
            }
            else
            {
                Device.SetComputeResource(3, Cells);
                Device.SetComputeResource(4, Lamps);
            }

            if (Stage == Stages.Direct)
            {
                Written = Direct;
                Device.SetComputeUnorderedAccess(0, Direct);
                Device.SetComputeUnorderedAccess(1, DirectSun);
            }
            else if (Stage == Stages.Bounce)
            {
                // The first bounce starts from the direct light; later ones alternate between the two radiosity buffers.
                ComputeBuffer Previous = Direct;
                ComputeBuffer Next = RadiosityA;
                ComputeBuffer PreviousSun = DirectSun;
                ComputeBuffer NextSun = SunA;
                if (BounceIndex % 2 == 1)
                {
                    Previous = RadiosityA;
                    Next = RadiosityB;
                    PreviousSun = SunA;
                    NextSun = SunB;
                }
                else if (BounceIndex > 0)
                {
                    Previous = RadiosityB;
                    PreviousSun = SunB;
                }

                Device.SetComputeResource(5, Direct);
                Device.SetComputeResource(6, Previous);
                Device.SetComputeResource(7, DirectSun);
                Device.SetComputeResource(8, PreviousSun);
                Written = Next;
                Device.SetComputeUnorderedAccess(0, Next);
                Device.SetComputeUnorderedAccess(1, NextSun);
            }
            else if (Stage == Stages.Gather)
            {
                ComputeBuffer FinalSun = SunA;
                if (Settings.Bounces % 2 == 0)
                {
                    FinalSun = SunB;
                }

                Device.SetComputeResource(6, GetLastRadiosity());
                Device.SetComputeResource(8, FinalSun);
                Written = Light;
                Device.SetComputeUnorderedAccess(0, Light);
                Device.SetComputeUnorderedAccess(1, Aim);
                Device.SetComputeUnorderedAccess(2, Sun);
                Device.SetComputeUnorderedAccess(3, SkyReturned);
            }

            Device.DispatchCompute((Count + 63) / 64, 1, 1);
            Device.UnbindCompute();
            // Reading one value waits for the dispatch, so its time is known.
            Written.GetData(0, ArraySync, 0, 1);
            double Milliseconds = DispatchTime.Elapsed.TotalMilliseconds;
            if (Milliseconds > SlowDispatchMilliseconds)
            {
                ChunkItems = Math.Max(SmallestChunk, ChunkItems / 2);
            }
            else if (Milliseconds < FastDispatchMilliseconds)
            {
                ChunkItems = Math.Min(Total, ChunkItems * 2);
            }

            NextItem += Count;
            if (NextItem < Total)
            {
                return false;
            }

            NextItem = 0;
            return true;
        }

        static byte[] ShaderBytes(string Name)
        {
            using (Stream Source = typeof(LightVolumeTracer).Assembly.GetManifestResourceStream(Name))
            {
                byte[] ArrayData = new byte[Source.Length];
                int Read = 0;
                while (Read < ArrayData.Length)
                {
                    Read += Source.Read(ArrayData, Read, ArrayData.Length - Read);
                }

                return ArrayData;
            }
        }

        void ReleaseJob()
        {
            if (Cells == null)
            {
                return;
            }

            SlicesX.Dispose();
            SlicesY.Dispose();
            SlicesZ.Dispose();
            Cells.Dispose();
            Lamps.Dispose();
            Direct.Dispose();
            RadiosityA.Dispose();
            RadiosityB.Dispose();
            Light.Dispose();
            Aim.Dispose();
            SkyReturned.Dispose();
            DirectSun.Dispose();
            SunA.Dispose();
            SunB.Dispose();
            Sun.Dispose();
            Cells = null;
            Scene = null;
        }

        public void Dispose()
        {
            ReleaseJob();
            VoxelEffect.Dispose();
            GridShader.Dispose();
            DirectShader.Dispose();
            BounceShader.Dispose();
            GatherShader.Dispose();
            Constants.Dispose();
        }
    }
}
