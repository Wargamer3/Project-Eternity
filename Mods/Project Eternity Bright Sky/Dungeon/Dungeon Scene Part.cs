using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One part of a town map's scene.scn (a PTS pack member, EPARTS_ARCHIVE), as LoadPTS reads it: its name, where its level-of-detail 0
    /// model starts (the offset the imported model's name ends with), its cells (EPARTS_INFO_HEADER) and its collision and camera-collision
    /// models, kept as the game's own MDS bytes for DungeonCollisionMesh. Such as Muska Racka's e04h01, Chief Bonga's house on 3 by 3 cells.
    /// </summary>
    public class DungeonScenePart
    {
        private const int PackHeaderSize = 0x10;
        private const int PackEntrySize = 0x30;
        private const int PackEntryCountOffset = 4;
        private const int PackEntryNameSize = 0x10;
        private const int ArchiveInfoOffset = 4;
        private const int ArchiveModelOffset = 0x48;
        private const int ArchiveModelSizeOffset = 0x58;
        private const int ArchiveCollisionOffset = 0x78;
        private const int ArchiveShadowOffset = 0x90;
        private const int ArchiveShadeOffset = 0xA8;
        private const int ArchiveCameraOffset = 0xC0;
        private const int ArchiveExtraOffset = 0xD8;
        public const long NoExtra = 0;
        private const int InfoHeaderSizeOffset = 0;
        private const int InfoWidthOffset = 8;
        private const int InfoHeightOffset = 0xC;
        private const int InfoKindOffset = 0x10;
        private const int InfoSize = 0x78;

        public readonly string Name;
        public readonly long ModelOffset;
        public readonly int Kind;
        public readonly GeoramaShape Shape;

        /// <summary>
        /// The part's collision model (EPARTS_ARCHIVE's collision chunk, the cfg's _a.mds), or null when it has none.
        /// </summary>
        public readonly byte[] ArrayCollisionMesh;

        /// <summary>
        /// The model only the camera meets (the camera chunk, _v.mds), or null.
        /// </summary>
        public readonly byte[] ArrayCameraMesh;

        /// <summary>
        /// Where the archive's extra chunk starts in scene.scn (LoadPTS's ripple_frame, names[7]: the ripples of a river piece, a bridge or a
        /// pond, as Norune's e01w02_0), the offset the imported model's name ends with; NoExtra for none.
        /// </summary>
        public long ExtraOffset;

        /// <summary>
        /// Where the archive's shadow and shade chunks start in scene.scn (shadow_frame, dropped away from the light, and shade_frame, always
        /// dark), the offsets the imported models' names end with; NoExtra for none.
        /// </summary>
        public long ShadowOffset;
        public long ShadeOffset;

        /// <summary>
        /// Where each of the archive's levels of detail starts in scene.scn, NoExtra for one it lacks: the first is ModelOffset, the next two are
        /// for the distance, and the last is what the building mode shows from above, with no walls inside.
        /// </summary>
        public readonly long[] ArrayDetailOffset;
        public const int DetailCount = 4;

        public DungeonScenePart(string Name, long ModelOffset, int Kind, GeoramaShape Shape, byte[] ArrayCollisionMesh, byte[] ArrayCameraMesh)
        {
            ExtraOffset = NoExtra;
            ShadowOffset = NoExtra;
            ShadeOffset = NoExtra;
            ArrayDetailOffset = new long[] { ModelOffset, NoExtra, NoExtra, NoExtra };
            this.Name = Name;
            this.ModelOffset = ModelOffset;
            this.Kind = Kind;
            this.Shape = Shape;
            this.ArrayCollisionMesh = ArrayCollisionMesh;
            this.ArrayCameraMesh = ArrayCameraMesh;
        }

        /// <summary>
        /// The coarsest level of detail the archive has, which the edit cursor shows of a part not placed yet (CMapParts::preview_frame).
        /// </summary>
        public long GetCoarsestOffset()
        {
            for (int L = DetailCount - 1; L > 0; --L)
            {
                if (ArrayDetailOffset[L] != NoExtra)
                {
                    return ArrayDetailOffset[L];
                }
            }

            return ModelOffset;
        }

        /// <summary>
        /// Every part of the pack, in its order; none when the file is not there.
        /// </summary>
        public static List<DungeonScenePart> ReadAll(string ScenePath)
        {
            List<DungeonScenePart> ListPart = new List<DungeonScenePart>();
            if (!File.Exists(ScenePath))
            {
                return ListPart;
            }

            byte[] ArrayScene = File.ReadAllBytes(ScenePath);
            if (ArrayScene.Length < PackHeaderSize)
            {
                return ListPart;
            }

            int EntryCount = BitConverter.ToInt32(ArrayScene, PackEntryCountOffset);
            for (int E = 0; E < EntryCount; ++E)
            {
                int EntryOffset = PackHeaderSize + E * PackEntrySize;
                if (EntryOffset + PackEntrySize > ArrayScene.Length)
                {
                    break;
                }

                int ArchiveOffset = BitConverter.ToInt32(ArrayScene, EntryOffset + PackEntryNameSize);
                if (ArchiveOffset < 0 || ArchiveOffset + ArchiveCameraOffset + 8 > ArrayScene.Length)
                {
                    continue;
                }

                int InfoOffset = ArchiveOffset + BitConverter.ToInt32(ArrayScene, ArchiveOffset + ArchiveInfoOffset);
                if (InfoOffset < 0 || InfoOffset + InfoSize > ArrayScene.Length)
                {
                    continue;
                }

                int Width = BitConverter.ToInt32(ArrayScene, InfoOffset + InfoWidthOffset);
                int Height = BitConverter.ToInt32(ArrayScene, InfoOffset + InfoHeightOffset);
                int CellOffset = InfoOffset + BitConverter.ToInt32(ArrayScene, InfoOffset + InfoHeaderSizeOffset);
                byte[] ArrayCell = new byte[Math.Max(Width * Height, 0)];
                if (CellOffset >= 0 && CellOffset + ArrayCell.Length <= ArrayScene.Length)
                {
                    Array.Copy(ArrayScene, CellOffset, ArrayCell, 0, ArrayCell.Length);
                }

                DungeonScenePart NewPart = new DungeonScenePart(ReadName(ArrayScene, EntryOffset, PackEntryNameSize),
                    ArchiveOffset + BitConverter.ToInt32(ArrayScene, ArchiveOffset + ArchiveModelOffset), BitConverter.ToInt32(ArrayScene, InfoOffset + InfoKindOffset),
                    new GeoramaShape(Width, Height, ArrayCell), ReadChunk(ArrayScene, ArchiveOffset, ArchiveCollisionOffset),
                    ReadChunk(ArrayScene, ArchiveOffset, ArchiveCameraOffset));
                if (ArchiveOffset + ArchiveExtraOffset + 8 <= ArrayScene.Length && BitConverter.ToInt32(ArrayScene, ArchiveOffset + ArchiveExtraOffset + 4) > 0)
                {
                    NewPart.ExtraOffset = ArchiveOffset + BitConverter.ToInt32(ArrayScene, ArchiveOffset + ArchiveExtraOffset);
                }

                NewPart.ShadowOffset = GetChunkStart(ArrayScene, ArchiveOffset, ArchiveShadowOffset);
                NewPart.ShadeOffset = GetChunkStart(ArrayScene, ArchiveOffset, ArchiveShadeOffset);
                for (int L = 1; L < DetailCount; ++L)
                {
                    if (BitConverter.ToInt32(ArrayScene, ArchiveOffset + ArchiveModelSizeOffset + L * 4) > 0)
                    {
                        NewPart.ArrayDetailOffset[L] = ArchiveOffset + BitConverter.ToInt32(ArrayScene, ArchiveOffset + ArchiveModelOffset + L * 4);
                    }
                }

                ListPart.Add(NewPart);
            }

            return ListPart;
        }

        /// <summary>
        /// The part named Name (a cfg's BLD_PARTS or GROUND name, without ".pts"), or null.
        /// </summary>
        public static DungeonScenePart Find(List<DungeonScenePart> ListPart, string Name)
        {
            foreach (DungeonScenePart ActivePart in ListPart)
            {
                if (ActivePart.Name == Name)
                {
                    return ActivePart;
                }
            }

            return null;
        }

        /// <summary>
        /// Where an archive chunk starts in the pack, NoExtra when its length is 0.
        /// </summary>
        private static long GetChunkStart(byte[] ArrayScene, int ArchiveOffset, int ChunkOffset)
        {
            if (BitConverter.ToInt32(ArrayScene, ArchiveOffset + ChunkOffset + 4) <= 0)
            {
                return NoExtra;
            }

            return ArchiveOffset + BitConverter.ToInt32(ArrayScene, ArchiveOffset + ChunkOffset);
        }

        /// <summary>
        /// An archive chunk given as its offset from the archive and its length; null when the length is 0 or it runs past the pack.
        /// </summary>
        private static byte[] ReadChunk(byte[] ArrayScene, int ArchiveOffset, int ChunkOffset)
        {
            int Offset = ArchiveOffset + BitConverter.ToInt32(ArrayScene, ArchiveOffset + ChunkOffset);
            int Length = BitConverter.ToInt32(ArrayScene, ArchiveOffset + ChunkOffset + 4);
            if (Length <= 0 || Offset < 0 || Offset + Length > ArrayScene.Length)
            {
                return null;
            }

            byte[] ArrayChunk = new byte[Length];
            Array.Copy(ArrayScene, Offset, ArrayChunk, 0, Length);
            return ArrayChunk;
        }

        private static string ReadName(byte[] ArrayData, int Offset, int Size)
        {
            int Length = 0;
            while (Length < Size && ArrayData[Offset + Length] != 0)
            {
                ++Length;
            }

            return Encoding.ASCII.GetString(ArrayData, Offset, Length);
        }
    }
}
