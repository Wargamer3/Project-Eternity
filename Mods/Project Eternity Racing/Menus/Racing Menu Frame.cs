using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The frame every menu scene of the original shares, its FIUIStaticComponents: the lit metal background, the light streaks from the corners,
    /// the header and footer bands and the menu line's curve down the left side, drawn in the original's order. Its places are the class defaults'
    /// faces on the 1280 by 720 screen; the scenes keep them. Two streaks are turned, by the yaw of their rotation about their centre.
    /// The scenes' heading, menu and button regions are given for the widgets the scenes dock in them.
    /// </summary>
    public class RacingMenuFrame
    {
        private const float ReferenceWidth = 1280f;
        private const float ReferenceHeight = 720f;
        /// <summary>
        /// The yaw of Light_Top's rotation, 31129 of Unreal's 65536 turn units.
        /// </summary>
        private const float LightTopAngle = 31129f / 65536f * MathHelper.TwoPi;
        private const float LightTopLeftAngle = MathHelper.Pi;

        public static readonly Rectangle HeadingRegion = GetPercentRegion(0.092188f, 0.07f, 0.95f, 0.133889f);
        public static readonly Rectangle MenuRegion = GetPercentRegion(0.112187f, 0.219444f, 0.95f, 0.830556f);
        public static readonly Rectangle ButtonRegion = GetPercentRegion(0.09375f, 0.866667f, 0.912499f, 0.955556f);

        private readonly RacingMenuArt Art;
        private float MaterialTime = 0f;

        public RacingMenuFrame(RacingMenuArt Art)
        {
            this.Art = Art;
        }

        public void Update(GameTime gameTime)
        {
            MaterialTime += (float)gameTime.ElapsedGameTime.TotalSeconds;
        }

        /// <summary>
        /// Draws the frame with the menu effect, which it leaves begun for the scene's widgets.
        /// </summary>
        public void Draw(CustomSpriteBatch g)
        {
            Art.Begin(g, MaterialTime);

            Art.UseBackground();
            RacingMenuArt.DrawFaces(g, Art.sprBackgroundMetal, 0f, 0f, ReferenceWidth, ReferenceHeight, 0f);
            DrawLightsAndBands(g);
        }

        /// <summary>
        /// Draws only the frame's lit metal background, BG_base, as the story screens show it, with the menu effect left begun for the scene's widgets.
        /// </summary>
        public void DrawBackground(CustomSpriteBatch g)
        {
            Art.Begin(g, MaterialTime);

            Art.UseBackground();
            RacingMenuArt.DrawFaces(g, Art.sprBackgroundMetal, 0f, 0f, ReferenceWidth, ReferenceHeight, 0f);
        }

        /// <summary>
        /// Darkens what is drawn with the pause menu's material, as the series details lay FadedMat (Background_Overlay_MAT) over their banners.
        /// </summary>
        public void DrawBackgroundOverlay(CustomSpriteBatch g)
        {
            g.End();
            Art.DrawBackgroundOverlay(g, MaterialTime, 1f);
        }

        /// <summary>
        /// The frame over a scene of the menu's 3D world, as the craft selection hides BG_base to show it.
        /// </summary>
        public void DrawOverScene(CustomSpriteBatch g)
        {
            Art.Begin(g, MaterialTime);
            DrawLightsAndBands(g);
        }

        private void DrawLightsAndBands(CustomSpriteBatch g)
        {
            Art.UseLightStreak1();
            DrawPercentFaces(g, Art.sprLightStreak1, 0f, 0f, 0.399999f, 0.711109f, LightTopLeftAngle);
            RacingMenuArt.DrawFaces(g, Art.sprLightStreak1, 491.891846f, 0.162573f * ReferenceHeight, 1.026562f * ReferenceWidth, 1.066667f * ReferenceHeight, 0f);

            Art.UseHeader();
            DrawPercentFaces(g, Art.sprHeaderBand, 0f, 0.863889f, 1.6f, 1.041666f, 0f);
            DrawPercentFaces(g, Art.sprHeaderBand, 0f, 0f, 1.6f, 0.177778f, 0f);

            Art.UseMenuLine();
            DrawPercentFaces(g, Art.sprMenuLineCurve, -0.051562f, 0f, 0.128126f, 1f, 0f);

            Art.UseLightStreak2();
            DrawPercentFaces(g, Art.sprLightStreak2, 0.006251f, 0.288889f, 0.206251f, 1f, 0f);
            DrawPercentFaces(g, Art.sprLightStreak2, -0.033763f, -0.031176f, 0.166237f, 0.679935f, LightTopAngle);
        }

        private static void DrawPercentFaces(CustomSpriteBatch g, Texture2D sprPicture, float Left, float Top, float Right, float Bottom, float Angle)
        {
            RacingMenuArt.DrawFaces(g, sprPicture, Left * ReferenceWidth, Top * ReferenceHeight, Right * ReferenceWidth, Bottom * ReferenceHeight, Angle);
        }

        /// <summary>
        /// A region of the 1280 by 720 screen from faces given as parts of the screen.
        /// </summary>
        private static Rectangle GetPercentRegion(float Left, float Top, float Right, float Bottom)
        {
            int RegionLeft = (int)(Left * ReferenceWidth);
            int RegionTop = (int)(Top * ReferenceHeight);
            return new Rectangle(RegionLeft, RegionTop, (int)(Right * ReferenceWidth) - RegionLeft, (int)(Bottom * ReferenceHeight) - RegionTop);
        }
    }
}
