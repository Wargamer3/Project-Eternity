using System.Collections.Generic;
using System.Globalization;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A picture of a credits scene, read from the credits file, such as the Dolby logo and the title logo: the picture, in the menus folder,
    /// and its faces on the 1280 by 720 screen.
    /// </summary>
    public class RacingCreditsImage
    {
        private const string MenuFolder = "Racing/Menus/";

        public readonly Texture2D sprPicture;
        public readonly float Left;
        public readonly float Top;
        public readonly float Right;
        public readonly float Bottom;

        public RacingCreditsImage(ContentManager Content, Dictionary<string, string> DicSceneValueByField, int ImageIndex)
        {
            string Prefix = "Image" + ImageIndex;
            sprPicture = Content.Load<Texture2D>(MenuFolder + DicSceneValueByField[Prefix + "Picture"]);
            Left = ReadFloat(DicSceneValueByField[Prefix + "Left"]);
            Top = ReadFloat(DicSceneValueByField[Prefix + "Top"]);
            Right = ReadFloat(DicSceneValueByField[Prefix + "Right"]);
            Bottom = ReadFloat(DicSceneValueByField[Prefix + "Bottom"]);
        }

        private static float ReadFloat(string Value)
        {
            return float.Parse(Value, CultureInfo.InvariantCulture);
        }
    }
}
