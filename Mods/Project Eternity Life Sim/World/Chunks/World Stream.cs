using System;
using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class WorldStream
    {
        public static WorldSlot Slot;
        public static StructureWorld Structures;
        public static LotWorld Lots;
        public static readonly DungeonPlaces DungeonPlaces;
        public static readonly DistantResidents DistantResidents;
        public static readonly SharedPathMesh Paths;
        public static Dictionary<long, MapInfo> ByCoord;
        internal const float DetailPreviewReach = NavMapGameManager.DrawChunkRadius + 640f;

        // Keep nearby buildings at full detail independently of the character simulation radius.
        // How near the ground of a chunk has to be for its collision to be built. A smaller ground, in indices, is built when it is needed.
        const float GroundMeshReach = 96f * PracticeMath.UnitsPerMeter;
        const int SmallestPreparedGround = 24576;
        internal const float BuildingDetailReach = 32f * PracticeMath.UnitsPerMeter;
        internal const float BuildingReleaseReach = BuildingDetailReach + NavMapGameManager.SimReleaseRadius - NavMapGameManager.SimChunkRadius;

        public const float RoomOpenDistance = 96f;
        static readonly HashSet<MapInfo> ConsideredLandmarks;
        static readonly List<MapInfo> OpenLandmarkChunks;
        static readonly List<Structure> ListStructureToUnload;

        static HeaderRead PendingHeader;
        static ChunkFile.GroundRead PendingGround;
        static MapInfo GrowingChunk;
        static int GrowingRevision;
        static IEnumerator<int> GrowingRows;
        static float PreparationSeconds = 0.5f;


        sealed class HeaderRead
        {
            internal readonly WorldSlot Source;
            internal readonly int X;
            internal readonly int Z;
            internal readonly MapInfo Chunk;
            internal readonly System.Threading.Tasks.Task Reading;

            internal HeaderRead(WorldSlot Source, int X, int Z)
            {
                this.Source = Source;
                this.X = X;
                this.Z = Z;
                Chunk = CreateChunk(Source, X, Z);
                Reading = System.Threading.Tasks.Task.Run(Read);
            }

            void Read()
            {
                ReadHeader(Source, Chunk);
            }
        }

        static WorldStream()
        {
            DungeonPlaces = new DungeonPlaces();
            DistantResidents = new DistantResidents();
            Paths = new SharedPathMesh(new PathWorld());
            ByCoord = new Dictionary<long, MapInfo>();
            ConsideredLandmarks = new HashSet<MapInfo>();
            OpenLandmarkChunks = new List<MapInfo>();
            ListStructureToUnload = new List<Structure>();
        }


        public static long Key(int X, int Z)
        {
            return ((long)X << 32) ^ (uint)Z;
        }

        // The chunk reads in flight: one header read and one ground read run at a time.
        public static int CountPendingReads()
        {
            int Count = 0;
            if (PendingHeader != null)
            {
                Count++;
            }
            if (PendingGround != null)
            {
                Count++;
            }
            return Count;
        }

        public static void Start(NavMapGameManager Manager)
        {
            Start(Manager, WorldSlot.OpenOrCreate());
        }

        public static void Start(NavMapGameManager Manager, WorldSlot SelectedWorld)
        {
            LifeSimCharacterParams.UseRules(SelectedWorld.RulesPath);
            TerrainDigging.Reset();
            LifeSimLoadScreen.Report("Reading the save");
            if (PendingHeader != null)
            {
                FinishHeader();
            }
            Slot = SelectedWorld;
            Manager.Home.Entrances = Slot.Entrances;
            Manager.Clock.Weather = Slot.Weather;
            Slot.Clock = Manager.Clock;
            Slot.Logic.Start(Manager);
            SkyFade.Reset();
            if (PendingGround != null)
            {
                PendingGround.Reading.GetAwaiter().GetResult();
                PendingGround = null;
            }
            EndGrowth();
            PreparationSeconds = 0.5f;
            HorizonSheet.Load(Slot);
            RoadRibbon.Load(Slot);
            ByCoord = new Dictionary<long, MapInfo>();
            ForestCanopy.Load(Slot);
            LifeSimRenderResources.ResetForestBatches();
            TownMass.Reset();
            WaterDraw.ClearMeshes();
            WaterReflection.Reset();
            OpenLandmarkChunks.Clear();
            Structures = Manager.Structures;
            Structures.Reset();
            Lots = Manager.Lots;
            Lots.Reset();
            DungeonPlaces.Reset();
            DistantResidents.Reset();
            Paths.Reset();
            LocalPathQuery.ForgetApartGround();
            if (Manager.AllChunks == null)
            {
                Manager.AllChunks = new List<MapInfo>();
            }
            else
            {
                Manager.AllChunks.Clear();
            }

            ChunkCross.Maps = Manager.AllChunks;
            Manager.FarChunk = null;
            LifeSimLoadScreen.Report("Loading homes");
            LotFile.Load(Slot, Lots);
            LifeSimLoadScreen.Report("Loading buildings");
            StructureFile.Load(Slot, Structures, Lots);
            CliffModelFolder.DeleteUnusedFiles(Slot, Structures);
            LifeSimLoadScreen.Report("Loading the ground");
            MapInfo Root = ChunkAt(0, 0, true);
            Root.Physics = Manager.Physics;
            Manager.RootMapContainer = Root;
            float OriginX;
            if (Root.MapMapContainer != null)
            {
                OriginX = Root.MapMapContainer.OffsetX;
            }
            else
            {
                OriginX = 0f;
            }
            float OriginZ;
            if (Root.MapMapContainer != null)
            {
                OriginZ = Root.MapMapContainer.OffsetY;
            }
            else
            {
                OriginZ = 0f;
            }
            LoadAround(Manager, new Vector3(OriginX + 32f, 8f, OriginZ + 32f));
            LifeSimLoadScreen.Report("Opening the view");
            OpenView(Root);
            if (Root.MapMapContainer.ActiveMap != null)
            {
                Slot.ApplyClock(Root.MapMapContainer.ActiveMap);
            }
            LifeSimLoadScreen.Report("Opening the town");
            TownLife.Open(Slot, Manager);
            ChunkAt(Biomes.HighlandChunkX, 0, false);
            OreField.Tend(Manager);
        }

        static MapInfo CreateChunk(WorldSlot Source, int X, int Z)
        {
            MapInfo Chunk = new MapInfo(new MapContainer(X + "_" + Z, null), null, null);
            Chunk.Scatter = null;
            Chunk.ChunkX = X;
            Chunk.ChunkZ = Z;
            ChunkFile.Place(Source, Chunk);
            Source.LoadDroppedWeapons(Chunk);
            return Chunk;
        }

        static void ReadHeader(WorldSlot Source, MapInfo Chunk)
        {
            if (ChunkFile.Read(Source, Chunk, false, false))
            {
                return;
            }
            if (Source.Holds(Chunk.ChunkX, Chunk.ChunkZ))
            {
                throw new System.IO.FileNotFoundException("Chunk " + Chunk.ChunkX + "_" + Chunk.ChunkZ + " is inside the generated world but its file is gone.", Source.ChunkPath(Chunk.ChunkX, Chunk.ChunkZ));
            }
            Chunk.Kind = GroundKind.None;
            Chunk.HeaderReady = true;
            Chunk.Forest = new ForestRecipe();
        }

        internal static MapInfo GetDistantHeader(int X, int Z)
        {
            if (ByCoord.TryGetValue(Key(X, Z), out MapInfo ResidentChunk))
            {
                return ResidentChunk;
            }
            if (PendingHeader == null)
            {
                PendingHeader = new HeaderRead(Slot, X, Z);
            }
            return null;
        }

        static MapInfo FinishHeader()
        {
            HeaderRead Completed = PendingHeader;
            PendingHeader = null;
            Completed.Reading.GetAwaiter().GetResult();
            return Completed.Chunk;
        }

        public static MapInfo ChunkAt(int X, int Z, bool Body)
        {
            long Id = Key(X, Z);
            MapInfo Info;
            if (!ByCoord.TryGetValue(Id, out Info))
            {
                if (PendingHeader != null && PendingHeader.Source == Slot && PendingHeader.X == X && PendingHeader.Z == Z)
                {
                    Info = FinishHeader();
                }
                else
                {
                    Info = CreateChunk(Slot, X, Z);
                }
                if (Structures != null)
                {
                    Structures.Attach(Info);
                }

                if (Lots != null)
                {
                    Lots.Attach(Info);
                }

                ByCoord.Add(Id, Info);
                if (ChunkCross.Maps != null && !ChunkCross.Maps.Contains(Info))
                {
                    ChunkCross.Maps.Add(Info);
                }
            }

            if (!Info.HeaderReady)
            {
                LifeSimPassTimings.BeginUpdatePass(LifeSimPassTimings.Passes.ChunkHeader);
                ReadHeader(Slot, Info);
                LifeSimPassTimings.EndUpdatePass();
            }

            bool FreshBody = false;
            if (Body && !Info.BodyReady && Info.Kind != GroundKind.None)
            {
                FinishGroundRead(Info);
                if (!Info.BodyReady)
                {
                    LifeSimPassTimings.BeginUpdatePass(LifeSimPassTimings.Passes.ChunkBody);
                    ChunkFile.Read(Slot, Info, true, false);
                    if (Info.Heights != null && Info.Water.Count > 0)
                    {
                        WaterDraw.Prepare(Info.Water, Info.Heights);
                    }

                    LifeSimPassTimings.EndUpdatePass();
                }
                FreshBody = Info.Kind == GroundKind.Heightmap && Info.Heights != null;
            }

            // A road trip may already have read the heights. Trees and the weld still wait for a real body open.
            if (Body && Info.Kind == GroundKind.Heightmap && Info.Heights != null && Info.Scatter == null)
            {
                if (GrowingChunk == Info)
                {
                    EndGrowth();
                }
                WeldGround(Info);
                LifeSimPassTimings.BeginUpdatePass(LifeSimPassTimings.Passes.ForestFill);
                ForestScatter.Fill(Info);
                LifeSimPassTimings.EndUpdatePass();
            }
            else if (FreshBody)
            {
                WeldGround(Info);
            }

            DungeonPlace GroundPlace = null;
            if (Info.Kind == GroundKind.None)
            {
                GroundPlace = DungeonPlaces.GetPlaceOn(Info.ChunkX, Info.ChunkZ, Slot.ChunkSize);
            }

            // An open floor lays its ground as soon as the chunk is near, so that its trees have the time to grow.
            if (GroundPlace != null && (Body || GroundPlace.Landscape != null))
            {
                // The ground under a dungeon is land: people cross from one chunk to the next on it. It has no file to read.
                Info.Kind = GroundKind.Heightmap;
                GroundPlace.LayGround(Info, Slot);
                Info.BodyReady = true;
            }
            else if (Body && Info.Kind == GroundKind.None && Info.Heights == null)
            {
                Info.Heights = HeightField.Create(Slot.ChunkSize, Slot.Spacing, 0f);
            }

            LinkNeighbors(Info);
            return Info;
        }

        /// <summary>
        /// Reads one chunk's height samples so a road trip can walk it. Trees, physics, and townspeople stay asleep until streaming asks for the body.
        /// </summary>
        public static MapInfo Survey(int X, int Z)
        {
            if (Slot == null || !Slot.Holds(X, Z))
            {
                return null;
            }

            MapInfo Info = ChunkAt(X, Z, false);
            if (Info == null || Info.Kind == GroundKind.None)
            {
                return null;
            }

            if (!Info.BodyReady)
            {
                FinishGroundRead(Info);
                if (!Info.BodyReady && !ChunkFile.Read(Slot, Info, true, false))
                {
                    return null;
                }

                WeldGround(Info);
            }

            if (Info.Heights == null)
            {
                return null;
            }
            else
            {
                return Info;
            }
        }

        static void LinkNeighbors(MapInfo Info)
        {
            ChunkRing.Border(Info, Neighbor(Info, 1, 0));
            ChunkRing.Border(Info, Neighbor(Info, -1, 0));
            ChunkRing.Border(Info, Neighbor(Info, 0, 1));
            ChunkRing.Border(Info, Neighbor(Info, 0, -1));
        }

        internal static void WeldGround(MapInfo Info)
        {
            LifeSimPassTimings.BeginUpdatePass(LifeSimPassTimings.Passes.ChunkWeld);
            WeldOne(Info);
            WeldOne(Neighbor(Info, 1, 0));
            WeldOne(Neighbor(Info, -1, 0));
            WeldOne(Neighbor(Info, 0, 1));
            WeldOne(Neighbor(Info, 0, -1));
            LifeSimPassTimings.EndUpdatePass();
        }

        static void WeldOne(MapInfo Info)
        {
            if (Info == null || Info.Heights == null)
            {
                return;
            }

            WeldSide(Info, 1, 0, 0);
            WeldSide(Info, -1, 0, 1);
            WeldSide(Info, 0, 1, 2);
            WeldSide(Info, 0, -1, 3);
        }

        static MapInfo Neighbor(MapInfo Info, int DX, int DZ)
        {
            if (Info == null)
            {
                return null;
            }

            MapInfo Other;
            if (!ByCoord.TryGetValue(Key(Info.ChunkX + DX, Info.ChunkZ + DZ), out Other))
            {
                return null;
            }

            return Other;
        }

        static void WeldSide(MapInfo Info, int DX, int DZ, int Side)
        {
            MapInfo Other;
            if (!ByCoord.TryGetValue(Key(Info.ChunkX + DX, Info.ChunkZ + DZ), out Other) || Other.Heights == null)
            {
                return;
            }

            if (Info.Heights.Spacing < Other.Heights.Spacing)
            {
                JoinFinerGround(Info, Other, Side);
            }
            else if (Info.Heights.Spacing > Other.Heights.Spacing)
            {
                JoinFinerGround(Other, Info, Side ^ 1);
            }
            else
            {
                Info.Heights.Weld(Other.Heights, Side);
            }
        }

        // The ground with the closer samples follows the border of the other one.
        static void JoinFinerGround(MapInfo Finer, MapInfo Coarser, int Side)
        {
            if (Finer.Heights.FitCoarserSide(Coarser.Heights, Side))
            {
                Finer.Heights.RebuildStamped();
                Submit(Finer);
            }

            Finer.Heights.WeldCoarserSide(Coarser.Heights, Side);
        }

        static void LoadAround(NavMapGameManager Manager, Vector3 Eye)
        {
            if (Slot == null || Slot.ChunkSize < 1f)
            {
                return;
            }

            float Size = Slot.ChunkSize;
            float BodyReach = NavMapGameManager.DrawChunkRadius;
            float HeaderReach = BodyReach + Size;
            int MinX = (int)Math.Floor((Eye.X - HeaderReach) / Size);
            int MaxX = (int)Math.Floor((Eye.X + HeaderReach) / Size);
            int MinZ = (int)Math.Floor((Eye.Z - HeaderReach) / Size);
            int MaxZ = (int)Math.Floor((Eye.Z + HeaderReach) / Size);
            List<Point> ListCells = new List<Point>();
            List<bool> ListBodies = new List<bool>();
            for (int Z = MinZ; Z <= MaxZ; Z++)
            {
                for (int X = MinX; X <= MaxX; X++)
                {
                    float Distance = DistanceToChunk(Eye, X, Z, Size);
                    if (Distance > HeaderReach)
                    {
                        continue;
                    }

                    ListCells.Add(new Point(X, Z));
                    ListBodies.Add(Distance <= BodyReach);
                }
            }

            int Total = ListCells.Count;
            if (Total > 0)
            {
                LifeSimLoadScreen.Report("Loading chunks", 0, Total);
            }
            for (int C = 0; C < Total; C++)
            {
                MapInfo Info = ChunkAt(ListCells[C].X, ListCells[C].Y, ListBodies[C]);
                if (Manager != null)
                {
                    Info.Physics = Manager.Physics;
                }

                LifeSimLoadScreen.Report("Loading chunks", C + 1, Total);
            }
        }

        static float DistanceToChunk(Vector3 Eye, int X, int Z, float Size)
        {
            float ChunkMinX = X * Size;
            float ChunkMinZ = Z * Size;
            float DX = Eye.X - MathHelper.Clamp(Eye.X, ChunkMinX, ChunkMinX + Size);
            float DZ = Eye.Z - MathHelper.Clamp(Eye.Z, ChunkMinZ, ChunkMinZ + Size);
            return (float)Math.Sqrt(DX * DX + DZ * DZ);
        }

        public static void OpenView(MapInfo Info)
        {
            if (Info == null || Info.MapMapContainer == null || Info.ViewReady)
            {
                return;
            }

            if (Info.Kind == GroundKind.Grid && !string.IsNullOrEmpty(Info.GridPath))
            {
                LifeSimMap Grid = new LifeSimMap(Info.GridPath, new GameModeInfo());
                Grid.Chunk = Info;
                Info.MapMapContainer.ActiveMap = Grid;
                Grid.Load();
                Grid.Init();
                Grid.TogglePreview(true);
                if (Slot != null)
                {
                    Slot.ApplyClock(Grid);
                }

                Info.ViewReady = true;
                return;
            }

            if (Info.Forest == null)
            {
                Info.Forest = new ForestRecipe();
            }

            Submit(Info);
            if (Info.Kind == GroundKind.Mesh)
            {
                MeshChunk.Ensure(Info, 0f);
            }

            Info.ViewReady = true;
        }

        // Builds in the background the collision of the grounds the players come near, so the frame that wakes a chunk doesn't wait for it.
        public static void PrepareGroundMeshes(PhysicsManager Physics, IList<Vector3> Eyes)
        {
            foreach (MapInfo ActiveChunk in ByCoord.Values)
            {
                if (ActiveChunk.MapMapContainer == null || ActiveChunk.Heights == null || ActiveChunk.Heights.PhysicsIndices == null
                    || ActiveChunk.Heights.PhysicsIndices.Length < SmallestPreparedGround)
                {
                    continue;
                }

                bool IsNear = NavMapGameManager.ChunkDistance(ActiveChunk, Eyes) <= GroundMeshReach;
                if (!IsNear || Physics.HoldsChunk(ActiveChunk))
                {
                    ActiveChunk.GroundMesh = null;
                }
                else if (ActiveChunk.GroundMesh == null || !ActiveChunk.GroundMesh.IsMadeFrom(ActiveChunk.Heights))
                {
                    ActiveChunk.GroundMesh = new PreparedGroundMesh(ActiveChunk.Heights);
                }
            }
        }

        public static void Submit(MapInfo Info)
        {
            if (Info == null || Info.Physics == null)
            {
                return;
            }

            Vector3 Shift = SimOrigin.Shift(Info);
            Info.Physics.ClearChunkMeshes(Info);
            if (Info.Heights != null && Info.Heights.PhysicsVertices != null && Info.Heights.PhysicsIndices != null && Info.Heights.PhysicsIndices.Length >= 3)
            {
                if (Info.GroundMesh != null && Info.GroundMesh.IsMadeFrom(Info.Heights))
                {
                    Info.Physics.AddPreparedGround(Info, Info.GroundMesh, Shift);
                }
                else
                {
                    Info.Physics.AddChunkMesh(Info, Info.Heights.PhysicsVertices, Info.Heights.PhysicsIndices, Shift);
                }
            }

            if (Info.MeshVertices != null && Info.MeshIndices != null && Info.MeshIndices.Length >= 3)
            {
                Info.Physics.AddChunkMesh(Info, Info.MeshVertices, Info.MeshIndices, Shift);
            }
        }

        public static void Gather(NavMapGameManager Manager, HashSet<MapInfo> Keep, IList<Vector3> Eyes)
        {
            Gather(Manager.Physics, Keep, Eyes);
        }

        static void EndGrowth()
        {
            if (GrowingRows != null)
            {
                GrowingRows.Dispose();
            }
            GrowingRows = null;
            GrowingChunk = null;
        }

        internal static void BeforeWrite(WorldSlot Destination, MapInfo EditedChunk)
        {
            if (PendingHeader != null && PendingHeader.Source.Folder == Destination.Folder && PendingHeader.X == EditedChunk.ChunkX && PendingHeader.Z == EditedChunk.ChunkZ)
            {
                FinishHeader();
            }
            if (PendingGround != null && Slot.Folder == Destination.Folder && PendingGround.Target.ChunkX == EditedChunk.ChunkX && PendingGround.Target.ChunkZ == EditedChunk.ChunkZ)
            {
                PendingGround.Reading.GetAwaiter().GetResult();
                PendingGround = null;
            }
        }

        internal static float GetDetailCoverage(float Distance)
        {
            return MathHelper.SmoothStep(0f, 1f, (DetailPreviewReach - Distance) / (DetailPreviewReach - 512f));
        }

        internal static void DetailPrepared(MapInfo Info)
        {
            if (Info.PreparationStarted != 0)
            {
                long Elapsed = System.Diagnostics.Stopwatch.GetTimestamp() - Info.PreparationStarted;
                float Seconds = Convert.ToSingle(Elapsed) / System.Diagnostics.Stopwatch.Frequency;
                PreparationSeconds = MathHelper.Clamp(PreparationSeconds * 0.75f + Seconds * 0.25f, 0.4f, 2f);
                Info.PreparationStarted = 0;
            }
        }

        static void FinishGroundRead(MapInfo Info)
        {
            if (PendingGround == null || PendingGround.Target != Info)
            {
                return;
            }
            ChunkFile.GroundRead Completed = PendingGround;
            PendingGround = null;
            if (!Info.BodyReady)
            {
                LifeSimPassTimings.BeginUpdatePass(LifeSimPassTimings.Passes.ChunkBody);
                Completed.Publish();
                LifeSimPassTimings.EndUpdatePass();
            }
        }

        public static void Gather(PhysicsManager Physics, HashSet<MapInfo> Keep, IList<Vector3> Eyes)
        {
            Gather(Physics, Keep, Eyes, null);
        }

        internal static void Gather(PhysicsManager Physics, HashSet<MapInfo> Keep, IList<Vector3> Eyes, IList<Vector3> Velocities)
        {
            if (Slot == null || Eyes == null)
            {
                return;
            }

            if (PendingHeader != null && PendingHeader.Reading.IsCompleted)
            {
                if (PendingHeader.Source == Slot && !ByCoord.ContainsKey(Key(PendingHeader.X, PendingHeader.Z)))
                {
                    ChunkAt(PendingHeader.X, PendingHeader.Z, false);
                }
                else
                {
                    FinishHeader();
                }
            }
            float BodyReach = NavMapGameManager.DrawChunkRadius;
            float HeaderReach = BodyReach + Slot.ChunkSize;
            if (PendingGround != null && PendingGround.Reading.IsCompleted)
            {
                MapInfo Prepared = PendingGround.Target;
                if (ByCoord.TryGetValue(Key(Prepared.ChunkX, Prepared.ChunkZ), out MapInfo Current) && Current == Prepared)
                {
                    FinishGroundRead(Prepared);
                    WeldGround(Prepared);
                }
                else
                {
                    PendingGround = null;
                }
            }
            float BestDistance = float.MaxValue;
            MapInfo UpcomingGround = null;
            ConsideredLandmarks.Clear();
            for (int O = OpenLandmarkChunks.Count - 1; O >= 0; O--)
            {
                MapInfo Info = OpenLandmarkChunks[O];
                ConsideredLandmarks.Add(Info);
                if (!ConsiderLandmarks(Info, Eyes, Keep))
                {
                    OpenLandmarkChunks.RemoveAt(O);
                }
            }

            for (int E = 0; E < Eyes.Count; E++)
            {
                Vector3 Eye = Eyes[E];
                Vector3 Lead = Vector3.Zero;
                if (Velocities != null)
                {
                    Lead = Velocities[E] * (PreparationSeconds + 0.5f);
                    float Length = Lead.Length();
                    float Maximum = Slot.ChunkSize * 0.4f;
                    if (Length > Maximum)
                    {
                        Lead *= Maximum / Length;
                    }
                }
                float SideMargin = Math.Min(Slot.ChunkSize * 0.15f, 160f + Lead.Length() * 0.55f);
                int MinX = (int)Math.Floor((Eye.X - HeaderReach) / Slot.ChunkSize);
                int MaxX = (int)Math.Floor((Eye.X + HeaderReach) / Slot.ChunkSize);
                int MinZ = (int)Math.Floor((Eye.Z - HeaderReach) / Slot.ChunkSize);
                int MaxZ = (int)Math.Floor((Eye.Z + HeaderReach) / Slot.ChunkSize);
                for (int Z = MinZ; Z <= MaxZ; Z++)
                {
                    for (int X = MinX; X <= MaxX; X++)
                    {
                        float Distance = DistanceToChunk(Eye, X, Z, Slot.ChunkSize);
                        if (Distance > HeaderReach)
                        {
                            continue;
                        }

                        bool Body = Distance <= BodyReach;
                        // Distant headers can arrive on a later update. Immediate body and survey requests still get the authoritative chunk.
                        MapInfo Info;
                        if (Body)
                        {
                            Info = ChunkAt(X, Z, true);
                        }
                        else
                        {
                            Info = GetDistantHeader(X, Z);
                            if (Info == null)
                            {
                                continue;
                            }
                        }
                        Info.Physics = Physics;
                        if (Body)
                        {
                            Keep.Add(Info);
                            if (Info.Kind == GroundKind.Mesh)
                            {
                                MeshChunk.Ensure(Info, Eye.Y);
                            }
                        }
                        else if (Info.Kind == GroundKind.Heightmap && Info.Scatter == null && (Slot.Holds(X, Z) || Info.Landscape != null))
                        {
                            float Projected = DistanceToChunk(Eye + Lead, X, Z, Slot.ChunkSize);
                            float Priority = Math.Min(Distance, Projected);
                            if (Priority < BodyReach + SideMargin && Priority < BestDistance)
                            {
                                BestDistance = Priority;
                                UpcomingGround = Info;
                            }
                        }

                        if (ConsideredLandmarks.Add(Info))
                        {
                            if (ConsiderLandmarks(Info, Eyes, Keep))
                            {
                                OpenLandmarkChunks.Add(Info);
                            }
                        }
                    }
                }
            }
            if (UpcomingGround == null)
            {
                UpcomingGround = DistantResidents.GetGroundToPrepare();
            }

            // Prepare at most one stage per update. Views and physics still open at their normal distances.
            if (UpcomingGround != null && UpcomingGround.Scatter == null)
            {
                if (UpcomingGround.BodyReady)
                {
                    if (GrowingChunk != UpcomingGround || GrowingRevision != UpcomingGround.Heights.SurfaceRevision)
                    {
                        EndGrowth();
                        WeldGround(UpcomingGround);
                        GrowingChunk = UpcomingGround;
                        GrowingRevision = UpcomingGround.Heights.SurfaceRevision;
                        GrowingRows = ForestScatter.Grow(UpcomingGround).GetEnumerator();
                    }
                    LifeSimPassTimings.BeginUpdatePass(LifeSimPassTimings.Passes.ForestFill);
                    long Start = System.Diagnostics.Stopwatch.GetTimestamp();
                    do
                    {
                        if (!GrowingRows.MoveNext())
                        {
                            EndGrowth();
                            break;
                        }
                    }
                    while (System.Diagnostics.Stopwatch.GetTimestamp() - Start < System.Diagnostics.Stopwatch.Frequency / 1000);
                    LifeSimPassTimings.EndUpdatePass();
                    if (UpcomingGround.Scatter != null && GameScreen.GraphicsDevice != null && ForestCanopy.HasSavedTrees(UpcomingGround))
                    {
                        LifeSimPassTimings.BeginUpdatePass(LifeSimPassTimings.Passes.ForestPrepare);
                        LifeSimRenderResources.Get(GameScreen.GraphicsDevice).Forest.Prepare(GameScreen.GraphicsDevice, UpcomingGround);
                        LifeSimPassTimings.EndUpdatePass();
                    }
                }
                else if (PendingGround == null)
                {
                    UpcomingGround.PreparationStarted = System.Diagnostics.Stopwatch.GetTimestamp();
                    PendingGround = new ChunkFile.GroundRead(Slot, UpcomingGround);
                }
            }
        }

        public static void StreamStructures(IList<Vector3> Eyes)
        {
            if (Slot == null || Structures == null || Eyes == null)
            {
                return;
            }

            ListStructureToUnload.Clear();
            foreach (Structure ActiveStructure in Structures.Structures)
            {
                if (ActiveStructure.Lot == null)
                {
                    continue;
                }

                float Distance = float.MaxValue;
                BoundingBox Bounds = ActiveStructure.Bounds;
                foreach (Vector3 CameraPosition in Eyes)
                {
                    float X;
                    if (CameraPosition.X < Bounds.Min.X)
                    {
                        X = Bounds.Min.X;
                    }
                    else
 if (CameraPosition.X > Bounds.Max.X)
                        {
                            X = Bounds.Max.X;
                        }
                        else
                        {
                            X = CameraPosition.X;
                        }
                    float Y;
                    if (CameraPosition.Z < Bounds.Min.Y)
                    {
                        Y = Bounds.Min.Y;
                    }
                    else
 if (CameraPosition.Z > Bounds.Max.Y)
                        {
                            Y = Bounds.Max.Y;
                        }
                        else
                        {
                            Y = CameraPosition.Z;
                        }
                    float DX = CameraPosition.X - X;
                    float DY = CameraPosition.Z - Y;
                    Distance = Math.Min(Distance, (float)Math.Sqrt(DX * DX + DY * DY));
                }

                if (Distance <= BuildingDetailReach)
                {
                    ActiveStructure.IsFarFromPlayers = false;
                }
                else if (Distance >= BuildingReleaseReach)
                {
                    ActiveStructure.IsFarFromPlayers = true;
                }

                bool IsAmongResidents = DistantResidents.IsAmongResidents(ActiveStructure);
                if (!ActiveStructure.PiecesLoaded && (Distance < BuildingReleaseReach || IsAmongResidents))
                {
                    LifeSimPassTimings.BeginUpdatePass(LifeSimPassTimings.Passes.StructurePieces);
                    if (Distance <= NavMapGameManager.SimChunkRadius)
                    {
                        StructureFile.LoadPieces(Slot, Structures, ActiveStructure);
                    }
                    else
                    {
                        StructureFile.BeginPieceRead(Slot, ActiveStructure);
                        if ((Distance <= BuildingDetailReach || IsAmongResidents) && ActiveStructure.PieceRead.IsCompleted)
                        {
                            StructureFile.LoadPieces(Slot, Structures, ActiveStructure);
                        }
                    }
                    LifeSimPassTimings.EndUpdatePass();
                }
                else if (IsAmongResidents)
                {
                    continue;
                }
                else if (Distance >= BuildingReleaseReach && ActiveStructure.PieceRead != null && ActiveStructure.PieceRead.IsCompleted)
                {
                    ActiveStructure.PieceRead = null;
                }
                else if (Distance >= BuildingReleaseReach && ActiveStructure.PiecesLoaded && ActiveStructure.EditorViewCount == 0 && ActiveStructure.Revision == ActiveStructure.SavedRevision)
                {
                    ListStructureToUnload.Add(ActiveStructure);
                }
            }

            if (ListStructureToUnload.Count == 0)
            {
                return;
            }

            LifeSimPassTimings.BeginUpdatePass(LifeSimPassTimings.Passes.StructurePieces);
            foreach (Structure StructureToUnload in ListStructureToUnload)
            {
                if (GameScreen.GraphicsDevice != null)
                {
                    LifeSimRenderResources.Get(GameScreen.GraphicsDevice).LeftPlaceModels.NotePlace(StructureToUnload);
                }

                Structures.UnloadPieces(StructureToUnload);
            }
            LifeSimPassTimings.EndUpdatePass();
        }

        static bool ConsiderLandmarks(MapInfo Info, IList<Vector3> Eyes, HashSet<MapInfo> Keep)
        {
            if (Info.Landmarks == null)
            {
                return false;
            }

            bool AnyOpen = false;
            Vector3 Shift = ChunkOrigin.Shift(Info);
            for (int L = 0; L < Info.Landmarks.Count; L++)
            {
                LandmarkHeader Landmark = Info.Landmarks[L];
                Vector3 Min = Landmark.Min + Shift;
                Vector3 Max = Landmark.Max + Shift;
                bool LandmarkOpen = false;
                for (int E = 0; E < Eyes.Count; E++)
                {
                    if (DistanceToBox(Eyes[E], Min, Max) <= Slot.GroundRadius)
                    {
                        LandmarkOpen = true;
                        break;
                    }
                }

                Landmark.MeshOpen = LandmarkOpen;
                if (LandmarkOpen)
                {
                    AnyOpen = true;
                    Keep.Add(Info);
                }

                if (Landmark.Rooms == null)
                {
                    continue;
                }

                for (int R = 0; R < Landmark.Rooms.Count; R++)
                {
                    RoomHeader Room = Landmark.Rooms[R];
                    Vector3 RoomMin = Room.Min + Shift;
                    Vector3 RoomMax = Room.Max + Shift;
                    bool Open = false;
                    for (int E = 0; E < Eyes.Count; E++)
                    {
                        if (DistanceToBox(Eyes[E], Min, Max) <= Slot.GroundRadius && DistanceToBox(Eyes[E], RoomMin, RoomMax) <= RoomOpenDistance)
                        {
                            Open = true;
                            break;
                        }
                    }

                    if (Open && !Room.PropsOpen)
                    {
                        ChunkFile.ReadRoomProps(Slot, Info, Room);
                        AdoptProps(Info, Room.Props, true);
                    }
                    else if (!Open && Room.PropsOpen)
                    {
                        AdoptProps(Info, Room.Props, false);
                        Room.PropsOpen = false;
                    }

                    AnyOpen |= Room.PropsOpen;
                }
            }

            return AnyOpen;
        }

        static void AdoptProps(MapInfo Info, List<FurnitureItem> Props, bool Add)
        {
            if (Props == null)
            {
                return;
            }

            for (int P = 0; P < Props.Count; P++)
            {
                FurnitureItem Prop = Props[P];
                if (Prop == null)
                {
                    continue;
                }

                Prop.RoomProp = true;
                if (Add)
                {
                    if (!Info.LooseFurniture.Contains(Prop))
                    {
                        Info.LooseFurniture.Add(Prop);
                    }
                }
                else
                {
                    Info.LooseFurniture.Remove(Prop);
                }
            }
        }

        public static float DistanceToBox(Vector3 Point, Vector3 Min, Vector3 Max)
        {
            float X;
            if (Point.X < Min.X)
            {
                X = Min.X;
            }
            else
 if (Point.X > Max.X)
                {
                    X = Max.X;
                }
                else
                {
                    X = Point.X;
                }
            float Y;
            if (Point.Y < Min.Y)
            {
                Y = Min.Y;
            }
            else
 if (Point.Y > Max.Y)
                {
                    Y = Max.Y;
                }
                else
                {
                    Y = Point.Y;
                }
            float Z;
            if (Point.Z < Min.Z)
            {
                Z = Min.Z;
            }
            else
 if (Point.Z > Max.Z)
                {
                    Z = Max.Z;
                }
                else
                {
                    Z = Point.Z;
                }
            float DX = Point.X - X;
            float DY = Point.Y - Y;
            float DZ = Point.Z - Z;
            return (float)Math.Sqrt(DX * DX + DY * DY + DZ * DZ);
        }

        /// <summary>
        /// Records lot edits for autosave when the lots belong to the open slot.
        /// </summary>
        internal static void QueueLotsSave(LotWorld World)
        {
            if (Slot == null || World == null || World != Lots)
            {
                return;
            }

            Slot.LotsNeedSave = true;
        }

        internal static void UpdateDroppedWeapons(MapInfo Info)
        {
            if (Slot != null && ByCoord.TryGetValue(Key(Info.ChunkX, Info.ChunkZ), out MapInfo ResidentChunk) && ResidentChunk == Info)
            {
                Slot.UpdateDroppedWeapons(Info);
            }
        }

        internal static void QueueChunkSave(MapInfo Info)
        {
            if (Slot != null && Info != null && Info.TerrainSlot == Slot)
            {
                Slot.SetEditedChunk.Add(Info);
            }
        }

        internal static void QueueWildStructureSave(Structure EditedStructure)
        {
            if (Slot != null && Structures == EditedStructure.World && EditedStructure.StorageChunkX.HasValue && EditedStructure.StorageChunkZ.HasValue)
            {
                QueueChunkSave(ChunkAt(EditedStructure.StorageChunkX.Value, EditedStructure.StorageChunkZ.Value, true));
            }
        }

        internal static string SaveWorld()
        {
            if (Slot == null)
            {
                return string.Empty;
            }

            try
            {
                List<string> ListSavedPath = GetSavedFiles();
                WorldSaveJournal.Keep(Slot, ListSavedPath);
                foreach (MapInfo EditedChunk in Slot.SetEditedChunk)
                {
                    WriteChunk(EditedChunk);
                }

                if (TownLife.Slot == Slot)
                {
                    TownLife.Capture();
                }
                HorizonSheet.WritePending(Slot);
                if (Structures != null)
                {
                    StructureFile.Save(Slot, Structures, null);
                }
                if (Lots != null)
                {
                    LotFile.Save(Slot, Lots);
                    if (Slot.LotsNeedSave)
                    {
                        Slot.DropCanopy();
                    }
                }
                if (Slot.RoadsNeedSave)
                {
                    RoadRibbon.Write(Slot);
                }
                Slot.Write();
                Slot.DropUnchangedFiles(ListSavedPath);
                WorldSaveJournal.Discard(Slot);
                Slot.RoadsNeedSave = false;
                Slot.SetEditedChunk.Clear();
                Slot.LotsNeedSave = false;
                Slot.CatalogLinksNeedSave = false;
                Slot.LogicNeedsSave = false;
                Slot.LooksNeedSave = false;
                Slot.SavedWeatherRevision = Slot.Weather.ZoneRevision;
                return string.Empty;
            }
            catch (Exception Error) when (Error is IOException || Error is UnauthorizedAccessException || Error is OverflowException)
            {
                return "Could not save the world. " + Error.Message;
            }
        }

        // The authored files SaveWorld rewrites or deletes. The forest canopy and the horizon are caches rebuilt from them.
        static List<string> GetSavedFiles()
        {
            List<string> ListSavedPath = new List<string>();
            foreach (MapInfo EditedChunk in Slot.SetEditedChunk)
            {
                ListSavedPath.Add(Slot.ChunkPath(EditedChunk.ChunkX, EditedChunk.ChunkZ));
            }
            if (Structures != null && Directory.Exists(Slot.StructureFolder))
            {
                ListSavedPath.AddRange(Directory.GetFiles(Slot.StructureFolder));
            }
            if (Structures != null && Slot.OriginalFolder.Length > 0)
            {
                // A saved game does not hold these files before its first change to them.
                ListSavedPath.Add(Slot.StructureIndexPath);
                foreach (Structure SavedStructure in Structures.Structures)
                {
                    if (SavedStructure.PiecesLoaded && SavedStructure.SavedRevision != SavedStructure.Revision)
                    {
                        ListSavedPath.Add(Slot.StructurePath(SavedStructure.Id));
                    }
                }
            }
            ListSavedPath.Add(Slot.LotsPath);
            ListSavedPath.Add(Slot.RoadsPath);
            ListSavedPath.Add(Slot.CitiesPath);
            ListSavedPath.Add(Path.Combine(Slot.Folder, "world.bin"));
            return ListSavedPath;
        }

        public static void Save(MapInfo Info)
        {
            if (Slot == null || Info == null)
            {
                return;
            }

            WriteChunk(Info);
            HorizonSheet.WritePending(Slot);
            if (Structures != null)
            {
                StructureFile.Save(Slot, Structures, Info);
            }

            if (Lots != null)
            {
                LotFile.Save(Slot, Lots);
            }
            Slot.SetEditedChunk.Remove(Info);
        }

        private static void WriteChunk(MapInfo Info)
        {
            if (Info.Kind == GroundKind.None && Info.Heights != null)
            {
                Info.Kind = GroundKind.Heightmap;
            }
            ChunkFile.Write(Slot, Info, true);
            ForestCanopy.UpdateSavedClearance(Slot, Info);
            HorizonSheet.UpdateSavedGround(Slot, Info);
        }

        /// <summary>
        /// Drops chunks outside the neighborhood around the eyes. Awake chunks, the origin, and the far sentinel stay.
        /// Forest buffers and grass for a dropped chunk are released here. The next visit reads the file again.
        /// </summary>
        public static void ForgetOutside(IList<Vector3> Eyes, ICollection<MapInfo> Held, IList<MapInfo> Idle, PhysicsManager Physics, MapInfo Root, MapInfo Far)
        {
            if (Slot == null || Slot.ChunkSize < 1f || Eyes == null || Eyes.Count == 0 || ByCoord.Count == 0)
            {
                return;
            }

            float Reach = Math.Max(NavMapGameManager.DrawChunkRadius, Slot.GroundRadius) + Slot.ChunkSize * 2f;
            List<MapInfo> ListDrop = new List<MapInfo>();
            foreach (MapInfo LoadedChunk in ByCoord.Values)
            {
                if (LoadedChunk == null || LoadedChunk == Root || LoadedChunk == Far || LoadedChunk.EditorPropViews > 0 || TerrainDigging.Retains(LoadedChunk) || Slot.SetEditedChunk.Contains(LoadedChunk)
                    || (Held != null && Held.Contains(LoadedChunk)))
                {
                    continue;
                }

                // Gathering and the Highland Road use this header even while its terrain and vegetation are unloaded.
                if (LoadedChunk.ChunkX == Biomes.HighlandChunkX && LoadedChunk.ChunkZ == 0 && !LoadedChunk.BodyReady && LoadedChunk.Heights == null)
                {
                    continue;
                }

                if (LoadedChunk.People != null && LoadedChunk.People.Count > 0)
                {
                    continue;
                }

                if (DistantResidents.IsSurrounding(LoadedChunk))
                {
                    continue;
                }

                if (NearAny(LoadedChunk, Eyes, Reach))
                {
                    continue;
                }

                ListDrop.Add(LoadedChunk);
            }

            for (int D = 0; D < ListDrop.Count; D++)
            {
                Forget(ListDrop[D], Physics, Idle);
            }
        }

        static bool NearAny(MapInfo Info, IList<Vector3> Eyes, float Reach)
        {
            for (int E = 0; E < Eyes.Count; E++)
            {
                if (DistanceToChunk(Eyes[E], Info.ChunkX, Info.ChunkZ, Slot.ChunkSize) <= Reach)
                {
                    return true;
                }
            }

            return false;
        }

        static void Forget(MapInfo Info, PhysicsManager Physics, IList<MapInfo> Idle)
        {
            if (GrowingChunk == Info)
            {
                EndGrowth();
            }
            LifeSimRenderResources.ForgetForestChunk(Info);
            WaterDraw.Forget(Info.Water);
            GrassDraw.Forget(Info);
            PhysicsManager World;

            if (Physics != null)
            {
                World = Physics;
            }
            else
            {
                World = Info.Physics;
            }
            if (World != null)
            {
                World.DetachChunk(Info);
            }

            Unlink(Info);
            ByCoord.Remove(Key(Info.ChunkX, Info.ChunkZ));
            if (ChunkCross.Maps != null)
            {
                ChunkCross.Maps.Remove(Info);
            }

            if (Idle != null)
            {
                Idle.Remove(Info);
            }

            OpenLandmarkChunks.Remove(Info);
            // The content owner retains the shared GPU model; this chunk only drops its reference.
            Info.MeshModel = null;

            Info.Heights = null;
            Info.Landscape = null;
            Info.ListDroppedWeapon.Clear();
            Info.Scatter = null;
            Info.Treeline = null;
            Info.MeshVertices = null;
            Info.MeshIndices = null;
            Info.BodyReady = false;
            Info.HeaderReady = false;
            Info.ViewReady = false;
        }

        static void Unlink(MapInfo Info)
        {
            List<MapInfo> ListOthers = new List<MapInfo>();
            if (Info.DicNeighbourByName != null)
            {
                foreach (MapInfo NeighbourChunk in Info.DicNeighbourByName.Values)
                {
                    if (NeighbourChunk != null && NeighbourChunk != Info)
                    {
                        ListOthers.Add(NeighbourChunk);
                    }
                }
            }

            if (Info.ListLink != null)
            {
                for (int L = 0; L < Info.ListLink.Count; L++)
                {
                    MapInfo Other = OtherSide(Info.ListLink[L], Info);
                    if (Other != null && !ListOthers.Contains(Other))
                    {
                        ListOthers.Add(Other);
                    }
                }
            }

            for (int O = 0; O < ListOthers.Count; O++)
            {
                Strip(ListOthers[O], Info);
            }

            if (Info.ListLink != null)
            {
                Info.ListLink.Clear();
            }

            if (Info.DicNeighbourByName != null)
            {
                Info.DicNeighbourByName.Clear();
            }

            if (Info.ListConnectedMapByName != null)
            {
                Info.ListConnectedMapByName.Clear();
            }
        }

        static MapInfo OtherSide(ChunkHop Link, MapInfo Info)
        {
            if (Link == null)
            {
                return null;
            }

            if (Link.FromChunk == Info)
            {
                if (Link.ToChunk == Info)
                {
                    return null;
                }
                else
                {
                    return Link.ToChunk;
                }
            }

            if (Link.ToChunk == Info)
            {
                return Link.FromChunk;
            }

            return null;
        }

        static void Strip(MapInfo Host, MapInfo Gone)
        {
            if (Host == null || Gone == null)
            {
                return;
            }

            if (Host.ListLink != null)
            {
                for (int L = Host.ListLink.Count - 1; L >= 0; L--)
                {
                    ChunkHop Link = Host.ListLink[L];
                    if (Link != null && (Link.FromChunk == Gone || Link.ToChunk == Gone))
                    {
                        Host.ListLink.RemoveAt(L);
                    }
                }
            }

            if (Host.DicNeighbourByName != null && Gone.MapMapContainer != null)
            {
                Host.DicNeighbourByName.Remove(Gone.MapMapContainer.AreaName);
            }

            if (Host.ListConnectedMapByName != null)
            {
                Host.ListConnectedMapByName.Remove(Gone);
            }
        }
    }
}
