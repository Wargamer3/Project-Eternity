using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The craft selection, the original's 04_ShipSelect, over the menu's 3D world where the chosen ship hovers: the frame without its metal background,
    /// the class's logo, the heading, the stats of the chosen craft, its tiles and, for the stock crafts, the mini palette with LB and RB.
    /// The stock list holds each class's craft of the race's league, the custom list the player's garage. Left and right choose the craft: the camera
    /// moves to its class's place at once, the ship changes 0.3 seconds later and drops in, and the logo and stats fade in again. LB and RB repaint the
    /// stock craft from the palette. The third button switches between the stock and custom lists, the list sliding down and out, then in from above,
    /// as the palette and its buttons bounce out or in; with an empty garage it does nothing and its hint is hidden, as the original's Hide Y.
    /// Confirm starts the race with the chosen craft as it is painted and the selection closes, so the race's menus go back to the quick race menu
    /// as the original's load it; cancel goes back. In a split screen, the first player's confirm opens the second player's selection,
    /// the original's 04_ShipSelect_P2 headed with the second player's name, whose cancel comes back to the first and whose confirm starts the
    /// race and closes both; a split screen series does the same, the original's 04_ShipSelect in its cup mode, and both crafts serve the whole
    /// series. A stock craft's tile is its class's thumbnail in its paint, a custom craft's the render of the craft.
    /// </summary>
    public sealed class RacingShipSelectScreen : GameScreen
    {
        /// <summary>
        /// What confirm does: start the race, start the career series' event, open the second player's selection for a race or a series,
        /// or start the split screen race or series.
        /// </summary>
        private enum Closings { StartRace, StartSeries, SelectSecondPlayerCraft, StartSplitScreenRace, SelectSecondPlayerSeriesCraft, StartSplitScreenSeries }

        private const string HeadingText = "CRAFT SELECT";
        private const float ShipSwitchDelay = 0.3f;
        private const float LogoLeft = -0.06875f * 1280f;
        private const float LogoTop = -0.11111f * 720f;
        private const float LogoRight = 0.40625f * 1280f;
        private const float LogoBottom = 0.73333f * 720f;
        private const float ListSlideDistance = 0.05f * 720f;
        private const float PaletteRaise = (0.7056f - 0.6697f) * 720f;

        private readonly RacingMenuSounds Sounds;

        private readonly RacingMenuArt Art;
        private readonly string MapPath;
        private readonly BotDifficultyConstants.Difficulties Difficulty;
        private readonly RacingMap.RaceModes RaceMode;
        private readonly Closings Closing;
        /// <summary>
        /// The career series the craft is chosen for, whose current event confirm starts as the selection closes and the series goes on without it.
        /// Null outside a series.
        /// </summary>
        private readonly RacingCareerSeriesRun SeriesRun;
        /// <summary>
        /// In a split screen, the pad the second player joined with; in the second player's selection, the first player's craft and selection,
        /// which closes with the second's. Null outside the second player's selection.
        /// </summary>
        private readonly PlayerIndex SecondPlayerPadIndex;
        private readonly RacingCraft FirstPlayerCraft;
        private readonly RacingShipSelectScreen FirstPlayerSelectScreen;
        private readonly string ShownPilotName;
        private readonly List<RacingCraft> ListStockCraft;
        private readonly List<RacingCraft> ListCustomCraft;
        private readonly List<RacingShipThumbnail> ListStockThumbnail;
        private readonly List<RenderTarget2D> ListCustomPicture;
        private readonly RacingMenuFadeIn SceneFadeIn;
        private readonly RacingShipSelectTiles Tiles;
        private readonly RacingMenuCurve LogoFade;
        private readonly RacingMenuCurve StatsFade;
        private readonly RacingMenuCurve PaletteShowOpacity;
        private readonly RacingMenuCurve PaletteShowRaise;
        private readonly RacingMenuCurve ButtonShowOpacity;
        private readonly RacingMenuCurve PaletteHideOpacity;
        private readonly RacingMenuCurve PaletteHideRaise;
        private readonly RacingMenuCurve ButtonHideOpacity;
        private readonly RacingMenuCurve ListOutOffset;
        private readonly RacingMenuCurve ListOutOpacity;
        private readonly RacingMenuCurve ListInOffset;
        private readonly RacingMenuCurve ListInOpacity;
        private RacingCraftShowroom Showroom;
        private RacingMenuButtonBar StockButtonBar;
        private RacingMenuButtonBar EmptyGarageButtonBar;
        private RacingMenuButtonBar CustomButtonBar;
        private RacingShipSelectPalette Palette;
        private RacingCraftStats ShownStats;
        private bool IsCustomList;
        private bool IsListSwitching;
        private bool IsShipSwitching;
        private int PaintIndex;
        private float SelectionTime;
        private float PaletteTime;
        private float SwitchTime;
        private float ShipSwitchTimeLeft;

        public RacingShipSelectScreen(RacingMenuSounds Sounds, RacingMenuArt Art, string MapPath, BotDifficultyConstants.Difficulties Difficulty, RacingMap.RaceModes RaceMode)
            : this(Sounds, Art, MapPath, Difficulty, RaceMode, Closings.StartRace, null, PlayerIndex.Two, null, null, RacingMap.PlayerPilotName)
        {
        }

        /// <summary>
        /// The first player's selection in a split screen, the second player having joined with the given pad.
        /// </summary>
        public RacingShipSelectScreen(RacingMenuSounds Sounds, RacingMenuArt Art, string MapPath, BotDifficultyConstants.Difficulties Difficulty, RacingMap.RaceModes RaceMode, PlayerIndex SecondPlayerPadIndex)
            : this(Sounds, Art, MapPath, Difficulty, RaceMode, Closings.SelectSecondPlayerCraft, null, SecondPlayerPadIndex, null, null, RacingMap.PlayerPilotName)
        {
        }

        /// <summary>
        /// The stock crafts are the series league's. A split screen series opens the second player's selection next.
        /// </summary>
        public RacingShipSelectScreen(RacingMenuSounds Sounds, RacingMenuArt Art, RacingCareerSeriesRun SeriesRun)
            : this(Sounds, Art, SeriesRun.GetCurrentEvent().MapPath, SeriesRun.Difficulty, SeriesRun.GetCurrentEvent().RaceMode, GetSeriesClosing(SeriesRun), SeriesRun, PlayerIndex.Two,
                  null, null, RacingMap.PlayerPilotName)
        {
        }

        private RacingShipSelectScreen(RacingMenuSounds Sounds, RacingMenuArt Art, string MapPath, BotDifficultyConstants.Difficulties Difficulty, RacingMap.RaceModes RaceMode, Closings Closing,
            RacingCareerSeriesRun SeriesRun, PlayerIndex SecondPlayerPadIndex, RacingCraft FirstPlayerCraft, RacingShipSelectScreen FirstPlayerSelectScreen, string ShownPilotName)
            : base()
        {
            RequireDrawFocus = true;
            RequireFocus = true;
            this.Sounds = Sounds;
            this.Art = Art;
            this.MapPath = MapPath;
            this.Difficulty = Difficulty;
            this.RaceMode = RaceMode;
            this.Closing = Closing;
            this.SeriesRun = SeriesRun;
            this.SecondPlayerPadIndex = SecondPlayerPadIndex;
            this.FirstPlayerCraft = FirstPlayerCraft;
            this.FirstPlayerSelectScreen = FirstPlayerSelectScreen;
            this.ShownPilotName = ShownPilotName;

            ListStockCraft = new List<RacingCraft>();
            ListCustomCraft = new List<RacingCraft>();
            ListStockThumbnail = new List<RacingShipThumbnail>();
            ListCustomPicture = new List<RenderTarget2D>();
            SceneFadeIn = new RacingMenuFadeIn(0f, 0.48636f, 4.92616f);
            Tiles = new RacingShipSelectTiles(0.24687f, 0.69583f, 0.83594f, 0.87361f, false);
            LogoFade = new RacingMenuCurve().AddKey(0.47557f, 0f).AddKey(1.07946f, 0.25f);
            StatsFade = new RacingMenuCurve().AddKey(0.47561f, 0f).AddKey(1.07884f, 1f);
            PaletteShowOpacity = new RacingMenuCurve().AddKey(0.26816f, 0f).AddKey(0.54054f, 1f);
            PaletteShowRaise = new RacingMenuCurve().AddKey(0.23578f, 0f).AddKey(0.25434f, PaletteRaise).AddKey(0.64518f, 0f);
            ButtonShowOpacity = new RacingMenuCurve().AddKey(0.59201f, 0f).AddKey(0.84973f, 1f);
            PaletteHideOpacity = new RacingMenuCurve().AddKey(0.09936f, 1f).AddKey(0.36505f, 0f);
            PaletteHideRaise = new RacingMenuCurve().AddKey(0.10063f, 0f).AddKey(0.35123f, PaletteRaise).AddKey(0.37231f, 0f);
            ButtonHideOpacity = new RacingMenuCurve().AddKey(0f, 1f).AddKey(0.2006f, 0f);
            ListOutOffset = new RacingMenuCurve().AddKey(0f, 0f).AddKey(0.20831f, ListSlideDistance).AddKey(0.21076f, 0f);
            ListOutOpacity = new RacingMenuCurve().AddKey(0f, 1f).AddKey(0.17957f, 0f);
            ListInOffset = new RacingMenuCurve().AddKey(-0.00005f, 0f).AddKey(0.00568f, -ListSlideDistance).AddKey(0.19615f, 0f);
            ListInOpacity = new RacingMenuCurve().AddKey(0.01636f, 0f).AddKey(0.19467f, 1f);
            IsCustomList = false;
            IsListSwitching = false;
            IsShipSwitching = false;
            PaintIndex = 0;
            SelectionTime = 0f;
            PaletteTime = 0f;
            SwitchTime = ListInOpacity.GetEndTime();
            ShipSwitchTimeLeft = 0f;
        }

        public override void Load()
        {
            Showroom = new RacingCraftShowroom(GraphicsDevice, Content, Sounds, Art);
            Palette = new RacingShipSelectPalette(Content);

            List<RacingMenuButtonHint> ListStockHint = new List<RacingMenuButtonHint>();
            ListStockHint.Add(new RacingMenuButtonHint(RacingMenuButtonHint.ButtonYCoordinates, "Custom Craft"));
            ListStockHint.Add(new RacingMenuButtonHint(RacingMenuButtonHint.ButtonACoordinates, "Start Race"));
            ListStockHint.Add(new RacingMenuButtonHint(RacingMenuButtonHint.ButtonBCoordinates, "Back"));
            StockButtonBar = new RacingMenuButtonBar(ListStockHint);

            List<RacingMenuButtonHint> ListEmptyGarageHint = new List<RacingMenuButtonHint>();
            ListEmptyGarageHint.Add(new RacingMenuButtonHint(RacingMenuButtonHint.ButtonACoordinates, "Start Race"));
            ListEmptyGarageHint.Add(new RacingMenuButtonHint(RacingMenuButtonHint.ButtonBCoordinates, "Back"));
            EmptyGarageButtonBar = new RacingMenuButtonBar(ListEmptyGarageHint);

            List<RacingMenuButtonHint> ListCustomHint = new List<RacingMenuButtonHint>();
            ListCustomHint.Add(new RacingMenuButtonHint(RacingMenuButtonHint.ButtonYCoordinates, "Stock Craft"));
            ListCustomHint.Add(new RacingMenuButtonHint(RacingMenuButtonHint.ButtonACoordinates, "Start Race"));
            ListCustomHint.Add(new RacingMenuButtonHint(RacingMenuButtonHint.ButtonBCoordinates, "Back"));
            CustomButtonBar = new RacingMenuButtonBar(ListCustomHint);

            foreach (RacingShipSelectClass StockClass in Showroom.ShipSelectCatalog.ListClass)
            {
                RacingCraft StockCraft = new RacingCraft(RacingCraft.GetContentCraftFilePath(StockClass.DicStockCraftPathByDifficulty[Difficulty]));
                ListStockCraft.Add(StockCraft);
                ListStockThumbnail.Add(new RacingShipThumbnail(Content, StockClass.sprThumbnail, StockCraft.Paint));
            }

            LoadCustomCrafts();
            ShowList(false, 0);
        }

        public override void Unload()
        {
            RacingCraftShowroom.ReleasePictures(ListCustomPicture);
            Showroom.Dispose();
        }

        /// <summary>
        /// Reads the player's garage again, as it opens and when the garage above it closes.
        /// </summary>
        private void LoadCustomCrafts()
        {
            RacingCraftShowroom.ReleasePictures(ListCustomPicture);
            ListCustomCraft.Clear();
            if (!Directory.Exists(RacingCraft.PlayerCraftsFolder))
            {
                return;
            }

            foreach (string CraftFilePath in Directory.GetFiles(RacingCraft.PlayerCraftsFolder, "*" + RacingCraft.CraftExtension))
            {
                RacingCraft CustomCraft = new RacingCraft(CraftFilePath);
                ListCustomCraft.Add(CustomCraft);
                ListCustomPicture.Add(Showroom.DrawCraftPicture(CustomCraft, null));
            }
        }

        private List<RacingCraft> GetShownCrafts()
        {
            if (IsCustomList)
            {
                return ListCustomCraft;
            }

            return ListStockCraft;
        }

        private RacingCraft GetSelectedCraft()
        {
            return GetShownCrafts()[Tiles.SelectedIndex];
        }

        /// <summary>
        /// Shows the stock or custom list from the given craft, with the camera at its class at once.
        /// </summary>
        private void ShowList(bool IsCustom, int SelectedIndex)
        {
            IsCustomList = IsCustom;
            List<RacingShipThumbnail> ListShownThumbnail = new List<RacingShipThumbnail>();
            if (IsCustom)
            {
                foreach (RenderTarget2D CustomPicture in ListCustomPicture)
                {
                    ListShownThumbnail.Add(new RacingShipThumbnail(CustomPicture, RacingShipThumbnail.RenderMultiply, RacingShipThumbnail.RenderAdd));
                }
            }
            else
            {
                ListShownThumbnail.AddRange(ListStockThumbnail);
            }

            Tiles.SetThumbnails(ListShownThumbnail, SelectedIndex);
            Showroom.Stage.SetCamera(Showroom.ShipSelectCatalog.GetClass(GetSelectedCraft()).DicCameraViewByView[RacingShipCameraView.Views.Overview], true);
            ShowSelectedShip();
        }

        /// <summary>
        /// The original's SelectVehicle and ShipSelected: the chosen ship drops in, its stats are computed and the palette points at its paint.
        /// </summary>
        private void ShowSelectedShip()
        {
            RacingCraft SelectedCraft = GetSelectedCraft();
            RacingVehicle SelectedVehicle = Showroom.GetVehicle(SelectedCraft.VehiclePath);
            Showroom.Stage.ShowCraft(SelectedVehicle, SelectedCraft, true);
            ShownStats = new RacingCraftStats(SelectedVehicle, SelectedCraft);
            PaintIndex = 0;
            for (int P = 0; P < Showroom.ShipSelectCatalog.ListPaint.Count; ++P)
            {
                if (Showroom.ShipSelectCatalog.ListPaint[P].IsWornBy(SelectedCraft.Paint))
                {
                    PaintIndex = P;
                }
            }

            SelectionTime = 0f;
            IsShipSwitching = false;
        }

        public override void Update(GameTime gameTime)
        {
            float DeltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;
            Showroom.Update(gameTime);
            SceneFadeIn.Update(DeltaTime);
            SelectionTime += DeltaTime;
            PaletteTime += DeltaTime;
            UpdateShipSwitch(DeltaTime);
            UpdateListSwitch(DeltaTime);
            if (IsListSwitching)
            {
                return;
            }

            UpdateSelection();
            if (!IsCustomList)
            {
                UpdatePaint();
            }

            if (InputHelper.InputConfirmPressed())
            {
                InputHelper.ResetState();
                Sounds.PlaySceneOpened();
                Close();
            }
            else if (InputHelper.InputCommand1Pressed() && (IsCustomList || ListCustomCraft.Count > 0))
            {
                IsListSwitching = true;
                SwitchTime = 0f;
                PaletteTime = 0f;
            }
            else if (InputHelper.InputCancelPressed())
            {
                Sounds.PlaySceneClosed();
                RemoveScreen(this);
            }
        }

        private static Closings GetSeriesClosing(RacingCareerSeriesRun SeriesRun)
        {
            if (SeriesRun.IsSplitScreen())
            {
                return Closings.SelectSecondPlayerSeriesCraft;
            }

            return Closings.StartSeries;
        }

        private void Close()
        {
            switch (Closing)
            {
                case Closings.StartRace:
                    RemoveScreen(this);
                    PushScreen(new RacingLoadingScreen(new RacingMap(MapPath, RaceLocalPlayer.GetSoloPlayers(GetSelectedCraft()), Difficulty, RaceMode, Sounds, Art)));
                    break;

                case Closings.StartSeries:
                    SeriesRun.ListLocalPlayer[0].Craft = GetSelectedCraft();
                    StartSeries();
                    break;

                case Closings.SelectSecondPlayerCraft:
                    PushScreen(new RacingShipSelectScreen(Sounds, Art, MapPath, Difficulty, RaceMode, Closings.StartSplitScreenRace, null, SecondPlayerPadIndex, GetSelectedCraft(), this,
                        RaceLocalPlayer.SecondPlayerPilotName));
                    break;

                case Closings.StartSplitScreenRace:
                    RemoveScreen(this);
                    RemoveScreen(FirstPlayerSelectScreen);
                    List<RaceLocalPlayer> ListSplitScreenPlayer = RaceLocalPlayer.GetSplitScreenPlayers(FirstPlayerCraft, GetSelectedCraft(), SecondPlayerPadIndex);
                    PushScreen(new RacingLoadingScreen(new RacingMap(MapPath, ListSplitScreenPlayer, Difficulty, RaceMode, Sounds, Art)));
                    break;

                case Closings.SelectSecondPlayerSeriesCraft:
                    PushScreen(new RacingShipSelectScreen(Sounds, Art, MapPath, Difficulty, RaceMode, Closings.StartSplitScreenSeries, SeriesRun, SecondPlayerPadIndex, GetSelectedCraft(), this,
                        RaceLocalPlayer.SecondPlayerPilotName));
                    break;

                case Closings.StartSplitScreenSeries:
                    RemoveScreen(FirstPlayerSelectScreen);
                    SeriesRun.ListLocalPlayer[0].Craft = FirstPlayerCraft;
                    SeriesRun.ListLocalPlayer[1].Craft = GetSelectedCraft();
                    StartSeries();
                    break;
            }
        }

        private void StartSeries()
        {
            SeriesRun.HasStarted = true;
            RemoveScreen(this);
            PushScreen(new RacingLoadingScreen(new RacingMap(SeriesRun, Sounds, Art)));
        }

        private void UpdateSelection()
        {
            int Direction = Tiles.UpdateSelection();
            if (Direction == 0)
            {
                return;
            }

            Sounds.PlayListMove(Direction);
            Showroom.Stage.SetCamera(Showroom.ShipSelectCatalog.GetClass(GetSelectedCraft()).DicCameraViewByView[RacingShipCameraView.Views.Overview], false);
            RacingCraft SelectedCraft = GetSelectedCraft();
            ShownStats = new RacingCraftStats(Showroom.GetVehicle(SelectedCraft.VehiclePath), SelectedCraft);
            SelectionTime = 0f;
            IsShipSwitching = true;
            ShipSwitchTimeLeft = ShipSwitchDelay;
        }

        private void UpdateShipSwitch(float DeltaTime)
        {
            if (!IsShipSwitching)
            {
                return;
            }

            ShipSwitchTimeLeft -= DeltaTime;
            if (ShipSwitchTimeLeft <= 0f)
            {
                float KeptSelectionTime = SelectionTime;
                ShowSelectedShip();
                SelectionTime = KeptSelectionTime;
            }
        }

        /// <summary>
        /// LB and RB choose the paint before or after, round the palette, and put it on the chosen stock craft, its ship and its tile.
        /// The tile takes the new paint's settings, as the original copies them again.
        /// </summary>
        private void UpdatePaint()
        {
            int Direction = 0;
            if (InputHelper.InputLButtonPressed())
            {
                Direction = -1;
            }
            else if (InputHelper.InputRButtonPressed())
            {
                Direction = 1;
            }

            if (Direction == 0)
            {
                return;
            }

            PaintIndex = (PaintIndex + Direction + Showroom.ShipSelectCatalog.ListPaint.Count) % Showroom.ShipSelectCatalog.ListPaint.Count;
            Sounds.PlayListMove(Direction);
            RacingCraft SelectedCraft = GetSelectedCraft();
            Showroom.ShipSelectCatalog.ListPaint[PaintIndex].ApplyTo(SelectedCraft.Paint);
            Showroom.Stage.ShowCraft(Showroom.GetVehicle(SelectedCraft.VehiclePath), SelectedCraft, false);
            RacingShipThumbnail RepaintedThumbnail = new RacingShipThumbnail(Content, Showroom.ShipSelectCatalog.GetClass(SelectedCraft).sprThumbnail, SelectedCraft.Paint);
            ListStockThumbnail[Tiles.SelectedIndex] = RepaintedThumbnail;
            Tiles.SetThumbnail(Tiles.SelectedIndex, RepaintedThumbnail);
        }

        /// <summary>
        /// The list slides out, then the other list slides in, as the original's Switch matinees: the time runs on after the switch for the slide in.
        /// </summary>
        private void UpdateListSwitch(float DeltaTime)
        {
            SwitchTime += DeltaTime;
            if (!IsListSwitching)
            {
                return;
            }

            if (SwitchTime < ListOutOffset.GetEndTime())
            {
                return;
            }

            IsListSwitching = false;
            SwitchTime = 0f;
            ShowList(!IsCustomList, 0);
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

            Showroom.Art.UsePicture();
            RacingShipSelectClass SelectedClass = Showroom.ShipSelectCatalog.GetClass(GetSelectedCraft());
            Texture2D sprLogo = SelectedClass.sprLogo;
            RacingMenuArt.DrawFaces(g, sprLogo, new Rectangle(0, 0, sprLogo.Width, sprLogo.Height), LogoLeft, LogoTop, LogoRight, LogoBottom, 0f, LogoFade.GetValue(SelectionTime));

            Showroom.DrawHeadingWithPlayer(g, HeadingText, ShownPilotName, Opacity);

            Showroom.StatsPanel.Draw(g, Showroom.Art, ShownStats, StatsFade.GetValue(SelectionTime));
            DrawTiles(g);
            DrawPalette(g);

            if (IsCustomList)
            {
                CustomButtonBar.Draw(g, Showroom.Art, 1f);
            }
            else if (ListCustomCraft.Count == 0)
            {
                EmptyGarageButtonBar.Draw(g, Showroom.Art, 1f);
            }
            else
            {
                StockButtonBar.Draw(g, Showroom.Art, 1f);
            }

            Showroom.EndDraw(g);
        }

        private void DrawTiles(CustomSpriteBatch g)
        {
            float ListOpacity = ListInOpacity.GetValue(SwitchTime);
            float ListOffset = ListInOffset.GetValue(SwitchTime);
            if (IsListSwitching)
            {
                ListOpacity = ListOutOpacity.GetValue(SwitchTime);
                ListOffset = ListOutOffset.GetValue(SwitchTime);
            }

            Tiles.Draw(g, Showroom.Art, ListOpacity, ListOffset);
        }

        /// <summary>
        /// The palette and its buttons show with the stock list and hide with the custom one, bouncing up as they fade.
        /// </summary>
        private void DrawPalette(CustomSpriteBatch g)
        {
            bool IsPaletteShown = !IsCustomList;
            if (IsListSwitching)
            {
                IsPaletteShown = IsCustomList;
            }

            float PaletteOpacity = PaletteShowOpacity.GetValue(PaletteTime);
            float RaiseOffset = PaletteShowRaise.GetValue(PaletteTime);
            float ButtonOpacity = ButtonShowOpacity.GetValue(PaletteTime);
            if (!IsPaletteShown)
            {
                PaletteOpacity = PaletteHideOpacity.GetValue(PaletteTime);
                RaiseOffset = PaletteHideRaise.GetValue(PaletteTime);
                ButtonOpacity = ButtonHideOpacity.GetValue(PaletteTime);
            }

            if (PaletteOpacity <= 0f && ButtonOpacity <= 0f)
            {
                return;
            }

            Palette.Draw(g, Showroom.Art, Showroom.ShipSelectCatalog.ListPaint, PaintIndex, PaletteOpacity, RaiseOffset, ButtonOpacity);
        }
    }
}
