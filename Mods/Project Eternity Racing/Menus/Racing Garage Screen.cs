using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The garage, the original's 11_Garage, over the menu's 3D world: the frame without its metal background, the heading, the row of tiles, the
    /// new craft's tile first, then the player's crafts. On a craft, its ship hovers, seen from its class's place, with the class's logo and the
    /// craft's stats fading in, and X deletes it after 11_ShipDelete. On the new craft's tile, no ship shows and the Create label asks for A, which
    /// opens 11_ClassSelect, or Popup_MaxShips when the garage holds its 50 crafts, the original's MaxShips. A on a craft opens its customization.
    /// The garage reads the player's crafts again each time it comes back on top.
    /// </summary>
    public sealed class RacingGarageScreen : GameScreen
    {
        private const string HeadingText = "GARAGE";
        private const string CreateTextBefore = "Press";
        private const string CreateTextAfter = "to create a new racecraft";
        private const float CreateTextScale = 0.5f;
        private const float CreateLeft = 0.23125f * 1280f;
        private const float CreateTop = 0.44445f * 720f;
        private const float CreateRight = 0.75625f * 1280f;
        private const float CreateBottom = 0.5f * 720f;
        private const int MaxShips = 50;
        private const float LogoLeft = -0.06875f * 1280f;
        private const float LogoTop = -0.11111f * 720f;
        private const float LogoRight = 0.40625f * 1280f;
        private const float LogoBottom = 0.73333f * 720f;

        private readonly RacingMenuSounds Sounds;

        private readonly RacingMenuArt Art;
        private readonly List<string> ListCraftFilePath;
        private readonly List<RacingCraft> ListCraft;
        private readonly List<RenderTarget2D> ListCraftPicture;
        private readonly RacingMenuFadeIn SceneFadeIn;
        private readonly RacingShipSelectTiles Tiles;
        private readonly RacingMenuCurve LogoFade;
        private readonly RacingMenuCurve StatsFade;
        private RacingCraftShowroom Showroom;
        private RacingMenuButtonBar CraftButtonBar;
        private RacingMenuButtonBar NewCraftButtonBar;
        private RacingCraftStats ShownStats;
        private float SelectionTime;
        private bool IsScreenAbove;
        private bool IsSceneCovered;

        public RacingGarageScreen(RacingMenuSounds Sounds, RacingMenuArt Art)
            : base()
        {
            RequireDrawFocus = false;
            RequireFocus = true;
            this.Sounds = Sounds;
            this.Art = Art;

            ListCraftFilePath = new List<string>();
            ListCraft = new List<RacingCraft>();
            ListCraftPicture = new List<RenderTarget2D>();
            SceneFadeIn = new RacingMenuFadeIn(0f, 0.48636f, 4.92616f);
            Tiles = new RacingShipSelectTiles(0.15f, 0.70833f, 0.85f, 0.88611f, false);
            LogoFade = new RacingMenuCurve().AddKey(0.47557f, 0f).AddKey(1.07946f, 0.25f);
            StatsFade = new RacingMenuCurve().AddKey(0.47561f, 0f).AddKey(1.07884f, 1f);
            SelectionTime = 0f;
            IsScreenAbove = false;
            IsSceneCovered = false;
        }

        public override void Load()
        {
            Showroom = new RacingCraftShowroom(GraphicsDevice, Content, Sounds, Art);

            List<RacingMenuButtonHint> ListCraftHint = new List<RacingMenuButtonHint>();
            ListCraftHint.Add(new RacingMenuButtonHint(RacingMenuButtonHint.ButtonXCoordinates, "Delete Craft"));
            ListCraftHint.Add(new RacingMenuButtonHint(RacingMenuButtonHint.ButtonACoordinates, "Select"));
            ListCraftHint.Add(new RacingMenuButtonHint(RacingMenuButtonHint.ButtonBCoordinates, "Back"));
            CraftButtonBar = new RacingMenuButtonBar(ListCraftHint);

            List<RacingMenuButtonHint> ListNewCraftHint = new List<RacingMenuButtonHint>();
            ListNewCraftHint.Add(new RacingMenuButtonHint(RacingMenuButtonHint.ButtonACoordinates, "Select"));
            ListNewCraftHint.Add(new RacingMenuButtonHint(RacingMenuButtonHint.ButtonBCoordinates, "Back"));
            NewCraftButtonBar = new RacingMenuButtonBar(ListNewCraftHint);

            LoadCrafts(0);
            ShowSelectedTile(true);
        }

        public override void Unload()
        {
            RacingCraftShowroom.ReleasePictures(ListCraftPicture);
            Showroom.Dispose();
        }

        /// <summary>
        /// Reads the player's crafts, in name order, and draws their tiles after the new craft's, keeping the selection on the given tile.
        /// </summary>
        private void LoadCrafts(int SelectedIndex)
        {
            RacingCraftShowroom.ReleasePictures(ListCraftPicture);
            ListCraftFilePath.Clear();
            ListCraft.Clear();
            if (Directory.Exists(RacingCraft.PlayerCraftsFolder))
            {
                ListCraftFilePath.AddRange(Directory.GetFiles(RacingCraft.PlayerCraftsFolder, "*" + RacingCraft.CraftExtension));
                ListCraftFilePath.Sort();
            }

            List<RacingShipThumbnail> ListShownThumbnail = new List<RacingShipThumbnail>();
            ListShownThumbnail.Add(new RacingShipThumbnail(Showroom.Art.sprNewShipTile, RacingShipThumbnail.PlainMultiply, RacingShipThumbnail.PlainAdd));
            foreach (string CraftFilePath in ListCraftFilePath)
            {
                RacingCraft PlayerCraft = new RacingCraft(CraftFilePath);
                ListCraft.Add(PlayerCraft);
                RenderTarget2D CraftPicture = Showroom.DrawCraftPicture(PlayerCraft, null);
                ListCraftPicture.Add(CraftPicture);
                ListShownThumbnail.Add(new RacingShipThumbnail(CraftPicture, RacingShipThumbnail.RenderMultiply, RacingShipThumbnail.RenderAdd));
            }

            if (SelectedIndex >= ListShownThumbnail.Count)
            {
                SelectedIndex = ListShownThumbnail.Count - 1;
            }

            Tiles.SetThumbnails(ListShownThumbnail, SelectedIndex);
        }

        private bool IsNewCraftSelected()
        {
            return Tiles.SelectedIndex == 0;
        }

        private RacingCraft GetSelectedCraft()
        {
            return ListCraft[Tiles.SelectedIndex - 1];
        }

        /// <summary>
        /// The chosen craft's ship drops in, seen from its class's place, and its stats are computed; the new craft's tile shows no ship.
        /// </summary>
        private void ShowSelectedTile(bool IsMovedAtOnce)
        {
            SelectionTime = 0f;
            if (IsNewCraftSelected())
            {
                Showroom.Stage.SetCamera(Showroom.ShipSelectCatalog.ListClass[0].DicCameraViewByView[RacingShipCameraView.Views.Overview], IsMovedAtOnce);
                Showroom.Stage.HideCraft();
                return;
            }

            RacingCraft SelectedCraft = GetSelectedCraft();
            RacingVehicle SelectedVehicle = Showroom.GetVehicle(SelectedCraft.VehiclePath);
            Showroom.Stage.SetCamera(Showroom.ShipSelectCatalog.GetClass(SelectedCraft).DicCameraViewByView[RacingShipCameraView.Views.Overview], IsMovedAtOnce);
            Showroom.Stage.ShowCraft(SelectedVehicle, SelectedCraft, true);
            ShownStats = new RacingCraftStats(SelectedVehicle, SelectedCraft);
        }

        public override void Update(GameTime gameTime)
        {
            if (IsScreenAbove)
            {
                IsScreenAbove = false;
                IsSceneCovered = false;
                LoadCrafts(Tiles.SelectedIndex);
                ShowSelectedTile(false);
                SceneFadeIn.Restart();
            }

            float DeltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;
            Showroom.Update(gameTime);
            SceneFadeIn.Update(DeltaTime);
            SelectionTime += DeltaTime;

            int Direction = Tiles.UpdateSelection();
            if (Direction != 0)
            {
                Sounds.PlayListMove(Direction);
                ShowSelectedTile(false);
            }

            if (InputHelper.InputConfirmPressed())
            {
                InputHelper.ResetState();
                OpenSelectedTile();
            }
            else if (InputHelper.InputCommand2Pressed() && !IsNewCraftSelected())
            {
                PushScreen(new RacingShipDeletePopupScreen(Showroom, ListCraftFilePath[Tiles.SelectedIndex - 1]));
                IsScreenAbove = true;
            }
            else if (InputHelper.InputCancelPressed())
            {
                Sounds.PlaySceneClosed();
                RemoveScreen(this);
            }
        }

        private void OpenSelectedTile()
        {
            IsScreenAbove = true;
            if (IsNewCraftSelected() && ListCraft.Count >= MaxShips)
            {
                PushScreen(new RacingMaxShipsPopupScreen(Showroom));
                return;
            }

            Sounds.PlaySceneOpened();
            IsSceneCovered = true;
            if (IsNewCraftSelected())
            {
                PushScreen(new RacingCraftClassScreen(Showroom));
                return;
            }

            RacingCraft SelectedCraft = GetSelectedCraft();
            RacingCraftEdit Edit = new RacingCraftEdit(ListCraftFilePath[Tiles.SelectedIndex - 1], Showroom.GetVehicle(SelectedCraft.VehiclePath), Showroom.ShipSelectCatalog.GetClass(SelectedCraft));
            PushScreen(new RacingCraftCustomizeScreen(Showroom, Edit));
        }

        public override void BeginDraw(CustomSpriteBatch g)
        {
            if (IsSceneCovered)
            {
                return;
            }

            Showroom.DrawScene();
        }

        public override void Draw(CustomSpriteBatch g)
        {
            if (IsSceneCovered)
            {
                return;
            }

            Showroom.BeginDraw(g);
            float Opacity = SceneFadeIn.GetOpacity();
            if (!IsNewCraftSelected())
            {
                Showroom.Art.UsePicture();
                Texture2D sprLogo = Showroom.ShipSelectCatalog.GetClass(GetSelectedCraft()).sprLogo;
                RacingMenuArt.DrawFaces(g, sprLogo, new Rectangle(0, 0, sprLogo.Width, sprLogo.Height), LogoLeft, LogoTop, LogoRight, LogoBottom, 0f, LogoFade.GetValue(SelectionTime));
            }

            Showroom.DrawHeading(g, HeadingText, Opacity);
            if (IsNewCraftSelected())
            {
                DrawCreateLabel(g, Opacity);
                Tiles.Draw(g, Showroom.Art, Opacity, 0f);
                NewCraftButtonBar.Draw(g, Showroom.Art, 1f);
            }
            else
            {
                Showroom.StatsPanel.Draw(g, Showroom.Art, ShownStats, StatsFade.GetValue(SelectionTime));
                Tiles.Draw(g, Showroom.Art, Opacity, 0f);
                CraftButtonBar.Draw(g, Showroom.Art, 1f);
            }

            Showroom.EndDraw(g);
        }

        /// <summary>
        /// The Create label, NoShipMessage: its texts around the A button, an inline button twice as high as the text, all centred in the label.
        /// </summary>
        private void DrawCreateLabel(CustomSpriteBatch g, float Opacity)
        {
            SpriteFont Font = Showroom.Art.RegularFont;
            Texture2D sprButtons = Showroom.Art.sprControllerButtons;
            Vector4 Coordinates = RacingMenuButtonHint.ButtonACoordinates;
            Rectangle IconSource = RacingMenuArt.GetSourceRectangle(sprButtons, Coordinates.X, Coordinates.Y, Coordinates.Z, Coordinates.W);
            float TextHeight = CreateTextScale * RaceHudLayout.GetCellHeight(Font);
            float IconHeight = RacingMenuButtonHint.IconHeightPerTextHeight * TextHeight;
            float IconWidth = IconHeight * IconSource.Width / IconSource.Height;
            float BeforeWidth = RaceHudLayout.GetReferenceTextWidth(Font, CreateTextBefore, TextHeight);
            float AfterWidth = RaceHudLayout.GetReferenceTextWidth(Font, CreateTextAfter, TextHeight);
            float DrawX = (CreateLeft + CreateRight - BeforeWidth - IconWidth - AfterWidth) / 2f;
            float TextTop = (CreateTop + CreateBottom - TextHeight) / 2f;
            float IconTop = (CreateTop + CreateBottom - IconHeight) / 2f;

            Showroom.Art.UseText(RacingMenuTextMaterial.Plain);
            RaceHudLayout.DrawTopLeftText(g, Font, CreateTextBefore, new Vector2(DrawX, TextTop), TextHeight, Color.White * Opacity);
            DrawX += BeforeWidth;
            Showroom.Art.UseButton(Vector3.Zero);
            RacingMenuArt.DrawFaces(g, sprButtons, IconSource, DrawX, IconTop, DrawX + IconWidth, IconTop + IconHeight, 0f, Opacity);
            DrawX += IconWidth;
            Showroom.Art.UseText(RacingMenuTextMaterial.Plain);
            RaceHudLayout.DrawTopLeftText(g, Font, CreateTextAfter, new Vector2(DrawX, TextTop), TextHeight, Color.White * Opacity);
        }
    }
}
