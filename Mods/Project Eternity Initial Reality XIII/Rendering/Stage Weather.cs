using System;
using System.IO;
using System.Text.Json.Nodes;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.InitialRealityXIIIScreen
{
    /// <summary>
    /// The rain of a place, as its scenery shows it: the rings of the drops in the water, the marks the water leaves on the walls and the water that runs down.
    /// </summary>
    public sealed class StageWeather
    {
        private const float FramesPerSecond = 60;

        // The rings, one picture after the other.
        private readonly Texture[] ArrayRipple;
        private readonly Texture Streak;
        private readonly Texture Flow;
        private readonly float RipplesPerSecond;
        private readonly float FlowSpeed;
        private readonly float Amount;
        private readonly float WetShine;
        private int ShownRipple;

        // What covers the place, seen from above: red where something does, then its height in green and blue.
        public readonly Texture Roofs;
        // Where this picture is, one over its size, then the height of its darkest dot; how high the brightest one is over it.
        public readonly Vector4 RoofPlace;
        public readonly Vector4 RoofHeight;
        // The shapes of the drops on the lens.
        public readonly Texture Drops;
        // The dashes that a falling drop leaves, one over the other.
        public readonly Texture Trails;
        // What stretches these dashes.
        public readonly Texture TrailNoise;
        public readonly float RainStrength;
        public readonly float LensStrength;
        // How much water runs down the characters: a frame, the amount from there on, the next frame...
        private readonly float[] ArrayBodyWater;

        // How far the water has run down, how much it rains, how much the wet parts reflect, then how much water is on the characters.
        public Vector4 Move { get; private set; }

        public StageWeather(JsonNode Textures, JsonNode Values, string FolderPath, StagePictures Pictures)
        {
            JsonArray ListRipple = Textures["Ripples"].AsArray();
            ArrayRipple = new Texture[ListRipple.Count];
            for (int R = 0; R < ArrayRipple.Length; R++)
            {
                ArrayRipple[R] = Pictures.Read(Path.Combine(FolderPath, ListRipple[R].GetValue<string>()));
            }

            Streak = Pictures.Read(Path.Combine(FolderPath, Textures["Streak"].GetValue<string>()));
            Flow = Pictures.Read(Path.Combine(FolderPath, Textures["Flow"].GetValue<string>()));
            Roofs = Pictures.Read(Path.Combine(FolderPath, Textures["Roofs"].GetValue<string>()));
            Drops = Pictures.Read(Path.Combine(FolderPath, Textures["Drops"].GetValue<string>()));
            Trails = Pictures.Read(Path.Combine(FolderPath, Textures["Trails"].GetValue<string>()));
            TrailNoise = Pictures.Read(Path.Combine(FolderPath, Textures["TrailNoise"].GetValue<string>()));
            RoofPlace = StagePlace.ReadSetting(Values["RoofPlace"]);
            RoofHeight = StagePlace.ReadSetting(Values["RoofHeight"]);
            Vector4 Downpour = StagePlace.ReadSetting(Values["Downpour"]);
            RainStrength = Downpour.X;
            LensStrength = Downpour.Y;
            ArrayBodyWater = StagePlace.ReadNumbers(Values, "BodyWater");
            Vector4 Settings = StagePlace.ReadSetting(Values["Weather"]);
            RipplesPerSecond = Settings.X;
            FlowSpeed = Settings.Y;
            Amount = Settings.Z;
            WetShine = Settings.W;
            Read(0);
        }

        /// <summary>
        /// The water only depends on the frame, so that a scene looks the same each time it is played.
        /// </summary>
        public void Read(int Frame)
        {
            float Seconds = Frame / FramesPerSecond;
            ShownRipple = (int)(Seconds * RipplesPerSecond) % ArrayRipple.Length;
            float FlowDistance = Seconds * FlowSpeed;
            Move = new Vector4(FlowDistance - (float)Math.Floor(FlowDistance), Amount, WetShine, StagePlace.ReadChange(ArrayBodyWater, Frame, 0));
        }

        /// <summary>
        /// Tells the pictures that come from the weather from those of the materials.
        /// </summary>
        public static bool IsWeatherPicture(string Role)
        {
            return Role == "Ripple" || Role == "Streak" || Role == "Flow";
        }

        public Texture GetPicture(string Role)
        {
            switch (Role)
            {
                case "Ripple":
                    return ArrayRipple[ShownRipple];

                case "Streak":
                    return Streak;

                default:
                    return Flow;
            }
        }
    }
}
