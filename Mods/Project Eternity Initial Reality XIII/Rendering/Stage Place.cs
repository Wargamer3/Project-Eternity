using System;
using System.IO;
using System.Text.Json.Nodes;
using Microsoft.Xna.Framework;
using SharpGLTF.Schema2;
using Texture = Microsoft.Xna.Framework.Graphics.Texture;

namespace ProjectEternity.GameScreens.InitialRealityXIIIScreen
{
    /// <summary>
    /// What a piece of scenery says of the place it makes: the pictures of what surrounds the characters, and what the place does to the picture of a scene.
    /// </summary>
    public sealed class StagePlace
    {
        private readonly Texture[] ArraySurroundings;
        private readonly Texture Ambient;
        // Null when the place leaves the picture as it is.
        private readonly Texture Colors;
        private readonly Vector4 GlowSettings;
        private readonly Vector4 GlowCurves;
        // The curves of the glow on one side of the world; that side, then how wide it is (0 without it).
        private readonly Vector4 SecondGlowCurves;
        private readonly Vector4 SecondGlowDirection;
        private readonly Vector4 EdgeSettings;
        // Frames of the scene where the strength of the glow changes, each followed by its new strength. Empty when it stays the same.
        private readonly float[] ArrayGlowChange;
        // How the fog of the scene thickens between its two distances, and the most it ever hides.
        public readonly Vector4 FogCurve;
        // The fog on one side of the world: start, end, the most it hides and how it thickens; its colour, then how wide it is (0 without it); its side.
        public readonly Vector4 SecondFog;
        public readonly Vector4 SecondFogColor;
        public readonly Vector4 SecondFogDirection;
        // The fog of the shots that have their own, see StageFog. Empty when they all have the one of the place.
        public readonly float[] ArrayFogChange;
        // Frames where the lamps start to fade in another way, each followed by how fast they do.
        private readonly float[] ArrayLampFade;

        public StagePlace(ModelRoot ModelFile, string FolderPath, StagePictures Pictures)
        {
            JsonNode Textures = ModelFile.DefaultScene.Extras["Textures"];
            JsonArray ListSurroundings = Textures["Surroundings"].AsArray();
            ArraySurroundings = new Texture[ListSurroundings.Count];
            for (int S = 0; S < ArraySurroundings.Length; S++)
            {
                ArraySurroundings[S] = Pictures.Read(Path.Combine(FolderPath, ListSurroundings[S].GetValue<string>()));
            }

            Ambient = Pictures.Read(Path.Combine(FolderPath, Textures["Ambient"].GetValue<string>()));
            FogCurve = new Vector4(1, 1, 0, 0);
            JsonNode Values = ModelFile.DefaultScene.Extras["Values"];
            ArrayGlowChange = ReadNumbers(Values, "GlowChanges");
            ArrayFogChange = ReadNumbers(Values, "FogChanges");
            ArrayLampFade = ReadNumbers(Values, "LampFades");
            if (Values != null && Values["FogCurve"] != null)
            {
                FogCurve = ReadSetting(Values["FogCurve"]);
            }

            if (Values != null && Values["SecondFog"] != null)
            {
                SecondFog = ReadSetting(Values["SecondFog"]);
                SecondFogColor = ReadSetting(Values["SecondFogColor"]);
                SecondFogDirection = ReadSetting(Values["SecondFogDirection"]);
            }

            if (Textures["Colors"] != null)
            {
                Colors = Pictures.Read(Path.Combine(FolderPath, Textures["Colors"].GetValue<string>()));
                GlowSettings = ReadSetting(Values["Glow"]);
                GlowCurves = ReadSetting(Values["GlowCurves"]);
                EdgeSettings = ReadSetting(Values["Edges"]);
                if (Values["SecondGlowCurves"] != null)
                {
                    SecondGlowCurves = ReadSetting(Values["SecondGlowCurves"]);
                    SecondGlowDirection = ReadSetting(Values["SecondGlowDirection"]);
                }
            }
        }

        /// <summary>
        /// Tells whether a model file says anything of its place. Characters don't.
        /// </summary>
        public static bool IsIn(ModelRoot ModelFile)
        {
            JsonNode PlaceSettings = ModelFile.DefaultScene.Extras;
            return PlaceSettings != null && PlaceSettings["Textures"] != null;
        }

        private static Vector4 ReadSetting(JsonNode Setting)
        {
            float[] ArrayValue = new float[4];
            JsonArray ListValue = Setting.AsArray();
            for (int V = 0; V < ListValue.Count; V++)
            {
                ArrayValue[V] = ListValue[V].GetValue<float>();
            }

            return new Vector4(ArrayValue[0], ArrayValue[1], ArrayValue[2], ArrayValue[3]);
        }

        // Empty when the place doesn't have them.
        private static float[] ReadNumbers(JsonNode Values, string Name)
        {
            if (Values == null || Values[Name] == null)
            {
                return new float[0];
            }

            JsonArray ListNumber = Values[Name].AsArray();
            float[] ArrayNumber = new float[ListNumber.Count];
            for (int N = 0; N < ArrayNumber.Length; N++)
            {
                ArrayNumber[N] = ListNumber[N].GetValue<float>();
            }

            return ArrayNumber;
        }

        public void ApplyTo(StagePictures Pictures, StageFinish Finish)
        {
            Pictures.SetSurroundings(ArraySurroundings, Ambient);
            if (Colors != null)
            {
                Finish.SetPlace(Colors, GlowSettings, GlowCurves, EdgeSettings);
            }
        }

        /// <summary>
        /// How fast the light of the lamps fades with the distance.
        /// </summary>
        public float GetLampFade(int Frame)
        {
            float LampFade = 1;
            for (int C = 0; C < ArrayLampFade.Length && ArrayLampFade[C] <= Frame; C += 2)
            {
                LampFade = ArrayLampFade[C + 1];
            }

            return LampFade;
        }

        /// <summary>
        /// How much the camera looks toward a side of the world: 1 when it faces it, 0 when it is outside of its spread.
        /// </summary>
        public static float GetSideShare(Matrix View, Vector4 Side, float Spread)
        {
            Vector3 ViewDirection = new Vector3(-View.M13, -View.M23, -View.M33);
            float Facing = 0.5f + 0.5f * Vector3.Dot(new Vector3(Side.X, Side.Y, Side.Z), ViewDirection);
            return Math.Clamp((Facing - (1 - Spread)) / Spread, 0, 1);
        }

        /// <summary>
        /// Some sides of a place glow in another way.
        /// </summary>
        public void ApplyView(Matrix View, StageFinish Finish)
        {
            if (SecondGlowDirection.W > 0)
            {
                float SideShare = GetSideShare(View, SecondGlowDirection, SecondGlowDirection.W);
                Finish.SetGlowCurves(Vector4.Lerp(GlowCurves, SecondGlowCurves, SideShare));
            }
        }

        /// <summary>
        /// Some shots of a scene glow more than others.
        /// </summary>
        public void ApplyFrame(int Frame, StageFinish Finish)
        {
            if (ArrayGlowChange.Length == 0)
            {
                return;
            }

            float Strength = GlowSettings.Z;
            for (int C = 0; C < ArrayGlowChange.Length && ArrayGlowChange[C] <= Frame; C += 2)
            {
                Strength = ArrayGlowChange[C + 1];
            }

            Finish.SetGlow(new Vector4(GlowSettings.X, GlowSettings.Y, Strength, GlowSettings.W));
        }
    }
}
