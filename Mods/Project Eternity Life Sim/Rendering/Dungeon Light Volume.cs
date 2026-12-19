using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Bakes the shown floor's candle light on the GPU, holds it, and binds it to the model shader as a single volume.
    // Until the bake is done, the floor keeps its real-time candles. The admin can ask for a traced bake of the shown floor, or go back to the fast one.
    // Traced bakes are saved in the world's Lighting folder, named by the floor's layout, and read back the first time the floor shows.
    // A Max bake's lightmaps replace the volume on the cells' models: each piece finds its charts by its model and pose.
    public sealed class DungeonLightVolume : IDisposable
    {
        readonly Vector4[] ArrayMin;
        readonly Vector4[] ArraySize;
        readonly Vector4[] ArrayInfo;
        DungeonLightBaker Baker;
        DungeonLightBake UploadedBake;
        DungeonLightBake ShownBake;
        DungeonFloor ShownFloor;
        readonly Dictionary<DungeonFloor, LightTraceSettings> DicRequested;
        readonly HashSet<DungeonFloor> RemoveSavedFast;
        // Floors whose lighting file was already looked for this session.
        readonly List<DungeonFloor> ListLoadTried;
        readonly Dictionary<Matrix, DungeonLightmapPiece> DicLightmapPieceByWorld;
        LightmapTextures ShownLightmap;
        int SelectedTriangleStart;
        Texture3D Light;
        Texture3D Aim;
        bool Shown;
        WorldSlot ActiveWorld;

        public DungeonLightVolume()
        {
            ArrayMin = new Vector4[BakedLightParameters.MaxVolumes];
            ArraySize = new Vector4[BakedLightParameters.MaxVolumes];
            ArrayInfo = new Vector4[BakedLightParameters.MaxVolumes];
            ListLoadTried = new List<DungeonFloor>();
            DicRequested = new Dictionary<DungeonFloor, LightTraceSettings>();
            RemoveSavedFast = new HashSet<DungeonFloor>();
            DicLightmapPieceByWorld = new Dictionary<Matrix, DungeonLightmapPiece>();
            SelectedTriangleStart = -1;
        }

        public void Show(GraphicsDevice Device, DungeonFloor Floor)
        {
            BindWorld();
            Shown = true;
            ShownFloor = Floor;
            if (PictureOptions.BakedLight && PictureOptions.Lamps)
            {
                if (Baker == null)
                {
                    Baker = new DungeonLightBaker(Device);
                }

                if (Baker.BakingFloor == null)
                {
                    if (DicRequested.Remove(Floor, out LightTraceSettings Settings))
                    {
                        if (Settings == null)
                        {
                            RemoveSavedFast.Add(Floor);
                        }
                        Baker.Start(Floor, Settings);
                    }
                    else if (Floor.LightBake == null && !LoadSavedBake(Floor))
                    {
                        Baker.Start(Floor, null);
                    }
                }
                DungeonFloor BakingFloor = Baker.BakingFloor;
                if (BakingFloor != null)
                {
                    DungeonLightBake Bake = Baker.Advance(LifeSimRenderResources.Get(Device).Shadows);
                    if (Bake != null)
                    {
                        BakingFloor.LightBake = Bake;
                        if (!Bake.Quality && HasLightingFolder() && RemoveSavedFast.Remove(BakingFloor))
                        {
                            ulong Old = LightingFile.Fingerprint(BakingFloor);
                            LightingFile.Delete(LightingFile.DungeonPath(WorldStream.Slot, Old));
                            LightingFile.Delete(LightingFile.DungeonLightmapPath(WorldStream.Slot, Old));
                            LightingFile.Delete(LightingFile.DungeonChartsPath(WorldStream.Slot, Old));
                        }
                        if (Bake.Quality && HasLightingFolder())
                        {
                            ulong Fingerprint = LightingFile.Fingerprint(BakingFloor);
                            LightingVolumeData Volume = new LightingVolumeData(Bake.Level, Bake.Origin, DungeonLightBake.Step, Bake.SizeX, Bake.SizeY, Bake.SizeZ, Bake.ArrayLight, Bake.ArrayAim, null);
                            LightingFile.Write(LightingFile.DungeonPath(WorldStream.Slot, Fingerprint), Fingerprint, Volume);
                            WriteLightmap(Fingerprint, Bake.Lightmap);
                        }
                    }
                }
            }

            ShownBake = Floor.LightBake;
            if (ShownBake != null && UploadedBake != ShownBake)
            {
                Upload(Device, ShownBake);
            }
        }

        public void RequestQuality(LightTraceSettings Settings)
        {
            if (ShownFloor != null)
            {
                Queue(ShownFloor, Settings);
            }
        }

        public void RequestFast()
        {
            if (ShownFloor != null)
            {
                Queue(ShownFloor, null);
            }
        }

        internal void Request(DungeonFloor Floor, int Level)
        {
            LightTraceSettings Settings = null;
            switch (Level)
            {
                case 1:
                    Settings = LightTraceSettings.Quality;
                    break;

                case 2:
                    Settings = LightTraceSettings.Ultra;
                    break;

                case 3:
                    Settings = LightTraceSettings.Max;
                    break;
            }
            Queue(Floor, Settings);
        }

        void BindWorld()
        {
            if (ActiveWorld != WorldStream.Slot)
            {
                if (Baker != null)
                {
                    Baker.Dispose();
                    Baker = null;
                }
                DicRequested.Clear();
                RemoveSavedFast.Clear();
                ListLoadTried.Clear();
                ReleaseTextures();
                ActiveWorld = WorldStream.Slot;
            }
        }

        void Queue(DungeonFloor Floor, LightTraceSettings Settings)
        {
            BindWorld();
            DicRequested[Floor] = Settings;
        }

        internal string Status(DungeonFloor Floor)
        {
            if (!PictureOptions.BakedLight || !PictureOptions.Lamps)
            {
                return "Baked lighting off";
            }
            if (DicRequested.ContainsKey(Floor))
            {
                return "Floor bake queued";
            }
            if (Baker != null && Baker.IsBaking(Floor))
            {
                return Baker.Status();
            }
            if (Floor.LightBake == null)
            {
                return "Preparing floor lighting";
            }
            switch (Floor.LightBake.Level)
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

        // A bake without lightmaps drops the files of an older Max bake, which would otherwise come back with it.
        static void WriteLightmap(ulong Fingerprint, BakedLightmap Lightmap)
        {
            string LightmapPathName = LightingFile.DungeonLightmapPath(WorldStream.Slot, Fingerprint);
            string ChartsPathName = LightingFile.DungeonChartsPath(WorldStream.Slot, Fingerprint);
            if (Lightmap == null)
            {
                LightingFile.Delete(LightmapPathName);
                LightingFile.Delete(ChartsPathName);
                return;
            }

            LightingFile.WriteLightmap(LightmapPathName, ChartsPathName, Fingerprint, Lightmap);
        }

        static BakedLightmap ReadLightmap(DungeonFloor Floor, ulong Fingerprint)
        {
            List<string> ListModelPath = new List<string>();
            List<Matrix> ListWorld = new List<Matrix>();
            PlacedBoxDraw.CopyDungeonLightmapPieces(Floor, ListModelPath, ListWorld, new List<bool>());
            return LightingFile.ReadLightmap(LightingFile.DungeonLightmapPath(WorldStream.Slot, Fingerprint), LightingFile.DungeonChartsPath(WorldStream.Slot, Fingerprint), Fingerprint, ListModelPath.Count);
        }

        static bool HasLightingFolder()
        {
            return WorldStream.Slot != null && !string.IsNullOrEmpty(WorldStream.Slot.Folder);
        }

        bool LoadSavedBake(DungeonFloor Floor)
        {
            if (ListLoadTried.Contains(Floor) || !HasLightingFolder())
            {
                return false;
            }

            ListLoadTried.Add(Floor);
            ulong Fingerprint = LightingFile.Fingerprint(Floor);
            LightingVolumeData Volume = LightingFile.Read(LightingFile.DungeonPath(WorldStream.Slot, Fingerprint), Fingerprint);
            if (Volume == null)
            {
                return false;
            }

            DungeonLightBake Bake = new DungeonLightBake(Volume.Origin, Volume.SizeX, Volume.SizeY, Volume.SizeZ, Volume.Level, ReadLightmap(Floor, Fingerprint));
            Array.Copy(Volume.ArrayLight, Bake.ArrayLight, Bake.ArrayLight.Length);
            Array.Copy(Volume.ArrayAim, Bake.ArrayAim, Bake.ArrayAim.Length);
            Floor.LightBake = Bake;
            return true;
        }

        public bool IsTracing()
        {
            return DicRequested.Count > 0 || (Baker != null && ShownFloor != null && Baker.IsBaking(ShownFloor) && Baker.IsQuality());
        }

        void Upload(GraphicsDevice Device, DungeonLightBake Bake)
        {
            ReleaseTextures();
            Light = new Texture3D(Device, Bake.SizeX, Bake.SizeZ, Bake.SizeY, false, SurfaceFormat.HalfVector4);
            Light.SetData(Bake.ArrayLight);
            Aim = new Texture3D(Device, Bake.SizeX, Bake.SizeZ, Bake.SizeY, false, SurfaceFormat.HalfVector4);
            Aim.SetData(Bake.ArrayAim);
            UploadedBake = Bake;
            ArrayMin[0] = new Vector4(Bake.Origin, DungeonLightBake.Step);
            ArraySize[0] = new Vector4(Bake.SizeX, Bake.SizeY, Bake.SizeZ, 0f);
            ArrayInfo[0] = BakedLightParameters.Info(Bake.Quality, false);
            if (Bake.Lightmap != null)
            {
                ShownLightmap = new LightmapTextures(Device, Bake.Lightmap);
                List<string> ListModelPath = new List<string>();
                List<Matrix> ListWorld = new List<Matrix>();
                PlacedBoxDraw.CopyDungeonLightmapPieces(ShownFloor, ListModelPath, ListWorld, new List<bool>());
                for (int P = 0; P < ListModelPath.Count && P < Bake.Lightmap.ListTriangleStart.Count; P++)
                {
                    if (!DicLightmapPieceByWorld.ContainsKey(ListWorld[P]))
                    {
                        DicLightmapPieceByWorld.Add(ListWorld[P], new DungeonLightmapPiece(ListModelPath[P], Bake.Lightmap.ListTriangleStart[P]));
                    }
                }
            }
        }

        // World is the piece's pose as the color pass draws it. A piece the bake did not chart keeps the volume.
        public void SelectLightmapPiece(string ModelPath, Matrix World)
        {
            SelectedTriangleStart = -1;
            DungeonLightmapPiece LightmapPiece;
            if (ShownLightmap == null || !HasBakedLight() || !DicLightmapPieceByWorld.TryGetValue(World, out LightmapPiece) || LightmapPiece.ModelPath != ModelPath)
            {
                return;
            }

            SelectedTriangleStart = LightmapPiece.TriangleStart;
        }

        public void ClearLightmapPiece()
        {
            SelectedTriangleStart = -1;
        }

        // PartTriangleStart is the drawn part's first triangle in its model's lightmap order, or -1 for a part without one.
        // The pieces were baked in the render frame, so the lightmap's origin is the frame's.
        public void ApplyLightmap(Effect Shade, int PartTriangleStart)
        {
            if (SelectedTriangleStart < 0 || PartTriangleStart < 0)
            {
                LightmapTextures.ApplyNone(Shade);
                return;
            }

            ShownLightmap.Apply(Shade, SelectedTriangleStart + PartTriangleStart, Vector3.Zero);
        }

        public void Hide()
        {
            Shown = false;
        }

        public bool IsShown()
        {
            return Shown;
        }

        // Without it, DungeonGlow sends every nearby candle to the shader instead.
        public bool HasBakedLight()
        {
            return Shown && ShownBake != null && DungeonGlow.Dark && PictureOptions.BakedLight;
        }

        public void Apply(Effect Shade)
        {
            if (!HasBakedLight())
            {
                BakedLightParameters.Apply(Shade, 0, ArrayMin, ArraySize, ArrayInfo, Vector3.One, Light, Aim, null, true);
                return;
            }

            BakedLightParameters.Apply(Shade, 1, ArrayMin, ArraySize, ArrayInfo, new Vector3(ShownBake.SizeX, ShownBake.SizeZ, ShownBake.SizeY), Light, Aim, null, true);
        }

        void ReleaseTextures()
        {
            if (Light != null)
            {
                Light.Dispose();
                Aim.Dispose();
            }

            if (ShownLightmap != null)
            {
                ShownLightmap.Dispose();
            }

            Light = null;
            Aim = null;
            ShownLightmap = null;
            DicLightmapPieceByWorld.Clear();
            SelectedTriangleStart = -1;
            UploadedBake = null;
        }

        public void Dispose()
        {
            if (Baker != null)
            {
                Baker.Dispose();
            }

            ReleaseTextures();
        }
    }
}
