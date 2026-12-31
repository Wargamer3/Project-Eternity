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
        // Null where it doesn't rain.
        public readonly StageWeather Weather;
        // What its scenery reflects from where the camera is; null when it always shows the same.
        public readonly StageViews Views;
        // Null when the place leaves the picture as it is.
        private readonly Texture Colors;
        // How many steps of each colour that picture has when it is a cube, 0 when it is a table for each channel.
        private readonly float ColorSteps;
        private readonly float ColorExposure;
        // What the air does to the colours of what is far: how much of them stays, the blue and the red it adds to them, and how much of the light stays.
        private readonly Vector4 AirSettings;
        // Where that starts, where it is complete (0 without it), how much the blue and the red follow the light, then 1 when the effects shine over it.
        private readonly Vector4 AirRange;
        // The sun behind the clouds, null in a place that doesn't show it.
        private readonly StageSunRays SunRays;
        private readonly Vector4 GlowSettings;
        private readonly Vector4 GlowCurves;
        // How much brighter than the threshold the nearest colours must be to glow, zero without it.
        private readonly float GlowRise;
        // The curves of the glow on one side of the world; that side, then how wide it is (0 without it).
        private readonly Vector4 SecondGlowCurves;
        private readonly Vector4 SecondGlowDirection;
        private readonly Vector4 EdgeSettings;
        // Frames of the scene where the glow changes, each followed by its new strength and its new kind. Empty when it stays the same.
        private readonly float[] ArrayGlowChange;
        private readonly float[] ArrayPictureChange;
        // Frames where the colours of the picture start to go away in another way, each followed by how much of them does.
        private readonly float[] ArrayColorChange;
        // 1 when the squares of the lights of the characters add up, as in FF13-2.
        public readonly Vector4 LightRoot;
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
        private readonly float[] ArrayLampShadow;
        // Frames where the shadows start to be seen until another distance from the camera, each followed by this distance.
        private readonly float[] ArrayShadowReach;
        // The light that was measured in its parts, the one to choose first before the others. Empty for a place without it.
        private readonly StageMeasuredLight[] ArrayMeasuredLight;
        // Frames where the scene changes how strong that light is, each followed by its new strength.
        private readonly float[] ArrayMeasuredChange;
        // What the focus cues of the scene stand for in the game: the distance, the depth that stays sharp and the blur of the cue, then the distance of the focus, what
        // stays sharp before and after it, over how far the blur grows before and after, and the most it reaches before and after.
        public readonly float[] ArrayFocusCue;

        public StagePlace(ModelRoot ModelFile, string FolderPath, StagePictures Pictures)
        {
            JsonNode Textures = ModelFile.DefaultScene.Extras["Textures"];
            // A place that says nothing of what is around the characters: they reflect nothing.
            ArraySurroundings = new Texture[0];
            Ambient = Pictures.PlainSurroundings;
            if (Textures["Surroundings"] != null)
            {
                JsonArray ListSurroundings = Textures["Surroundings"].AsArray();
                ArraySurroundings = new Texture[ListSurroundings.Count];
                for (int S = 0; S < ArraySurroundings.Length; S++)
                {
                    ArraySurroundings[S] = Pictures.Read(Path.Combine(FolderPath, ListSurroundings[S].GetValue<string>()));
                }

                Ambient = Pictures.Read(Path.Combine(FolderPath, Textures["Ambient"].GetValue<string>()));
            }

            FogCurve = new Vector4(1, 1, 0, 0);
            JsonNode Values = ModelFile.DefaultScene.Extras["Values"];
            ArrayGlowChange = ReadNumbers(Values, "GlowChanges");
            ArrayPictureChange = ReadNumbers(Values, "PictureChanges");
            ArrayColorChange = ReadNumbers(Values, "ColorChanges");
            ArrayFogChange = ReadNumbers(Values, "FogChanges");
            ArrayLampFade = ReadNumbers(Values, "LampFades");
            ArrayLampShadow = ReadNumbers(Values, "LampShadows");
            ArrayShadowReach = ReadNumbers(Values, "ShadowReaches");
            ArrayFocusCue = ReadNumbers(Values, "FocusCues");
            ArrayMeasuredChange = ReadNumbers(Values, "MeasuredLightChanges");
            ArrayMeasuredLight = ReadMeasuredLights(ModelFile.DefaultScene.Extras["MeasuredLights"]);
            if (Values != null && Values["FogCurve"] != null)
            {
                FogCurve = ReadSetting(Values["FogCurve"]);
            }

            if (Values != null && Values["LightRoot"] != null)
            {
                LightRoot = ReadSetting(Values["LightRoot"]);
            }

            if (Values != null && Values["SecondFog"] != null)
            {
                SecondFog = ReadSetting(Values["SecondFog"]);
                SecondFogColor = ReadSetting(Values["SecondFogColor"]);
                SecondFogDirection = ReadSetting(Values["SecondFogDirection"]);
            }

            if (Textures["Ripples"] != null)
            {
                Weather = new StageWeather(Textures, Values, FolderPath, Pictures);
            }

            if (Textures["Views"] != null)
            {
                Views = new StageViews(Textures, Values, FolderPath, Pictures);
            }

            if (Textures["Colors"] != null)
            {
                Colors = Pictures.Read(Path.Combine(FolderPath, Textures["Colors"].GetValue<string>()));
                GlowSettings = ReadSetting(Values["Glow"]);
                GlowCurves = ReadSetting(Values["GlowCurves"]);
                if (Values["GlowRise"] != null)
                {
                    GlowRise = ReadSetting(Values["GlowRise"]).X;
                }

                EdgeSettings = ReadSetting(Values["Edges"]);
                ColorExposure = 1;
                if (Values["ColorSteps"] != null)
                {
                    Vector4 CubeSettings = ReadSetting(Values["ColorSteps"]);
                    ColorSteps = CubeSettings.X;
                    ColorExposure = CubeSettings.Y;
                }

                if (Values["Air"] != null)
                {
                    AirSettings = ReadSetting(Values["Air"]);
                    AirRange = ReadSetting(Values["AirRange"]);
                }

                if (Values["SunPlace"] != null)
                {
                    SunRays = new StageSunRays(ReadSetting(Values["SunPlace"]), ReadSetting(Values["SunDisc"]), ReadSetting(Values["SunSky"]), ReadSetting(Values["SunStretch"]), ReadSetting(Values["SunTremble"]));
                }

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

        public static Vector4 ReadSetting(JsonNode Setting)
        {
            float[] ArrayValue = new float[4];
            JsonArray ListValue = Setting.AsArray();
            for (int V = 0; V < ListValue.Count; V++)
            {
                ArrayValue[V] = ListValue[V].GetValue<float>();
            }

            return new Vector4(ArrayValue[0], ArrayValue[1], ArrayValue[2], ArrayValue[3]);
        }

        private static StageMeasuredLight[] ReadMeasuredLights(JsonNode Grids)
        {
            if (Grids == null)
            {
                return new StageMeasuredLight[0];
            }

            JsonArray ListGrid = Grids.AsArray();
            StageMeasuredLight[] ArrayLight = new StageMeasuredLight[ListGrid.Count];
            for (int G = 0; G < ArrayLight.Length; G++)
            {
                ArrayLight[G] = new StageMeasuredLight(ListGrid[G]);
            }

            return ArrayLight;
        }

        // Empty when the place doesn't have them.
        public static float[] ReadNumbers(JsonNode Values, string Name)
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
            Pictures.SetSurroundings(ArraySurroundings, Ambient, Weather, Views);
            if (Colors != null)
            {
                Finish.SetPlace(Colors, ColorSteps, ColorExposure, GlowSettings, GlowCurves, EdgeSettings);
                Finish.SetGlowRise(GlowCurves, GlowRise);
                Finish.SetAir(AirSettings, AirRange.X, AirRange.Y, AirRange.Z, AirRange.W > 0, SunRays);
            }
        }

        /// <summary>
        /// How fast the light of the lamps fades with the distance.
        /// </summary>
        public float GetLampFade(int Frame)
        {
            return ReadChange(ArrayLampFade, Frame, 1);
        }

        /// <summary>
        /// True when the lamp casts the shadow in place of the first light.
        /// </summary>
        public bool HasLampShadow(int Frame)
        {
            return ReadChange(ArrayLampShadow, Frame, 0) > 0;
        }

        /// <summary>
        /// How far from the camera the shadows are seen, 0 when the scene doesn't say it.
        /// </summary>
        public float GetShadowReach(int Frame)
        {
            return ReadChange(ArrayShadowReach, Frame, 0);
        }

        /// <summary>
        /// Reads the light that was measured where a character stands. False when nothing was measured there.
        /// </summary>
        public bool ReadMeasuredLight(Vector3 Position, int Frame, Vector4[] ArrayLight)
        {
            foreach (StageMeasuredLight MeasuredLight in ArrayMeasuredLight)
            {
                if (MeasuredLight.Holds(Position))
                {
                    MeasuredLight.Read(Position, ReadChange(ArrayMeasuredChange, Frame, 1), ArrayLight);
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// The changes are written as a frame, then the value from this frame on.
        /// </summary>
        public static float ReadChange(float[] ArrayChange, int Frame, float FirstValue)
        {
            float ActiveValue = FirstValue;
            for (int C = 0; C < ArrayChange.Length && ArrayChange[C] <= Frame; C += 2)
            {
                ActiveValue = ArrayChange[C + 1];
            }

            return ActiveValue;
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
        /// Some shots of a scene glow more than others, or have more light or contrast.
        /// </summary>
        public void ApplyFrame(int Frame, StageFinish Finish)
        {
            ApplyPicture(Frame, Finish);
            Finish.SetColorLoss(ReadChange(ArrayColorChange, Frame, 0));
            if (ArrayGlowChange.Length == 0)
            {
                return;
            }

            float Strength = GlowSettings.Z;
            float Kind = GlowSettings.W;
            for (int C = 0; C < ArrayGlowChange.Length && ArrayGlowChange[C] <= Frame; C += 3)
            {
                Strength = ArrayGlowChange[C + 1];
                Kind = ArrayGlowChange[C + 2];
            }

            Finish.SetGlow(new Vector4(GlowSettings.X, GlowSettings.Y, Strength, Kind));
        }

        private void ApplyPicture(int Frame, StageFinish Finish)
        {
            float Exposure = 1;
            float Light = 0;
            float Contrast = 0;
            for (int C = 0; C < ArrayPictureChange.Length && ArrayPictureChange[C] <= Frame; C += 4)
            {
                Exposure = ArrayPictureChange[C + 1];
                Light = ArrayPictureChange[C + 2];
                Contrast = ArrayPictureChange[C + 3];
            }

            Finish.SetPicture(Exposure, Light, Contrast);
        }
    }
}
