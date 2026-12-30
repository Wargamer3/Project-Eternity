using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.InitialRealityXIIIScreen
{
    /// <summary>
    /// The pictures of the stage, each one loaded once, and the plain ones of the materials that have none.
    /// </summary>
    public sealed class StagePictures
    {
        private readonly GraphicsDevice Device;
        private readonly Dictionary<string, Texture> DicPictureByPath;
        private readonly Texture2D WhitePicture;
        private readonly Texture2D BlackPicture;
        private readonly Texture2D FlatPicture;

        // What the place shows around the characters, more and more blurred. Each material chooses the one its reflections show. Empty outside of a place.
        private Texture[] ArraySurroundings;

        // What is around the characters where nothing says it: a grey that adds nothing.
        public readonly TextureCube PlainSurroundings;

        // What the place shows around the characters, as the light that comes from everywhere.
        public Texture Ambient { get; private set; }

        // The rain of the place; null where it doesn't rain.
        public StageWeather Weather { get; private set; }

        // What the scenery of the place reflects; null when it always shows the same.
        private StageViews Views;

        public StagePictures(GraphicsDevice Device)
        {
            this.Device = Device;
            DicPictureByPath = new Dictionary<string, Texture>();
            WhitePicture = CreatePlainPicture(Color.White);
            BlackPicture = CreatePlainPicture(Color.Transparent);
            // A surface without bumps.
            FlatPicture = CreatePlainPicture(new Color(128, 128, 255));
            PlainSurroundings = new TextureCube(Device, 1, false, SurfaceFormat.Color);
            for (CubeMapFace Face = CubeMapFace.PositiveX; Face <= CubeMapFace.NegativeZ; Face++)
            {
                PlainSurroundings.SetData(Face, new Color[] { new Color(128, 128, 128, 0) });
            }

            ClearSurroundings();
        }

        private Texture2D CreatePlainPicture(Color PictureColor)
        {
            Texture2D PlainPicture = new Texture2D(Device, 1, 1);
            PlainPicture.SetData(new Color[] { PictureColor });
            return PlainPicture;
        }

        public Texture Read(string PicturePath)
        {
            string FullPath = Path.GetFullPath(PicturePath);
            if (!DicPictureByPath.TryGetValue(FullPath, out Texture Picture))
            {
                Picture = new PictureFile(FullPath).CreateTexture(Device);
                DicPictureByPath.Add(FullPath, Picture);
            }

            return Picture;
        }

        public void SetSurroundings(Texture[] ArraySurroundings, Texture Ambient, StageWeather Weather, StageViews Views)
        {
            this.ArraySurroundings = ArraySurroundings;
            this.Ambient = Ambient;
            this.Weather = Weather;
            this.Views = Views;
        }

        public void ClearSurroundings()
        {
            ArraySurroundings = new Texture[0];
            Ambient = PlainSurroundings;
            Weather = null;
            Views = null;
        }

        public Texture GetSurroundings(int SurroundingsIndex)
        {
            if (SurroundingsIndex < ArraySurroundings.Length)
            {
                return ArraySurroundings[SurroundingsIndex];
            }

            return PlainSurroundings;
        }

        /// <summary>
        /// What the scenery reflects from where the camera is: the first of the two pictures that are mixed, or the second one.
        /// </summary>
        public Texture GetView(bool IsFirst)
        {
            if (Views == null)
            {
                return GetSurroundings(0);
            }

            if (IsFirst)
            {
                return Views.First;
            }

            return Views.Second;
        }

        public Texture GetWeatherPicture(string Role)
        {
            if (Weather == null)
            {
                return GetPlainPicture(Role);
            }

            return Weather.GetPicture(Role);
        }

        /// <summary>
        /// The picture that changes nothing, for a role the material doesn't fill.
        /// </summary>
        public Texture GetPlainPicture(string Role)
        {
            switch (Role)
            {
                case "Normal":
                case "DetailNormal":
                case "LayerNormal":
                case "Ripple":
                case "Flow":
                    return FlatPicture;

                case "LayerColor":
                case "DetailSpecular":
                case "Fuzz":
                    return BlackPicture;

                default:
                    return WhitePicture;
            }
        }

        public void Dispose()
        {
            foreach (Texture LoadedPicture in DicPictureByPath.Values)
            {
                LoadedPicture.Dispose();
            }

            WhitePicture.Dispose();
            BlackPicture.Dispose();
            FlatPicture.Dispose();
            PlainSurroundings.Dispose();
        }
    }
}
