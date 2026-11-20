using System;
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
        public static Dictionary<long, MapInfo> ByCoord;
        public const float RoomOpenDistance = 96f;
        static readonly HashSet<MapInfo> ConsideredLandmarks;
        static readonly List<MapInfo> OpenLandmarkChunks;
        static readonly List<Structure> StructuresToUnload;

        static WorldStream()
        {
            ByCoord = new Dictionary<long, MapInfo>();
            ConsideredLandmarks = new HashSet<MapInfo>();
            OpenLandmarkChunks = new List<MapInfo>();
            StructuresToUnload = new List<Structure>();
        }


        public static long Key(int X, int Z)
        {
            return ((long)X << 32) ^ (uint)Z;
        }

        public static void Start(NavMapGameManager Manager)
        {
            Start(Manager, WorldSlot.OpenOrCreate());
        }

        public static void Start(NavMapGameManager Manager, WorldSlot SelectedWorld)
        {
            TerrainDigging.Reset();
            LifeSimLoadScreen.Report("Reading the save");
            Slot = SelectedWorld;
            HorizonSheet.Load(Slot);
            RoadRibbon.Load(Slot);
            ForestCanopy.Load(Slot);
            ByCoord = new Dictionary<long, MapInfo>();
            LifeSimRenderResources.ResetForestBatches();
            TownMass.Reset();
            WaterReflection.Reset();
            OpenLandmarkChunks.Clear();
            Structures = Manager.Structures;
            Structures.Reset();
            Lots = Manager.Lots;
            Lots.Reset();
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
        }

        public static MapInfo ChunkAt(int X, int Z, bool Body)
        {
            long Id = Key(X, Z);
            MapInfo Info;
            if (!ByCoord.TryGetValue(Id, out Info))
            {
                Info = new MapInfo(new MapContainer(X + "_" + Z, null), null, null);
                Info.ChunkX = X;
                Info.ChunkZ = Z;
                ChunkFile.Place(Slot, Info);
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
                if (!ChunkFile.Read(Slot, Info, false, false))
                {
                    if (Slot.Holds(X, Z))
                    {
                        throw new System.IO.FileNotFoundException("Chunk " + X + "_" + Z + " is inside the generated world but its file is gone.", Slot.ChunkPath(X, Z));
                    }

                    Info.Kind = GroundKind.None;
                    Info.HeaderReady = true;
                    Info.Forest = new ForestRecipe();
                    if (Body)
                    {
                        Info.Heights = HeightField.Create(Slot.ChunkSize, Slot.Spacing, 0f);
                    }
                }
            }

            bool FreshBody = false;
            if (Body && !Info.BodyReady && Info.Kind != GroundKind.None)
            {
                ChunkFile.Read(Slot, Info, true, false);
                FreshBody = Info.Kind == GroundKind.Heightmap && Info.Heights != null;
            }

            // A road trip may already have read the heights. Trees and the weld still wait for a real body open.
            if (Body && Info.Kind == GroundKind.Heightmap && Info.Heights != null && Info.Scatter == null)
            {
                ForestScatter.Fill(Info);
                WeldGround(Info);
            }
            else if (FreshBody)
            {
                WeldGround(Info);
            }

            if (Body && Info.Kind == GroundKind.None && Info.Heights == null)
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
                if (!ChunkFile.Read(Slot, Info, true, false))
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

        static void WeldGround(MapInfo Info)
        {
            WeldOne(Info);
            WeldOne(Neighbor(Info, 1, 0));
            WeldOne(Neighbor(Info, -1, 0));
            WeldOne(Neighbor(Info, 0, 1));
            WeldOne(Neighbor(Info, 0, -1));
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

            Info.Heights.Weld(Other.Heights, Side);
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
            float NearX;
            if (Eye.X < ChunkMinX)
            {
                NearX = ChunkMinX;
            }
            else
 if (Eye.X > ChunkMinX + Size)
                {
                    NearX = ChunkMinX + Size;
                }
                else
                {
                    NearX = Eye.X;
                }
            float NearZ;
            if (Eye.Z < ChunkMinZ)
            {
                NearZ = ChunkMinZ;
            }
            else
 if (Eye.Z > ChunkMinZ + Size)
                {
                    NearZ = ChunkMinZ + Size;
                }
                else
                {
                    NearZ = Eye.Z;
                }
            float DX = Eye.X - NearX;
            float DZ = Eye.Z - NearZ;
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
                Info.Physics.AddChunkMesh(Info, Info.Heights.PhysicsVertices, Info.Heights.PhysicsIndices, Shift);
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

        public static void Gather(PhysicsManager Physics, HashSet<MapInfo> Keep, IList<Vector3> Eyes)
        {
            if (Slot == null || Eyes == null)
            {
                return;
            }

            float BodyReach = NavMapGameManager.DrawChunkRadius;
            float HeaderReach = BodyReach + Slot.ChunkSize;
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
                int MinX = (int)Math.Floor((Eye.X - HeaderReach) / Slot.ChunkSize);
                int MaxX = (int)Math.Floor((Eye.X + HeaderReach) / Slot.ChunkSize);
                int MinZ = (int)Math.Floor((Eye.Z - HeaderReach) / Slot.ChunkSize);
                int MaxZ = (int)Math.Floor((Eye.Z + HeaderReach) / Slot.ChunkSize);
                for (int Z = MinZ; Z <= MaxZ; Z++)
                {
                    for (int X = MinX; X <= MaxX; X++)
                    {
                        float ChunkMinX = X * Slot.ChunkSize;
                        float ChunkMinZ = Z * Slot.ChunkSize;
                        float NearX;
                        if (Eye.X < ChunkMinX)
                        {
                            NearX = ChunkMinX;
                        }
                        else
 if (Eye.X > ChunkMinX + Slot.ChunkSize)
                            {
                                NearX = ChunkMinX + Slot.ChunkSize;
                            }
                            else
                            {
                                NearX = Eye.X;
                            }
                        float NearZ;
                        if (Eye.Z < ChunkMinZ)
                        {
                            NearZ = ChunkMinZ;
                        }
                        else
 if (Eye.Z > ChunkMinZ + Slot.ChunkSize)
                            {
                                NearZ = ChunkMinZ + Slot.ChunkSize;
                            }
                            else
                            {
                                NearZ = Eye.Z;
                            }
                        float DX = Eye.X - NearX;
                        float DZ = Eye.Z - NearZ;
                        float Distance = (float)Math.Sqrt(DX * DX + DZ * DZ);
                        if (Distance > HeaderReach)
                        {
                            continue;
                        }

                        bool Body = Distance <= BodyReach;
                        MapInfo Info = ChunkAt(X, Z, Body);
                        Info.Physics = Physics;
                        if (Body)
                        {
                            Keep.Add(Info);
                            if (Info.Kind == GroundKind.Mesh)
                            {
                                MeshChunk.Ensure(Info, Eye.Y);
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
        }

        public static void StreamStructures(IList<Vector3> Eyes)
        {
            if (Slot == null || Structures == null || Eyes == null)
            {
                return;
            }

            StructuresToUnload.Clear();
            foreach (Structure ActiveStructure in Structures.Structures)
            {
                if (ActiveStructure.Lot == null)
                {
                    continue;
                }

                float Distance = float.MaxValue;
                BoundingBox Bounds = ActiveStructure.Bounds;
                foreach (Vector3 ActiveEye in Eyes)
                {
                    float X;
                    if (ActiveEye.X < Bounds.Min.X)
                    {
                        X = Bounds.Min.X;
                    }
                    else
 if (ActiveEye.X > Bounds.Max.X)
                        {
                            X = Bounds.Max.X;
                        }
                        else
                        {
                            X = ActiveEye.X;
                        }
                    float Y;
                    if (ActiveEye.Z < Bounds.Min.Y)
                    {
                        Y = Bounds.Min.Y;
                    }
                    else
 if (ActiveEye.Z > Bounds.Max.Y)
                        {
                            Y = Bounds.Max.Y;
                        }
                        else
                        {
                            Y = ActiveEye.Z;
                        }
                    float DX = ActiveEye.X - X;
                    float DY = ActiveEye.Z - Y;
                    Distance = Math.Min(Distance, (float)Math.Sqrt(DX * DX + DY * DY));
                }

                if (Distance <= NavMapGameManager.SimChunkRadius)
                {
                    if (!ActiveStructure.PiecesLoaded)
                    {
                        StructureFile.LoadPieces(Slot, Structures, ActiveStructure);
                    }
                }
                else if (Distance >= NavMapGameManager.SimReleaseRadius && ActiveStructure.PiecesLoaded)
                {
                    StructuresToUnload.Add(ActiveStructure);
                }
            }

            if (StructuresToUnload.Count == 0)
            {
                return;
            }

            StructureFile.Save(Slot, Structures, null);
            foreach (Structure ActiveStructure in StructuresToUnload)
            {
                Structures.UnloadPieces(ActiveStructure);
            }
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
        /// Writes the lots when World is the one the open slot streams. Lots made outside a slot, as in tests, stay in memory.
        /// </summary>
        public static void SaveLots(LotWorld World)
        {
            if (Slot == null || World == null || World != Lots)
            {
                return;
            }

            LotFile.Save(Slot, World);
        }

        public static void Save(MapInfo Info)
        {
            if (Slot == null || Info == null)
            {
                return;
            }

            if (Info.Kind == GroundKind.None && Info.Heights != null)
            {
                Info.Kind = GroundKind.Heightmap;
            }

            ChunkFile.Write(Slot, Info, true);
            if (Structures != null)
            {
                StructureFile.Save(Slot, Structures, Info);
            }

            if (Lots != null)
            {
                LotFile.Save(Slot, Lots);
            }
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
            foreach (MapInfo Info in ByCoord.Values)
            {
                if (Info == null || Info == Root || Info == Far || TerrainDigging.Retains(Info) || (Held != null && Held.Contains(Info)))
                {
                    continue;
                }

                if (Info.People != null && Info.People.Count > 0)
                {
                    continue;
                }

                if (NearAny(Info, Eyes, Reach))
                {
                    continue;
                }

                ListDrop.Add(Info);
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
            LifeSimRenderResources.ForgetForestChunk(Info);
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
            Info.Scatter = null;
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
                foreach (MapInfo Other in Info.DicNeighbourByName.Values)
                {
                    if (Other != null && Other != Info)
                    {
                        ListOthers.Add(Other);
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
