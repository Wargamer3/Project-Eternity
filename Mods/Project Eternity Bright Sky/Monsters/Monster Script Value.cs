using System;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One slot of a monster script's stack. As in the game, the kind and the 32 bits are separate: a float slot holds the float's bits,
    /// a string holds its address in the code and a reference holds the index of the stack slot it points at.
    /// Loading a slot as a float only changes its kind, so the same bits are read again as a float.
    /// </summary>
    public struct MonsterScriptValue
    {
        public enum ValueKinds { Integer, Float, String, Reference }

        public ValueKinds Kind;
        public int Bits;

        public float Float
        {
            get
            {
                return BitConverter.Int32BitsToSingle(Bits);
            }
        }

        /// <summary>
        /// The game's is_true: every value but the integer 0 is true.
        /// </summary>
        public bool IsTrue
        {
            get
            {
                return !(Kind == ValueKinds.Integer && Bits == 0);
            }
        }

        public MonsterScriptValue(ValueKinds Kind, int Bits)
        {
            this.Kind = Kind;
            this.Bits = Bits;
        }

        public static MonsterScriptValue CreateInteger(int Value)
        {
            return new MonsterScriptValue(ValueKinds.Integer, Value);
        }

        public static MonsterScriptValue CreateFloat(float Value)
        {
            return new MonsterScriptValue(ValueKinds.Float, BitConverter.SingleToInt32Bits(Value));
        }
    }
}
