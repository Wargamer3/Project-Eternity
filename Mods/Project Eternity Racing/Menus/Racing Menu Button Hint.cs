using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A controller button and what it does, as a button bar writes it: the button's icon, then its text. The icon is the button's part of the
    /// controller buttons picture, the UVOffset of its Icon_ButtonXbox material, which the FIButtons data store gives for the button's name.
    /// The original draws a button inline at twice the height of the text around it, as measured on its craft selection: 41.7 pixels in the
    /// button bar, whose text is 0.4 of the font's cells. LB and RB beside a palette, labels of the skin's default text style, measure 53 pixels.
    /// </summary>
    public class RacingMenuButtonHint
    {
        public const float IconHeightPerTextHeight = 2f;
        public const float PaletteIconHeight = 53f;
        public static readonly Vector4 ButtonACoordinates = new Vector4(0.375f, 0.5f, 0.12f, 0.5f);
        public static readonly Vector4 ButtonBCoordinates = new Vector4(0.375f, 0f, 0.125f, 0.5f);
        public static readonly Vector4 ButtonYCoordinates = new Vector4(0.25f, 0f, 0.125f, 0.5f);
        public static readonly Vector4 ButtonXCoordinates = new Vector4(0.25f, 0.5f, 0.125f, 0.5f);
        /// <summary>
        /// The controller buttons by the FIButtons data store's names, as their Icon_ButtonXbox materials place them.
        /// </summary>
        private static readonly Dictionary<string, Vector4> DicCoordinatesByButtonName = new Dictionary<string, Vector4>()
        {
            { "A", ButtonACoordinates },
            { "B", ButtonBCoordinates },
            { "X", ButtonXCoordinates },
            { "Y", ButtonYCoordinates },
            { "RT", new Vector4(0f, 0f, 0.125f, 0.5f) },
            { "LT", new Vector4(0.125f, 0f, 0.125f, 0.5f) },
            { "RS", new Vector4(0.5f, 0f, 0.125f, 0.5f) },
            { "LS", new Vector4(0.625f, 0f, 0.125f, 0.5f) },
            { "Down", new Vector4(0.75f, 0f, 0.125f, 0.5f) },
            { "LB", new Vector4(0f, 0.5f, 0.125f, 0.5f) },
            { "RB", new Vector4(0.125f, 0.5f, 0.125f, 0.5f) },
            { "Back", new Vector4(0.5f, 0.5f, 0.125f, 0.5f) },
            { "Start", new Vector4(0.625f, 0.5f, 0.125f, 0.5f) }
        };

        public readonly Vector4 IconCoordinates;
        public readonly string Label;

        public RacingMenuButtonHint(Vector4 IconCoordinates, string Label)
        {
            this.IconCoordinates = IconCoordinates;
            this.Label = Label;
        }

        /// <summary>
        /// The part of the controller buttons picture that shows the button the FIButtons data store names.
        /// </summary>
        public static Vector4 GetButtonCoordinates(string ButtonName)
        {
            return DicCoordinatesByButtonName[ButtonName];
        }
    }
}
