using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The menu's 3D world the garage's scenes share, as the original's customization level stays behind 11_Garage and the scenes it opens:
    /// the stage with its ship and camera, the menus' art, frame and sounds, the classes, the upgrades, paints and emblems, the stats panel, the
    /// vehicles the shown crafts are built from, and the preview that draws the crafts' tile pictures. A scene draws the stage, then the frame over
    /// it and its heading, as the craft selection does. The career's unlocks, as the player's profile keeps them, choose the classes, parts, paints
    /// and emblem sets the scenes list, as the original's lists respect them (m_bRespectUnlocks, IsUnlocked 0x82cc7598 in default.xex).
    /// </summary>
    public class RacingCraftShowroom
    {
        private const float HeadingTextScale = 0.75f;
        private const float PlayerLabelTop = 0.09028f * 720f;
        private const float PlayerLabelBottom = 0.14583f * 720f;
        private const float PlayerLabelTextScale = 0.5f;
        private const int PictureSize = 128;
        private const float PictureCameraYaw = 0.4f;
        private const float PictureCameraPitch = 0.27f;

        public readonly RacingMenuArt Art;
        public readonly RacingMenuFrame Frame;
        public readonly RacingMenuSounds Sounds;
        public readonly RacingShipSelectCatalog ShipSelectCatalog;
        public readonly RacingCustomizationCatalog CustomizationCatalog;
        public readonly RacingShipSelectStage Stage;
        public readonly RacingShipSelectStats StatsPanel;
        public readonly RacingCareerProgress Progress;
        private readonly GraphicsDevice ShowroomGraphicsDevice;
        private readonly ShipPreview PicturePreview;
        private readonly Dictionary<string, RacingVehicle> DicVehicleByPath;

        public RacingCraftShowroom(GraphicsDevice ShowroomGraphicsDevice, ContentManager Content, RacingMenuSounds Sounds, RacingMenuArt Art)
        {
            this.ShowroomGraphicsDevice = ShowroomGraphicsDevice;
            this.Sounds = Sounds;

            this.Art = Art;
            Frame = new RacingMenuFrame(Art);
            ShipSelectCatalog = new RacingShipSelectCatalog(Content);
            CustomizationCatalog = new RacingCustomizationCatalog(Content);
            Stage = new RacingShipSelectStage(ShowroomGraphicsDevice, Content, ShipSelectCatalog.SceneryFilePath);
            StatsPanel = new RacingShipSelectStats();
            Progress = new RacingCareerProgress();
            Progress.LoadProgress(new RacingCareerCatalog());
            PicturePreview = new ShipPreview(ShowroomGraphicsDevice, Content);
            DicVehicleByPath = new Dictionary<string, RacingVehicle>();
        }

        public void Dispose()
        {
            Stage.Dispose();
            PicturePreview.Dispose();
        }

        public RacingVehicle GetVehicle(string VehiclePath)
        {
            RacingVehicle CraftVehicle;
            if (!DicVehicleByPath.TryGetValue(VehiclePath, out CraftVehicle))
            {
                CraftVehicle = new RacingVehicle(VehiclePath);
                DicVehicleByPath.Add(VehiclePath, CraftVehicle);
            }

            return CraftVehicle;
        }

        /// <summary>
        /// Draws the craft into a new tile picture, or into the given one, as the original captures its ships' thumbnails.
        /// </summary>
        public RenderTarget2D DrawCraftPicture(RacingCraft Craft, RenderTarget2D ExistingPicture)
        {
            RenderTarget2D Picture = ExistingPicture;
            if (Picture == null)
            {
                Picture = new RenderTarget2D(ShowroomGraphicsDevice, PictureSize, PictureSize, false, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
            }

            PicturePreview.ShowCraft(GetVehicle(Craft.VehiclePath), Craft);
            PicturePreview.DrawPicture(Picture, Color.Black, PictureCameraYaw, PictureCameraPitch, PicturePreview.GetStartCameraDistance());
            return Picture;
        }

        public static void ReleasePictures(List<RenderTarget2D> ListPicture)
        {
            foreach (RenderTarget2D ReleasedPicture in ListPicture)
            {
                ReleasedPicture.Dispose();
            }

            ListPicture.Clear();
        }

        /// <summary>
        /// Shows the edited craft as it is now, where it is.
        /// </summary>
        public void ShowEditedCraft(RacingCraftEdit Edit)
        {
            Stage.ShowCraft(Edit.Vehicle, Edit.Craft, false);
        }

        /// <summary>
        /// Moves the camera toward the edited craft's class's view.
        /// </summary>
        public void ShowView(RacingCraftEdit Edit, RacingShipCameraView.Views View)
        {
            Stage.SetCamera(Edit.CraftClass.DicCameraViewByView[View], false);
        }

        public void Update(GameTime gameTime)
        {
            float DeltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;
            Frame.Update(gameTime);
            Sounds.Update(DeltaTime);
            Stage.Update(DeltaTime);
        }

        /// <summary>
        /// Draws the stage's scene, from the scenes' BeginDraw.
        /// </summary>
        public void DrawScene()
        {
            PresentationParameters Presentation = ShowroomGraphicsDevice.PresentationParameters;
            Stage.DrawScene(Presentation.BackBufferWidth, Presentation.BackBufferHeight);
        }

        /// <summary>
        /// Ends the screens' sprite batch, draws the scene and the frame over it, and leaves the menu effect begun for the scene's widgets.
        /// </summary>
        public void BeginDraw(CustomSpriteBatch g)
        {
            g.End();
            Stage.DrawOnViewport();
            Frame.DrawOverScene(g);
        }

        /// <summary>
        /// The skin's FILabelButtonHeading, title_wide at three quarters of its cells' height, at the top left of the heading region.
        /// </summary>
        public void DrawHeading(CustomSpriteBatch g, string Heading, float Opacity)
        {
            Art.UseText(RacingMenuTextMaterial.Plain);
            Rectangle HeadingRegion = RacingMenuFrame.HeadingRegion;
            float HeadingHeight = HeadingTextScale * RaceHudLayout.GetCellHeight(Art.TitleFont);
            RaceHudLayout.DrawTopLeftText(g, Art.TitleFont, Heading, new Vector2(HeadingRegion.Left, HeadingRegion.Top), HeadingHeight, Color.White * Opacity);
        }

        /// <summary>
        /// The heading, then 04_ShipSelect's Player label docked to its right: the player's name in the skin's FIMenuStyle, regular_wide at half its
        /// cells' height, with Text_Glow_Blue, centred from 0.09028 to 0.14583 of the screen's height.
        /// </summary>
        public void DrawHeadingWithPlayer(CustomSpriteBatch g, string Heading, string PlayerName, float Opacity)
        {
            DrawHeading(g, Heading, Opacity);

            Rectangle HeadingRegion = RacingMenuFrame.HeadingRegion;
            float HeadingHeight = HeadingTextScale * RaceHudLayout.GetCellHeight(Art.TitleFont);
            float LabelHeight = PlayerLabelTextScale * RaceHudLayout.GetCellHeight(Art.RegularFont);
            float LabelLeft = HeadingRegion.Left + RaceHudLayout.GetReferenceTextWidth(Art.TitleFont, Heading, HeadingHeight);
            float LabelTop = (PlayerLabelTop + PlayerLabelBottom - LabelHeight) / 2f;
            Art.UseText(RacingMenuTextMaterial.GlowBlue);
            RaceHudLayout.DrawTopLeftText(g, Art.RegularFont, PlayerName, new Vector2(LabelLeft, LabelTop), LabelHeight, Color.White * Opacity);
        }

        /// <summary>
        /// Ends the menu effect's batch and begins the screens' batch again.
        /// </summary>
        public void EndDraw(CustomSpriteBatch g)
        {
            g.End();
            g.Begin(SpriteSortMode.Deferred, null);
        }
    }
}
