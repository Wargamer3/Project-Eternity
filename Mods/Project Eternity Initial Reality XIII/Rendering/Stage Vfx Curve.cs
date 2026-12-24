using System.Text.Json.Nodes;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.InitialRealityXIIIScreen
{
    /// <summary>
    /// Up to four numbers of an effect that change with time. Each part of the curve has the frame where it starts, then the numbers, their speeds and their accelerations.
    /// </summary>
    public sealed class StageVfxCurve
    {
        private readonly float[] ArrayNumber;
        private readonly int Width;
        private readonly int PartLength;

        private StageVfxCurve(float[] ArrayNumber, int Width)
        {
            this.ArrayNumber = ArrayNumber;
            this.Width = Width;
            PartLength = 1 + Width * 3;
        }

        /// <summary>
        /// Null when the settings don't have the curve.
        /// </summary>
        public static StageVfxCurve Read(JsonNode Settings, string Name, int Width)
        {
            return Read(Settings[Name], Width);
        }

        public static StageVfxCurve Read(JsonNode Numbers, int Width)
        {
            if (Numbers == null)
            {
                return null;
            }

            return new StageVfxCurve(ReadNumbers(Numbers), Width);
        }

        public static float[] ReadNumbers(JsonNode Numbers)
        {
            JsonArray ListNumber = Numbers.AsArray();
            float[] ArrayNumber = new float[ListNumber.Count];
            for (int N = 0; N < ArrayNumber.Length; N++)
            {
                ArrayNumber[N] = ListNumber[N].GetValue<float>();
            }

            return ArrayNumber;
        }

        public Vector4 GetValue(float Time)
        {
            int Start = ArrayNumber.Length - PartLength;
            while (Start > 0 && ArrayNumber[Start] > Time)
            {
                Start -= PartLength;
            }

            float PartTime = Time - ArrayNumber[Start];
            Vector4 Value = Vector4.Zero;
            Value.X = GetNumber(Start + 1, PartTime);
            if (Width > 1)
            {
                Value.Y = GetNumber(Start + 2, PartTime);
            }

            if (Width > 2)
            {
                Value.Z = GetNumber(Start + 3, PartTime);
            }

            if (Width > 3)
            {
                Value.W = GetNumber(Start + 4, PartTime);
            }

            return Value;
        }

        public Vector3 GetVector(float Time)
        {
            Vector4 Value = GetValue(Time);
            return new Vector3(Value.X, Value.Y, Value.Z);
        }

        private float GetNumber(int Index, float PartTime)
        {
            return ArrayNumber[Index] + ArrayNumber[Index + Width] * PartTime + ArrayNumber[Index + Width * 2] * PartTime * PartTime / 2;
        }
    }
}
