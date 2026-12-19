using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The menus' pictures, fonts and materials, as the Fatal Inertia Explorer exports them. Every menu sprite is drawn through the menu effect, which reads
    /// the pictures as stored and blends its materials premultiplied, translucent or additive as the original's; Use methods pick the material of the
    /// next sprites. The materials' textures wrap, as their coordinates turn and scroll past the pictures' edges.
    /// The fonts, the lists' arrow icons and the start gate icon are the race HUD's. The craft selection's class logos and paint swatches are its catalog's.
    /// The pause menu's darkening material multiplies the screen, so DrawBackgroundOverlay draws it in a batch of its own, with a blend that multiplies.
    /// The loading screen's ring and the title screen's picture, credit line and logo are here with the menus' pictures.
    /// One is loaded for a visit of the racing menus, by the title screen, and every menu and race of the visit draws with it.
    /// </summary>
    public class RacingMenuArt
    {
        private const string EffectPath = "Shaders/Racing Menu";
        public const float ReferenceWidth = 1280f;
        public const float ReferenceHeight = 720f;
        public const string MenuFolder = "Racing/Menus/";
        private const string ButtonIconsPath = "Racing/Hud/Button Icons";
        private const string StartGateIconPath = "Racing/Hud/Start Gate Icon";

        public readonly SpriteFont RegularFont;
        public readonly SpriteFont TitleFont;
        public readonly SpriteFont NumbersFont;
        public readonly Texture2D sprBackgroundMetal;
        public readonly Texture2D sprHeaderBand;
        public readonly Texture2D sprLightStreak1;
        public readonly Texture2D sprLightStreak2;
        public readonly Texture2D sprMenuLineCurve;
        public readonly Texture2D sprControllerButtons;
        public readonly Texture2D sprButtonIcons;
        public readonly Texture2D sprSinglePlayerLogo;
        public readonly Texture2D sprMultiplayerLogo;
        public readonly Texture2D sprGarageLogo;
        public readonly Texture2D sprOptionsLogo;
        public readonly Texture2D sprQuickRaceLogo;
        public readonly Texture2D sprCareerLogo;
        public readonly Texture2D sprTrainingLogo;
        public readonly Texture2D sprSplitscreenQuickRaceLogo;
        public readonly Texture2D sprSplitscreenSeriesLogo;
        public readonly Texture2D sprXboxLiveLogo;
        public readonly Texture2D sprSystemLinkLogo;
        public readonly Texture2D sprLeaderboardLogo;
        public readonly Texture2D sprStartGateIcon;
        public readonly Texture2D sprStatsWindow;
        public readonly Texture2D sprStatBarBase;
        public readonly Texture2D sprStatBarFill;
        public readonly Texture2D sprPopupBandEdgeMask;
        public readonly Texture2D sprStatBarPlus;
        public readonly Texture2D sprStatBarMinus;
        public readonly Texture2D sprNewShipTile;
        public readonly Texture2D sprNoEmblem;
        public readonly Texture2D sprLoadingRing;
        public readonly Texture2D sprTitlePicture;
        public readonly Texture2D sprTitleCredit;
        public readonly Texture2D sprTitleLogo;
        private readonly Texture2D sprBackgroundLightOverlay;
        private readonly Texture2D sprBackgroundPattern;
        private readonly Texture2D sprLightColours;
        private readonly Texture2D sprLightStreak1Mask;
        private readonly Texture2D sprLightStreak2Mask;
        private readonly Texture2D sprPictureBoxOutline;
        private readonly Texture2D sprShipTileMask;
        private readonly Texture2D sprShipTileOutline;
        private readonly Texture2D sprShipTileMetallic;
        private readonly Texture2D sprShipTileTwoTone;
        private readonly Texture2D sprPopupBandMask;
        private readonly Texture2D sprPopupBandOverlay;
        private readonly Texture2D sprPopupBandLines;
        private readonly Texture2D sprStoryPictureMask;
        private readonly Texture2D sprStoryPictureOutline;
        private readonly Texture2D sprBannerMask;
        private readonly Texture2D sprLoadingBloom;
        private readonly Texture2D sprLoadingEdge;
        private readonly Effect MenuEffect;
        private readonly BlendState ModulateBlendState;

        public RacingMenuArt(ContentManager Content)
        {
            RegularFont = RaceHudArt.LoadRegularFont(Content);
            TitleFont = RaceHudArt.LoadTitleFont(Content);
            NumbersFont = RaceHudArt.LoadNumbersFont(Content);
            sprBackgroundMetal = Content.Load<Texture2D>(MenuFolder + "Background Metal");
            sprHeaderBand = Content.Load<Texture2D>(MenuFolder + "Header Band");
            sprLightStreak1 = Content.Load<Texture2D>(MenuFolder + "Light Streak 1");
            sprLightStreak2 = Content.Load<Texture2D>(MenuFolder + "Light Streak 2");
            sprMenuLineCurve = Content.Load<Texture2D>(MenuFolder + "Menu Line Curve");
            sprControllerButtons = Content.Load<Texture2D>(MenuFolder + "Controller Buttons");
            sprButtonIcons = Content.Load<Texture2D>(ButtonIconsPath);
            sprSinglePlayerLogo = Content.Load<Texture2D>(MenuFolder + "Single Player Logo");
            sprMultiplayerLogo = Content.Load<Texture2D>(MenuFolder + "Multiplayer Logo");
            sprGarageLogo = Content.Load<Texture2D>(MenuFolder + "Garage Logo");
            sprOptionsLogo = Content.Load<Texture2D>(MenuFolder + "Options Logo");
            sprQuickRaceLogo = Content.Load<Texture2D>(MenuFolder + "Quick Race Logo");
            sprCareerLogo = Content.Load<Texture2D>(MenuFolder + "Career Logo");
            sprTrainingLogo = Content.Load<Texture2D>(MenuFolder + "Training Logo");
            sprSplitscreenQuickRaceLogo = Content.Load<Texture2D>(MenuFolder + "Splitscreen Quick Race Logo");
            sprSplitscreenSeriesLogo = Content.Load<Texture2D>(MenuFolder + "Splitscreen Series Logo");
            sprXboxLiveLogo = Content.Load<Texture2D>(MenuFolder + "Xbox Live Logo");
            sprSystemLinkLogo = Content.Load<Texture2D>(MenuFolder + "System Link Logo");
            sprLeaderboardLogo = Content.Load<Texture2D>(MenuFolder + "Leaderboard Logo");
            sprStartGateIcon = Content.Load<Texture2D>(StartGateIconPath);
            sprBackgroundLightOverlay = Content.Load<Texture2D>(MenuFolder + "Background Light Overlay");
            sprBackgroundPattern = Content.Load<Texture2D>(MenuFolder + "Background Pattern");
            sprLightColours = Content.Load<Texture2D>(MenuFolder + "Light Colours");
            sprLightStreak1Mask = Content.Load<Texture2D>(MenuFolder + "Light Streak 1 Mask");
            sprLightStreak2Mask = Content.Load<Texture2D>(MenuFolder + "Light Streak 2 Mask");
            sprPictureBoxOutline = Content.Load<Texture2D>(MenuFolder + "Picture Box Outline");
            sprStatsWindow = Content.Load<Texture2D>(MenuFolder + "Stats Window");
            sprStatBarBase = Content.Load<Texture2D>(MenuFolder + "Stat Bar Base");
            sprStatBarFill = Content.Load<Texture2D>(MenuFolder + "Stat Bar Fill");
            sprStatBarPlus = Content.Load<Texture2D>(MenuFolder + "Stat Bar Plus");
            sprStatBarMinus = Content.Load<Texture2D>(MenuFolder + "Stat Bar Minus");
            sprNewShipTile = Content.Load<Texture2D>(MenuFolder + "New Ship Tile");
            sprNoEmblem = Content.Load<Texture2D>(MenuFolder + "No Emblem");
            sprShipTileMask = Content.Load<Texture2D>(MenuFolder + "Ship Tile Mask");
            sprShipTileOutline = Content.Load<Texture2D>(MenuFolder + "Ship Tile Outline");
            sprShipTileMetallic = Content.Load<Texture2D>(MenuFolder + "Ship Tile Metallic");
            sprShipTileTwoTone = Content.Load<Texture2D>(MenuFolder + "Ship Tile Two Tone");
            sprPopupBandEdgeMask = Content.Load<Texture2D>(MenuFolder + "Popup Band Edge Mask");
            sprPopupBandMask = Content.Load<Texture2D>(MenuFolder + "Popup Band Mask");
            sprPopupBandOverlay = Content.Load<Texture2D>(MenuFolder + "Popup Band Overlay");
            sprPopupBandLines = Content.Load<Texture2D>(MenuFolder + "Popup Band Lines");
            sprStoryPictureMask = Content.Load<Texture2D>(MenuFolder + "Story Picture Mask");
            sprStoryPictureOutline = Content.Load<Texture2D>(MenuFolder + "Story Picture Outline");
            sprBannerMask = Content.Load<Texture2D>(MenuFolder + "Banner Mask");
            sprLoadingRing = Content.Load<Texture2D>(MenuFolder + "Loading Ring");
            sprLoadingBloom = Content.Load<Texture2D>(MenuFolder + "Loading Bloom");
            sprLoadingEdge = Content.Load<Texture2D>(MenuFolder + "Loading Edge");
            sprTitlePicture = Content.Load<Texture2D>(MenuFolder + "Title Picture");
            sprTitleCredit = Content.Load<Texture2D>(MenuFolder + "Title Credit");
            sprTitleLogo = Content.Load<Texture2D>(MenuFolder + "Title Logo");
            MenuEffect = Content.Load<Effect>(EffectPath);
            MenuEffect.Parameters["OverlayTexture"].SetValue(sprBackgroundLightOverlay);
            MenuEffect.Parameters["PatternTexture"].SetValue(sprBackgroundPattern);
            MenuEffect.Parameters["LightColoursTexture"].SetValue(sprLightColours);

            ModulateBlendState = new BlendState();
            ModulateBlendState.ColorSourceBlend = Blend.DestinationColor;
            ModulateBlendState.ColorDestinationBlend = Blend.Zero;
            ModulateBlendState.AlphaSourceBlend = Blend.Zero;
            ModulateBlendState.AlphaDestinationBlend = Blend.One;
        }

        /// <summary>
        /// Starts the sprite batch with the menu effect, the materials' time at the given seconds, and the header's material.
        /// </summary>
        public void Begin(CustomSpriteBatch g, float MaterialTime)
        {
            MenuEffect.Parameters["Time"].SetValue(MaterialTime);
            UseHeader();
            g.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, SamplerState.LinearWrap, DepthStencilState.None, RasterizerState.CullNone, MenuEffect);
        }

        /// <summary>
        /// Background_Overlay_MAT over the whole screen, which it multiplies by its colour, at the material's Alpha, in a sprite batch of its own:
        /// call it between batches.
        /// </summary>
        public void DrawBackgroundOverlay(CustomSpriteBatch g, float MaterialTime, float Alpha)
        {
            MenuEffect.Parameters["Time"].SetValue(MaterialTime);
            MenuEffect.CurrentTechnique = MenuEffect.Techniques["BackgroundOverlay"];
            g.Begin(SpriteSortMode.Immediate, ModulateBlendState, SamplerState.LinearWrap, DepthStencilState.None, RasterizerState.CullNone, MenuEffect);
            DrawFaces(g, sprBackgroundMetal, new Rectangle(0, 0, sprBackgroundMetal.Width, sprBackgroundMetal.Height), 0f, 0f, ReferenceWidth, ReferenceHeight, 0f, Alpha);
            g.End();
        }

        public void UseBackground()
        {
            MenuEffect.CurrentTechnique = MenuEffect.Techniques["Background"];
        }

        public void UseHeader()
        {
            MenuEffect.CurrentTechnique = MenuEffect.Techniques["Header"];
        }

        public void UseLightStreak1()
        {
            MenuEffect.Parameters["LightMaskTexture"].SetValue(sprLightStreak1Mask);
            MenuEffect.CurrentTechnique = MenuEffect.Techniques["LightStreak1"];
        }

        public void UseLightStreak2()
        {
            MenuEffect.Parameters["LightMaskTexture"].SetValue(sprLightStreak2Mask);
            MenuEffect.CurrentTechnique = MenuEffect.Techniques["LightStreak2"];
        }

        public void UseMenuLine()
        {
            MenuEffect.CurrentTechnique = MenuEffect.Techniques["MenuLine"];
        }

        public void UsePicture()
        {
            MenuEffect.CurrentTechnique = MenuEffect.Techniques["Picture"];
        }

        /// <summary>
        /// CreditsBG_MAT, which adds the darkened title picture over the lit metal behind the credits.
        /// </summary>
        public void UseCreditsBackground()
        {
            MenuEffect.CurrentTechnique = MenuEffect.Techniques["CreditsBackground"];
        }

        public void UseText(RacingMenuTextMaterial TextMaterial)
        {
            MenuEffect.Parameters["Colour"].SetValue(TextMaterial.Colour);
            MenuEffect.Parameters["Blink"].SetValue(TextMaterial.Blink);
            MenuEffect.Parameters["BlinkSpeed"].SetValue(TextMaterial.BlinkSpeed);
            MenuEffect.Parameters["TextOpacity"].SetValue(TextMaterial.Opacity);
            MenuEffect.CurrentTechnique = MenuEffect.Techniques["Text"];
        }

        /// <summary>
        /// Buttons_Mat: the controller buttons have no colour, the lists' arrows are purple.
        /// </summary>
        public void UseButton(Vector3 ButtonColour)
        {
            MenuEffect.Parameters["Colour"].SetValue(ButtonColour);
            MenuEffect.CurrentTechnique = MenuEffect.Techniques["Button"];
        }

        /// <summary>
        /// Box_Mat, a picture in the rounded box of the quick race, with the material's Colour, black.
        /// </summary>
        public void UsePictureBox()
        {
            MenuEffect.Parameters["Colour"].SetValue(Vector3.Zero);
            MenuEffect.Parameters["OutlineTexture"].SetValue(sprPictureBoxOutline);
            MenuEffect.CurrentTechnique = MenuEffect.Techniques["PictureBox"];
        }

        /// <summary>
        /// ShipThumb_Mat, a craft's thumbnail in the rounded tile of the craft selection, tinted with its paint and lit by the tile's Colour.
        /// </summary>
        public void UseShipTile(Vector3 TileColour, RacingShipThumbnail Thumbnail)
        {
            MenuEffect.Parameters["Colour"].SetValue(TileColour);
            MenuEffect.Parameters["OutlineTexture"].SetValue(sprShipTileOutline);
            MenuEffect.Parameters["MaskTexture"].SetValue(sprShipTileMask);
            MenuEffect.Parameters["MetallicTexture"].SetValue(sprShipTileMetallic);
            MenuEffect.Parameters["TwoToneTexture"].SetValue(sprShipTileTwoTone);
            MenuEffect.Parameters["PaintColour1"].SetValue(Thumbnail.PaintColour1);
            MenuEffect.Parameters["PaintColour2"].SetValue(Thumbnail.PaintColour2);
            MenuEffect.Parameters["Metallic"].SetValue(Thumbnail.MetallicShare);
            MenuEffect.Parameters["TwoTone"].SetValue(Thumbnail.TwoToneShare);
            MenuEffect.Parameters["CustomPaint"].SetValue(Thumbnail.CustomPaintShare);
            MenuEffect.Parameters["CustomTexture"].SetValue(Thumbnail.sprCustomPaint);
            MenuEffect.Parameters["Multiply"].SetValue(Thumbnail.Multiply);
            MenuEffect.Parameters["Add"].SetValue(Thumbnail.Add);
            MenuEffect.CurrentTechnique = MenuEffect.Techniques["ShipTile"];
        }

        /// <summary>
        /// DecalBox_Mike_Mat, an emblem in the rounded tile of the garage, over light grey, lit by the tile's Colour.
        /// </summary>
        public void UseEmblemTile(Vector3 TileColour)
        {
            MenuEffect.Parameters["Colour"].SetValue(TileColour);
            MenuEffect.Parameters["OutlineTexture"].SetValue(sprShipTileOutline);
            MenuEffect.Parameters["MaskTexture"].SetValue(sprShipTileMask);
            MenuEffect.CurrentTechnique = MenuEffect.Techniques["EmblemTile"];
        }

        /// <summary>
        /// fade_Mat, the band of the pause menu and its pop-ups, drawn with sprPopupBandEdgeMask as opaque as the material's Alpha.
        /// </summary>
        public void UsePopupBand()
        {
            MenuEffect.Parameters["BandMaskTexture"].SetValue(sprPopupBandMask);
            MenuEffect.Parameters["BandOverlayTexture"].SetValue(sprPopupBandOverlay);
            MenuEffect.Parameters["BandLinesTexture"].SetValue(sprPopupBandLines);
            MenuEffect.CurrentTechnique = MenuEffect.Techniques["PopupBand"];
        }

        /// <summary>
        /// fade_black_Mat, the black band of the race's end messages and record pop-ups, drawn with sprPopupBandEdgeMask as opaque as the material's Alpha.
        /// </summary>
        public void UsePopupBandBlack()
        {
            MenuEffect.Parameters["BandMaskTexture"].SetValue(sprPopupBandMask);
            MenuEffect.CurrentTechnique = MenuEffect.Techniques["PopupBandBlack"];
        }

        /// <summary>
        /// header_Mat, a story screen's picture inside its mask, with its outline over it.
        /// </summary>
        public void UseStoryHeader()
        {
            MenuEffect.Parameters["MaskTexture"].SetValue(sprStoryPictureMask);
            MenuEffect.Parameters["OutlineTexture"].SetValue(sprStoryPictureOutline);
            MenuEffect.CurrentTechnique = MenuEffect.Techniques["StoryHeader"];
        }

        /// <summary>
        /// Map_Masked, a location's banner in a series' details, shown where the slanted mask moved by the material's XPos is.
        /// </summary>
        public void UseBanner(Vector2 BannerOffset)
        {
            MenuEffect.Parameters["MaskTexture"].SetValue(sprBannerMask);
            MenuEffect.Parameters["BannerOffset"].SetValue(BannerOffset);
            MenuEffect.CurrentTechnique = MenuEffect.Techniques["Banner"];
        }

        /// <summary>
        /// loading_Mat, the loading screen's turning ring with its edge, over its still bloom.
        /// </summary>
        public void UseLoading()
        {
            MenuEffect.Parameters["MaskTexture"].SetValue(sprLoadingBloom);
            MenuEffect.Parameters["OutlineTexture"].SetValue(sprLoadingEdge);
            MenuEffect.CurrentTechnique = MenuEffect.Techniques["Loading"];
        }

        /// <summary>
        /// Draws the picture stretched over a box of the original's 1280 by 720 screen, from its left, top, right and bottom faces,
        /// turned by the angle about the box's centre.
        /// </summary>
        public static void DrawFaces(CustomSpriteBatch g, Texture2D sprPicture, float Left, float Top, float Right, float Bottom, float Angle)
        {
            DrawFaces(g, sprPicture, new Rectangle(0, 0, sprPicture.Width, sprPicture.Height), Left, Top, Right, Bottom, Angle, 1f);
        }

        /// <summary>
        /// Draws part of the picture stretched over a box of the original's screen, turned by the angle about the box's centre, as opaque as the opacity.
        /// </summary>
        public static void DrawFaces(CustomSpriteBatch g, Texture2D sprPicture, Rectangle SourceRectangle, float Left, float Top, float Right, float Bottom, float Angle, float Opacity)
        {
            Vector2 TopLeft = RaceHudLayout.GetScreenPosition(new Vector2(Left, Top));
            Vector2 BottomRight = RaceHudLayout.GetScreenPosition(new Vector2(Right, Bottom));
            Vector2 Origin = new Vector2(SourceRectangle.Width / 2f, SourceRectangle.Height / 2f);
            Vector2 Scale = (BottomRight - TopLeft) / new Vector2(SourceRectangle.Width, SourceRectangle.Height);
            g.Draw(sprPicture, (TopLeft + BottomRight) / 2f, SourceRectangle, Color.White * Opacity, Angle, Origin, Scale, SpriteEffects.None, 0f);
        }

        /// <summary>
        /// The part of a picture between texture coordinates, as the materials' UVOffset gives it: left, top, width and height.
        /// </summary>
        public static Rectangle GetSourceRectangle(Texture2D sprPicture, float U, float V, float UL, float VL)
        {
            return new Rectangle((int)(U * sprPicture.Width), (int)(V * sprPicture.Height), (int)(UL * sprPicture.Width), (int)(VL * sprPicture.Height));
        }
    }
}
