using System;
using System.Collections.Generic;
using FMOD;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public partial class NavMapGameManager
    {
        public void AddMapContainer(MapInfo ItemToAdd)
        {
            RootMapContainer.AddNestedMap(ItemToAdd);
        }

        public void AccessNewMap(string MapPath)
        {
        }

        public void UpdateChunkStreaming(IList<PlayerCharacter> Characters)
        {
            UpdateChunkStreaming(Characters, 1f / 60f, false);
        }

        // While the world opens, everyone who lives in sight comes at once. After that they come one at a time.
        void UpdateChunkStreaming(IList<PlayerCharacter> Characters, float Seconds, bool IsOpening)
        {
            List<PlayerCharacter> ListAnchors = new List<PlayerCharacter>();
            if (Characters != null)
            {
                for (int C = 0; C < Characters.Count; C++)
                {
                    PlayerCharacter Who = Characters[C];
                    if (TownLife.KeepsChunk(this, Who))
                    {
                        ListAnchors.Add(Who);
                    }
                }
            }

            List<MapInfo> ListCameras = new List<MapInfo>();
            foreach (PlayerOverseer LocalPlayer in ListLocalPlayer)
            {
                if (LocalPlayer.Cursor != null && LocalPlayer.Cursor.CurrentMapInfo != null)
                {
                    ListCameras.Add(LocalPlayer.Cursor.CurrentMapInfo);
                }
            }

            HashSet<MapInfo> Keep = ChunkStreaming.Needed(ListCameras, ListAnchors, MaximumMapLoadDistance);
            ListEyeVelocity.Clear();
            DicCurrentEye.Clear();
            List<Vector3> ListEyes = new List<Vector3>();
            for (int A = 0; A < ListAnchors.Count; A++)
            {
                PlayerCharacter Who = ListAnchors[A];
                if (Who.SharedMapContex == null || Who.SharedMapContex.CurrentMapInfo == null)
                {
                    continue;
                }

                Vector3 Shift = ChunkOrigin.Shift(Who.SharedMapContex.CurrentMapInfo);
                TrackEye(Who, new Vector3(Who.Position.X + Shift.X, Who.Position.Z, Who.Position.Y + Shift.Z), Seconds, ListEyes);
            }

            foreach (PlayerOverseer LocalPlayer in ListLocalPlayer)
            {
                WorldCursor Cursor = LocalPlayer.Cursor;
                if (Cursor == null || Cursor.CurrentMapInfo == null)
                {
                    continue;
                }

                TrackEye(Cursor, Cursor.WorldPosition, Seconds, ListEyes);
            }

            if (ListEyes.Count == 0 && RootMapContainer != null && RootMapContainer.MapMapContainer != null)
            {
                TrackEye(RootMapContainer, ChunkOrigin.Shift(RootMapContainer) + new Vector3(32f, 8f, 32f), Seconds, ListEyes);
            }

            Dictionary<object, Vector3> DicOld = DicPreviousEye;
            DicPreviousEye = DicCurrentEye;
            DicCurrentEye = DicOld;
            LifeSimPassTimings.BeginUpdatePass(LifeSimPassTimings.Passes.Streaming);
            WorldStream.DungeonPlaces.Update(Seconds);
            WorldStream.Gather(Physics, Keep, ListEyes, ListEyeVelocity);
            WorldStream.PrepareGroundMeshes(Physics, ListEyes);
            WorldStream.StreamStructures(ListEyes);
            WorldStream.Paths.Update(Structures, GetWalkerPlaces(Characters, ListAnchors, ListEyes));
            LifeSimRenderResources Resources = LifeSimRenderResources.Get(GraphicsDevice);
            Resources.LeftPlaceModels.Update(Resources, WorldStream.Slot, WorldStream.Structures, ListEyes, Seconds);
            for (int A = 0; A < ListAnchors.Count; A++)
            {
                PlayerCharacter Who = ListAnchors[A];
                if (Who.SharedMapContex == null)
                {
                    continue;
                }

                Vector3 Shift = ChunkOrigin.Shift(Who.SharedMapContex.CurrentMapInfo);
                ChunkStreaming.KeepAround(Keep, AllChunks, Who.Position.X + Shift.X, Who.Position.Y + Shift.Z, DrawChunkRadius * PictureOptions.Reach, FarChunk);
            }

            foreach (PlayerOverseer LocalPlayer in ListLocalPlayer)
            {
                WorldCursor Cursor = LocalPlayer.Cursor;
                if (Cursor == null || Cursor.CurrentMapInfo == null)
                {
                    continue;
                }

                ChunkStreaming.KeepEdge(Keep, Cursor.CurrentMapInfo, Cursor.LocalPosition.X, Cursor.LocalPosition.Z, MaximumMapLoadDistance);
                ChunkStreaming.KeepAround(Keep, AllChunks, Cursor.WorldPosition.X, Cursor.WorldPosition.Z, DrawChunkRadius * PictureOptions.Reach, FarChunk);
            }
            List<MapInfo> ListAwake = new List<MapInfo>(ListUpdatedMap);
            for (int A = 0; A < ListAwake.Count; A++)
            {
                if (!Keep.Contains(ListAwake[A]))
                {
                    SleepMap(ListAwake[A]);
                }
            }

            foreach (MapInfo RetainedChunk in Keep)
            {
                AwakeMap(RetainedChunk);
            }

            LifeSimPassTimings.BeginUpdatePass(LifeSimPassTimings.Passes.TownLife);
            List<Vector3> ListViewpoint = GetViewpoints(ListEyes, IsOpening);
            if (IsOpening)
            {
                WorldStream.DistantResidents.WakeEveryone(this, ListViewpoint);
            }
            else
            {
                WorldStream.DistantResidents.Update(this, ListViewpoint);
            }

            FollowDistantResidents(ListViewpoint);
            LifeSimPassTimings.EndUpdatePass();
            RefreshSimulation(ListEyes);
            SetCollisionCells.Clear();
            foreach (Vector3 ViewingPosition in ListEyes)
            {
                AddCollisionCell(ViewingPosition.X, ViewingPosition.Z);
            }
            foreach (MapInfo SimulatedChunk in SimChunks)
            {
                Vector3 Origin = ChunkOrigin.Shift(SimulatedChunk);
                foreach (PlayerCharacter MovingCharacter in SimulatedChunk.People)
                {
                    AddCollisionCell(Origin.X + MovingCharacter.Position.X, Origin.Z + MovingCharacter.Position.Y);
                }
            }
            LifeSimPassTimings.BeginUpdatePass(LifeSimPassTimings.Passes.ChunkUnload);
            WorldStream.ForgetOutside(ListEyes, Keep, ListIdleMap, Physics, RootMapContainer, FarChunk);
            LifeSimPassTimings.EndUpdatePass();
            LifeSimPassTimings.EndUpdatePass();
        }

        // Where everyone who can walk is in the world, with the height in Y: the players and those who keep the ground open first, then the townspeople.
        static List<Vector3> GetWalkerPlaces(IList<PlayerCharacter> Characters, List<PlayerCharacter> ListAnchors, List<Vector3> ListEyes)
        {
            List<Vector3> ListPlace = new List<Vector3>(ListEyes);
            if (Characters == null)
            {
                return ListPlace;
            }

            foreach (PlayerCharacter Walker in Characters)
            {
                if (Walker.SharedMapContex != null && Walker.SharedMapContex.CurrentMapInfo != null && !ListAnchors.Contains(Walker))
                {
                    Vector3 Shift = ChunkOrigin.Shift(Walker.SharedMapContex.CurrentMapInfo);
                    ListPlace.Add(new Vector3(Walker.Position.X + Shift.X, Walker.Position.Z, Walker.Position.Y + Shift.Z));
                }
            }

            return ListPlace;
        }

        void TrackEye(object Observer, Vector3 Position, float Seconds, List<Vector3> ListEyes)
        {
            ListEyes.Add(Position);
            Vector3 Velocity = Vector3.Zero;
            if (Seconds > 0f && DicPreviousEye.TryGetValue(Observer, out Vector3 Previous))
            {
                Velocity = (Position - Previous) / Seconds;
                Velocity.Y = 0f;
            }
            DicCurrentEye[Observer] = Position;
            ListEyeVelocity.Add(Velocity);
        }

        void AddCollisionCell(float X, float Z)
        {
            SetCollisionCells.Add(new Point(Convert.ToInt32(Math.Floor(X / PhysicsManager.ForestCellSize)), Convert.ToInt32(Math.Floor(Z / PhysicsManager.ForestCellSize))));
        }

        public void AwakeMap(MapInfo MapToWake)
        {
            if (MapToWake == null || MapToWake == FarChunk)
            {
                return;
            }

            MapToWake.Physics = Physics;
            if (MapToWake.MapMapContainer != null && MapToWake.MapMapContainer.ActiveMap != null)
            {
                MapToWake.MapMapContainer.ActiveMap.Chunk = MapToWake;
            }

            EnsureLoaded(MapToWake);
            if (ListUpdatedMap.Contains(MapToWake))
            {
                LifeSimPassTimings.BeginUpdatePass(LifeSimPassTimings.Passes.TownLife);
                TownLife.Wake(this, MapToWake);
                LifeSimPassTimings.EndUpdatePass();
                return;
            }

            ListIdleMap.Remove(MapToWake);
            ListDistantMap.Remove(MapToWake);
            ListUpdatedMap.Add(MapToWake);
            LifeSimPassTimings.BeginUpdatePass(LifeSimPassTimings.Passes.TownLife);
            TownLife.Wake(this, MapToWake);
            LifeSimPassTimings.EndUpdatePass();
        }

        public void SleepMap(MapInfo MapToSleep)
        {
            if (MapToSleep == null || MapToSleep == RootMapContainer || !ListUpdatedMap.Contains(MapToSleep))
            {
                return;
            }

            LifeSimPassTimings.BeginUpdatePass(LifeSimPassTimings.Passes.TownLife);
            TownLife.Stow(this, MapToSleep);
            LifeSimPassTimings.EndUpdatePass();
            ListUpdatedMap.Remove(MapToSleep);
            if (ChunkHasPeople(MapToSleep))
            {
                ListDistantMap.Add(MapToSleep);
            }
            else
            {
                CloseMap(MapToSleep);
            }
        }

        // Nobody lives in the chunk any more. It stays loaded for a while.
        void CloseMap(MapInfo EmptyChunk)
        {
            if (WorldStream.Slot != null)
            {
                WorldStream.Slot.Logic.ForgetChunk(EmptyChunk);
            }

            if (!ListIdleMap.Contains(EmptyChunk))
            {
                ListIdleMap.Add(EmptyChunk);
            }

            Physics.DetachChunk(EmptyChunk);
        }

        // Someone comes to live in the chunk, away from the players.
        public void OpenDistantMap(MapInfo DistantChunk)
        {
            if (ListUpdatedMap.Contains(DistantChunk) || ListDistantMap.Contains(DistantChunk))
            {
                return;
            }

            DistantChunk.Physics = Physics;
            EnsureLoaded(DistantChunk);
            ListIdleMap.Remove(DistantChunk);
            ListDistantMap.Add(DistantChunk);
        }

        // The chunks that live for their people only are those the residents and the dwellers of the dungeon floors walk in now.
        void FollowDistantResidents(List<Vector3> ListEye)
        {
            foreach (PlayerCharacter AwakeResident in TownLife.GetAwakeResidents())
            {
                OpenDistantMap(AwakeResident.SharedMapContex.CurrentMapInfo);
            }

            foreach (PlayerCharacter Dweller in WorldStream.DungeonPlaces.GetDwellers())
            {
                OpenDistantMap(Dweller.SharedMapContex.CurrentMapInfo);
            }

            for (int M = ListDistantMap.Count - 1; M >= 0; M--)
            {
                MapInfo DistantChunk = ListDistantMap[M];
                if (!ChunkHasPeople(DistantChunk))
                {
                    ListDistantMap.RemoveAt(M);
                    CloseMap(DistantChunk);
                }
            }

            DicDistanceByDistantMap.Clear();
            foreach (MapInfo DistantChunk in ListDistantMap)
            {
                DicDistanceByDistantMap.Add(DistantChunk, ChunkDistance(DistantChunk, ListEye));
            }
        }

        // Where the players see the world from: their characters and their cameras. The life cursor can stay far behind the character a player follows.
        List<Vector3> GetViewpoints(List<Vector3> ListEye, bool IsOpening)
        {
            List<Vector3> ListViewpoint = new List<Vector3>();
            foreach (PlayerOverseer LocalPlayer in ListLocalPlayer)
            {
                PlayerCharacter FollowedCharacter = LocalPlayer.ActiveControlledCharacter;
                if (FollowedCharacter != null && FollowedCharacter.SharedMapContex != null && FollowedCharacter.SharedMapContex.CurrentMapInfo != null)
                {
                    Vector3 Shift = ChunkOrigin.Shift(FollowedCharacter.SharedMapContex.CurrentMapInfo);
                    ListViewpoint.Add(new Vector3(FollowedCharacter.Position.X + Shift.X, FollowedCharacter.Position.Z, FollowedCharacter.Position.Y + Shift.Z));
                }

                // The camera takes its place once the world is open.
                if (LocalPlayer.Camera != null && !IsOpening)
                {
                    ListViewpoint.Add(LocalPlayer.Camera.CameraPosition3D);
                }
            }

            if (ListViewpoint.Count == 0)
            {
                return ListEye;
            }

            return ListViewpoint;
        }

        // Every chunk where the world goes on: those open around the players, then those that live for their residents.
        List<MapInfo> GetLivingMaps()
        {
            List<MapInfo> ListLivingMap = new List<MapInfo>(ListUpdatedMap);
            ListLivingMap.AddRange(ListDistantMap);
            return ListLivingMap;
        }

        void EnsureLoaded(MapInfo Map)
        {
            if (Map == null || Map.MapMapContainer == null || Map.ViewReady)
            {
                return;
            }

            LifeSimPassTimings.BeginUpdatePass(LifeSimPassTimings.Passes.ChunkView);
            WorldStream.OpenView(Map);
            LifeSimPassTimings.EndUpdatePass();
        }

        public void ReloadWorld()
        {
            ReloadWorld(WorldSlot.ReadSavedGame(WorldStream.Slot.Folder, WorldStream.Slot.OriginalFolder));
        }

        internal void ReloadWorld(WorldSlot Destination)
        {
            TownLife.Capture();
            List<PlayerCharacter> ListPeople = new List<PlayerCharacter>();
            foreach (MapInfo UpdatedChunk in ListUpdatedMap)
            {
                if (UpdatedChunk.People == null)
                {
                    continue;
                }

                for (int P = 0; P < UpdatedChunk.People.Count; P++)
                {
                    if (UpdatedChunk.People[P] != null && !ListPeople.Contains(UpdatedChunk.People[P]))
                    {
                        ListPeople.Add(UpdatedChunk.People[P]);
                    }
                }
            }

            foreach (PlayerCharacter KeptPerson in ListPeople)
            {
                TownLife.LeaveBondsToBook(KeptPerson, ListPeople);
            }

            Physics.Reset();

            ListUpdatedMap.Clear();
            ListDistantMap.Clear();
            ListIdleMap.Clear();
            WorldStream.Start(this, Destination);
            AutosaveElapsedTicks = 0;
            ManualSaveRequested = false;
            LifeSimMap Root = RootMapContainer.MapMapContainer.ActiveMap as LifeSimMap;
            if (Root != null && WorldStream.Slot != null)
            {
                WorldStream.Slot.ApplyClock(Root);
            }

            float LocalX = WorldStream.Slot.ChunkSize * 0.5f;
            float LocalY = LocalX;
            float Feet;
            if (RootMapContainer != null && RootMapContainer.Heights != null)
            {
                Feet = HeightField.Stand(RootMapContainer, LocalX, LocalY);
            }
            else
            {
                Feet = 8f;
            }
            Vector3 Spawn = new Vector3(LocalX, LocalY, Feet);
            for (int P = 0; P < ListPeople.Count; P++)
            {
                PlayerCharacter Who = ListPeople[P];
                if (TownLife.PlaceSaved(this, Who))
                {
                    if (!Who.AI.AIControlled)
                    {
                        Physics.Adopt(Who);
                    }

                    continue;
                }

                if (Who.SharedMapContex != null)
                {
                    Who.SharedMapContex.CurrentMapInfo = RootMapContainer;
                }

                if (RootMapContainer != null)
                {
                    RootMapContainer.Adopt(Who);
                }

                Who.Movement.SetPosition(Spawn);
                if (!Who.AI.AIControlled)
                {
                    Physics.Adopt(Who);
                }
            }

            foreach (PlayerCharacter KeptPerson in ListPeople)
            {
                TownLife.RestoreBonds(KeptPerson);
            }

            foreach (PlayerOverseer LocalPlayer in ListLocalPlayer)
            {
                WorldCursor Cursor = LocalPlayer.Cursor;
                if (Cursor == null)
                {
                    continue;
                }

                Cursor.Place(RootMapContainer, new Vector3(LocalX, HeightField.View(RootMapContainer, LocalX, LocalY, 0), LocalY));
            }

            AwakeMap(RootMapContainer);
            WarmStartingForest();
        }

        public void UnloadMap(MapInfo MapToUnload)
        {
        }

        void RefreshSimulation(List<Vector3> Eyes)
        {
            SimChunks.Clear();
            foreach (MapInfo Info in GetLivingMaps())
            {
                float Distance = ChunkDistance(Info, Eyes);
                bool People = ChunkHasPeople(Info);
                if (People || Distance <= SimChunkRadius)
                {
                    SimChunks.Add(Info);
                }

                if (People || Distance <= SimReleaseRadius)
                {
                    if (!Physics.HoldsChunk(Info))
                    {
                        LifeSimPassTimings.BeginUpdatePass(LifeSimPassTimings.Passes.ChunkPhysics);
                        EnsureChunkPhysics(Info);
                        LifeSimPassTimings.EndUpdatePass();
                    }
                }
                else
                {
                    Physics.DetachChunk(Info);
                }
            }
        }

        static void EnsureChunkPhysics(MapInfo Info)
        {
            LifeSimMap Map;
            if (Info.MapMapContainer == null)
            {
                Map = null;
            }
            else
            {
                Map = Info.MapMapContainer.ActiveMap as LifeSimMap;
            }
            if (Map != null && Map.LayerManager != null && Map.LayerManager.LayerHolderDrawable is Map3DDrawable Drawable)
            {
                Drawable.SubmitChunkPhysics();
                return;
            }

            WorldStream.Submit(Info);
        }

        static bool ChunkHasPeople(MapInfo Info)
        {
            return Info != null && Info.People != null && Info.People.Count > 0;
        }

    }
}
