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
            foreach (PlayerOverseer Player in ListLocalPlayer)
            {
                if (Player.Cursor != null && Player.Cursor.CurrentMapInfo != null)
                {
                    ListCameras.Add(Player.Cursor.CurrentMapInfo);
                }
            }

            HashSet<MapInfo> Keep = ChunkStreaming.Needed(ListCameras, ListAnchors, MaximumMapLoadDistance);
            List<Vector3> ListEyes = new List<Vector3>();
            for (int A = 0; A < ListAnchors.Count; A++)
            {
                PlayerCharacter Who = ListAnchors[A];
                if (Who.SharedMapContex == null || Who.SharedMapContex.CurrentMapInfo == null)
                {
                    continue;
                }

                Vector3 Shift = ChunkOrigin.Shift(Who.SharedMapContex.CurrentMapInfo);
                ListEyes.Add(new Vector3(Who.Position.X + Shift.X, Who.Position.Z, Who.Position.Y + Shift.Z));
            }

            foreach (PlayerOverseer Player in ListLocalPlayer)
            {
                WorldCursor Cursor = Player.Cursor;
                if (Cursor == null || Cursor.CurrentMapInfo == null)
                {
                    continue;
                }

                ListEyes.Add(Cursor.WorldPosition);
            }

            if (ListEyes.Count == 0 && RootMapContainer != null && RootMapContainer.MapMapContainer != null)
            {
                ListEyes.Add(new Vector3(RootMapContainer.MapMapContainer.OffsetX + 32f, 8f, RootMapContainer.MapMapContainer.OffsetY + 32f));
            }

            WorldStream.Gather(this, Keep, ListEyes);
            WorldStream.StreamStructures(ListEyes);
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

            foreach (PlayerOverseer Player in ListLocalPlayer)
            {
                WorldCursor Cursor = Player.Cursor;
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

            foreach (MapInfo Map in Keep)
            {
                AwakeMap(Map);
            }

            RefreshSimulation(ListEyes);
            WorldStream.ForgetOutside(ListEyes, Keep, ListIdleMap, Physics, RootMapContainer, FarChunk);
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
                TownLife.Wake(this, MapToWake);
                return;
            }

            ListIdleMap.Remove(MapToWake);
            ListUpdatedMap.Add(MapToWake);
            TownLife.Wake(this, MapToWake);
        }

        public void SleepMap(MapInfo MapToSleep)
        {
            if (MapToSleep == null || MapToSleep == RootMapContainer || !ListUpdatedMap.Contains(MapToSleep))
            {
                return;
            }

            TownLife.Stow(this, MapToSleep);
            ListUpdatedMap.Remove(MapToSleep);
            if (!ListIdleMap.Contains(MapToSleep))
            {
                ListIdleMap.Add(MapToSleep);
            }

            Physics.DetachChunk(MapToSleep);
        }

        void EnsureLoaded(MapInfo Map)
        {
            if (Map == null || Map.MapMapContainer == null || Map.ViewReady)
            {
                return;
            }

            WorldStream.OpenView(Map);
        }

        public void ReloadWorld()
        {
            TownLife.Capture();
            List<PlayerCharacter> ListPeople = new List<PlayerCharacter>();
            foreach (MapInfo Active in ListUpdatedMap)
            {
                if (Active.People == null)
                {
                    continue;
                }

                for (int P = 0; P < Active.People.Count; P++)
                {
                    if (Active.People[P] != null && !ListPeople.Contains(Active.People[P]))
                    {
                        ListPeople.Add(Active.People[P]);
                    }
                }
            }

            Physics.Reset();

            ListUpdatedMap.Clear();
            ListIdleMap.Clear();
            WorldStream.Start(this);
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

            foreach (PlayerOverseer Player in ListLocalPlayer)
            {
                WorldCursor Cursor = Player.Cursor;
                if (Cursor == null)
                {
                    continue;
                }

                Cursor.Place(RootMapContainer, new Vector3(LocalX, HeightField.View(RootMapContainer, LocalX, LocalY, 0), LocalY));
            }

            AwakeMap(RootMapContainer);
        }

        public void UnloadMap(MapInfo MapToUnload)
        {
        }

        void RefreshSimulation(List<Vector3> Eyes)
        {
            SimChunks.Clear();
            for (int U = 0; U < ListUpdatedMap.Count; U++)
            {
                MapInfo Info = ListUpdatedMap[U];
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
                        EnsureChunkPhysics(Info);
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
