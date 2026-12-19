using System;
using System.Text;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// Reads an SPT stream: little-endian int32 tokens, each followed by the value it names, as SpeedTreeRT's loader does.
    /// </summary>
    public sealed class SpeedTreeTokenReader
    {
        private readonly byte[] ArraySource;
        private int Position;

        public SpeedTreeTokenReader(byte[] ArraySource)
        {
            this.ArraySource = ArraySource;
            Position = 0;
        }

        public bool HasMoreData
        {
            get { return Position < ArraySource.Length; }
        }

        public int GetToken()
        {
            return GetInteger();
        }

        /// <summary>
        /// The next token, without moving past it.
        /// </summary>
        public int PeekToken()
        {
            return BitConverter.ToInt32(ArraySource, Position);
        }

        public int GetInteger()
        {
            int Value = BitConverter.ToInt32(ArraySource, Position);
            Position += 4;
            return Value;
        }

        public float GetSingle()
        {
            float Value = BitConverter.ToSingle(ArraySource, Position);
            Position += 4;
            return Value;
        }

        public bool GetBoolean()
        {
            bool Value = ArraySource[Position] != 0;
            Position += 1;
            return Value;
        }

        public string GetString()
        {
            int Length = GetInteger();
            string Value = Encoding.Latin1.GetString(ArraySource, Position, Length);
            Position += Length;
            return Value;
        }

        public void SkipBoolean()
        {
            Position += 1;
        }

        public void SkipValue()
        {
            Position += 4;
        }

        /// <summary>
        /// Moves past the value that follows Token, whatever its type, for settings the generator does not read.
        /// </summary>
        public void SkipSetting(int Token)
        {
            switch (Token)
            {
                case 1001:
                case 1002:
                case 1003:
                case 1004:
                case 1005:
                case 1007:
                case 1008:
                case 1009:
                case 1010:
                case 1011:
                case 1012:
                case 1015:
                case 1016:
                case 1017:
                case 7000:
                case 7001:
                case 8000:
                case 8001:
                case 9000:
                case 9001:
                case 9005:
                case 9006:
                case 10000:
                case 10001:
                case 12000:
                case 12001:
                case 13000:
                case 13001:
                case 14000:
                case 14001:
                case 18000:
                case 18001:
                case 19000:
                case 19001:
                case 20000:
                case 20001:
                case 25000:
                case 25001:
                case 28000:
                case 28001:
                case 30000:
                case 30001:
                case 60000:
                case 60001:
                case 60002:
                case 60003:
                case 60004:
                case 60005:
                case 60009:
                case 70000:
                case 70001:
                case 71000:
                case 71002:
                case 71005:
                case 71011:
                case 71014:
                case 71015:
                case 72000:
                case 72004:
                case 73000:
                case 73001:
                case 73002:
                case 73003:
                case 75000:
                case 75001:
                    break;

                case 2002:
                case 3003:
                case 3006:
                case 3009:
                case 4000:
                case 5006:
                case 10006:
                case 10007:
                case 13007:
                case 20003:
                case 20004:
                case 25007:
                case 28002:
                case 72001:
                case 75004:
                    SkipBoolean();
                    break;

                case 2000:
                case 4003:
                case 10005:
                case 13005:
                case 14002:
                case 18005:
                case 20002:
                case 60006:
                case 70002:
                case 70003:
                case 70004:
                case 70005:
                case 70006:
                case 70007:
                case 70008:
                case 71003:
                    GetString();
                    break;

                case 71010:
                    Position += 8;
                    break;

                case 4001:
                case 4004:
                case 4005:
                case 4006:
                case 5000:
                case 5001:
                case 5002:
                case 5003:
                case 5004:
                case 18002:
                case 18003:
                case 18004:
                case 71006:
                case 71007:
                case 71008:
                case 71009:
                    Position += 12;
                    break;

                case 12002:
                    Position += 16;
                    break;

                case 12003:
                    Position += 20;
                    break;

                case 12004:
                    Position += 24;
                    break;

                case 20005:
                    Position += 32;
                    break;

                case 8003:
                case 8005:
                case 8009:
                    Position += 52;
                    break;

                case 10002:
                case 10003:
                case 10004:
                    int PointCount = GetInteger();
                    Position += PointCount * 32;
                    break;

                default:
                    SkipValue();
                    break;
            }
        }
    }
}
