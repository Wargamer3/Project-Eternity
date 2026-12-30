using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The ground maps of the loaded chunks. A chunk's map is read from the world's Lighting folder the first time the chunk comes in,
    // and stays shown while its fingerprint matches what is around the chunk: one shown map is checked each frame, and a chunk whose
    // ground, trees, or nearby pieces changed goes back to its real-time light, stale, until the admin traces it again.
    // The admin's Max bake traces the loaded chunks one at a time. The maps nearest the camera also go into an atlas for the trees.
    public sealed class GroundMaps : IDisposable
    {
        readonly Dictionary<MapInfo, GroundMapTextures> DicTexturesByChunk;
        // Chunks whose map file was already looked for since they came in.
        readonly List<MapInfo> ListLoadTried;
        // Chunks with a traced map, current or stale, and the ones still waiting for their trace.
        readonly List<MapInfo> ListTraced;
        readonly List<MapInfo> ListPending;
        readonly List<MapInfo> ListShown;
        readonly List<MapInfo> ListReleased;
        // The chunks of the last Gather, which the admin's request traces.
        readonly List<MapInfo> ListLoadedChunk;
        readonly GroundMapScene Scene;
        readonly GroundMapAtlas Atlas;
        GroundMapBaker Baker;
        MapInfo BakingChunk;
        int NextCheck;

        public GroundMaps()
        {
            DicTexturesByChunk = new Dictionary<MapInfo, GroundMapTextures>();
            ListLoadTried = new List<MapInfo>();
            ListTraced = new List<MapInfo>();
            ListPending = new List<MapInfo>();
            ListShown = new List<MapInfo>();
            ListReleased = new List<MapInfo>();
            ListLoadedChunk = new List<MapInfo>();
            Scene = new GroundMapScene();
            Atlas = new GroundMapAtlas();
        }

        public void Gather(GraphicsDevice Device, IList<MapInfo> Maps, Vector3 Eye)
        {
            ListLoadedChunk.Clear();
            ListLoadedChunk.AddRange(Maps);
            if (!PictureOptions.BakedLight)
            {
                ReleaseMaps(Maps, true);
                Atlas.Update(Device, DicTexturesByChunk, Eye);
                return;
            }

            AdvanceBake(Device);
            ReleaseMaps(Maps, false);
            LoadSavedMap(Device, Maps);
            CheckShownMap();
            StartPendingBake(Device);
            Atlas.Update(Device, DicTexturesByChunk, Eye);
        }

        // Traces every loaded chunk that can be baked now and has no current map: its ground can be mapped and every neighbour within
        // the scene's margin is loaded.
        public void Request()
        {
            foreach (MapInfo LoadedChunk in ListLoadedChunk)
            {
                if (!Scene.Gather(LoadedChunk))
                {
                    continue;
                }

                if (!ListTraced.Contains(LoadedChunk))
                {
                    ListTraced.Add(LoadedChunk);
                }

                if (!DicTexturesByChunk.ContainsKey(LoadedChunk) && !ListPending.Contains(LoadedChunk) && LoadedChunk != BakingChunk)
                {
                    ListPending.Add(LoadedChunk);
                }
            }
        }

        // Drops every ground map and its file, so the ground goes back to its real-time light.
        public void RequestFast()
        {
            if (WorldStream.Slot != null && !string.IsNullOrEmpty(WorldStream.Slot.Folder))
            {
                foreach (MapInfo TracedChunk in ListTraced)
                {
                    LightingFile.Delete(LightingFile.GroundPath(WorldStream.Slot, TracedChunk));
                }
            }

            ListTraced.Clear();
            ListPending.Clear();
            foreach (GroundMapTextures ShownMap in DicTexturesByChunk.Values)
            {
                ShownMap.Dispose();
            }

            DicTexturesByChunk.Clear();
        }

        public bool IsTracing()
        {
            return ListPending.Count > 0 || BakingChunk != null;
        }

        // The traced chunks whose map no longer matches what is around them.
        internal string TraceStatus()
        {
            if (BakingChunk != null)
            {
                return "Ground " + BakingChunk.ChunkX + ", " + BakingChunk.ChunkZ + "   " + Baker.Progress().ToString("P0") + "   Queued: " + ListPending.Count;
            }
            return "Ground chunks queued: " + ListPending.Count;
        }

        public int StaleCount()
        {
            int Stale = 0;
            foreach (MapInfo TracedChunk in ListTraced)
            {
                if (!DicTexturesByChunk.ContainsKey(TracedChunk) && !ListPending.Contains(TracedChunk) && TracedChunk != BakingChunk)
                {
                    Stale++;
                }
            }

            return Stale;
        }

        // Binds the chunk's map to Height Triplanar.fx, or tells it the chunk has none.
        public void Apply(Effect Shade, MapInfo Chunk)
        {
            GroundMapTextures ShownMap;
            if (Chunk != null && DicTexturesByChunk.TryGetValue(Chunk, out ShownMap))
            {
                ShownMap.Apply(Shade);
            }
            else
            {
                GroundMapTextures.ApplyNone(Shade);
            }
        }

        // Binds the atlas of the maps nearest the camera to Foliage.fx. The baked lamps fade by day as LampGlow's do.
        public void ApplyAtlas(Effect Shade)
        {
            float Lift = MathHelper.Clamp(SkyDraw.SunDirection.Y * 1.6f + 0.05f, 0f, 1f);
            Atlas.Apply(Shade, Convert.ToSingle(PictureOptions.Lamps) * MathHelper.Lerp(1f, 0.12f, Lift));
        }

        void AdvanceBake(GraphicsDevice Device)
        {
            if (BakingChunk == null)
            {
                return;
            }

            GroundMap Map = Baker.Advance();
            if (Map == null)
            {
                return;
            }

            MapInfo BakedChunk = BakingChunk;
            BakingChunk = null;
            if (!ListTraced.Contains(BakedChunk) || !Scene.Gather(BakedChunk) || LightingFile.Fingerprint(Scene) != Map.Fingerprint)
            {
                return;
            }

            if (WorldStream.Slot != null && !string.IsNullOrEmpty(WorldStream.Slot.Folder))
            {
                LightingFile.WriteGroundMap(LightingFile.GroundPath(WorldStream.Slot, BakedChunk), Map);
            }

            Show(Device, BakedChunk, Map);
        }

        // Maps of chunks that left are dropped; their files are read again when the chunks come back.
        void ReleaseMaps(IList<MapInfo> Maps, bool All)
        {
            ListReleased.Clear();
            foreach (MapInfo ShownChunk in DicTexturesByChunk.Keys)
            {
                if (All || !Maps.Contains(ShownChunk))
                {
                    ListReleased.Add(ShownChunk);
                }
            }

            foreach (MapInfo ReleasedChunk in ListReleased)
            {
                DicTexturesByChunk[ReleasedChunk].Dispose();
                DicTexturesByChunk.Remove(ReleasedChunk);
            }

            if (All)
            {
                ListLoadTried.Clear();
                return;
            }

            RemoveLeftChunks(ListLoadTried, Maps);
            RemoveLeftChunks(ListTraced, Maps);
            RemoveLeftChunks(ListPending, Maps);
        }

        static void RemoveLeftChunks(List<MapInfo> ListChunk, IList<MapInfo> Maps)
        {
            for (int C = ListChunk.Count - 1; C >= 0; C--)
            {
                if (!Maps.Contains(ListChunk[C]))
                {
                    ListChunk.RemoveAt(C);
                }
            }
        }

        // Reads the map file of one chunk that just came in. A chunk with a file whose neighbours are still loading waits for them, as
        // its fingerprint needs them.
        void LoadSavedMap(GraphicsDevice Device, IList<MapInfo> Maps)
        {
            if (WorldStream.Slot == null || string.IsNullOrEmpty(WorldStream.Slot.Folder))
            {
                return;
            }

            foreach (MapInfo LoadedChunk in Maps)
            {
                if (ListLoadTried.Contains(LoadedChunk) || DicTexturesByChunk.ContainsKey(LoadedChunk) || !GroundMapScene.HasMappableGround(LoadedChunk))
                {
                    continue;
                }

                string PathName = WorldStream.Slot.GetReadPath(LightingFile.GroundPath(WorldStream.Slot, LoadedChunk));
                if (!System.IO.File.Exists(PathName))
                {
                    ListLoadTried.Add(LoadedChunk);
                    continue;
                }

                if (!Scene.Gather(LoadedChunk))
                {
                    continue;
                }

                ListLoadTried.Add(LoadedChunk);
                GroundMap Map = LightingFile.ReadGroundMap(PathName, LightingFile.Fingerprint(Scene));
                if (!ListTraced.Contains(LoadedChunk))
                {
                    ListTraced.Add(LoadedChunk);
                }
                if (Map != null)
                {
                    Show(Device, LoadedChunk, Map);
                }

                return;
            }
        }

        // Checks one shown map a frame against what is around its chunk now.
        void CheckShownMap()
        {
            if (DicTexturesByChunk.Count == 0)
            {
                return;
            }

            ListShown.Clear();
            ListShown.AddRange(DicTexturesByChunk.Keys);
            NextCheck = (NextCheck + 1) % ListShown.Count;
            MapInfo ShownChunk = ListShown[NextCheck];
            GroundMapTextures ShownMap = DicTexturesByChunk[ShownChunk];
            if (!Scene.Gather(ShownChunk) || LightingFile.Fingerprint(Scene) == ShownMap.Map.Fingerprint)
            {
                return;
            }

            ShownMap.Dispose();
            DicTexturesByChunk.Remove(ShownChunk);
        }

        void StartPendingBake(GraphicsDevice Device)
        {
            if (BakingChunk != null || ListPending.Count == 0)
            {
                return;
            }

            MapInfo PendingChunk = ListPending[0];
            ListPending.RemoveAt(0);
            if (Baker == null)
            {
                Baker = new GroundMapBaker(Device);
            }

            if (Baker.Start(PendingChunk))
            {
                BakingChunk = PendingChunk;
            }
        }

        void Show(GraphicsDevice Device, MapInfo Chunk, GroundMap Map)
        {
            GroundMapTextures OldMap;
            if (DicTexturesByChunk.TryGetValue(Chunk, out OldMap))
            {
                OldMap.Dispose();
            }

            DicTexturesByChunk[Chunk] = new GroundMapTextures(Device, Map);
        }

        public void Dispose()
        {
            foreach (GroundMapTextures ShownMap in DicTexturesByChunk.Values)
            {
                ShownMap.Dispose();
            }

            DicTexturesByChunk.Clear();
            Atlas.Dispose();
            if (Baker != null)
            {
                Baker.Dispose();
            }
        }
    }
}
