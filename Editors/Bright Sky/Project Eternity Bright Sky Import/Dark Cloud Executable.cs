using System;
using System.Text;
using System.Collections.Generic;

namespace ProjectEternity.Editors.BrightSkyImport
{
    /// <summary>
    /// The game's PS2 executable (an ELF file), read by memory address through its loadable segments.
    /// </summary>
    public class DarkCloudExecutable
    {
        private const int LoadableSegmentType = 1;

        private readonly byte[] ArrayData;
        private readonly List<ExecutableSegment> ListSegment;

        public DarkCloudExecutable(byte[] ArrayData)
        {
            this.ArrayData = ArrayData;
            ListSegment = new List<ExecutableSegment>();

            //0x7F followed by "ELF".
            if (ArrayData.Length < 0x34 || ArrayData[0] != 0x7F || ArrayData[1] != 0x45 || ArrayData[2] != 0x4C || ArrayData[3] != 0x46)
            {
                return;
            }

            int ProgramHeaderOffset = BitConverter.ToInt32(ArrayData, 0x1C);
            int ProgramHeaderCount = BitConverter.ToUInt16(ArrayData, 0x2C);

            for (int H = 0; H < ProgramHeaderCount; ++H)
            {
                int HeaderOffset = ProgramHeaderOffset + H * 32;
                if (HeaderOffset + 32 > ArrayData.Length)
                {
                    break;
                }

                int SegmentType = BitConverter.ToInt32(ArrayData, HeaderOffset);
                int FileOffset = BitConverter.ToInt32(ArrayData, HeaderOffset + 4);
                int Address = BitConverter.ToInt32(ArrayData, HeaderOffset + 8);
                int FileSize = BitConverter.ToInt32(ArrayData, HeaderOffset + 16);

                if (SegmentType == LoadableSegmentType && FileSize > 0 && FileOffset + FileSize <= ArrayData.Length)
                {
                    ListSegment.Add(new ExecutableSegment(FileOffset, Address, FileSize));
                }
            }
        }

        public bool HasAddress(int Address, int Length)
        {
            int FileOffset = GetFileOffset(Address);
            if (FileOffset < 0)
            {
                return false;
            }

            return GetFileOffset(Address + Length - 1) == FileOffset + Length - 1;
        }

        public int ReadByte(int Address)
        {
            return ArrayData[GetFileOffset(Address)];
        }

        public int ReadSignedByte(int Address)
        {
            int Value = ArrayData[GetFileOffset(Address)];
            if (Value > 127)
            {
                return Value - 256;
            }

            return Value;
        }

        public int ReadInt16(int Address)
        {
            return BitConverter.ToInt16(ArrayData, GetFileOffset(Address));
        }

        public int ReadInt32(int Address)
        {
            return BitConverter.ToInt32(ArrayData, GetFileOffset(Address));
        }

        public uint ReadUInt32(int Address)
        {
            return BitConverter.ToUInt32(ArrayData, GetFileOffset(Address));
        }

        public float ReadSingle(int Address)
        {
            return BitConverter.ToSingle(ArrayData, GetFileOffset(Address));
        }

        /// <summary>
        /// The ASCII text at Address, up to its first zero or MaximumLength bytes.
        /// </summary>
        public string ReadString(int Address, int MaximumLength)
        {
            int FileOffset = GetFileOffset(Address);
            int Length = 0;

            while (Length < MaximumLength && ArrayData[FileOffset + Length] != 0)
            {
                ++Length;
            }

            return Encoding.ASCII.GetString(ArrayData, FileOffset, Length);
        }

        private int GetFileOffset(int Address)
        {
            foreach (ExecutableSegment ActiveSegment in ListSegment)
            {
                if (Address >= ActiveSegment.Address && Address < ActiveSegment.Address + ActiveSegment.FileSize)
                {
                    return ActiveSegment.FileOffset + Address - ActiveSegment.Address;
                }
            }

            return -1;
        }
    }
}
