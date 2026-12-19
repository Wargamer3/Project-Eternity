using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The light the game puts on its characters on a floor (main_ambientlight, main_light and main_lightcolor): an ambient colour and four
    /// directional lights, on the PS2's scale where 128 leaves a colour as it is. A floor starts from an ambient of 64 and a first light of 120
    /// with no direction, which lights nothing; the cfg's AMBIENT and LIGHT_C lines replace them. A light's direction points toward the light:
    /// a surface facing it takes its whole colour, one turned away none.
    /// </summary>
    public class DungeonLighting
    {
        public const int LightCount = 4;

        public static readonly Vector3 DefaultAmbient = new Vector3(64f, 64f, 64f);
        public static readonly Vector3 DefaultFirstLightColor = new Vector3(120f, 120f, 120f);

        public readonly Vector3[] ArrayLightDirection;
        public readonly Vector3[] ArrayLightColor;
        public Vector3 Ambient;

        /// <summary>
        /// DNG_BATTLE_AREA.bright_rate (_BSCN_SET_BLIGHT_RATE): DngMainDraw multiplies the ambient and the lights by it, 1 leaving them as they are.
        /// </summary>
        public float BrightRate;

        public DungeonLighting()
        {
            ArrayLightDirection = new Vector3[LightCount];
            ArrayLightColor = new Vector3[LightCount];
            Ambient = DefaultAmbient;
            ArrayLightColor[0] = DefaultFirstLightColor;
            BrightRate = 1f;
        }

        /// <summary>
        /// Takes another's lights, ambient and bright rate.
        /// </summary>
        public void CopyFrom(DungeonLighting Other)
        {
            for (int L = 0; L < LightCount; ++L)
            {
                ArrayLightDirection[L] = Other.ArrayLightDirection[L];
                ArrayLightColor[L] = Other.ArrayLightColor[L];
            }

            Ambient = Other.Ambient;
            BrightRate = Other.BrightRate;
        }

        /// <summary>
        /// A LIGHT_C line: light 1 to 4 comes from the direction given, normalized, with its colour. A number outside them changes nothing.
        /// </summary>
        public void SetLight(int LightNumber, Vector3 Direction, Vector3 Color)
        {
            if (LightNumber < 1 || LightNumber > LightCount)
            {
                return;
            }

            if (Direction.LengthSquared() > 0f)
            {
                Direction.Normalize();
            }

            ArrayLightDirection[LightNumber - 1] = Direction;
            ArrayLightColor[LightNumber - 1] = Color;
        }
    }
}
