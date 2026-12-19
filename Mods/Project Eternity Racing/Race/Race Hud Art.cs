using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The race HUD's pictures, fonts and materials, as the Fatal Inertia Explorer exports them. Every HUD sprite is drawn through the HUD effect,
    /// which reads the pictures as stored and blends its materials premultiplied; Use methods pick the material of the next sprites.
    /// A font's kerning is the space the original adds after every glyph, which its glyph sheet cannot hold.
    /// </summary>
    public class RaceHudArt
    {
        private const string EffectPath = "Shaders/Racing Hud";
        private const string HudFolder = "Racing/Hud/";
        private const float RegularFontKerning = -15f;
        private const float NumbersFontKerning = -25f;
        private const float TitleFontKerning = -28f;

        public readonly SpriteFont RegularFont;
        public readonly SpriteFont NumbersFont;
        public readonly SpriteFont TitleFont;
        public readonly Texture2D sprBoostMeterBase;
        public readonly Texture2D sprWeaponIcons;
        public readonly Texture2D sprAlertIcons;
        public readonly Texture2D sprRankLabel;
        public readonly Texture2D sprShipIcon;
        public readonly Texture2D sprVampireShipIcon;
        public readonly Texture2D sprCheckpointIcon;
        public readonly Texture2D sprStartGateIcon;
        public readonly Texture2D sprBlastMask;
        public readonly Texture2D sprLapsGradient;
        public readonly Texture2D sprButtonIcons;
        public readonly Texture2D sprFadeEdgeMask;
        public readonly Texture2D sprSmokeFlipBook;
        public readonly Texture2D sprShipExplosionFlipBook;
        private readonly Effect HudEffect;
        private readonly Texture2D sprBoostMeterBars;
        private readonly Texture2D sprBoostMeterFill;
        private readonly Texture2D sprBoostMeterMask;
        private readonly Texture2D sprFadeMask;

        public RaceHudArt(ContentManager Content)
        {
            RegularFont = LoadFont(Content, "Regular Font", RegularFontKerning);
            NumbersFont = LoadFont(Content, "Numbers Font", NumbersFontKerning);
            TitleFont = LoadFont(Content, "Title Font", TitleFontKerning);
            sprBoostMeterBase = Content.Load<Texture2D>(HudFolder + "Boost Meter Base");
            sprBoostMeterBars = Content.Load<Texture2D>(HudFolder + "Boost Meter Bars");
            sprBoostMeterFill = Content.Load<Texture2D>(HudFolder + "Boost Meter Fill");
            sprBoostMeterMask = Content.Load<Texture2D>(HudFolder + "Boost Meter Mask");
            sprWeaponIcons = Content.Load<Texture2D>(HudFolder + "Weapon Icons");
            sprAlertIcons = Content.Load<Texture2D>(HudFolder + "Alert Icons");
            sprRankLabel = Content.Load<Texture2D>(HudFolder + "Rank Label");
            sprShipIcon = Content.Load<Texture2D>(HudFolder + "Ship Icon");
            sprVampireShipIcon = Content.Load<Texture2D>(HudFolder + "Vampire Ship Icon");
            sprCheckpointIcon = Content.Load<Texture2D>(HudFolder + "Checkpoint Icon");
            sprStartGateIcon = Content.Load<Texture2D>(HudFolder + "Start Gate Icon");
            sprBlastMask = Content.Load<Texture2D>(HudFolder + "Blast Mask");
            sprLapsGradient = Content.Load<Texture2D>(HudFolder + "Laps Gradient");
            sprButtonIcons = Content.Load<Texture2D>(HudFolder + "Button Icons");
            sprFadeEdgeMask = Content.Load<Texture2D>(HudFolder + "Fade Edge Mask");
            sprFadeMask = Content.Load<Texture2D>(HudFolder + "Fade Mask");
            sprSmokeFlipBook = Content.Load<Texture2D>(HudFolder + "Smoke Flip Book");
            sprShipExplosionFlipBook = Content.Load<Texture2D>(HudFolder + "Ship Explosion Flip Book");
            HudEffect = Content.Load<Effect>(EffectPath);
            HudEffect.Parameters["BoostBarsTexture"].SetValue(sprBoostMeterBars);
            HudEffect.Parameters["BoostFillTexture"].SetValue(sprBoostMeterFill);
            HudEffect.Parameters["BoostMaskTexture"].SetValue(sprBoostMeterMask);
            HudEffect.Parameters["FadeMaskTexture"].SetValue(sprFadeMask);
        }

        /// <summary>
        /// The regular_wide font, with its kerning, for the menus that write with the HUD's fonts.
        /// </summary>
        public static SpriteFont LoadRegularFont(ContentManager Content)
        {
            return LoadFont(Content, "Regular Font", RegularFontKerning);
        }

        /// <summary>
        /// The title_wide font, with its kerning, for the menus that write with the HUD's fonts.
        /// </summary>
        public static SpriteFont LoadTitleFont(ContentManager Content)
        {
            return LoadFont(Content, "Title Font", TitleFontKerning);
        }

        /// <summary>
        /// The Numbers_wide font, with its kerning, for the menus that write ranks with the HUD's fonts.
        /// </summary>
        public static SpriteFont LoadNumbersFont(ContentManager Content)
        {
            return LoadFont(Content, "Numbers Font", NumbersFontKerning);
        }

        /// <summary>
        /// The engine's SmallFont, without kerning, which the credits' copyright notice is written with.
        /// </summary>
        public static SpriteFont LoadSmallFont(ContentManager Content)
        {
            return LoadFont(Content, "Small Font", 0f);
        }

        private static SpriteFont LoadFont(ContentManager Content, string FontName, float Kerning)
        {
            SpriteFont LoadedFont = Content.Load<SpriteFont>(HudFolder + FontName);
            LoadedFont.Spacing = Kerning;
            return LoadedFont;
        }

        /// <summary>
        /// Starts the sprite batch with the HUD effect, the materials' time at the given seconds, and the plain material.
        /// </summary>
        public void Begin(CustomSpriteBatch g, float MaterialTime)
        {
            Begin(g, MaterialTime, Matrix.Identity);
        }

        /// <summary>
        /// Begins a batch whose drawing is moved by Transform, as a split view moves a widget to its place. The transform moves the HUD's own
        /// coordinates, before the sprite batch's scale to the screen, which the batch applies first.
        /// </summary>
        public void Begin(CustomSpriteBatch g, float MaterialTime, Matrix Transform)
        {
            HudEffect.Parameters["Time"].SetValue(MaterialTime);
            UsePlain();
            Matrix ScaledTransform = Matrix.Invert(g.Scale) * Transform * g.Scale;
            g.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone, HudEffect, ScaledTransform);
        }

        public void UsePlain()
        {
            UsePlain(Vector3.One);
        }

        public void UsePlain(Vector3 Tint)
        {
            HudEffect.Parameters["Tint"].SetValue(Tint);
            HudEffect.CurrentTechnique = HudEffect.Techniques["Plain"];
        }

        public void UseTextGlow(Vector3 GlowColour)
        {
            HudEffect.Parameters["GlowColour"].SetValue(GlowColour);
            HudEffect.CurrentTechnique = HudEffect.Techniques["TextGlow"];
        }

        public void UseTinted(Vector3 Colour, float Blink, float BlinkPeriod, float BlinkOffset)
        {
            HudEffect.Parameters["Colour"].SetValue(Colour);
            HudEffect.Parameters["Blink"].SetValue(Blink);
            HudEffect.Parameters["BlinkPeriod"].SetValue(BlinkPeriod);
            HudEffect.Parameters["BlinkOffset"].SetValue(BlinkOffset);
            HudEffect.CurrentTechnique = HudEffect.Techniques["Tinted"];
        }

        public void UseBoostMeter(float UpgradeMask, Vector2 FillGradientPosition, float FillGradientScale, Vector2 BoostScale, float Overheat)
        {
            HudEffect.Parameters["UpgradeMask"].SetValue(UpgradeMask);
            HudEffect.Parameters["FillGradientPosition"].SetValue(FillGradientPosition);
            HudEffect.Parameters["FillGradientScale"].SetValue(FillGradientScale);
            HudEffect.Parameters["BoostScale"].SetValue(BoostScale);
            HudEffect.Parameters["Overheat"].SetValue(Overheat);
            HudEffect.CurrentTechnique = HudEffect.Techniques["BoostMeter"];
        }

        public void UseBlast(Vector3 Colour, float BlastScale)
        {
            HudEffect.Parameters["Colour"].SetValue(Colour);
            HudEffect.Parameters["BlastScale"].SetValue(BlastScale);
            HudEffect.CurrentTechnique = HudEffect.Techniques["Blast"];
        }

        public void UseFadeBlack()
        {
            HudEffect.CurrentTechnique = HudEffect.Techniques["FadeBlack"];
        }

        /// <summary>
        /// Draws the picture, or the part of it the source gives, stretched over a box of the original's screen, centered on its place and turned by the angle.
        /// </summary>
        public static void DrawCentered(CustomSpriteBatch g, Texture2D sprPicture, Rectangle SourceRectangle, Vector2 ReferenceCenter, Vector2 ReferenceSize, float Angle, Color DrawColor)
        {
            Vector2 Origin = new Vector2(SourceRectangle.Width / 2f, SourceRectangle.Height / 2f);
            Vector2 Scale = ReferenceSize * RaceHudLayout.GetScreenScale() / new Vector2(SourceRectangle.Width, SourceRectangle.Height);
            g.Draw(sprPicture, RaceHudLayout.GetScreenPosition(ReferenceCenter), SourceRectangle, DrawColor, Angle, Origin, Scale, SpriteEffects.None, 0f);
        }

        public static void DrawCentered(CustomSpriteBatch g, Texture2D sprPicture, Vector2 ReferenceCenter, Vector2 ReferenceSize, Color DrawColor)
        {
            DrawCentered(g, sprPicture, sprPicture.Bounds, ReferenceCenter, ReferenceSize, 0f, DrawColor);
        }
    }
}
