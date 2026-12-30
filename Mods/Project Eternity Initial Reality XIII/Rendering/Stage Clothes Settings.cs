using System.Numerics;
using System.Text.Json.Nodes;

namespace ProjectEternity.GameScreens.InitialRealityXIIIScreen
{
    /// <summary>
    /// Reads the numbers of the clothes and of the joint rules of a character. What a setting leaves out is 0.
    /// </summary>
    public static class StageClothesSettings
    {
        public static float GetNumber(JsonNode Settings, string Name)
        {
            if (Settings[Name] == null)
            {
                return 0;
            }

            return Settings[Name].GetValue<float>();
        }

        public static int GetWhole(JsonNode Settings, string Name)
        {
            if (Settings[Name] == null)
            {
                return 0;
            }

            return Settings[Name].GetValue<int>();
        }

        public static string GetText(JsonNode Settings, string Name)
        {
            return Settings[Name].GetValue<string>();
        }

        public static Vector3 GetPlace(JsonNode Settings, string Name)
        {
            float[] ArrayNumber = StageVfxCurve.ReadNumbers(Settings[Name]);
            return new Vector3(ArrayNumber[0], ArrayNumber[1], ArrayNumber[2]);
        }

        public static Quaternion GetTurn(JsonNode Settings, string Name)
        {
            float[] ArrayNumber = StageVfxCurve.ReadNumbers(Settings[Name]);
            return new Quaternion(ArrayNumber[0], ArrayNumber[1], ArrayNumber[2], ArrayNumber[3]);
        }
    }
}
