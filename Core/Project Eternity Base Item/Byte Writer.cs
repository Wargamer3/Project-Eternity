using System;

namespace ProjectEternity.Core.Online
{
    public unsafe class ByteWriter
    {
        private const int InitialCapacity = 64;

        //Capacity doubles when full, only the first WrittenLength bytes hold data.
        protected byte[] WriteBuffer;
        protected int WrittenLength;

        public int Length
        {
            get
            {
                return WrittenLength;
            }
        }

        public ByteWriter()
        {
            WriteBuffer = new byte[InitialCapacity];
            WrittenLength = 0;
        }

        public string GetDebugContent()
        {
           return System.Text.Encoding.Unicode.GetString(WriteBuffer, 0, WrittenLength); //UTF-16 encoding
        }

        public byte[] GetBytes()
        {
            byte[] ArrayWrittenData = new byte[WrittenLength];
            Buffer.BlockCopy(WriteBuffer, 0, ArrayWrittenData, 0, WrittenLength);

            return ArrayWrittenData;
        }

        public void ClearWriteBuffer()
        {
            WrittenLength = 0;
        }

        public void AppendBoolean(bool NewEntry)
        {
            if (NewEntry)
            {
                AppendByte(1);
            }
            else
            {
                AppendByte(0);
            }
        }

        public void AppendByte(byte NewEntry)
        {
            ReserveSpace(1);
            WriteBuffer[WrittenLength] = NewEntry;
            WrittenLength += 1;
        }

        public void AppendByteArray(byte[] NewEntry)
        {
            AppendInt32(NewEntry.Length);
            AppendRawBytes(NewEntry);
        }

        public void AppendInt32(int NewEntry)
        {
            Append4ByteArray((byte*)&NewEntry);
        }

        public void AppendUInt32(uint NewEntry)
        {
            Append4ByteArray((byte*)&NewEntry);
        }

        public void AppendInt64(long NewEntry)
        {
            Append8ByteArray((byte*)&NewEntry);
        }

        public void AppendUInt64(ulong NewEntry)
        {
            Append8ByteArray((byte*)&NewEntry);
        }

        public void AppendFloat(float NewEntry)
        {
            Append4ByteArray((byte*)&NewEntry);
        }

        public void AppendDouble(double NewEntry)
        {
            Append8ByteArray((byte*)&NewEntry);
        }

        public void AppendString(string NewEntry)
        {
            byte[] ArrayTextData;

            if (string.IsNullOrEmpty(NewEntry))
            {
                ArrayTextData = new byte[0];
            }
            else
            {
                ArrayTextData = System.Text.Encoding.Unicode.GetBytes(NewEntry); //UTF-16 encoding
            }

            AppendInt32(ArrayTextData.Length);
            AppendRawBytes(ArrayTextData);
        }

        /// <summary>
        /// Overwrite 4 bytes already written at Position, used to store a length once the data after it is known.
        /// </summary>
        public void ReplaceInt32(int Position, int NewValue)
        {
            int OriginalLength = WrittenLength;
            WrittenLength = Position;
            AppendInt32(NewValue);
            WrittenLength = OriginalLength;
        }

        private void AppendRawBytes(byte[] ArrayNewData)
        {
            ReserveSpace(ArrayNewData.Length);
            Buffer.BlockCopy(ArrayNewData, 0, WriteBuffer, WrittenLength, ArrayNewData.Length);
            WrittenLength += ArrayNewData.Length;
        }

        private void Append4ByteArray(byte* DataPointer)
        {
            ReserveSpace(4);

            //Big-endian on the wire, ByteReader reverses it back.
            if (BitConverter.IsLittleEndian)
            {
                WriteBuffer[WrittenLength] = DataPointer[3];
                WriteBuffer[WrittenLength + 1] = DataPointer[2];
                WriteBuffer[WrittenLength + 2] = DataPointer[1];
                WriteBuffer[WrittenLength + 3] = DataPointer[0];
            }
            else
            {
                WriteBuffer[WrittenLength] = DataPointer[0];
                WriteBuffer[WrittenLength + 1] = DataPointer[1];
                WriteBuffer[WrittenLength + 2] = DataPointer[2];
                WriteBuffer[WrittenLength + 3] = DataPointer[3];
            }

            WrittenLength += 4;
        }

        private void Append8ByteArray(byte* DataPointer)
        {
            ReserveSpace(8);

            for (int B = 0; B < 8; ++B)
            {
                if (BitConverter.IsLittleEndian)
                {
                    WriteBuffer[WrittenLength + B] = DataPointer[7 - B];
                }
                else
                {
                    WriteBuffer[WrittenLength + B] = DataPointer[B];
                }
            }

            WrittenLength += 8;
        }

        private void ReserveSpace(int AddedLength)
        {
            int RequiredCapacity = WrittenLength + AddedLength;

            if (RequiredCapacity <= WriteBuffer.Length)
            {
                return;
            }

            int NewCapacity = WriteBuffer.Length * 2;
            while (NewCapacity < RequiredCapacity)
            {
                NewCapacity *= 2;
            }

            byte[] ArrayNewBuffer = new byte[NewCapacity];
            Buffer.BlockCopy(WriteBuffer, 0, ArrayNewBuffer, 0, WrittenLength);
            WriteBuffer = ArrayNewBuffer;
        }
    }
}
