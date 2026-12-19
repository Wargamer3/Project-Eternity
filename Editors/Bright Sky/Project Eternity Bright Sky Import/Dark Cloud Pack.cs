using System;
using System.Collections.Generic;
using System.Text;

namespace ProjectEternity.Editors.BrightSkyImport
{
    /// <summary>
    /// A pack file of the game (.pak, .pac, .chr...): a chain of 80-byte member headers.
    /// Each header holds the member name (64 bytes), then the data offset, the data size and the offset of the next header, all relative to the header.
    /// </summary>
    public static class DarkCloudPack
    {
        private const int NameLength = 64;
        private const int HeaderLength = 76;

        /// <summary>
        /// The names of the pack's members, in order.
        /// </summary>
        public static List<string> GetMemberNames(byte[] ArrayPack)
        {
            List<string> ListMemberName = new List<string>();
            int HeaderOffset = 0;

            while (HeaderOffset + HeaderLength <= ArrayPack.Length && ArrayPack[HeaderOffset] != 0)
            {
                ListMemberName.Add(GetMemberName(ArrayPack, HeaderOffset));

                int NextHeaderOffset = BitConverter.ToInt32(ArrayPack, HeaderOffset + NameLength + 8);
                if (NextHeaderOffset < HeaderLength)
                {
                    break;
                }

                HeaderOffset += NextHeaderOffset;
            }

            return ListMemberName;
        }

        /// <summary>
        /// The bytes of the member named MemberName, or null when the pack has no such member.
        /// </summary>
        public static byte[] GetMember(byte[] ArrayPack, string MemberName)
        {
            int HeaderOffset = 0;

            while (HeaderOffset + HeaderLength <= ArrayPack.Length && ArrayPack[HeaderOffset] != 0)
            {
                string ActiveMemberName = GetMemberName(ArrayPack, HeaderOffset);
                int DataOffset = BitConverter.ToInt32(ArrayPack, HeaderOffset + NameLength);
                int DataSize = BitConverter.ToInt32(ArrayPack, HeaderOffset + NameLength + 4);
                int NextHeaderOffset = BitConverter.ToInt32(ArrayPack, HeaderOffset + NameLength + 8);

                if (string.Equals(ActiveMemberName, MemberName, StringComparison.OrdinalIgnoreCase))
                {
                    if (DataOffset < 0 || DataSize < 0 || HeaderOffset + DataOffset + DataSize > ArrayPack.Length)
                    {
                        return null;
                    }

                    byte[] ArrayMember = new byte[DataSize];
                    Array.Copy(ArrayPack, HeaderOffset + DataOffset, ArrayMember, 0, DataSize);
                    return ArrayMember;
                }

                if (NextHeaderOffset < HeaderLength)
                {
                    return null;
                }

                HeaderOffset += NextHeaderOffset;
            }

            return null;
        }

        private static string GetMemberName(byte[] ArrayPack, int HeaderOffset)
        {
            int NameEnd = 0;
            while (NameEnd < NameLength && ArrayPack[HeaderOffset + NameEnd] != 0)
            {
                ++NameEnd;
            }

            return Encoding.ASCII.GetString(ArrayPack, HeaderOffset, NameEnd);
        }
    }
}
