using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One function record (EPARTS_FUNC_DATA, 0xC0 bytes) of a part of a town map's scene.scn, as LoadPTS reads them: what stands on the part
    /// and when, its hours from StartHour to EndHour. The archive is a PTS pack (a 0x10 header, then 0x30 entries of name and offset); each
    /// member is an EPARTS_ARCHIVE whose info_offset (4) leads to the part's EPARTS_INFO_HEADER, whose func (0x70) and func_count (0x74) list
    /// the records, and whose lod0_offset (0x48) leads to the model the import wrote with that offset in its name.
    /// </summary>
    public class DungeonSceneFunction
    {
        public const int ObjectTimerKind = 9;
        public const int FireLargeKind = 3;
        public const int FireSmallKind = 12;
        public const int FireMediumKind = 5;
        public const int FireDoubleKind = 13;
        public const int SoundKind = 21;

        /// <summary>
        /// EPARTS_FUNC_UNK_E: a lamp that is not drawn and lights its own part during its hours, its parameters the light's colour.
        /// </summary>
        public const int LampKind = 14;

        /// <summary>
        /// EPARTS_FUNC_SMOKE: a chimney's smoke (DungeonTownPuffs), its size in Parameters.X.
        /// </summary>
        public const int SmokeKind = 4;

        /// <summary>
        /// EPARTS_FUNC_OBJ_ANIME: an animation of the frame it names (DungeonSceneAnimation).
        /// </summary>
        public const int ObjectAnimationKind = 6;

        /// <summary>
        /// EPARTS_FUNC_EVENT: an event point, its program in Values.X, its range in Parameters.X (DungeonEventPoint).
        /// </summary>
        public const int EventKind = 18;

        /// <summary>
        /// EPARTS_FUNC_ITEM_BOX: a treasure box (DungeonTownBox).
        /// </summary>
        public const int ItemBoxKind = 17;

        // EPARTS_FUNC kinds of the georama's houses (objanime.hpp): where a villager stands, a door and its two sides, the fixed camera of an
        // interior.
        public const int VillagerKind = 1;
        public const int DoorKind = 2;
        public const int CameraKind = 7;
        public const int DoorSideAKind = 10;
        public const int DoorSideBKind = 11;

        private const int PackHeaderSize = 0x10;
        private const int PackEntrySize = 0x30;
        private const int PackEntryCountOffset = 4;
        private const int PackEntryNameSize = 0x10;
        private const int ArchiveInfoOffset = 4;
        private const int ArchiveModelOffset = 0x48;
        private const int InfoFunctionOffset = 0x70;
        private const int InfoFunctionCountOffset = 0x74;
        private const int FunctionSize = 0xC0;
        private const int FunctionKindOffset = 0x10;
        private const int FunctionStartOffset = 0x18;
        private const int FunctionEndOffset = 0x1C;
        private const int FunctionLinkOffset = 0x20;
        private const int FunctionFlagOffset = 0x24;
        private const int FunctionShownOffset = 0x28;
        private const int FunctionFrameNameOffset = 0x30;
        private const int FunctionFrameNameSize = 0x10;
        private const int FunctionPositionOffset = 0x40;
        private const int FunctionRotationOffset = 0x50;
        private const int FunctionParametersOffset = 0x60;
        private const int FunctionValuesOffset = 0x70;
        private const int FunctionMatrixOffset = 0x80;
        private const int MatrixFloatCount = 16;

        public readonly string PartName;

        /// <summary>
        /// Where the part's model starts in scene.scn, as the imported model's name ends with it.
        /// </summary>
        public readonly long ModelOffset;
        public readonly int Kind;
        public readonly float StartHour;
        public readonly float EndHour;
        public readonly int LinkNumber;
        public readonly int CompletionFlag;
        public readonly string FrameName;
        public readonly Vector3 Position;
        public readonly Vector3 Rotation;

        /// <summary>
        /// A sound's other end when W is 1 (a line it is heard along), a fire's size.
        /// </summary>
        public readonly Vector4 Parameters;

        /// <summary>
        /// A sound's number (X), the distance it is full up to (Y) and the one it fades out at (Z).
        /// </summary>
        public readonly Vector4 Values;

        /// <summary>
        /// The record's own matrix (0x80), its frame's in the part: an interior's camera stands at its translation, which its position can
        /// differ from (SetCameraPos).
        /// </summary>
        public readonly Matrix Transform;

        /// <summary>
        /// LoadPTS: whether the record's map flag starts clear, the record on (the byte at 0x28); a new game's flag is set for one that is not,
        /// such as the box of Dran's Windmill, which its scene brings out.
        /// </summary>
        public bool StartsShown;

        public DungeonSceneFunction(string PartName, long ModelOffset, int Kind, float StartHour, float EndHour, int LinkNumber, int CompletionFlag,
            string FrameName, Vector3 Position, Vector3 Rotation, Vector4 Parameters, Vector4 Values)
            : this(PartName, ModelOffset, Kind, StartHour, EndHour, LinkNumber, CompletionFlag, FrameName, Position, Rotation, Parameters, Values,
                  Matrix.CreateTranslation(Position))
        {
        }

        public DungeonSceneFunction(string PartName, long ModelOffset, int Kind, float StartHour, float EndHour, int LinkNumber, int CompletionFlag,
            string FrameName, Vector3 Position, Vector3 Rotation, Vector4 Parameters, Vector4 Values, Matrix Transform)
        {
            this.Transform = Transform;
            this.PartName = PartName;
            this.ModelOffset = ModelOffset;
            this.Kind = Kind;
            this.StartHour = StartHour;
            this.EndHour = EndHour;
            this.LinkNumber = LinkNumber;
            this.CompletionFlag = CompletionFlag;
            this.FrameName = FrameName;
            this.Position = Position;
            this.Rotation = Rotation;
            this.Parameters = Parameters;
            this.Values = Values;
            StartsShown = true;
        }

        /// <summary>
        /// Every record of every part of the pack, in its order; none when the file is not there or too short.
        /// </summary>
        public static List<DungeonSceneFunction> ReadAll(string ScenePath)
        {
            List<DungeonSceneFunction> ListFunction = new List<DungeonSceneFunction>();
            if (!File.Exists(ScenePath))
            {
                return ListFunction;
            }

            byte[] ArrayScene = File.ReadAllBytes(ScenePath);
            if (ArrayScene.Length < PackHeaderSize)
            {
                return ListFunction;
            }

            int EntryCount = BitConverter.ToInt32(ArrayScene, PackEntryCountOffset);
            for (int E = 0; E < EntryCount; ++E)
            {
                int EntryOffset = PackHeaderSize + E * PackEntrySize;
                if (EntryOffset + PackEntrySize > ArrayScene.Length)
                {
                    break;
                }

                string PartName = ReadName(ArrayScene, EntryOffset, PackEntryNameSize);
                int ArchiveOffset = BitConverter.ToInt32(ArrayScene, EntryOffset + PackEntryNameSize);
                if (ArchiveOffset < 0 || ArchiveOffset + ArchiveModelOffset + 4 > ArrayScene.Length)
                {
                    continue;
                }

                int InfoOffset = ArchiveOffset + BitConverter.ToInt32(ArrayScene, ArchiveOffset + ArchiveInfoOffset);
                long ModelOffset = ArchiveOffset + BitConverter.ToInt32(ArrayScene, ArchiveOffset + ArchiveModelOffset);
                if (InfoOffset < 0 || InfoOffset + InfoFunctionCountOffset + 4 > ArrayScene.Length)
                {
                    continue;
                }

                int FunctionTable = InfoOffset + BitConverter.ToInt32(ArrayScene, InfoOffset + InfoFunctionOffset);
                int FunctionCount = BitConverter.ToInt32(ArrayScene, InfoOffset + InfoFunctionCountOffset);
                for (int F = 0; F < FunctionCount; ++F)
                {
                    int Record = FunctionTable + F * FunctionSize;
                    if (Record < 0 || Record + FunctionSize > ArrayScene.Length)
                    {
                        break;
                    }

                    DungeonSceneFunction NewFunction = new DungeonSceneFunction(PartName, ModelOffset, BitConverter.ToInt32(ArrayScene, Record + FunctionKindOffset),
                        BitConverter.ToSingle(ArrayScene, Record + FunctionStartOffset), BitConverter.ToSingle(ArrayScene, Record + FunctionEndOffset),
                        BitConverter.ToInt32(ArrayScene, Record + FunctionLinkOffset), BitConverter.ToInt32(ArrayScene, Record + FunctionFlagOffset),
                        ReadName(ArrayScene, Record + FunctionFrameNameOffset, FunctionFrameNameSize), ReadVector3(ArrayScene, Record + FunctionPositionOffset),
                        ReadVector3(ArrayScene, Record + FunctionRotationOffset), ReadVector4(ArrayScene, Record + FunctionParametersOffset),
                        ReadVector4(ArrayScene, Record + FunctionValuesOffset), ReadMatrix(ArrayScene, Record + FunctionMatrixOffset));
                    NewFunction.StartsShown = ArrayScene[Record + FunctionShownOffset] != 0;
                    ListFunction.Add(NewFunction);
                }
            }

            return ListFunction;
        }

        /// <summary>
        /// EdCheckTime and CheckEditEffect on the clock (0 to 12 from 10:00, ConvertTime): on from the start to before the end, across midnight
        /// when the start is later; always on when they are the same.
        /// </summary>
        public bool IsOn(float Clock)
        {
            return CheckTime(Clock, DungeonPartSet.ConvertTime(StartHour), DungeonPartSet.ConvertTime(EndHour));
        }

        /// <summary>
        /// EdCheckTime: on from Start to End on the clock, across midnight when Start is the later; always on when they are the same.
        /// </summary>
        public static bool CheckTime(float Clock, float Start, float End)
        {
            if (Start > End && Start > Clock && End <= Clock)
            {
                return false;
            }

            if (Start < End && (Start > Clock || End <= Clock))
            {
                return false;
            }

            return true;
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

        private static Vector3 ReadVector3(byte[] ArrayData, int Offset)
        {
            return new Vector3(BitConverter.ToSingle(ArrayData, Offset), BitConverter.ToSingle(ArrayData, Offset + 4), BitConverter.ToSingle(ArrayData, Offset + 8));
        }

        private static Vector4 ReadVector4(byte[] ArrayData, int Offset)
        {
            return new Vector4(ReadVector3(ArrayData, Offset), BitConverter.ToSingle(ArrayData, Offset + 12));
        }

        /// <summary>
        /// A 4 by 4 matrix by rows, its translation in the last row as XNA keeps it.
        /// </summary>
        private static Matrix ReadMatrix(byte[] ArrayData, int Offset)
        {
            float[] ArrayValue = new float[MatrixFloatCount];
            for (int V = 0; V < MatrixFloatCount; ++V)
            {
                ArrayValue[V] = BitConverter.ToSingle(ArrayData, Offset + V * 4);
            }

            return new Matrix(ArrayValue[0], ArrayValue[1], ArrayValue[2], ArrayValue[3], ArrayValue[4], ArrayValue[5], ArrayValue[6], ArrayValue[7],
                ArrayValue[8], ArrayValue[9], ArrayValue[10], ArrayValue[11], ArrayValue[12], ArrayValue[13], ArrayValue[14], ArrayValue[15]);
        }
    }
}
