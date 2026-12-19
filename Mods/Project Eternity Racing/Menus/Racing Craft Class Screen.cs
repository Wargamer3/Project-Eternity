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
    /// The garage's 11_ClassSelect, SELECT NEW CRAFT, over the menu's 3D world: a tile for each ship class, its row from 0.21797, 0.70833
    /// to 0.80703, 0.88611 of the screen, each the class's thumbnail in the paint of its stock craft of the standard league, which the stage shows
    /// with the class's logo and the craft's stats, as the garage shows a craft. A copies the chosen class's stock craft into the player's crafts as Craft and the first free number, then opens its
    /// customization in place of this scene. B goes back to the garage. The row shows the classes the career opened, as FIBaseVehicleListCreate
    /// lists only the unlocked ships (0x82d1f5b8 in default.xex), and stays empty until the career opens one.
    /// </summary>
    public sealed class RacingCraftClassScreen : GameScreen
    {
        private const string HeadingText = "SELECT NEW CRAFT";
        private const string NewCraftPrefix = "Craft ";
        private const BotDifficultyConstants.Difficulties StockDifficulty = BotDifficultyConstants.Difficulties.Standard;
        private const float LogoLeft = -0.06875f * 1280f;
        private const float LogoTop = -0.11111f * 720f;
        private const float LogoRight = 0.40625f * 1280f;
        private const float LogoBottom = 0.73333f * 720f;

        private readonly RacingCraftShowroom Showroom;
        private readonly List<RacingShipSelectClass> ListShownClass;
        private readonly List<RacingCraft> ListStockCraft;
        private readonly RacingMenuFadeIn SceneFadeIn;
        private readonly RacingShipSelectTiles Tiles;
        private readonly RacingMenuCurve LogoFade;
        private readonly RacingMenuCurve StatsFade;
        private RacingMenuButtonBar ButtonBar;
        private RacingCraftStats ShownStats;
        private float SelectionTime;

        public RacingCraftClassScreen(RacingCraftShowroom Showroom)
            : base()
        {
            RequireDrawFocus = true;
            RequireFocus = true;
            this.Showroom = Showroom;

            ListShownClass = new List<RacingShipSelectClass>();
            ListStockCraft = new List<RacingCraft>();
            SceneFadeIn = new RacingMenuFadeIn(0f, 0.48636f, 4.92616f);
            Tiles = new RacingShipSelectTiles(0.21797f, 0.70833f, 0.80703f, 0.88611f, false);
            LogoFade = new RacingMenuCurve().AddKey(0.47557f, 0f).AddKey(1.07946f, 0.25f);
            StatsFade = new RacingMenuCurve().AddKey(0.47561f, 0f).AddKey(1.07884f, 1f);
            SelectionTime = 0f;
        }

        public override void Load()
        {
            List<RacingMenuButtonHint> ListHint = new List<RacingMenuButtonHint>();
            ListHint.Add(new RacingMenuButtonHint(RacingMenuButtonHint.ButtonACoordinates, "Select"));
            ListHint.Add(new RacingMenuButtonHint(RacingMenuButtonHint.ButtonBCoordinates, "Back"));
            ButtonBar = new RacingMenuButtonBar(ListHint);

            List<RacingShipThumbnail> ListShownThumbnail = new List<RacingShipThumbnail>();
            List<RacingShipSelectClass> ListClass = Showroom.ShipSelectCatalog.ListClass;
            for (int C = 0; C < ListClass.Count; ++C)
            {
                if (!Showroom.Progress.IsUnlocked(RacingCareerUnlock.ClassesCategory, C))
                {
                    continue;
                }

                RacingShipSelectClass StockClass = ListClass[C];
                ListShownClass.Add(StockClass);
                RacingCraft StockCraft = new RacingCraft(RacingCraft.GetContentCraftFilePath(StockClass.DicStockCraftPathByDifficulty[StockDifficulty]));
                ListStockCraft.Add(StockCraft);
                ListShownThumbnail.Add(new RacingShipThumbnail(Content, StockClass.sprThumbnail, StockCraft.Paint));
            }

            Tiles.SetThumbnails(ListShownThumbnail, 0);
            ShowSelectedClass();
        }

        private void ShowSelectedClass()
        {
            if (ListShownClass.Count == 0)
            {
                Showroom.Stage.SetCamera(Showroom.ShipSelectCatalog.ListClass[0].DicCameraViewByView[RacingShipCameraView.Views.Overview], false);
                Showroom.Stage.HideCraft();
                return;
            }

            RacingCraft SelectedCraft = ListStockCraft[Tiles.SelectedIndex];
            RacingVehicle SelectedVehicle = Showroom.GetVehicle(SelectedCraft.VehiclePath);
            Showroom.Stage.SetCamera(ListShownClass[Tiles.SelectedIndex].DicCameraViewByView[RacingShipCameraView.Views.Overview], false);
            Showroom.Stage.ShowCraft(SelectedVehicle, SelectedCraft, true);
            ShownStats = new RacingCraftStats(SelectedVehicle, SelectedCraft);
            SelectionTime = 0f;
        }

        public override void Update(GameTime gameTime)
        {
            float DeltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;
            Showroom.Update(gameTime);
            SceneFadeIn.Update(DeltaTime);
            SelectionTime += DeltaTime;

            int Direction = Tiles.UpdateSelection();
            if (Direction != 0)
            {
                Showroom.Sounds.PlayListMove(Direction);
                ShowSelectedClass();
            }

            if (InputHelper.InputConfirmPressed() && ListShownClass.Count > 0)
            {
                InputHelper.ResetState();
                Showroom.Sounds.PlaySceneOpened();
                CreateCraft();
            }
            else if (InputHelper.InputCancelPressed())
            {
                Showroom.Sounds.PlaySceneClosed();
                RemoveScreen(this);
            }
        }

        /// <summary>
        /// Saves the chosen class's stock craft as the player's new craft and opens it to customize.
        /// </summary>
        private void CreateCraft()
        {
            string CraftFilePath = RacingCraft.PlayerCraftsFolder + GetFreeCraftName() + RacingCraft.CraftExtension;
            RacingCraft StockCraft = ListStockCraft[Tiles.SelectedIndex];
            StockCraft.SaveFile(CraftFilePath);

            RacingCraftEdit Edit = new RacingCraftEdit(CraftFilePath, Showroom.GetVehicle(StockCraft.VehiclePath), ListShownClass[Tiles.SelectedIndex]);
            RemoveScreen(this);
            PushScreen(new RacingCraftCustomizeScreen(Showroom, Edit));
        }

        /// <summary>
        /// Craft 1, Craft 2 and so on: the first one no craft of the player is named after.
        /// </summary>
        private static string GetFreeCraftName()
        {
            int CraftNumber = 1;
            while (File.Exists(RacingCraft.PlayerCraftsFolder + NewCraftPrefix + CraftNumber + RacingCraft.CraftExtension))
            {
                ++CraftNumber;
            }

            return NewCraftPrefix + CraftNumber;
        }

        public override void BeginDraw(CustomSpriteBatch g)
        {
            if (!IsOnTop)
            {
                return;
            }

            Showroom.DrawScene();
        }

        public override void Draw(CustomSpriteBatch g)
        {
            Showroom.BeginDraw(g);
            float Opacity = SceneFadeIn.GetOpacity();

            if (ListShownClass.Count > 0)
            {
                Showroom.Art.UsePicture();
                Texture2D sprLogo = ListShownClass[Tiles.SelectedIndex].sprLogo;
                RacingMenuArt.DrawFaces(g, sprLogo, new Rectangle(0, 0, sprLogo.Width, sprLogo.Height), LogoLeft, LogoTop, LogoRight, LogoBottom, 0f, LogoFade.GetValue(SelectionTime));
            }

            Showroom.DrawHeading(g, HeadingText, Opacity);
            if (ListShownClass.Count > 0)
            {
                Showroom.StatsPanel.Draw(g, Showroom.Art, ShownStats, StatsFade.GetValue(SelectionTime));
            }

            Tiles.Draw(g, Showroom.Art, Opacity, 0f);
            ButtonBar.Draw(g, Showroom.Art, 1f);
            Showroom.EndDraw(g);
        }
    }
}
