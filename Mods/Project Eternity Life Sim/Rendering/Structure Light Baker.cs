using System;
using System.Collections.Generic;
using System.Diagnostics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Bakes a structure's light volume on the GPU from depth maps of its own models.
    // Sky maps look down on the structure from directions spread over the sky; each indoor lamp gets six cube faces.
    // The maps are drawn a few per frame so a bake never stalls the game; LightVolumeFill then fills every voxel in one dispatch.
    // A quality bake instead hands the same volume and lamps to LightVolumeTracer, which adds soft shadows and bounced light.
    // A Max bake then hands the structure's models, its plain boxes, its lamps, and what stands around it to LightmapBaker for lightmaps
    // of the models. Each lamp lights with its own color times intensity; night lamps are never baked, so they can switch on and off.
    // The rooms of a dungeon are structures open on each other and closed to the sky: each one is baked with the others around it and with
    // the lamps that shine into it from there, so its light goes on into the next room without a seam.
    // A quality bake times its volume trace and its lightmaps, which HouseLightAtlas uses to estimate the next bakes.
    public sealed class StructureLightBaker : IDisposable
    {
        public const int MaxLamps = 16;
        // The lamps a bake lights with: the structure's own, and the ones of the rooms around it.
        public const int MaxLightingLamps = 48;
        // The part of the sky's light that the ground around a house sends back in a traced bake.
        public const float GroundShare = 0.3f;
        // A fast bake sees no light come back from the walls. It gives this share of what a lamp sends straight, which has its own shadows.
        const float ReturnedShare = 0.25f;
        // A fast bake does not see the color of the walls either. It takes the one of plaster and wood, about what a traced bake finds in most houses.
        static readonly Vector3 UsualWallTint = new Vector3(1.25f, 0.94f, 0.68f);
        const int SkyRayCount = 32;
        const int SkyColumns = 8;
        const int LampColumns = 12;
        const int TilesPerFrame = 12;
        // A frame draws no further map once it spent this long on them.
        const double TilesMilliseconds = 4d;
        // The smallest voxel. Larger structures use larger voxels to fit in a slot.
        const float FinestStep = 8f;
        // Room around the walls for light leaving through doors and windows, and for the ground below the first floor.
        const float SidePad = 64f;
        const float BelowPad = 16f;
        const float AbovePad = 32f;
        const float LampNear = 1f;
        const float LampFar = 16f * PracticeMath.UnitsPerMeter;

        static readonly Vector3[] ArraySkyRay;
        static readonly Vector3[] ArrayFaceAxis;
        static readonly Vector3[] ArrayFaceUp;

        readonly GraphicsDevice Device;
        readonly RenderTarget2D SkyMaps;
        readonly RenderTarget2D LampMaps;
        readonly LightVolumeFill Fill;
        readonly LightVolumeTracer Tracer;
        readonly LightmapBaker LightmapBaker;
        readonly LightmapSurroundings Surroundings;
        readonly Matrix[] ArrayView;
        readonly Vector4[] ArrayLamp;
        readonly Vector3[] ArrayLampColor;
        readonly Vector4[] ArrayResultLight;
        readonly Vector4[] ArrayResultAim;
        readonly Matrix LampProjection;
        readonly Stopwatch BakeTime;
        readonly Stopwatch TilesTime;

        Structure BakingStructure;
        StructureTraceScene Scene;
        bool Quality;
        int Level;
        int LightmapPaths;
        bool VolumeTraced;
        Vector4[] ArrayResultSun;
        float[] ArrayResultSkyReturned;
        Vector3 WallTint;
        int BakingRevision;
        List<BakedLamp> ListBakedLamp;
        Vector3 Origin;
        float Step;
        int SizeX;
        int SizeY;
        int SizeZ;
        int LampCount;
        // How many sky maps the bake draws: none in a dungeon.
        int SkyCount;
        int NextTile;
        float SkyBias;
        // How long the last quality bake took to trace its volume, then its lightmaps, in seconds.
        double VolumeSeconds;
        double LightmapSeconds;

        // Cosine-weighted directions over the upper half of the sky, so each map counts the same.
        static StructureLightBaker()
        {
            ArraySkyRay = new Vector3[SkyRayCount];
            float GoldenAngle = MathHelper.Pi * (3f - MathF.Sqrt(5f));
            for (int R = 0; R < SkyRayCount; R++)
            {
                float Share = (R + 0.5f) / SkyRayCount;
                float Spread = MathF.Sqrt(Share);
                float Turn = R * GoldenAngle;
                ArraySkyRay[R] = new Vector3(Spread * MathF.Cos(Turn), MathF.Sqrt(1f - Share), Spread * MathF.Sin(Turn));
            }

            ArrayFaceAxis = new Vector3[] { Vector3.UnitX, -Vector3.UnitX, Vector3.UnitY, -Vector3.UnitY, Vector3.UnitZ, -Vector3.UnitZ };
            ArrayFaceUp = new Vector3[] { Vector3.UnitY, Vector3.UnitY, Vector3.UnitZ, Vector3.UnitZ, Vector3.UnitY, Vector3.UnitY };
        }

        public StructureLightBaker(GraphicsDevice Device)
        {
            this.Device = Device;
            int LampRows = (MaxLightingLamps * 6 + LampColumns - 1) / LampColumns;
            int TileSize = LightVolumeFill.TileSize;
            SkyMaps = new RenderTarget2D(Device, SkyColumns * TileSize, (SkyRayCount / SkyColumns) * TileSize, false, SurfaceFormat.Single, DepthFormat.Depth24, 0, RenderTargetUsage.PreserveContents);
            LampMaps = new RenderTarget2D(Device, LampColumns * TileSize, LampRows * TileSize, false, SurfaceFormat.Single, DepthFormat.Depth24, 0, RenderTargetUsage.PreserveContents);
            Fill = new LightVolumeFill(Device, SkyRayCount + MaxLightingLamps * 6, MaxLightingLamps);
            Tracer = new LightVolumeTracer(Device, LifeSimRenderResources.Get(Device).Content);
            LightmapBaker = new LightmapBaker(Device);
            Surroundings = new LightmapSurroundings();
            int VoxelCount = StructureLightBake.SlotX * StructureLightBake.SlotY * StructureLightBake.SlotZ;
            ArrayView = new Matrix[SkyRayCount + MaxLightingLamps * 6];
            ArrayLamp = new Vector4[MaxLightingLamps];
            ArrayLampColor = new Vector3[MaxLightingLamps];
            ArrayResultLight = new Vector4[VoxelCount];
            ArrayResultAim = new Vector4[VoxelCount];
            LampProjection = Matrix.CreatePerspectiveFieldOfView(MathHelper.PiOver2, 1f, LampNear, LampFar);
            BakeTime = new Stopwatch();
            TilesTime = new Stopwatch();
        }

        public bool IsBaking()
        {
            return BakingStructure != null;
        }

        public Structure BakedStructure()
        {
            return BakingStructure;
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

        public double LastVolumeSeconds()
        {
            return VolumeSeconds;
        }

        public double LastLightmapSeconds()
        {
            return LightmapSeconds;
        }

        // Settings is null for the fast bake. A Max bake reads the ground, pieces, and trees around the house from the loaded chunks in Maps.
        public void Start(Structure House, LightTraceSettings Settings, IList<MapInfo> Maps)
        {
            BakingStructure = House;
            BakingRevision = House.Revision;
            Quality = Settings != null;
            Level = 0;
            LightmapPaths = 0;
            VolumeTraced = false;
            BakeTime.Restart();
            if (Quality)
            {
                Level = Settings.Level;
                LightmapPaths = Settings.LightmapPaths;
            }

            Surroundings.Clear();
            if (LightmapPaths > 0)
            {
                Surroundings.Gather(Device, House, Maps);
            }

            NextTile = 0;
            FitVolume(House);
            List<Structure> ListOtherRoom = WorldStream.DungeonPlaces.GetOtherRooms(House);
            Scene = new StructureTraceScene(Device);
            Scene.AddStructure(House, Vector3.Zero, true);
            float SkyShare = 1f;
            float SentBackShare = GroundShare;
            SkyCount = SkyRayCount;
            // The game draws the light that comes straight from the lamps of a house, with their shadows: the volume only holds what comes back from the walls.
            bool HoldsStraightLight = ListOtherRoom.Count > 0;
            if (ListOtherRoom.Count > 0)
            {
                SkyShare = 0f;
                SentBackShare = 0f;
                SkyCount = 0;
            }

            PlaceSkyMaps();
            PlaceLamps(House);
            PlaceOtherRooms(House, ListOtherRoom);
            if (Quality)
            {
                // Cells finer than a voxel keep thin walls solid for the rays.
                Tracer.Start(Scene, Origin, Step, SizeX, SizeY, SizeZ, Step / Settings.CellsPerVoxel, ArrayLamp, ArrayLampColor, LampCount, SkyShare, SentBackShare, HoldsStraightLight, Settings);
                return;
            }

            if (!HoldsStraightLight)
            {
                for (int L = 0; L < LampCount; L++)
                {
                    ArrayLampColor[L] *= ReturnedShare;
                }
            }

            RenderTargetBinding[] ArrayPrevious = Device.GetRenderTargets();
            Viewport PreviousViewport = Device.Viewport;
            Device.SetRenderTarget(SkyMaps);
            Device.Clear(ClearOptions.Target | ClearOptions.DepthBuffer, Color.White, 1f, 0);
            Device.SetRenderTarget(LampMaps);
            Device.Clear(ClearOptions.Target | ClearOptions.DepthBuffer, Color.White, 1f, 0);
            Device.SetRenderTargets(ArrayPrevious);
            Device.Viewport = PreviousViewport;
        }

        // Draws the next maps. Returns the bake once every map is drawn and the volume is filled, null before that.
        public StructureLightBake Advance(CharacterShadow Shadows)
        {
            if (Quality)
            {
                if (!VolumeTraced)
                {
                    if (!Tracer.Advance())
                    {
                        return null;
                    }

                    if (ArrayResultSun == null)
                    {
                        ArrayResultSun = new Vector4[ArrayResultLight.Length];
                        ArrayResultSkyReturned = new float[ArrayResultLight.Length];
                    }

                    WallTint = Tracer.GetWallTint();
                    Tracer.Read(ArrayResultLight, ArrayResultAim, ArrayResultSun, ArrayResultSkyReturned);
                    VolumeTraced = true;
                    VolumeSeconds = BakeTime.Elapsed.TotalSeconds;
                    LightmapSeconds = 0d;
                    if (LightmapPaths > 0)
                    {
                        StartLightmaps();
                        return null;
                    }

                    ForgetStructure();
                    return CopyResult(null);
                }

                BakedLightmap Lightmap = LightmapBaker.Advance();
                if (Lightmap == null)
                {
                    return null;
                }

                ForgetStructure();
                Surroundings.Clear();
                LightmapSeconds = BakeTime.Elapsed.TotalSeconds - VolumeSeconds;
                return CopyResult(Lightmap);
            }

            int TileCount = SkyCount + LampCount * 6;
            int LastTile = Math.Min(TileCount, NextTile + TilesPerFrame);
            RenderTargetBinding[] ArrayPrevious = Device.GetRenderTargets();
            Viewport PreviousViewport = Device.Viewport;
            Shadows.DrawSceneDepth(Device, Depth =>
            {
                DrawTiles(Depth, LastTile);
            });
            Device.SetRenderTargets(ArrayPrevious);
            Device.Viewport = PreviousViewport;
            if (NextTile < TileCount)
            {
                return null;
            }

            StructureLightBake Bake = FillVolume();
            ForgetStructure();
            return Bake;
        }

        void ForgetStructure()
        {
            BakingStructure = null;
            Scene = null;
        }

        void FitVolume(Structure House)
        {
            MeasureVolume(House, out Origin, out Step, out SizeX, out SizeY, out SizeZ);
        }

        // The volume a bake of the structure fills: its corner, its voxel size, and its voxel counts.
        public static void MeasureVolume(Structure House, out Vector3 Origin, out float Step, out int SizeX, out int SizeY, out int SizeZ)
        {
            Vector3 Low = new Vector3(float.MaxValue);
            Vector3 High = new Vector3(float.MinValue);
            foreach (BuildingItem ActiveBuilding in House.Buildings)
            {
                BoxVolume Box = ActiveBuilding.Body;
                Vector3 Center = new Vector3(Box.Position.X, Box.Position.Z + Box.Height * 0.5f, Box.Position.Y);
                Matrix Turn = Matrix.CreateRotationY(-Box.Angle);
                for (int C = 0; C < 8; C++)
                {
                    Vector3 Corner = new Vector3(Box.Width * Side(C, 1), Box.Height * Side(C, 2), Box.Length * Side(C, 4)) * 0.5f;
                    Vector3 Placed = Center + Vector3.Transform(Corner, Turn);
                    Low = Vector3.Min(Low, Placed);
                    High = Vector3.Max(High, Placed);
                }
            }

            Low -= new Vector3(SidePad, BelowPad, SidePad);
            High += new Vector3(SidePad, AbovePad, SidePad);
            Vector3 Span = High - Low;
            Step = Math.Max(FinestStep, Math.Max(Span.X / StructureLightBake.SlotX, Math.Max(Span.Y / StructureLightBake.SlotY, Span.Z / StructureLightBake.SlotZ)));
            Origin = Low;
            SizeX = Math.Min(StructureLightBake.SlotX, Convert.ToInt32(MathF.Ceiling(Span.X / Step)));
            SizeY = Math.Min(StructureLightBake.SlotY, Convert.ToInt32(MathF.Ceiling(Span.Y / Step)));
            SizeZ = Math.Min(StructureLightBake.SlotZ, Convert.ToInt32(MathF.Ceiling(Span.Z / Step)));
        }

        static float Side(int Corner, int Bit)
        {
            if ((Corner & Bit) == 0)
            {
                return -1f;
            }

            return 1f;
        }

        // Each sky map is an orthographic view down one sky direction, framing the whole volume.
        void PlaceSkyMaps()
        {
            Vector3 Extent = new Vector3(SizeX, SizeY, SizeZ) * Step;
            Vector3 Center = Origin + Extent * 0.5f;
            float Radius = Extent.Length() * 0.5f;
            Matrix Projection = Matrix.CreateOrthographic(Radius * 2f, Radius * 2f, 1f, Radius * 4f);
            for (int S = 0; S < SkyCount; S++)
            {
                Vector3 SkyRay = ArraySkyRay[S];
                Vector3 Up = Vector3.Up;
                if (Math.Abs(SkyRay.Y) > 0.99f)
                {
                    Up = Vector3.Forward;
                }

                ArrayView[S] = Matrix.CreateLookAt(Center + SkyRay * Radius * 2f, Center, Up) * Projection;
            }

            // One voxel of slack, in the maps' depth range.
            SkyBias = Step / (Radius * 4f - 1f);
        }

        // A lamp counts as indoors when a floor or roof stands above it. Lamps in the open keep their real-time light.
        void PlaceLamps(Structure House)
        {
            ListBakedLamp = BakedLamps(House);
            LampCount = 0;
            foreach (BakedLamp OwnLamp in ListBakedLamp)
            {
                PlaceLamp(OwnLamp, Vector3.Zero);
            }
        }

        // Shift goes from the lamp's own structure to the one being baked.
        void PlaceLamp(BakedLamp LightingLamp, Vector3 Shift)
        {
            Vector3 Position = new Vector3(LightingLamp.Bulb.X, LightingLamp.Bulb.Y, LightingLamp.Bulb.Z) + Shift;
            ArrayLamp[LampCount] = new Vector4(Position, Math.Min(LightingLamp.Bulb.W, LampFar));
            ArrayLampColor[LampCount] = LightingLamp.LightColor;
            for (int F = 0; F < 6; F++)
            {
                ArrayView[SkyCount + LampCount * 6 + F] = Matrix.CreateLookAt(Position, Position + ArrayFaceAxis[F], ArrayFaceUp[F]) * LampProjection;
            }

            LampCount++;
        }

        // The dungeon rooms around the structure stop the light like its own walls, and their lamps that reach its volume light it too.
        void PlaceOtherRooms(Structure House, List<Structure> ListOtherRoom)
        {
            BoundingBox Volume = new BoundingBox(Origin, Origin + new Vector3(SizeX, SizeY, SizeZ) * Step);
            foreach (Structure OtherRoom in ListOtherRoom)
            {
                Vector3 Shift = new Vector3(Convert.ToSingle(OtherRoom.OriginX - House.OriginX), 0f, Convert.ToSingle(OtherRoom.OriginY - House.OriginY));
                Scene.AddStructure(OtherRoom, Shift, true);
                foreach (BakedLamp OtherLamp in BakedLamps(OtherRoom))
                {
                    BoundingSphere Glow = new BoundingSphere(new Vector3(OtherLamp.Bulb.X, OtherLamp.Bulb.Y, OtherLamp.Bulb.Z) + Shift, OtherLamp.Bulb.W);
                    if (LampCount < MaxLightingLamps && Volume.Intersects(Glow))
                    {
                        PlaceLamp(OtherLamp, Shift);
                    }
                }
            }
        }

        // The lamps a bake holds, as they are now: the first MaxLamps lit at every hour whose bulb stands under a floor or roof. A saved bake
        // gets the same list back, since its fingerprint guarantees the same furniture and lamp settings.
        public static List<BakedLamp> BakedLamps(Structure House)
        {
            List<BakedLamp> ListLamp = new List<BakedLamp>();
            foreach (FurnitureItem ActiveFurniture in House.Furniture)
            {
                Vector4 Bulb;
                if (ListLamp.Count < MaxLamps && LampGlow.IsAlwaysOn(ActiveFurniture) && LampGlow.HasLampLight(ActiveFurniture, Vector3.Zero, out Bulb) && IsUnderCover(House, Bulb))
                {
                    ListLamp.Add(new BakedLamp(ActiveFurniture));
                }
            }

            return ListLamp;
        }

        static bool IsUnderCover(Structure House, Vector4 Bulb)
        {
            foreach (BuildingItem ActiveBuilding in House.Buildings)
            {
                if (ActiveBuilding.Kind != BuildingKind.Roof && ActiveBuilding.Kind != BuildingKind.Floor && ActiveBuilding.Kind != BuildingKind.FlimsyFloor)
                {
                    continue;
                }

                BoxVolume Box = ActiveBuilding.Body;
                if (Box.Position.Z < Bulb.Y)
                {
                    continue;
                }

                Vector2 Offset = new Vector2(Bulb.X - Box.Position.X, Bulb.Z - Box.Position.Y);
                float Cos = MathF.Cos(Box.Angle);
                float Sin = MathF.Sin(Box.Angle);
                // Undoes the piece's turn, the inverse of its RotationY(-Angle).
                Vector2 Along = new Vector2(Offset.X * Cos + Offset.Y * Sin, Offset.Y * Cos - Offset.X * Sin);
                if (Math.Abs(Along.X) <= Box.Width * 0.5f && Math.Abs(Along.Y) <= Box.Length * 0.5f)
                {
                    return true;
                }
            }

            return false;
        }

        void DrawTiles(Effect Depth, int LastTile)
        {
            Device.BlendState = BlendState.Opaque;
            Device.DepthStencilState = DepthStencilState.Default;
            Device.RasterizerState = RasterizerState.CullNone;
            int FirstTile = NextTile;
            TilesTime.Restart();
            for (; NextTile < LastTile && (NextTile == FirstTile || TilesTime.Elapsed.TotalMilliseconds < TilesMilliseconds); NextTile++)
            {
                if (NextTile < SkyCount)
                {
                    Device.SetRenderTarget(SkyMaps);
                    Device.Viewport = TileViewport(NextTile, SkyColumns);
                }
                else
                {
                    Device.SetRenderTarget(LampMaps);
                    Device.Viewport = TileViewport(NextTile - SkyCount, LampColumns);
                }

                Scene.DrawGeometry(Device, Depth, ArrayView[NextTile], false);
            }
        }

        static Viewport TileViewport(int Tile, int Columns)
        {
            int TileSize = LightVolumeFill.TileSize;
            return new Viewport((Tile % Columns) * TileSize, (Tile / Columns) * TileSize, TileSize, TileSize);
        }

        StructureLightBake FillVolume()
        {
            int VoxelCount = SizeX * SizeY * SizeZ;
            float LampBias = Math.Min(Step, BuildFloor.Thickness * 0.5f);
            Fill.Fill(Origin, Step, SizeX, SizeY, SizeZ, SkyMaps, SkyCount, SkyColumns, SkyBias, LampMaps, LampCount, LampColumns, LampBias, ArrayView, ArrayLamp, ArrayLampColor, LampProjection, false);
            Fill.Read(VoxelCount, ArrayResultLight, ArrayResultAim);
            return CopyResult(null);
        }

        void StartLightmaps()
        {
            List<PlacedPiece> ListPiece = new List<PlacedPiece>();
            List<Matrix> ListWorld = new List<Matrix>();
            List<bool> ListFixture = new List<bool>();
            PlacedBoxDraw.CopyLightmapPieces(BakingStructure.Buildings, BakingStructure.Furniture, ListPiece, ListWorld, ListFixture);
            List<string> ListModelPath = new List<string>();
            foreach (PlacedPiece LightmapPiece in ListPiece)
            {
                ListModelPath.Add(LightmapPiece.Model);
            }

            List<Vector3> ListBlockerCorner = new List<Vector3>();
            List<Vector3> ListBlockerAlbedo = new List<Vector3>();
            PlacedBoxDraw.CopyLightmapBlockers(BakingStructure.Buildings, BakingStructure.Furniture, ListBlockerCorner, ListBlockerAlbedo);
            LightmapBaker.Start(ListModelPath, ListWorld, ListFixture, ListBlockerCorner, ListBlockerAlbedo, Surroundings, ArrayLamp, ArrayLampColor, LampCount, false, LightmapPaths);
        }

        StructureLightBake CopyResult(BakedLightmap Lightmap)
        {
            LightingVolumeData Volume;
            if (Quality)
            {
                Volume = new LightingVolumeData(Level, Origin, Step, SizeX, SizeY, SizeZ, ArrayResultLight, ArrayResultAim, ArrayResultSun, ArrayResultSkyReturned, WallTint);
            }
            else
            {
                Volume = new LightingVolumeData(Level, Origin, Step, SizeX, SizeY, SizeZ, ArrayResultLight, ArrayResultAim, null, null, UsualWallTint);
            }

            return new StructureLightBake(BakingRevision, Volume, ListBakedLamp, Lightmap);
        }

        public void Dispose()
        {
            SkyMaps.Dispose();
            LampMaps.Dispose();
            Fill.Dispose();
            Tracer.Dispose();
            LightmapBaker.Dispose();
        }
    }

    // The structure's pieces, for the maps of the fast bake and the voxel slices of the quality bake, with the rooms open on it in a dungeon.
    public class StructureTraceScene : LightTraceScene
    {
        readonly LifeSimRenderResources Resources;
        readonly List<LightBlockerPiece> ListBlocker;

        public StructureTraceScene(GraphicsDevice Device)
        {
            Resources = LifeSimRenderResources.Get(Device);
            ListBlocker = new List<LightBlockerPiece>();
        }

        // Shift goes from the structure to the one being baked.
        public void AddStructure(Structure House, Vector3 Shift, bool WithFurniture)
        {
            PlacedBoxDraw.CopyLightBlockers(Resources.Device, House, Matrix.CreateTranslation(Shift), WithFurniture, ListBlocker);
        }

        public override void DrawGeometry(GraphicsDevice Device, Effect Voxel, Matrix ViewProjection, bool FloorsOnly)
        {
            BoundingFrustum Sight = new BoundingFrustum(ViewProjection);
            foreach (LightBlockerPiece Blocker in ListBlocker)
            {
                if (!FloorsOnly || !Blocker.IsUpright)
                {
                    Blocker.DrawDepth(Resources, Voxel, ViewProjection, Sight);
                }
            }
        }
    }
}
