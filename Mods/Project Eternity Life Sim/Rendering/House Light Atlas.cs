using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Keeps the baked indoor light of the structures around the camera in one texture, one slot per structure stacked along its depth. The texture has as many
    // slots as the houses shown in detail need. A piece reads the slot of its own house; what stands free, such as a body, reads the one it stands in.
    // The light of a house is baked once and saved in the world's Lighting folder. SavedLightRead reads it back as soon as the pieces of the house are
    // loaded, and the house shows its distant model until then, so its light does not change in front of the player.
    // A house without a saved light, or that was built on, gets the fast bake on the GPU, a few depth maps per frame. Until it lands, the old one stays shown.
    // A quality bake runs only when the admin asks for it, as it takes most of the GPU. Building on a traced structure brings back the fast bake, and the
    // admin menu counts those structures as stale until they are traced again. A saved bake is only used while its fingerprint matches the structure's content.
    // A Max bake also holds lightmaps of the structure's models. PlacedBoxDraw selects each piece before drawing it, and the model shader
    // reads the selected piece's texels in place of the volume.
    // Each bake keeps the lamps it holds with the bulb and light they were baked with. A lamp edited since then brings back the fast bake,
    // and the editor sees which lamps a quality bake no longer fits. The admin may also trace a chosen list of structures: those in the
    // loaded chunks are traced one after the other and saved, nearest or not; the others wait in the queue until their chunk loads.
    public sealed class HouseLightAtlas : IDisposable
    {
        // Where a lamp's light comes from. RealTime: the lamp is never baked, being outdoors, a night lamp, or past the lamp limit.
        // Baked: the structure's quality bake holds the lamp as it is now. NeedsRebake: a quality bake would hold it, but the structure
        // has none, or its bake is stale or was made before the lamp was placed, moved, or edited.
        public enum LampBakeStates { RealTime, Baked, NeedsRebake }

        // Structures farther than this keep only real-time light.
        const float GatherReach = 64f * PracticeMath.UnitsPerMeter;
        // Until a quality bake of this session measures them, the rays per second of the volume trace and of the lightmap trace, as
        // LightVolumeTracer.EstimateRays and LightmapPathTracer.EstimateRays count them. Rough figures for a mid-range GPU.
        const double DefaultVolumeRaysPerSecond = 10000000d;
        const double DefaultLightmapRaysPerSecond = 10000000d;
        const int FirstSlotCount = 8;

        readonly Dictionary<Structure, StructureLightBake> DicBakeByStructure;
        // The saved bakes being read.
        readonly Dictionary<Structure, SavedLightRead> DicReadByStructure;
        readonly Structure[] ArraySlotStructure;
        readonly StructureLightBake[] ArraySlotBake;
        readonly bool[] ArraySlotKept;
        readonly List<Structure> ListNearby;
        readonly List<Structure> ListChosen;
        readonly List<float> ListChosenDistance;
        readonly List<Structure> ListReleased;
        // Structures the admin asked to trace, and the ones still waiting for their turn.
        readonly List<Structure> ListQualityStructure;
        readonly List<Structure> ListQualityPending;
        // What the lighting file of each structure was baked for, read from its header.
        readonly Dictionary<Structure, LightingHeader> DicSavedHeaderByStructure;
        readonly Vector4[] ArrayMin;
        readonly Vector4[] ArraySize;
        readonly Vector4[] ArrayInfo;
        readonly Vector4[] ArrayWallTint;
        // The place of each structure among the volumes of the shader.
        readonly Dictionary<Structure, int> DicVolumeByStructure;
        readonly Dictionary<Structure, StructureLightmapTextures> DicLightmapByStructure;
        readonly List<Structure> ListLightmapReleased;
        StructureLightmapTextures SelectedLightmap;
        int SelectedTriangleStart;
        Vector3 SelectedOrigin;
        StructureLightBaker Baker;
        LampShadowMaps LampMaps;
        LightTraceSettings QualitySettings;
        Texture3D Light;
        Texture3D Aim;
        Texture3D SunLight;
        // The slots the textures have.
        int SlotCount;
        int BoundCount;
        // The volumes that the piece being drawn may stand in, from the first up to the end.
        int SelectedFirst;
        int SelectedEnd;
        // The rays the running quality bake was estimated at, and the estimates and seconds of the quality bakes done this session.
        double RunningVolumeRays;
        double RunningLightmapRays;
        double MeasuredVolumeRays;
        double MeasuredVolumeSeconds;
        double MeasuredLightmapRays;
        double MeasuredLightmapSeconds;

        public HouseLightAtlas()
        {
            DicBakeByStructure = new Dictionary<Structure, StructureLightBake>();
            DicReadByStructure = new Dictionary<Structure, SavedLightRead>();
            ArraySlotStructure = new Structure[BakedLightParameters.MaxVolumes];
            ArraySlotBake = new StructureLightBake[BakedLightParameters.MaxVolumes];
            ArraySlotKept = new bool[BakedLightParameters.MaxVolumes];
            ListNearby = new List<Structure>();
            ListChosen = new List<Structure>();
            ListChosenDistance = new List<float>();
            ListReleased = new List<Structure>();
            ListQualityStructure = new List<Structure>();
            ListQualityPending = new List<Structure>();
            DicSavedHeaderByStructure = new Dictionary<Structure, LightingHeader>();
            ArrayMin = new Vector4[BakedLightParameters.MaxVolumes];
            ArraySize = new Vector4[BakedLightParameters.MaxVolumes];
            ArrayInfo = new Vector4[BakedLightParameters.MaxVolumes];
            ArrayWallTint = new Vector4[BakedLightParameters.MaxVolumes];
            DicVolumeByStructure = new Dictionary<Structure, int>();
            SlotCount = FirstSlotCount;
            DicLightmapByStructure = new Dictionary<Structure, StructureLightmapTextures>();
            ListLightmapReleased = new List<Structure>();
        }

        public void Gather(GraphicsDevice Device, List<MapInfo> Maps, Vector3 Eye)
        {
            BoundCount = 0;
            DicVolumeByStructure.Clear();
            SelectAllVolumes();
            StructureWorld World = null;
            foreach (MapInfo ActiveMap in Maps)
            {
                if (ActiveMap.Structures != null)
                {
                    World = ActiveMap.Structures;
                    break;
                }
            }

            if (!PictureOptions.BakedLight || World == null)
            {
                ReleaseLightmaps(false);
                return;
            }

            ListNearby.Clear();
            // The same houses as the drawing shows, which stand farther than the chunks that are awake.
            World.GatherBuildingView(Maps, WorldAnchor.Absolute(Eye), GatherReach, ListNearby);
            LifeSimPassTimings PassTimings = LifeSimRenderResources.Get(Device).PassTimings;
            PassTimings.BeginCpuPass(LifeSimPassTimings.Passes.HouseBakeAdvance);
            AdvanceBake(Device);
            PassTimings.EndCpuPass();
            ReleaseFarBakes();
            PassTimings.BeginCpuPass(LifeSimPassTimings.Passes.HouseBakeLoad);
            ReadSavedLights();
            PassTimings.EndCpuPass();
            ChooseNearest(Eye);
            LoadNearestWalls(Device);
            QueueQualityBake(Device, Maps);
            foreach (Structure ChosenStructure in ListChosen)
            {
                QueueBake(Device, ChosenStructure, Maps);
            }

            if (LampMaps == null)
            {
                LampMaps = new LampShadowMaps(Device);
            }

            LampMaps.Gather(ListChosen, DicBakeByStructure, LifeSimRenderResources.Get(Device).Shadows);

            PassTimings.BeginCpuPass(LifeSimPassTimings.Passes.HouseBind);
            BindSlots(Device);
            SelectAllVolumes();
            BindLightmaps(Device);
            PassTimings.EndCpuPass();
        }

        // The structure has a saved bake that is not read yet, or one whose lamps do not cast their shadows yet. A fast bake is never saved: its house is
        // on screen already, with its lamps in real time.
        public bool IsReadingLight(Structure House)
        {
            if (DicVolumeByStructure.ContainsKey(House))
            {
                return DicBakeByStructure[House].Quality && LampMaps.IsDrawing(House);
            }

            return DicReadByStructure.ContainsKey(House) && !DicBakeByStructure.ContainsKey(House);
        }

        // Whether the structure has a baked light volume, current or not.
        public bool HasBake(Structure House)
        {
            return DicBakeByStructure.ContainsKey(House);
        }

        // The structure's baked light volume. Compare its Revision with the structure's to know whether an edit made it out of date.
        public StructureLightBake GetBake(Structure House)
        {
            return DicBakeByStructure[House];
        }

        // The structures the bake around the camera covers: the ones nearest the camera.
        public void GatherCameraStructures(List<Structure> ListScope)
        {
            ListScope.Clear();
            ListScope.AddRange(ListChosen);
        }

        // Traces the structures near the camera, and the stale ones in the loaded chunks the admin traced before. A structure traced at
        // another level traces again at this one.
        public void RequestQuality(LightTraceSettings Settings)
        {
            foreach (Structure ChosenStructure in ListChosen)
            {
                if (!ListQualityStructure.Contains(ChosenStructure))
                {
                    ListQualityStructure.Add(ChosenStructure);
                }
            }

            List<Structure> ListScope = new List<Structure>();
            foreach (Structure TracedStructure in ListQualityStructure)
            {
                if (ListNearby.Contains(TracedStructure) && (IsStale(TracedStructure) || !IsTracedAt(TracedStructure, Settings.Level)))
                {
                    ListScope.Add(TracedStructure);
                }
            }

            RequestQuality(Settings, ListScope);
        }

        // Traces exactly these structures at this level, current or not, one after the other, and saves their bakes. A structure outside
        // the loaded chunks waits in the queue until its chunk loads; one without walls, floors, or roofs is skipped.
        public void RequestQuality(LightTraceSettings Settings, IList<Structure> ListScope)
        {
            QualitySettings = Settings;
            foreach (Structure ScopeStructure in ListScope)
            {
                if (!ListQualityStructure.Contains(ScopeStructure))
                {
                    ListQualityStructure.Add(ScopeStructure);
                }

                if (!ListQualityPending.Contains(ScopeStructure))
                {
                    ListQualityPending.Add(ScopeStructure);
                }
            }
        }

        // Drops every traced bake and its file, so the structures go back to the fast bake.
        public void RequestFast()
        {
            if (HasLightingFolder())
            {
                foreach (Structure TracedStructure in ListQualityStructure)
                {
                    LightingFile.Delete(LightingFile.StructurePath(WorldStream.Slot, TracedStructure));
                    LightingFile.Delete(LightingFile.LightmapPath(WorldStream.Slot, TracedStructure));
                    LightingFile.Delete(LightingFile.ChartsPath(WorldStream.Slot, TracedStructure));
                    DicSavedHeaderByStructure[TracedStructure] = new LightingHeader(0UL, 0);
                }
            }

            ListQualityStructure.Clear();
            ListQualityPending.Clear();
            ListReleased.Clear();
            foreach (KeyValuePair<Structure, StructureLightBake> ActiveBake in DicBakeByStructure)
            {
                if (ActiveBake.Value.Quality)
                {
                    ListReleased.Add(ActiveBake.Key);
                }
            }

            foreach (Structure ReleasedStructure in ListReleased)
            {
                DicBakeByStructure.Remove(ReleasedStructure);
            }
        }

        // A structure waiting for its chunk to load does not count.
        public bool IsTracing()
        {
            if (Baker != null && Baker.IsBaking() && Baker.IsQuality())
            {
                return true;
            }

            foreach (Structure PendingStructure in ListQualityPending)
            {
                if (ListNearby.Contains(PendingStructure))
                {
                    return true;
                }
            }

            return false;
        }

        internal string LightingAtCamera()
        {
            if (!PictureOptions.BakedLight)
            {
                return "Baked lighting off";
            }
            if (IsTracing())
            {
                if (Baker != null && Baker.IsBaking() && Baker.IsQuality())
                {
                    return QualitySettings.Name + "   " + Baker.TraceStatus();
                }
                return "Queued buildings: " + ListQualityPending.Count;
            }
            if (StaleQualityCount() > 0)
            {
                return "Lighting needs rebaking";
            }
            foreach (Structure NearbyStructure in ListChosen)
            {
                StructureLightBake Bake;
                if (DicBakeByStructure.TryGetValue(NearbyStructure, out Bake) && Bake.Revision == NearbyStructure.Revision)
                {
                    switch (Bake.Volume.Level)
                    {
                        case 1:
                            return "Quality applied";

                        case 2:
                            return "Ultra applied";

                        case 3:
                            return "Max applied";

                        default:
                            return "Fast lighting applied";
                    }
                }
                if (HasLightBlocker(NearbyStructure))
                {
                    return "Preparing building lights";
                }
            }
            return "No nearby building to bake";
        }

        public int StaleQualityCount()
        {
            int Stale = 0;
            foreach (Structure TracedStructure in ListQualityStructure)
            {
                if (TracedStructure.Alive && IsStale(TracedStructure) && !ListQualityPending.Contains(TracedStructure))
                {
                    Stale++;
                }
            }

            return Stale;
        }

        // Changed since its last trace, a lamp it holds edited, or never traced.
        bool IsStale(Structure TracedStructure)
        {
            StructureLightBake Bake;
            return !DicBakeByStructure.TryGetValue(TracedStructure, out Bake) || !Bake.Quality || Bake.Revision != TracedStructure.Revision || !Bake.AreLampsCurrent();
        }

        bool IsTracedAt(Structure TracedStructure, int Level)
        {
            StructureLightBake Bake;
            return DicBakeByStructure.TryGetValue(TracedStructure, out Bake) && Bake.Volume.Level == Level;
        }

        // A night lamp is never baked, so the real-time lamps always keep it. A lamp moved or edited since the bound bake lights in real
        // time until the rebake holds it as it is now, rather than going dark at its new place. A loose lamp has no structure bake.
        public bool BakesLamp(FurnitureItem Lamp)
        {
            if (!LampGlow.IsAlwaysOn(Lamp))
            {
                return false;
            }

            if (Lamp.Structure == null || !DicVolumeByStructure.ContainsKey(Lamp.Structure))
            {
                return false;
            }

            if (LampMaps.LightsLamp(Lamp))
            {
                return true;
            }

            return DicBakeByStructure[Lamp.Structure].HoldsCurrentLamp(Lamp) && !LampShadowMaps.HasOwnLamps(Lamp.Structure);
        }

        public LampBakeStates GetLampBakeState(FurnitureItem Lamp)
        {
            Structure House = Lamp.Structure;
            if (House == null || !House.Alive || !WouldBakeLamp(House, Lamp))
            {
                return LampBakeStates.RealTime;
            }

            StructureLightBake Bake;
            if (DicBakeByStructure.TryGetValue(House, out Bake) && Bake.Quality && Bake.Revision == House.Revision && Bake.HoldsCurrentLamp(Lamp))
            {
                return LampBakeStates.Baked;
            }

            // A saved bake whose fingerprint still matches was made with the lamps as they are now.
            if (HasCurrentTracedFile(House))
            {
                return LampBakeStates.Baked;
            }

            return LampBakeStates.NeedsRebake;
        }

        // The structures in the loaded chunks, and the ones traced before, that hold a lamp needing a rebake or whose bake is stale.
        public void GatherStaleBakes(List<Structure> ListStale)
        {
            foreach (Structure NearbyStructure in ListNearby)
            {
                if (!ListStale.Contains(NearbyStructure) && IsBakeStale(NearbyStructure))
                {
                    ListStale.Add(NearbyStructure);
                }
            }

            foreach (Structure TracedStructure in ListQualityStructure)
            {
                if (!ListStale.Contains(TracedStructure) && IsBakeStale(TracedStructure))
                {
                    ListStale.Add(TracedStructure);
                }
            }
        }

        // Seconds a quality bake of these structures should take at these settings: the rays each trace casts, from its voxel and lamp
        // counts and its estimated lightmap texels, over the rays per second the quality bakes of this session reached, or the default
        // speeds before the first one. Structures a bake would skip, or whose pieces are not loaded, add nothing.
        public float EstimateBakeSeconds(IList<Structure> ListScope, LightTraceSettings Settings)
        {
            double Seconds = 0d;
            foreach (Structure ScopeStructure in ListScope)
            {
                if (!ScopeStructure.Alive || !ScopeStructure.PiecesLoaded || !HasLightBlocker(ScopeStructure))
                {
                    continue;
                }

                Seconds += EstimateVolumeRays(ScopeStructure, Settings) / VolumeRaysPerSecond();
                Seconds += EstimateLightmapRays(ScopeStructure, Settings) / LightmapRaysPerSecond();
            }

            return Convert.ToSingle(Seconds);
        }

        static double EstimateVolumeRays(Structure House, LightTraceSettings Settings)
        {
            Vector3 Origin;
            float Step;
            int SizeX;
            int SizeY;
            int SizeZ;
            StructureLightBaker.MeasureVolume(House, out Origin, out Step, out SizeX, out SizeY, out SizeZ);
            return LightVolumeTracer.EstimateRays(SizeX * SizeY * SizeZ, StructureLightBaker.BakedLamps(House).Count, Settings);
        }

        // The lightmap texels follow the surface of the pieces' boxes, which their models roughly fill.
        static double EstimateLightmapRays(Structure House, LightTraceSettings Settings)
        {
            if (Settings.LightmapPaths <= 0)
            {
                return 0d;
            }

            double SurfaceArea = 0d;
            foreach (BuildingItem ActiveBuilding in House.Buildings)
            {
                SurfaceArea += BoxSurfaceArea(ActiveBuilding.Body);
            }

            foreach (FurnitureItem ActiveFurniture in House.Furniture)
            {
                SurfaceArea += BoxSurfaceArea(ActiveFurniture.Body);
            }

            return LightmapPathTracer.EstimateRays(LightmapBaker.EstimateTexels(SurfaceArea), StructureLightBaker.BakedLamps(House).Count, Settings.LightmapPaths);
        }

        static double BoxSurfaceArea(BoxVolume Box)
        {
            return 2d * (Convert.ToDouble(Box.Width) * Box.Length + Convert.ToDouble(Box.Width) * Box.Height + Convert.ToDouble(Box.Length) * Box.Height);
        }

        double VolumeRaysPerSecond()
        {
            if (MeasuredVolumeSeconds <= 0d)
            {
                return DefaultVolumeRaysPerSecond;
            }

            return MeasuredVolumeRays / MeasuredVolumeSeconds;
        }

        double LightmapRaysPerSecond()
        {
            if (MeasuredLightmapSeconds <= 0d)
            {
                return DefaultLightmapRaysPerSecond;
            }

            return MeasuredLightmapRays / MeasuredLightmapSeconds;
        }

        // Stale when the structure would bake one of its lamps, or was traced before, and no quality bake fits it as it is now.
        bool IsBakeStale(Structure House)
        {
            if (!House.Alive || !House.PiecesLoaded)
            {
                return false;
            }

            List<BakedLamp> ListWouldBake = StructureLightBaker.BakedLamps(House);
            if (ListWouldBake.Count == 0 && !ListQualityStructure.Contains(House))
            {
                return false;
            }

            return !HasCurrentQualityBake(House, ListWouldBake);
        }

        // The structure's quality bake in memory, or else its saved one, was traced with the structure and the lamps it would bake as they
        // are now.
        bool HasCurrentQualityBake(Structure House, List<BakedLamp> ListWouldBake)
        {
            StructureLightBake Bake;
            bool InMemory = DicBakeByStructure.TryGetValue(House, out Bake);
            if (InMemory && Bake.Quality && Bake.Revision == House.Revision && Bake.AreLampsCurrent() && Bake.HoldsEveryLamp(ListWouldBake))
            {
                return true;
            }

            return HasCurrentTracedFile(House);
        }

        static bool WouldBakeLamp(Structure House, FurnitureItem Lamp)
        {
            foreach (BakedLamp WouldBake in StructureLightBaker.BakedLamps(House))
            {
                if (WouldBake.Lamp == Lamp)
                {
                    return true;
                }
            }

            return false;
        }

        // The structure's lighting file was traced for the structure and its lamps as they are now. The header is read once and kept.
        bool HasCurrentSavedBake(Structure SavedStructure)
        {
            if (!CanSaveLighting(SavedStructure))
            {
                return false;
            }

            KeepSavedHeader(SavedStructure);
            ulong SavedFingerprint = DicSavedHeaderByStructure[SavedStructure].Fingerprint;
            return SavedFingerprint != 0UL && SavedFingerprint == LightingFile.Fingerprint(SavedStructure);
        }

        bool HasCurrentTracedFile(Structure SavedStructure)
        {
            return HasCurrentSavedBake(SavedStructure) && DicSavedHeaderByStructure[SavedStructure].Level > 0;
        }

        void KeepSavedHeader(Structure SavedStructure)
        {
            if (!DicSavedHeaderByStructure.ContainsKey(SavedStructure))
            {
                string SavedPath = WorldStream.Slot.GetReadPath(LightingFile.StructurePath(WorldStream.Slot, SavedStructure));
                DicSavedHeaderByStructure.Add(SavedStructure, LightingFile.ReadHeader(SavedPath));
            }
        }

        public void Apply(Effect Shade)
        {
            BakedLightParameters.Apply(Shade, BoundCount, ArrayMin, ArraySize, ArrayInfo, ArrayWallTint, new Vector3(StructureLightBake.SlotX, StructureLightBake.SlotZ, StructureLightBake.SlotY * SlotCount), Light, Aim,
                SunLight, PictureOptions.Lamps);
            if (LampMaps != null)
            {
                LampMaps.Apply(Shade);
            }
        }

        // Only a Max bake that still matches its structure shows its lightmaps: a moved piece would no longer fit its charts.
        void BindLightmaps(GraphicsDevice Device)
        {
            ReleaseLightmaps(true);
            foreach (Structure ChosenStructure in ListChosen)
            {
                StructureLightBake Bake;
                if (DicLightmapByStructure.ContainsKey(ChosenStructure) || !DicBakeByStructure.TryGetValue(ChosenStructure, out Bake) || Bake.Lightmap == null
                    || Bake.Revision != ChosenStructure.Revision)
                {
                    continue;
                }

                DicLightmapByStructure.Add(ChosenStructure, new StructureLightmapTextures(Device, ChosenStructure, Bake.Lightmap));
            }
        }

        // With KeepCurrent, keeps the lightmaps of chosen structures whose bake still holds them.
        void ReleaseLightmaps(bool KeepCurrent)
        {
            ListLightmapReleased.Clear();
            foreach (KeyValuePair<Structure, StructureLightmapTextures> ActiveLightmap in DicLightmapByStructure)
            {
                StructureLightBake Bake;
                bool Current = KeepCurrent && ListChosen.Contains(ActiveLightmap.Key) && DicBakeByStructure.TryGetValue(ActiveLightmap.Key, out Bake)
                    && Bake.Lightmap == ActiveLightmap.Value.Textures.Lightmap && Bake.Revision == ActiveLightmap.Key.Revision;
                if (!Current)
                {
                    ListLightmapReleased.Add(ActiveLightmap.Key);
                }
            }

            foreach (Structure ReleasedStructure in ListLightmapReleased)
            {
                DicLightmapByStructure[ReleasedStructure].Dispose();
                DicLightmapByStructure.Remove(ReleasedStructure);
            }
        }

        // Shift is the render-frame position of the structure's origin, as the piece is drawn.
        public void SelectLightmapPiece(Structure Owner, PlacedPiece Piece, Vector3 Shift)
        {
            SelectedLightmap = null;
            SelectVolume(Owner);
            StructureLightmapTextures Textures;
            int TriangleStart;
            if (Owner == null || !DicLightmapByStructure.TryGetValue(Owner, out Textures) || !Textures.DicTriangleStartByPiece.TryGetValue(Piece, out TriangleStart))
            {
                return;
            }

            SelectedLightmap = Textures;
            SelectedTriangleStart = TriangleStart;
            SelectedOrigin = Shift;
        }

        public void ClearLightmapPiece()
        {
            SelectedLightmap = null;
            SelectAllVolumes();
        }

        // A copy of a model sent with the others has only the volume of its house, not its lightmaps.
        public bool HasLightmapPiece()
        {
            return SelectedLightmap != null;
        }

        // The volume of the house of the piece being drawn, or -1 without one.
        public float GetSelectedVolume()
        {
            if (SelectedEnd > SelectedFirst)
            {
                return SelectedFirst;
            }

            return -1f;
        }

        // What belongs to no structure may stand in any volume. A structure without a bake has none.
        void SelectVolume(Structure Owner)
        {
            if (Owner == null)
            {
                SelectAllVolumes();
                return;
            }

            SelectedFirst = 0;
            SelectedEnd = 0;
            int Volume;
            if (DicVolumeByStructure.TryGetValue(Owner, out Volume))
            {
                SelectedFirst = Volume;
                SelectedEnd = Volume + 1;
            }
        }

        void SelectAllVolumes()
        {
            SelectedFirst = 0;
            SelectedEnd = BoundCount;
        }

        // PartTriangleStart is the drawn part's first triangle in its model's lightmap order, or -1 for a part without one.
        public void ApplyLightmap(Effect Shade, int PartTriangleStart)
        {
            BakedLightParameters.Select(Shade, SelectedFirst, SelectedEnd);
            if (SelectedLightmap == null || PartTriangleStart < 0)
            {
                LightmapTextures.ApplyNone(Shade);
                return;
            }

            SelectedLightmap.Textures.Apply(Shade, SelectedTriangleStart + PartTriangleStart, SelectedOrigin);
        }

        public bool IsBaking()
        {
            return Baker != null && Baker.IsBaking();
        }

        void AdvanceBake(GraphicsDevice Device)
        {
            if (!IsBaking())
            {
                return;
            }

            Structure BakedStructure = Baker.BakedStructure();
            StructureLightBake Bake = Baker.Advance(LifeSimRenderResources.Get(Device).Shadows);
            if (Bake == null)
            {
                return;
            }

            if (Bake.Quality)
            {
                MeasureQualityBake();
            }

            if (!BakedStructure.Alive)
            {
                return;
            }

            // While a house is being built, its fast bakes are not worth a file each.
            bool IsWorthSaving = Bake.Quality || BakedStructure.Revision == BakedStructure.SavedRevision;
            bool Saved = false;
            if (IsWorthSaving && Bake.Revision == BakedStructure.Revision && Bake.AreLampsCurrent() && CanSaveLighting(BakedStructure))
            {
                ulong Fingerprint = LightingFile.Fingerprint(BakedStructure);
                LightingFile.Write(LightingFile.StructurePath(WorldStream.Slot, BakedStructure), Fingerprint, Bake.Volume);
                WriteLightmap(BakedStructure, Bake.Lightmap, Fingerprint);
                DicSavedHeaderByStructure[BakedStructure] = new LightingHeader(Fingerprint, Bake.Volume.Level);
                Saved = true;
            }

            // A structure traced from the admin's list away from the camera keeps only its file, which loads when it comes near.
            if (Saved && !ListChosen.Contains(BakedStructure))
            {
                DicBakeByStructure.Remove(BakedStructure);
                return;
            }

            DicBakeByStructure[BakedStructure] = Bake;
        }

        // Adds the finished quality bake's estimate and time to the session's measured speed.
        void MeasureQualityBake()
        {
            MeasuredVolumeRays += RunningVolumeRays;
            MeasuredVolumeSeconds += Baker.LastVolumeSeconds();
            if (RunningLightmapRays > 0d)
            {
                MeasuredLightmapRays += RunningLightmapRays;
                MeasuredLightmapSeconds += Baker.LastLightmapSeconds();
            }
        }

        // Bakes of structures whose pieces are no longer loaded are dropped: the lamps they hold are gone with the pieces. A house reads its own back with them.
        void ReleaseFarBakes()
        {
            ListReleased.Clear();
            foreach (Structure BakedStructure in DicBakeByStructure.Keys)
            {
                if (!BakedStructure.Alive || !BakedStructure.ShowsPieces() || !ListNearby.Contains(BakedStructure))
                {
                    ListReleased.Add(BakedStructure);
                }
            }

            foreach (Structure ReleasedStructure in ListReleased)
            {
                DicBakeByStructure.Remove(ReleasedStructure);
            }

            ListReleased.Clear();
            foreach (Structure SavedStructure in DicSavedHeaderByStructure.Keys)
            {
                if (!SavedStructure.Alive || !SavedStructure.ShowsPieces() || !ListNearby.Contains(SavedStructure))
                {
                    ListReleased.Add(SavedStructure);
                }
            }

            foreach (Structure ReleasedStructure in ListReleased)
            {
                DicSavedHeaderByStructure.Remove(ReleasedStructure);
            }
        }

        // Reads the saved light of the houses whose pieces have just been loaded, and takes in the ones that were read.
        void ReadSavedLights()
        {
            foreach (Structure NearbyStructure in ListNearby)
            {
                if (!NearbyStructure.Alive || !NearbyStructure.ShowsPieces() || DicBakeByStructure.ContainsKey(NearbyStructure) || DicReadByStructure.ContainsKey(NearbyStructure)
                    || DicSavedHeaderByStructure.ContainsKey(NearbyStructure) || !CanSaveLighting(NearbyStructure) || !HasLightBlocker(NearbyStructure))
                {
                    continue;
                }

                DicReadByStructure.Add(NearbyStructure, new SavedLightRead(NearbyStructure));
            }

            ListReleased.Clear();
            foreach (KeyValuePair<Structure, SavedLightRead> ActiveRead in DicReadByStructure)
            {
                if (ActiveRead.Value.HasFinished())
                {
                    ListReleased.Add(ActiveRead.Key);
                }
            }

            foreach (Structure ReadStructure in ListReleased)
            {
                SavedLightRead FinishedRead = DicReadByStructure[ReadStructure];
                DicReadByStructure.Remove(ReadStructure);
                // The pieces were unloaded meanwhile, and the lamps of the bake with them.
                if (!ReadStructure.Alive || !ReadStructure.ShowsPieces())
                {
                    continue;
                }

                if (!FinishedRead.HasBake())
                {
                    KeepSavedHeader(ReadStructure);
                    continue;
                }

                StructureLightBake Bake = FinishedRead.GetBake();
                DicBakeByStructure[ReadStructure] = Bake;
                DicSavedHeaderByStructure[ReadStructure] = new LightingHeader(FinishedRead.Fingerprint, Bake.Volume.Level);
                if (Bake.Quality && !ListQualityStructure.Contains(ReadStructure))
                {
                    ListQualityStructure.Add(ReadStructure);
                }
            }
        }

        void ChooseNearest(Vector3 Eye)
        {
            ListChosen.Clear();
            ListChosenDistance.Clear();
            foreach (Structure NearbyStructure in ListNearby)
            {
                if (!NearbyStructure.Alive || !NearbyStructure.ShowsPieces() || !HasLightBlocker(NearbyStructure))
                {
                    continue;
                }

                // To its walls: the house the camera stands in comes first, however large it is.
                BoundingBox Bounds = NearbyStructure.Bounds;
                Vector3 Low = ChunkOrigin.Near(Bounds.Min.X, Bounds.Min.Y);
                Vector3 High = ChunkOrigin.Near(Bounds.Max.X, Bounds.Max.Y);
                Vector2 Closest = new Vector2(MathHelper.Clamp(Eye.X, Low.X, High.X), MathHelper.Clamp(Eye.Z, Low.Z, High.Z));
                float Distance = Vector2.Distance(Closest, new Vector2(Eye.X, Eye.Z));
                if (Distance > GatherReach)
                {
                    continue;
                }

                int Place = 0;
                while (Place < ListChosenDistance.Count && ListChosenDistance[Place] <= Distance)
                {
                    Place++;
                }

                if (Place >= BakedLightParameters.MaxVolumes)
                {
                    continue;
                }

                ListChosen.Insert(Place, NearbyStructure);
                ListChosenDistance.Insert(Place, Distance);
                if (ListChosen.Count > BakedLightParameters.MaxVolumes)
                {
                    ListChosen.RemoveAt(BakedLightParameters.MaxVolumes);
                    ListChosenDistance.RemoveAt(BakedLightParameters.MaxVolumes);
                }
            }
        }

        // The models come one at a time: the walls of the nearest house go ahead of those of the houses behind it.
        void LoadNearestWalls(GraphicsDevice Device)
        {
            foreach (Structure ChosenStructure in ListChosen)
            {
                if (!PlacedBoxDraw.ExteriorModelsReady(Device, ChosenStructure))
                {
                    return;
                }
            }
        }

        // Starts the first queued structure whose chunk is loaded. The others keep their place until their chunk comes in.
        void QueueQualityBake(GraphicsDevice Device, IList<MapInfo> Maps)
        {
            if (Baker != null && Baker.IsBaking())
            {
                return;
            }

            for (int P = 0; P < ListQualityPending.Count; P++)
            {
                Structure PendingStructure = ListQualityPending[P];
                if (!PendingStructure.Alive)
                {
                    ListQualityPending.RemoveAt(P);
                    return;
                }

                if (!ListNearby.Contains(PendingStructure) || !PendingStructure.ShowsPieces())
                {
                    continue;
                }

                if (!HasLightBlocker(PendingStructure))
                {
                    ListQualityPending.RemoveAt(P);
                    return;
                }

                if (!PlacedBoxDraw.ExteriorModelsReady(Device, PendingStructure))
                {
                    return;
                }

                ListQualityPending.RemoveAt(P);
                if (Baker == null)
                {
                    Baker = new StructureLightBaker(Device);
                }

                RunningVolumeRays = EstimateVolumeRays(PendingStructure, QualitySettings);
                RunningLightmapRays = EstimateLightmapRays(PendingStructure, QualitySettings);
                Baker.Start(PendingStructure, QualitySettings, Maps);
                return;
            }
        }

        // One bake runs at a time. A structure waits until its building models are loaded, so the maps see every wall.
        // A structure without a bake that fits it as it is now, with its lamps, takes the saved one if that one does, or a fast bake.
        void QueueBake(GraphicsDevice Device, Structure ChosenStructure, IList<MapInfo> Maps)
        {
            if (IsBaking() || DicReadByStructure.ContainsKey(ChosenStructure))
            {
                return;
            }

            StructureLightBake Bake;
            if (DicBakeByStructure.TryGetValue(ChosenStructure, out Bake) && Bake.Revision == ChosenStructure.Revision && Bake.AreLampsCurrent())
            {
                return;
            }

            if (HasCurrentSavedBake(ChosenStructure))
            {
                DicReadByStructure.Add(ChosenStructure, new SavedLightRead(ChosenStructure));
                return;
            }

            if (!PlacedBoxDraw.ExteriorModelsReady(Device, ChosenStructure))
            {
                return;
            }

            // The furniture stops the light too. Its models come one at a time, instead of all at once in the frame that starts the bake.
            LifeSimRenderResources Resources = LifeSimRenderResources.Get(Device);
            string PendingFurnishing = PlacedBoxDraw.GetPendingFurnishing(Resources, ChosenStructure);
            if (PendingFurnishing != null)
            {
                PlacedBoxDraw.PlacedModelReady(Resources, PendingFurnishing);
                return;
            }

            if (Baker == null)
            {
                Baker = new StructureLightBaker(Device);
            }

            Resources.PassTimings.BeginCpuPass(LifeSimPassTimings.Passes.HouseBakeStart);
            Baker.Start(ChosenStructure, null, Maps);
            Resources.PassTimings.EndCpuPass();
        }

        static bool HasLightingFolder()
        {
            return WorldStream.Slot != null && !string.IsNullOrEmpty(WorldStream.Slot.Folder);
        }

        // The lighting of a structure the world does not save is only kept while it stands.
        static bool CanSaveLighting(Structure LitStructure)
        {
            return LitStructure.IsSaved() && HasLightingFolder();
        }

        // A bake without lightmaps drops the files of an older Max bake, which would otherwise come back with it.
        static void WriteLightmap(Structure BakedStructure, BakedLightmap Lightmap, ulong Fingerprint)
        {
            string LightmapPathName = LightingFile.LightmapPath(WorldStream.Slot, BakedStructure);
            string ChartsPathName = LightingFile.ChartsPath(WorldStream.Slot, BakedStructure);
            if (Lightmap == null)
            {
                LightingFile.Delete(LightmapPathName);
                LightingFile.Delete(ChartsPathName);
                return;
            }

            LightingFile.WriteLightmap(LightmapPathName, ChartsPathName, Fingerprint, Lightmap);
        }

        // Doors and windows are their own pieces cut out of the walls, rails and beams are too thin to matter, and a road lies on the ground, so a fence or
        // a road alone needs no bake.
        static bool HasLightBlocker(Structure ChosenStructure)
        {
            foreach (BuildingItem ActiveBuilding in ChosenStructure.Buildings)
            {
                if (RoadTravel.Area(ActiveBuilding) != NavArea.Ground)
                {
                    continue;
                }

                BuildingKind Kind = ActiveBuilding.Kind;
                if (Kind == BuildingKind.Wall || Kind == BuildingKind.Floor || Kind == BuildingKind.Roof || Kind == BuildingKind.Stairs || Kind == BuildingKind.FlimsyWall
                    || Kind == BuildingKind.FlimsyFloor)
                {
                    return true;
                }
            }

            return false;
        }

        void BindSlots(GraphicsDevice Device)
        {
            for (int S = 0; S < ArraySlotKept.Length; S++)
            {
                ArraySlotKept[S] = false;
            }

            int LitCount = 0;
            foreach (Structure ChosenStructure in ListChosen)
            {
                if (!DicBakeByStructure.ContainsKey(ChosenStructure))
                {
                    continue;
                }

                LitCount++;
                int Slot = SlotOf(ChosenStructure);
                if (Slot >= 0)
                {
                    ArraySlotKept[Slot] = true;
                }
            }

            GrowSlots(LitCount);

            foreach (Structure ChosenStructure in ListChosen)
            {
                StructureLightBake Bake;
                if (!DicBakeByStructure.TryGetValue(ChosenStructure, out Bake))
                {
                    continue;
                }

                int Slot = SlotOf(ChosenStructure);
                if (Slot < 0)
                {
                    Slot = Array.IndexOf(ArraySlotKept, false);
                    ArraySlotKept[Slot] = true;
                    ArraySlotStructure[Slot] = ChosenStructure;
                    ArraySlotBake[Slot] = null;
                }

                if (ArraySlotBake[Slot] != Bake)
                {
                    Upload(Device, Slot, Bake);
                }

                Vector3 Shift = ChunkOrigin.Near(ChosenStructure.OriginX, ChosenStructure.OriginY);
                Vector3 Corner = Shift + Bake.Volume.Origin;
                ArrayMin[BoundCount] = new Vector4(Corner, Bake.Volume.Step);
                ArraySize[BoundCount] = new Vector4(Bake.Volume.SizeX, Bake.Volume.SizeY, Bake.Volume.SizeZ, Slot * StructureLightBake.SlotY);
                ArrayInfo[BoundCount] = BakedLightParameters.Info(Bake, LampMaps.PlaceLamps(ChosenStructure, Shift));
                ArrayWallTint[BoundCount] = new Vector4(Bake.Volume.WallTint, 0f);
                DicVolumeByStructure.Add(ChosenStructure, BoundCount);
                BoundCount++;
            }

            LampMaps.SendTable();
        }

        // Doubles the slots until there are enough. The textures are made anew, and every bake goes up again.
        void GrowSlots(int LitCount)
        {
            if (LitCount <= SlotCount)
            {
                return;
            }

            while (SlotCount < LitCount)
            {
                SlotCount = Math.Min(SlotCount * 2, BakedLightParameters.MaxVolumes);
            }

            ReleaseSlots();
        }

        void ReleaseSlots()
        {
            for (int S = 0; S < ArraySlotBake.Length; S++)
            {
                ArraySlotBake[S] = null;
            }

            if (Light != null)
            {
                Light.Dispose();
                Aim.Dispose();
                SunLight.Dispose();
                Light = null;
            }
        }

        int SlotOf(Structure ChosenStructure)
        {
            return Array.IndexOf(ArraySlotStructure, ChosenStructure);
        }

        void Upload(GraphicsDevice Device, int Slot, StructureLightBake Bake)
        {
            if (Light == null)
            {
                int Depth = StructureLightBake.SlotY * SlotCount;
                Light = new Texture3D(Device, StructureLightBake.SlotX, StructureLightBake.SlotZ, Depth, false, SurfaceFormat.Color);
                Aim = new Texture3D(Device, StructureLightBake.SlotX, StructureLightBake.SlotZ, Depth, false, SurfaceFormat.Color);
                SunLight = new Texture3D(Device, StructureLightBake.SlotX, StructureLightBake.SlotZ, Depth, false, SurfaceFormat.Color);
            }

            LightingVolumeData Volume = Bake.Volume;
            int Front = Slot * StructureLightBake.SlotY;
            Light.SetData(0, 0, 0, Volume.SizeX, Volume.SizeZ, Front, Front + Volume.SizeY, Volume.ArrayLight, 0, Volume.ArrayLight.Length);
            Aim.SetData(0, 0, 0, Volume.SizeX, Volume.SizeZ, Front, Front + Volume.SizeY, Volume.ArrayAim, 0, Volume.ArrayAim.Length);
            if (Volume.ArraySun != null)
            {
                SunLight.SetData(0, 0, 0, Volume.SizeX, Volume.SizeZ, Front, Front + Volume.SizeY, Volume.ArraySun, 0, Volume.ArraySun.Length);
            }

            ArraySlotBake[Slot] = Bake;
        }

        public void Dispose()
        {
            if (Baker != null)
            {
                Baker.Dispose();
            }

            if (LampMaps != null)
            {
                LampMaps.Dispose();
            }

            ReleaseSlots();
            foreach (StructureLightmapTextures ActiveLightmap in DicLightmapByStructure.Values)
            {
                ActiveLightmap.Dispose();
            }
        }
    }
}
