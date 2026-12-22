using Microsoft.Xna.Framework;
using ProjectEternity.Core.Rendering;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The light the game puts on a floor's parts and characters (main_ambientlight, main_light and main_lightcolor): an ambient colour and four
    /// directional lights, on the PS2's scale where 128 leaves a colour as it is. A floor starts from an ambient of 64 and a first light of 120
    /// with no direction, which lights nothing; the cfg's AMBIENT and LIGHT_C lines replace them. A light's direction points toward the light:
    /// a surface facing it takes its whole colour, one turned away none.
    /// </summary>
    public class DungeonLighting
    {
        public const int LightCount = 4;
        private const float FullLight = 128f;

        public static readonly Vector3 DefaultAmbient = new Vector3(64f, 64f, 64f);

        /// <summary>
        /// The ambient light of the part under the building cursor (CEditGround::Draw's focus_ambient), in place of the town's.
        /// </summary>
        public static readonly Vector3 FocusAmbient = new Vector3(32f, 32f, 128f);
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
        /// These lights with another ambient for a model placed at World, their directions turned into its own space. The PS2 can brighten a
        /// colour up to twice, a model's colours stop at their own: a second lighting less Excess (1) gives what a second draw adds over them.
        /// </summary>
        public SceneLighting CreateSceneLighting(Vector3 NewAmbient, Matrix World, float Excess)
        {
            SceneLighting NewLighting = new SceneLighting();
            NewLighting.LightDirections = new Vector4[LightCount];
            NewLighting.LightColors = new Vector3[LightCount];
            FillSceneLighting(NewLighting, NewAmbient, World, Excess);
            return NewLighting;
        }

        /// <summary>
        /// The same in a lighting CreateSceneLighting made before, for a model lit at every draw.
        /// </summary>
        public void FillSceneLighting(SceneLighting NewLighting, Vector3 NewAmbient, Matrix World, float Excess)
        {
            Matrix ToModel = Matrix.Invert(World);
            NewLighting.Ambient = NewAmbient / FullLight - new Vector3(Excess);
            for (int L = 0; L < LightCount; ++L)
            {
                Vector3 Direction = Vector3.TransformNormal(ArrayLightDirection[L], ToModel);
                if (Direction.LengthSquared() > 0f)
                {
                    Direction.Normalize();
                }

                NewLighting.LightDirections[L] = new Vector4(Direction, 0f);
                NewLighting.LightColors[L] = ArrayLightColor[L] / FullLight;
            }
        }

        /// <summary>
        /// Whether a face can take more light than its own colours show with that ambient, turned the way that takes the most: under some of the
        /// lights, that is the length of their directions' sum, each as long as its colour.
        /// </summary>
        public bool CanPassFull(Vector3 NewAmbient)
        {
            for (int LightSet = 0; LightSet < 1 << LightCount; ++LightSet)
            {
                Vector3 Red = Vector3.Zero;
                Vector3 Green = Vector3.Zero;
                Vector3 Blue = Vector3.Zero;
                for (int L = 0; L < LightCount; ++L)
                {
                    if ((LightSet & 1 << L) != 0)
                    {
                        Red += ArrayLightDirection[L] * ArrayLightColor[L].X;
                        Green += ArrayLightDirection[L] * ArrayLightColor[L].Y;
                        Blue += ArrayLightDirection[L] * ArrayLightColor[L].Z;
                    }
                }

                if (NewAmbient.X + Red.Length() > FullLight || NewAmbient.Y + Green.Length() > FullLight || NewAmbient.Z + Blue.Length() > FullLight)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// The light on a face turned to Normal, 1 leaving its colours as they are (MGCalcColor).
        /// </summary>
        public Vector3 GetLight(Vector3 Normal)
        {
            Vector3 Light = Ambient;
            for (int L = 0; L < LightCount; ++L)
            {
                Light += ArrayLightColor[L] * System.Math.Max(0f, Vector3.Dot(Normal, ArrayLightDirection[L]));
            }

            return Light / FullLight;
        }

        /// <summary>
        /// The light on a frame with the code T: that ambient and three tenths of the first light, whatever the normals (ambient_boost).
        /// </summary>
        public Vector3 GetBoostLight(Vector3 NewAmbient)
        {
            return Vector3.Clamp((NewAmbient + ArrayLightColor[0] * TownModelLight.BoostRate) / FullLight, Vector3.Zero, Vector3.One);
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
