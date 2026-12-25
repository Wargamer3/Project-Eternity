using System;
using System.IO;
using System.Text;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A compiled monster script, the game's own .stb file read as it is. The header gives the main function, the start of the code and the
    /// numbered programs the monster runs (1 when it appears, 100 each time it is free, 110 when hurt, 120 when defeated).
    /// Code addresses, jumps and strings count from the start of the code; function descriptions sit anywhere in the file.
    /// A dungeon's event script (dun/script/d01/event) also carries the messages its windows show, from the offset its header's sixth word gives.
    /// </summary>
    public class MonsterScript
    {
        public const string FileExtension = ".stb";
        public const int InstructionSize = 12;

        /// <summary>
        /// The code that ends a message (MES_CODE_END).
        /// </summary>
        public const short MessageEnd = -0xFF;

        /// <summary>
        /// Strings are Shift-JIS: Dark Cloud 2's action scripts name motions in Japanese; Dark Cloud's ASCII names read the same.
        /// </summary>
        private static readonly Encoding StringEncoding = CodePagesEncodingProvider.Instance.GetEncoding(932);

        private const int OperationPushConstant = 3;
        private const int ConstantInteger = 1;
        private const int OperationExternal = 21;

        /// <summary>
        /// Instructions stand on words; those of two functions are not always a whole number of instructions apart.
        /// </summary>
        private const int WordSize = 4;

        private readonly byte[] ArrayData;
        private readonly Dictionary<int, int> DicFunctionByProgram;

        public readonly int CodeOffset;
        public readonly int MainFunction;

        /// <summary>
        /// The global variables of a Dark Cloud 2 script signed "SB2" (RS_VERSION_2): slots kept below the stack across programs. 0 for others.
        /// </summary>
        public readonly int GlobalCount;

        /// <summary>
        /// Where the message section starts, or 0 when the script has none.
        /// </summary>
        public readonly int MessageOffset;

        /// <summary>
        /// ScriptPath is relative to the game data, without the extension, such as dun/monstor/e60a.
        /// </summary>
        public MonsterScript(string ScriptPath)
            : this(File.ReadAllBytes(BrightSkyContent.DataPath + ScriptPath + FileExtension))
        {
        }

        public MonsterScript(byte[] ArrayData)
        {
            this.ArrayData = ArrayData;
            DicFunctionByProgram = new Dictionary<int, int>();

            MainFunction = ReadInt(4);
            CodeOffset = ReadInt(8);
            int ProgramTable = ReadInt(12);
            int ProgramCount = ReadInt(16);
            MessageOffset = ReadInt(20);
            GlobalCount = 0;
            if (ArrayData.Length >= 0x1C && ArrayData[0] == 'S' && ArrayData[1] == 'B' && ArrayData[2] == '2')
            {
                GlobalCount = ReadInt(0x18);
            }

            if (MessageOffset <= 0 || MessageOffset + 4 > ArrayData.Length)
            {
                MessageOffset = 0;
            }

            for (int P = 0; P < ProgramCount; ++P)
            {
                int Program = ReadInt(ProgramTable + P * 8);
                if (!DicFunctionByProgram.ContainsKey(Program))
                {
                    DicFunctionByProgram.Add(Program, ReadInt(ProgramTable + P * 8 + 4));
                }
            }
        }

        public bool HasProgram(int Program)
        {
            return DicFunctionByProgram.ContainsKey(Program);
        }

        /// <summary>
        /// The function description a program starts with, or -1 when the script has no such program. A negative program is the main function.
        /// </summary>
        public int GetProgramFunction(int Program)
        {
            if (Program < 0)
            {
                return MainFunction;
            }

            int Function;
            if (DicFunctionByProgram.TryGetValue(Program, out Function))
            {
                return Function;
            }

            return -1;
        }

        public int ReadInt(int Offset)
        {
            return BitConverter.ToInt32(ArrayData, Offset);
        }

        public int GetOperation(int Address)
        {
            return ReadInt(CodeOffset + Address);
        }

        public int GetFirstArgument(int Address)
        {
            return ReadInt(CodeOffset + Address + 4);
        }

        public int GetSecondArgument(int Address)
        {
            return ReadInt(CodeOffset + Address + 8);
        }

        /// <summary>
        /// The function description a call names by its offset from the start of the code.
        /// </summary>
        public int GetCalledFunction(int CodeFunctionOffset)
        {
            return CodeOffset + CodeFunctionOffset;
        }

        /// <summary>
        /// The place of a call to an external function without arguments among all those of the script, from 1: what tells one scene of a script from the
        /// others. Address is that of the call.
        /// </summary>
        public int GetCallNumber(int ExternalFunction, int Address)
        {
            int CallNumber = 0;
            for (int Place = CodeOffset; Place <= CodeOffset + Address - InstructionSize; Place += WordSize)
            {
                if (ReadInt(Place) == OperationPushConstant && ReadInt(Place + WordSize) == ConstantInteger && ReadInt(Place + WordSize * 2) == ExternalFunction
                    && ReadInt(Place + InstructionSize) == OperationExternal && ReadInt(Place + InstructionSize + WordSize) == 1)
                {
                    ++CallNumber;
                }
            }

            return CallNumber;
        }

        public int GetFunctionAddress(int Function)
        {
            return ReadInt(Function);
        }

        /// <summary>
        /// Stack slots the function's frame holds, its arguments included.
        /// </summary>
        public int GetFunctionSlotCount(int Function)
        {
            return ReadInt(Function + 8);
        }

        public int GetFunctionArgumentCount(int Function)
        {
            return ReadInt(Function + 12);
        }

        /// <summary>
        /// The 16-bit codes of a message of the message section (localize.cpp ReadRetail): a count, (number, offset) pairs, and each message
        /// from 1 + count + its offset, in 16-bit words, to its end code, left out. Null when the script has no such message.
        /// </summary>
        public short[] ReadMessageCodes(int MessageNumber)
        {
            if (MessageOffset == 0)
            {
                return null;
            }

            return ReadMessageCodes(ArrayData, MessageOffset, MessageNumber);
        }

        /// <summary>
        /// A message of a message table starting at MessageOffset, such as a script's message section or a whole .mes file (offset 0), as a
        /// town map's talk messages (s34talk_1.mes). Null when the table has no such message.
        /// </summary>
        public static short[] ReadMessageCodes(byte[] ArrayData, int MessageOffset, int MessageNumber)
        {
            if (MessageOffset + 4 > ArrayData.Length)
            {
                return null;
            }

            int MessageCount = BitConverter.ToInt16(ArrayData, MessageOffset);
            for (int M = 0; M < MessageCount; ++M)
            {
                int EntryOffset = MessageOffset + 4 + M * 4;
                if (EntryOffset + 4 > ArrayData.Length)
                {
                    return null;
                }

                if (BitConverter.ToInt16(ArrayData, EntryOffset) != MessageNumber)
                {
                    continue;
                }

                int Start = MessageOffset + (1 + MessageCount + BitConverter.ToUInt16(ArrayData, EntryOffset + 2)) * 2;
                int End = Start;
                while (End + 2 <= ArrayData.Length && BitConverter.ToInt16(ArrayData, End) != MessageEnd)
                {
                    End += 2;
                }

                short[] ArrayCode = new short[(End - Start) / 2];
                for (int C = 0; C < ArrayCode.Length; ++C)
                {
                    ArrayCode[C] = BitConverter.ToInt16(ArrayData, Start + C * 2);
                }

                return ArrayCode;
            }

            return null;
        }

        /// <summary>
        /// A string constant of the code, such as a frame or motion name.
        /// </summary>
        public string ReadString(int Address)
        {
            int Start = CodeOffset + Address;
            int End = Start;
            while (End < ArrayData.Length && ArrayData[End] != 0)
            {
                ++End;
            }

            return StringEncoding.GetString(ArrayData, Start, End - Start);
        }
    }
}
