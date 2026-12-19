using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// An instance of the original's Text_Mat, the material of its menu text: the glyphs plus Colour and a blink of sin(Time * BlinkSpeed * pi) * Blink,
    /// as opaque as the glyphs times Opacity, its Alpha2. Text without a material is the glyphs as they are.
    /// </summary>
    public class RacingMenuTextMaterial
    {
        /// <summary>
        /// The text of a style without a material.
        /// </summary>
        public static readonly RacingMenuTextMaterial Plain = new RacingMenuTextMaterial(Vector3.Zero, 0f, 1f, 1f);
        /// <summary>
        /// Text_Glow_Purple_Flash, the list's current entry.
        /// </summary>
        public static readonly RacingMenuTextMaterial GlowPurpleFlash = new RacingMenuTextMaterial(new Vector3(0.5f, -0.1f, 1f), 0.4f, 1.5f, 1f);
        /// <summary>
        /// Text_Glow_Purple, the label of the quick race's focused choice box.
        /// </summary>
        public static readonly RacingMenuTextMaterial GlowPurple = new RacingMenuTextMaterial(new Vector3(0.5f, 0.001f, 1f), 0f, 1f, 1f);
        /// <summary>
        /// Text_Glow_Blue, the pause menu's title for the first player and the first player's highlight in the standings and the series' results.
        /// </summary>
        public static readonly RacingMenuTextMaterial GlowBlue = new RacingMenuTextMaterial(new Vector3(0.2f, 0.4f, 1f), 0f, 1f, 1f);
        /// <summary>
        /// Text_Glow_Red, the second player's highlight in the standings and the series' results.
        /// </summary>
        public static readonly RacingMenuTextMaterial GlowRed = new RacingMenuTextMaterial(new Vector3(0.673f, 0.001f, 0.001f), 0f, 1f, 1f);
        /// <summary>
        /// Text_Faded, a disabled entry.
        /// </summary>
        public static readonly RacingMenuTextMaterial Faded = new RacingMenuTextMaterial(Vector3.Zero, 0f, 1f, 0.2f);
        /// <summary>
        /// Text_Faded_Half, the series standings' column headings.
        /// </summary>
        public static readonly RacingMenuTextMaterial FadedHalf = new RacingMenuTextMaterial(Vector3.Zero, 0f, 1f, 0.5f);
        /// <summary>
        /// Text_Glow_Gold, the series standings' most combat points and the series' first rank.
        /// </summary>
        public static readonly RacingMenuTextMaterial GlowGold = new RacingMenuTextMaterial(new Vector3(1.2f, 0.639f, 0.051f), 0f, 1f, 1f);
        /// <summary>
        /// Text_Glow_Silver, the series' second rank.
        /// </summary>
        public static readonly RacingMenuTextMaterial GlowSilver = new RacingMenuTextMaterial(new Vector3(0.33f, 0.34f, 0.5f), 0f, 1f, 1f);
        /// <summary>
        /// Text_Glow_Bronze, the series' third rank.
        /// </summary>
        public static readonly RacingMenuTextMaterial GlowBronze = new RacingMenuTextMaterial(new Vector3(0.5f, 0.25f, 0f), 0f, 1f, 1f);

        public readonly Vector3 Colour;
        public readonly float Blink;
        public readonly float BlinkSpeed;
        public readonly float Opacity;

        public RacingMenuTextMaterial(Vector3 Colour, float Blink, float BlinkSpeed, float Opacity)
        {
            this.Colour = Colour;
            this.Blink = Blink;
            this.BlinkSpeed = BlinkSpeed;
            this.Opacity = Opacity;
        }
    }
}
