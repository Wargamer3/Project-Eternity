using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A series' races before it starts, the original's 06_CupSelect_Detail: the series' name as the heading and, for each of its four races, the
    /// banner of its map's location and condition, Map_Masked over the whole screen width with its diagonal band of the mask at the default XPos,
    /// darkened by FadedMat (Background_Overlay_MAT) under the frame, then over the frame the race's event picture, its large number, its event type,
    /// the HUD minimap of its track and the track's name. Race and Qualifier both show the combat race's picture and name, as the original's
    /// event type image does. As the scene becomes active, each race fades in with the original's timing, the second race first, and each number
    /// ends at a fifth of its opacity. A series of one race opens the craft selection as soon as the scene first opens, as SingleRaceCup does.
    /// Confirm opens the craft selection for a new run of the series and cancel goes back to the series. A run that started closes the details when it
    /// comes back, over or left, as the original goes back to the series menu.
    /// </summary>
    public sealed class RacingCareerSeriesDetailScreen : GameScreen
    {
        private const string MenuFolder = "Racing/Menus/";
        private const string BannerSuffix = " Banner";
        private const string TrackFilePrefix = "/Track ";
        private const int ShownEventCount = 4;
        private const float HeadingTextScale = 0.75f;
        private const float NumberTextScale = 0.85f;
        private const float LabelTextScale = 0.4f;
        private const float PictureSize = 0.20781f * 1280f;
        private const float TrackMapSize = 0.75188f * PictureSize;
        private const float TitleTop = 0.47944f * 720f;
        private const float TrackMapTop = 0.52389f * 720f;

        private static readonly Vector2 BannerOffset = new Vector2(-0.5f, 0f);
        private static readonly int[] ArrayBannerDrawOrder = new int[] { 0, 3, 1, 2 };
        private static readonly float[] ArrayBannerLeft = new float[] { -0.43828f * 1280f, -0.03984f * 1280f, 0.18203f * 1280f, 465f };
        private static readonly float[] ArrayBannerRight = new float[] { 0.56172f * 1280f, 0.91328f * 1280f, 1.13516f * 1280f, 1.36328f * 1280f };
        private static readonly float[] ArrayPictureLeft = new float[] { 0.08203f * 1280f, 0.2979f * 1280f, 0.51553f * 1280f, 0.74341f * 1280f };
        private static readonly float[] ArrayPictureTop = new float[] { 0.13333f * 720f, 0.13472f * 720f, 0.13472f * 720f, 0.13472f * 720f };
        private static readonly string[] ArrayNumberText = new string[] { "1", "2.", "3.", "4." };
        private static readonly float[] ArrayNumberLeft = new float[] { 0.07422f * 1280f, 0.30625f * 1280f, 0.52031f * 1280f, 0.74844f * 1280f };
        private static readonly float[] ArrayNumberTop = new float[] { 0.16972f * 720f, 0.16278f * 720f, 0.16278f * 720f, 0.16278f * 720f };
        private static readonly float[] ArrayTitleLeft = new float[] { 0.10703f * 1280f, 0.32836f * 1280f, 0.54522f * 1280f, 0.76997f * 1280f };
        private static readonly float[] ArrayTrackNameLeft = new float[] { 0.13828f * 1280f, 0.36743f * 1280f, 0.5921f * 1280f, 0.80903f * 1280f };
        private static readonly float[] ArrayTrackNameTop = new float[] { 0.7975f * 720f, 0.79611f * 720f, 0.79611f * 720f, 0.79611f * 720f };
        private static readonly float[] ArrayTrackMapLeft = new float[] { 0.13984f * 1280f, 0.35336f * 1280f, 0.57491f * 1280f, 0.80278f * 1280f };

        /// <summary>
        /// The banners' material Alpha, groups 1 to 4 of the scene's interpolation.
        /// </summary>
        private static readonly RacingMenuCurve[] ArrayBannerAlphaCurve = new RacingMenuCurve[]
        {
            new RacingMenuCurve().AddKey(0.50455f, 0f).AddKey(0.86364f, 1f),
            new RacingMenuCurve().AddKey(0.03182f, 0f).AddKey(0.39091f, 1f),
            new RacingMenuCurve().AddKey(0.27273f, 0f).AddKey(0.63182f, 1f),
            new RacingMenuCurve().AddKey(0.75454f, 0f).AddKey(1.11364f, 1f),
        };

        /// <summary>
        /// The opacity of each race's banner, picture and type, and of what the picture holds, groups 1 to 4 of the scene's interpolation.
        /// </summary>
        private static readonly RacingMenuCurve[] ArrayEventOpacityCurve = new RacingMenuCurve[]
        {
            new RacingMenuCurve().AddKey(0.55f, 0f).AddKey(0.9f, 1f),
            new RacingMenuCurve().AddKey(0.07727f, 0f).AddKey(0.42727f, 1f),
            new RacingMenuCurve().AddKey(0.29091f, 0f).AddKey(0.64091f, 1f),
            new RacingMenuCurve().AddKey(0.78636f, 0f).AddKey(1.13636f, 1f),
        };

        /// <summary>
        /// The numbers' opacity, groups title1 to title4 of the scene's interpolation.
        /// </summary>
        private static readonly RacingMenuCurve[] ArrayNumberOpacityCurve = new RacingMenuCurve[]
        {
            new RacingMenuCurve().AddKey(0.55455f, 0f).AddKey(0.93182f, 0.2f),
            new RacingMenuCurve().AddKey(0f, 0f).AddKey(0.37727f, 0.2f),
            new RacingMenuCurve().AddKey(0.30909f, 0f).AddKey(0.68636f, 0.2f),
            new RacingMenuCurve().AddKey(0.81818f, 0f).AddKey(1.19545f, 0.2f),
        };

        private readonly RacingMenuSounds Sounds;
        private readonly RacingCareerCatalog Catalog;
        private readonly RacingCareerProgress Progress;
        private readonly RacingCareerLeague League;
        private readonly RacingCareerSeries Series;
        private readonly List<Texture2D> ListBanner;
        private readonly List<Texture2D> ListEventPicture;
        private readonly List<string> ListEventTypeName;
        private readonly List<string> ListTrackName;
        private readonly List<RacingQuickRaceTrackDisplay> ListTrackDisplay;
        private readonly RacingMenuArt Art;
        private RacingMenuFrame Frame;
        private RacingMenuButtonBar ButtonBar;
        private float InterpTime;
        private bool IsFirstUpdate;
        private bool IsChoiceOpen;
        /// <summary>
        /// The series the craft selection was last opened for. Once its first event started, the details close when the series is over or left,
        /// as the original goes back to the series menu.
        /// </summary>
        private RacingCareerSeriesRun SeriesRun;

        public RacingCareerSeriesDetailScreen(RacingMenuSounds Sounds, RacingMenuArt Art, RacingCareerCatalog Catalog, RacingCareerProgress Progress, RacingCareerLeague League, RacingCareerSeries Series)
            : base()
        {
            RequireDrawFocus = true;
            RequireFocus = true;
            this.Sounds = Sounds;
            this.Art = Art;
            this.Catalog = Catalog;
            this.Progress = Progress;
            this.League = League;
            this.Series = Series;
            ListBanner = new List<Texture2D>();
            ListEventPicture = new List<Texture2D>();
            ListEventTypeName = new List<string>();
            ListTrackName = new List<string>();
            ListTrackDisplay = new List<RacingQuickRaceTrackDisplay>();
            InterpTime = 0f;
            IsFirstUpdate = true;
            IsChoiceOpen = false;
        }

        public override void Load()
        {
            Frame = new RacingMenuFrame(Art);
            RacingQuickRaceCatalog QuickRaceCatalog = new RacingQuickRaceCatalog(Content);

            for (int E = 0; E < Series.ListEvent.Count && E < ShownEventCount; ++E)
            {
                RacingCareerEvent ShownEvent = Series.ListEvent[E];
                int TrackFileIndex = ShownEvent.MapPath.IndexOf(TrackFilePrefix);
                string ConditionFolder = ShownEvent.MapPath.Substring(0, TrackFileIndex);
                int TrackNumber = int.Parse(ShownEvent.MapPath.Substring(TrackFileIndex + TrackFilePrefix.Length));
                ListBanner.Add(Content.Load<Texture2D>(MenuFolder + ConditionFolder + BannerSuffix));

                RacingQuickRaceEvent EventType = GetEventType(QuickRaceCatalog, ShownEvent.RaceMode);
                ListEventPicture.Add(EventType.sprPicture);
                ListEventTypeName.Add(EventType.Name);
                ListTrackName.Add(GetTrackName(QuickRaceCatalog, ConditionFolder, TrackNumber));

                RacingQuickRaceTrackDisplay TrackDisplay = new RacingQuickRaceTrackDisplay(ArrayTrackMapLeft[E], TrackMapTop, TrackMapSize);
                TrackDisplay.ShowTrack(GraphicsDevice, ShownEvent.MapPath);
                ListTrackDisplay.Add(TrackDisplay);
            }

            List<RacingMenuButtonHint> ListButtonHint = new List<RacingMenuButtonHint>();
            ListButtonHint.Add(new RacingMenuButtonHint(RacingMenuButtonHint.ButtonACoordinates, "Continue"));
            ListButtonHint.Add(new RacingMenuButtonHint(RacingMenuButtonHint.ButtonBCoordinates, "Back"));
            ButtonBar = new RacingMenuButtonBar(ListButtonHint);
        }

        public override void Unload()
        {
            foreach (RacingQuickRaceTrackDisplay ShownTrackDisplay in ListTrackDisplay)
            {
                ShownTrackDisplay.ReleasePicture();
            }
        }

        /// <summary>
        /// The quick race's event that shows the race mode; a qualifier shows the combat race, as the original's event type image does.
        /// </summary>
        private static RacingQuickRaceEvent GetEventType(RacingQuickRaceCatalog QuickRaceCatalog, RacingMap.RaceModes RaceMode)
        {
            RacingMap.RaceModes ShownRaceMode = RaceMode;
            if (RaceMode == RacingMap.RaceModes.Qualifier)
            {
                ShownRaceMode = RacingMap.RaceModes.Race;
            }

            foreach (RacingQuickRaceEvent ListedEvent in QuickRaceCatalog.ListEvent)
            {
                if (ListedEvent.RaceMode == ShownRaceMode)
                {
                    return ListedEvent;
                }
            }

            return null;
        }

        /// <summary>
        /// The name of the quick race's course that races the track of the location's condition folder.
        /// </summary>
        private static string GetTrackName(RacingQuickRaceCatalog QuickRaceCatalog, string ConditionFolder, int TrackNumber)
        {
            foreach (RacingQuickRaceLocation ListedLocation in QuickRaceCatalog.ListLocation)
            {
                for (int C = 0; C < ListedLocation.ListCondition.Count; ++C)
                {
                    if (ListedLocation.GetConditionFolder(C) == ConditionFolder)
                    {
                        return ListedLocation.ListCourseName[ListedLocation.ListCourseTrackNumber.IndexOf(TrackNumber)];
                    }
                }
            }

            return string.Empty;
        }

        public override void Update(GameTime gameTime)
        {
            float DeltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;
            if (IsChoiceOpen)
            {
                IsChoiceOpen = false;
                InterpTime = 0f;
                if (SeriesRun.HasStarted)
                {
                    RemoveScreen(this);
                    return;
                }
            }

            Frame.Update(gameTime);
            Sounds.Update(DeltaTime);
            InterpTime += DeltaTime;

            if (IsFirstUpdate)
            {
                IsFirstUpdate = false;
                if (Series.ListEvent.Count == 1)
                {
                    OpenCraftSelection();
                    return;
                }
            }

            if (InputHelper.InputConfirmPressed())
            {
                InputHelper.ResetState();
                Sounds.PlaySceneOpened();
                OpenCraftSelection();
            }
            else if (InputHelper.InputCancelPressed())
            {
                Sounds.PlaySceneClosed();
                RemoveScreen(this);
            }
        }

        private void OpenCraftSelection()
        {
            SeriesRun = new RacingCareerSeriesRun(Catalog, Progress, Series, League.Difficulty, RacingCareerSeriesPlayer.GetSoloPlayers());
            PushScreen(new RacingShipSelectScreen(Sounds, Art, SeriesRun));
            IsChoiceOpen = true;
        }

        public override void Draw(CustomSpriteBatch g)
        {
            g.End();
            Frame.DrawBackground(g);
            DrawBanners(g);
            Frame.DrawBackgroundOverlay(g);
            Frame.DrawOverScene(g);

            Art.UseText(RacingMenuTextMaterial.Plain);
            Rectangle HeadingRegion = RacingMenuFrame.HeadingRegion;
            float HeadingHeight = HeadingTextScale * RaceHudLayout.GetCellHeight(Art.TitleFont);
            RaceHudLayout.DrawTopLeftText(g, Art.TitleFont, Series.Name, new Vector2(HeadingRegion.Left, HeadingRegion.Top), HeadingHeight, Color.White);

            for (int E = 0; E < ListBanner.Count; ++E)
            {
                DrawEvent(g, E);
            }

            ButtonBar.Draw(g, Art, 1f);
            g.End();
            g.Begin(SpriteSortMode.Deferred, null);
        }

        private void DrawBanners(CustomSpriteBatch g)
        {
            Art.UseBanner(BannerOffset);
            foreach (int BannerIndex in ArrayBannerDrawOrder)
            {
                if (BannerIndex >= ListBanner.Count)
                {
                    continue;
                }

                Texture2D sprBanner = ListBanner[BannerIndex];
                float BannerAlpha = ArrayBannerAlphaCurve[BannerIndex].GetValue(InterpTime) * ArrayEventOpacityCurve[BannerIndex].GetValue(InterpTime);
                Rectangle BannerSource = new Rectangle(0, 0, sprBanner.Width, sprBanner.Height);
                RacingMenuArt.DrawFaces(g, sprBanner, BannerSource, ArrayBannerLeft[BannerIndex], 0f, ArrayBannerRight[BannerIndex], 720f, 0f, BannerAlpha);
            }
        }

        private void DrawEvent(CustomSpriteBatch g, int EventIndex)
        {
            float EventOpacity = ArrayEventOpacityCurve[EventIndex].GetValue(InterpTime);
            float NumberOpacity = ArrayNumberOpacityCurve[EventIndex].GetValue(InterpTime);

            Texture2D sprEventPicture = ListEventPicture[EventIndex];
            float PictureLeft = ArrayPictureLeft[EventIndex];
            float PictureTop = ArrayPictureTop[EventIndex];
            Art.UsePicture();
            RacingMenuArt.DrawFaces(g, sprEventPicture, new Rectangle(0, 0, sprEventPicture.Width, sprEventPicture.Height), PictureLeft, PictureTop, PictureLeft + PictureSize, PictureTop + PictureSize, 0f, EventOpacity);
            ListTrackDisplay[EventIndex].Draw(g, Art, EventOpacity);

            Art.UseText(RacingMenuTextMaterial.Plain);
            float NumberHeight = NumberTextScale * RaceHudLayout.GetCellHeight(Art.NumbersFont);
            float LabelHeight = LabelTextScale * RaceHudLayout.GetCellHeight(Art.RegularFont);
            Vector2 NumberPosition = new Vector2(ArrayNumberLeft[EventIndex], ArrayNumberTop[EventIndex]);
            RaceHudLayout.DrawTopLeftText(g, Art.NumbersFont, ArrayNumberText[EventIndex], NumberPosition, NumberHeight, Color.White * NumberOpacity);
            RaceHudLayout.DrawTopLeftText(g, Art.RegularFont, ListEventTypeName[EventIndex], new Vector2(ArrayTitleLeft[EventIndex], TitleTop), LabelHeight, Color.White * EventOpacity);
            Vector2 TrackNamePosition = new Vector2(ArrayTrackNameLeft[EventIndex], ArrayTrackNameTop[EventIndex]);
            RaceHudLayout.DrawTopLeftText(g, Art.RegularFont, ListTrackName[EventIndex], TrackNamePosition, LabelHeight, Color.White * EventOpacity);
        }
    }
}
