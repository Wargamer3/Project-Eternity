using System;

namespace ProjectEternity.Core.Online
{
    public unsafe class ByteReader
    {
        protected byte[] ReadBuffer;
        protected int ReadBufferPos;

        public bool CanRead
        {
            get
            {
                return ReadBufferPos < ReadBuffer.Length;
            }
        }

        protected ByteReader()
        {
            ReadBuffer = new byte[0];
            ReadBufferPos = 0;
        }

        public ByteReader(byte[] ReadBuffer)
        {
            this.ReadBuffer = ReadBuffer;
            ReadBufferPos = 0;
        }

        public void Clear()
        {
            ReadBuffer = new byte[0];
            ReadBufferPos = 0;
        }

        public bool ReadBoolean()
        {
            return ReadBuffer[ReadBufferPos++] == 1 ? true : false;
        }

        public byte ReadByte()
        {
            return ReadBuffer[ReadBufferPos++];
        }

        public byte[] ReadByteArray()
        {
            int ArrayLength = ReadInt32();
            byte[] ArrayData = new byte[ArrayLength];

            Buffer.BlockCopy(ReadBuffer, ReadBufferPos, ArrayData, 0, ArrayLength);

            ReadBufferPos += ArrayLength;

            return ArrayData;
        }

        public int ReadInt32()
        {
            int Value;
            Read4Bytes((byte*)&Value);
            return Value;
        }

        public long ReadInt64()
        {
            long Value;
            Read8Bytes((byte*)&Value);
            return Value;
        }

        public uint ReadUInt32()
        {
            uint Value;
            Read4Bytes((byte*)&Value);
            return Value;
        }

        public ulong ReadUInt64()
        {
            ulong Value;
            Read8Bytes((byte*)&Value);
            return Value;
        }

        public float ReadFloat()
        {
            float Value;
            Read4Bytes((byte*)&Value);
            return Value;
        }

        public double ReadDouble()
        {
            double Value;
            Read8Bytes((byte*)&Value);
            return Value;
        }

        private void Read4Bytes(byte* DataPointer)
        {
            for (int B = 0; B < 4; ++B)
            {
                if (BitConverter.IsLittleEndian)
                {
                    DataPointer[B] = ReadBuffer[ReadBufferPos + 3 - B];
                }
                else
                {
                    DataPointer[B] = ReadBuffer[ReadBufferPos + B];
                }
            }

            ReadBufferPos += 4;
        }

        private void Read8Bytes(byte* DataPointer)
        {
            for (int B = 0; B < 8; ++B)
            {
                if (BitConverter.IsLittleEndian)
                {
                    DataPointer[B] = ReadBuffer[ReadBufferPos + 7 - B];
                }
                else
                {
                    DataPointer[B] = ReadBuffer[ReadBufferPos + B];
                }
            }

            ReadBufferPos += 8;
        }

        public string ReadString()
        {
            int TextLength = ReadInt32();
            string Text = System.Text.Encoding.Unicode.GetString(ReadBuffer, ReadBufferPos, TextLength); //UTF-16 encoding
            ReadBufferPos += TextLength;

            return Text;
        }
    }
}
