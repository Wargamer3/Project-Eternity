using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The quick race, the original's 80_QuickRace: the league, event, location, course and condition boxes under their labels, the focused box's
    /// label glowing with Text_Glow_Purple. The league and event boxes show the event's picture and the league's badge, the location and condition
    /// boxes the location's picture in that condition and the badge, the course box the track display; those pictures fade in with their Alpha
    /// as their box takes the focus and as their value changes, and the track display as the course changes. The panel under them shows the player's
    /// records on the course in the event. As the scene becomes active, its global sequence fades the heading, boxes, labels, panel and display in.
    /// Up and down move the focus round the boxes, left and right their value. Confirm continues to the craft selection, to the first player's
    /// in a split screen, or starts the race of bots alone to watch; the second button chooses at random three times, 0.05 seconds apart, as the
    /// original's Randomize; cancel goes back. The split screen quick race, the original's 80_QuickRaceMulti, has the same boxes, and neither it
    /// nor the race of bots has the time trial. The choices are kept in the single or multiplayer menu's settings.
    /// </summary>
    public sealed class RacingQuickRaceScreen : GameScreen
    {
        private enum Fields { League, Event, Location, Course, Condition }

        /// <summary>
        /// Who races: the player alone, the bots alone, or two players on a split screen.
        /// </summary>
        public enum PlayerSetups { SinglePlayer, NoPlayer, SplitScreen }

        private const float HeadingTextScale = 0.75f;
        private const float LabelTextScale = 0.5f;
        private const int RandomizeStepCount = 3;
        private const float RandomizeDelay = 0.05f;
        /// <summary>
        /// The event and location pictures and the track display share a box, the badge sits in its top right.
        /// </summary>
        private const float PictureLeft = 0.7f * 1280f;
        private const float PictureTop = 0.16944f * 720f;
        private const float PictureRight = 0.93437f * 1280f;
        private const float PictureBottom = 0.58611f * 720f;
        private const float BadgeLeft = 0.84531f * 1280f;
        private const float BadgeTop = 0.22916f * 720f;
        private const float BadgeRight = 0.91562f * 1280f;
        private const float BadgeBottom = 0.35416f * 720f;

        private readonly RacingMenuSounds Sounds;
        private readonly RacingQuickRaceSettings Settings;
        private readonly PlayerSetups PlayerSetup;
        /// <summary>
        /// The pad the second player joined with, in a split screen.
        /// </summary>
        private readonly PlayerIndex SecondPlayerPadIndex;
        private readonly List<Fields> ListField;
        private readonly List<string> ListLabel;
        private readonly List<Vector2> ListLabelPosition;
        private readonly List<RacingMenuChoiceBox> ListChoiceBox;
        private readonly List<RacingQuickRaceEvent> ListEvent;
        private readonly RacingMenuFadeIn SceneFadeIn;
        private readonly RacingMenuFadeIn PictureFadeIn;
        private readonly RacingMenuFadeIn TrackFadeIn;
        private readonly RacingQuickRaceTrackDisplay TrackDisplay;
        private readonly RacingQuickRaceTrackInfo TrackInfo;
        private readonly RaceRecords PlayerRaceRecords;
        private readonly Random ChoiceRandom;
        private readonly RacingMenuArt Art;
        private RacingMenuFrame Frame;
        private RacingMenuButtonBar ButtonBar;
        private RacingQuickRaceCatalog Catalog;
        private RaceRecord ShownRecord;
        private int FocusedFieldIndex;
        private int RandomizeStepsLeft;
        private float RandomizeTimeLeft;
        private bool IsRaceOpen;

        public RacingQuickRaceScreen(RacingMenuSounds Sounds, RacingMenuArt Art, RacingQuickRaceSettings Settings, PlayerSetups PlayerSetup)
            : this(Sounds, Art, Settings, PlayerSetup, PlayerIndex.Two)
        {
        }

        /// <summary>
        /// The split screen quick race, once the second player joined with the given pad.
        /// </summary>
        public RacingQuickRaceScreen(RacingMenuSounds Sounds, RacingMenuArt Art, RacingQuickRaceSettings Settings, PlayerIndex SecondPlayerPadIndex)
            : this(Sounds, Art, Settings, PlayerSetups.SplitScreen, SecondPlayerPadIndex)
        {
        }

        private RacingQuickRaceScreen(RacingMenuSounds Sounds, RacingMenuArt Art, RacingQuickRaceSettings Settings, PlayerSetups PlayerSetup, PlayerIndex SecondPlayerPadIndex)
            : base()
        {
            RequireDrawFocus = true;
            RequireFocus = true;
            this.Sounds = Sounds;
            this.Art = Art;
            this.Settings = Settings;
            this.PlayerSetup = PlayerSetup;
            this.SecondPlayerPadIndex = SecondPlayerPadIndex;

            ListField = new List<Fields>();
            ListLabel = new List<string>();
            ListLabelPosition = new List<Vector2>();
            ListChoiceBox = new List<RacingMenuChoiceBox>();
            ListEvent = new List<RacingQuickRaceEvent>();
            SceneFadeIn = new RacingMenuFadeIn(0f, 0.48636f, 4.92616f);
            PictureFadeIn = new RacingMenuFadeIn(0f, 0.48886f, 4.8234f);
            TrackFadeIn = new RacingMenuFadeIn(0f, 0.37997f, 4.92616f);
            TrackDisplay = new RacingQuickRaceTrackDisplay(PictureLeft, PictureTop, PictureRight - PictureLeft);
            TrackInfo = new RacingQuickRaceTrackInfo();
            PlayerRaceRecords = new RaceRecords();
            ChoiceRandom = new Random();
            FocusedFieldIndex = 0;
            RandomizeStepsLeft = 0;
            RandomizeTimeLeft = 0f;
            IsRaceOpen = false;

            AddField(Fields.League, "League", 143.6f, 0.22083f, 0.34349f, 0.65391f, 0.27917f);
            AddField(Fields.Event, "Event", 151.6f, 0.2875f, 0.34974f, 0.66016f, 0.34583f);
            AddField(Fields.Location, "Location", 159.6f, 0.35695f, 0.35599f, 0.66641f, 0.41528f);
            AddField(Fields.Course, "Course", 167.6f, 0.42778f, 0.36224f, 0.67266f, 0.48611f);
            AddField(Fields.Condition, "Condition", 175.6f, 0.49444f, 0.36849f, 0.67891f, 0.55278f);
        }

        /// <summary>
        /// A field's label, its left in pixels and its top in shares of the screen as the scene places it, and its box beside it from the box's
        /// left, right and bottom in shares of the screen, its top the label's.
        /// </summary>
        private void AddField(Fields Field, string Label, float LabelLeft, float Top, float BoxLeft, float BoxRight, float BoxBottom)
        {
            ListField.Add(Field);
            ListLabel.Add(Label);
            ListLabelPosition.Add(new Vector2(LabelLeft, Top * 720f));
            ListChoiceBox.Add(new RacingMenuChoiceBox(BoxLeft * 1280f, Top * 720f, BoxRight * 1280f, BoxBottom * 720f));
        }

        public override void Load()
        {
            Frame = new RacingMenuFrame(Art);
            Catalog = new RacingQuickRaceCatalog(Content);

            List<RacingMenuButtonHint> ListButtonHint = new List<RacingMenuButtonHint>();
            ListButtonHint.Add(new RacingMenuButtonHint(RacingMenuButtonHint.ButtonYCoordinates, "Randomize"));
            ListButtonHint.Add(new RacingMenuButtonHint(RacingMenuButtonHint.ButtonACoordinates, "Continue"));
            ListButtonHint.Add(new RacingMenuButtonHint(RacingMenuButtonHint.ButtonBCoordinates, "Back"));
            ButtonBar = new RacingMenuButtonBar(ListButtonHint);

            foreach (RacingQuickRaceEvent QuickRaceEvent in Catalog.ListEvent)
            {
                if (PlayerSetup == PlayerSetups.SinglePlayer || QuickRaceEvent.RaceMode != RacingMap.RaceModes.TimeAttack)
                {
                    ListEvent.Add(QuickRaceEvent);
                }
            }

            List<string> ListLeagueName = new List<string>();
            int LeagueIndex = 0;
            for (int L = 0; L < Catalog.ListLeague.Count; ++L)
            {
                ListLeagueName.Add(Catalog.ListLeague[L].Name);
                if (Catalog.ListLeague[L].Difficulty == Settings.Difficulty)
                {
                    LeagueIndex = L;
                }
            }

            List<string> ListEventName = new List<string>();
            int EventIndex = 0;
            for (int E = 0; E < ListEvent.Count; ++E)
            {
                ListEventName.Add(ListEvent[E].Name);
                if (ListEvent[E].RaceMode == Settings.RaceMode)
                {
                    EventIndex = E;
                }
            }

            List<string> ListLocationName = new List<string>();
            foreach (RacingQuickRaceLocation QuickRaceLocation in Catalog.ListLocation)
            {
                ListLocationName.Add(QuickRaceLocation.Name);
            }

            GetChoiceBox(Fields.League).SetValues(ListLeagueName, LeagueIndex);
            GetChoiceBox(Fields.Event).SetValues(ListEventName, EventIndex);
            GetChoiceBox(Fields.Location).SetValues(ListLocationName, Settings.LocationIndex);
            ShowLocation();
            StoreChoices();

            Activate();
        }

        public override void Unload()
        {
            TrackDisplay.ReleasePicture();
        }

        private RacingMenuChoiceBox GetChoiceBox(Fields Field)
        {
            return ListChoiceBox[ListField.IndexOf(Field)];
        }

        private RacingQuickRaceLocation GetSelectedLocation()
        {
            return Catalog.ListLocation[GetChoiceBox(Fields.Location).SelectedIndex];
        }

        private string GetSelectedMapPath()
        {
            return GetSelectedLocation().GetMapPath(GetChoiceBox(Fields.Course).SelectedIndex, GetChoiceBox(Fields.Condition).SelectedIndex);
        }

        /// <summary>
        /// Gives the course and condition boxes the location's values, keeping their places as far as the location has them, as the original
        /// gives them the location's providers and sets back the places it remembers.
        /// </summary>
        private void ShowLocation()
        {
            RacingQuickRaceLocation SelectedLocation = GetSelectedLocation();
            GetChoiceBox(Fields.Course).SetValues(SelectedLocation.ListCourseName, Settings.CourseIndex);
            GetChoiceBox(Fields.Condition).SetValues(SelectedLocation.ListConditionName, Settings.ConditionIndex);
            ShowTrack();
        }

        private void ShowTrack()
        {
            TrackDisplay.ShowTrack(GraphicsDevice, GetSelectedMapPath());
            TrackFadeIn.Restart();
        }

        /// <summary>
        /// Keeps the boxes' choices in the settings and shows the player's records for them.
        /// </summary>
        private void StoreChoices()
        {
            Settings.Difficulty = Catalog.ListLeague[GetChoiceBox(Fields.League).SelectedIndex].Difficulty;
            Settings.RaceMode = ListEvent[GetChoiceBox(Fields.Event).SelectedIndex].RaceMode;
            Settings.LocationIndex = GetChoiceBox(Fields.Location).SelectedIndex;
            Settings.CourseIndex = GetChoiceBox(Fields.Course).SelectedIndex;
            Settings.ConditionIndex = GetChoiceBox(Fields.Condition).SelectedIndex;
            ShownRecord = PlayerRaceRecords.GetRaceRecord(GetSelectedMapPath(), Settings.RaceMode);
        }

        /// <summary>
        /// Fades the scene in again and reads the player's records, as the scene becomes active when it opens and when the race above it closes.
        /// </summary>
        private void Activate()
        {
            SceneFadeIn.Restart();
            PictureFadeIn.Restart();
            TrackFadeIn.Restart();
            PlayerRaceRecords.LoadRecords();
            ShownRecord = PlayerRaceRecords.GetRaceRecord(GetSelectedMapPath(), Settings.RaceMode);
        }

        public override void Update(GameTime gameTime)
        {
            if (IsRaceOpen)
            {
                IsRaceOpen = false;
                Activate();
            }

            float DeltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;
            Frame.Update(gameTime);
            SceneFadeIn.Update(DeltaTime);
            PictureFadeIn.Update(DeltaTime);
            TrackFadeIn.Update(DeltaTime);
            Sounds.Update(DeltaTime);
            UpdateRandomize(DeltaTime);

            UpdateFocus();
            UpdateFocusedChoice();

            if (InputHelper.InputConfirmPressed())
            {
                InputHelper.ResetState();
                Sounds.PlaySceneOpened();
                OpenRace();
            }
            else if (InputHelper.InputCommand1Pressed())
            {
                RandomizeStepsLeft = RandomizeStepCount;
                RandomizeTimeLeft = 0f;
            }
            else if (InputHelper.InputCancelPressed())
            {
                Sounds.PlaySceneClosed();
                RemoveScreen(this);
            }
        }

        private void UpdateFocus()
        {
            int Direction = 0;
            if (InputHelper.InputUpPressed())
            {
                Direction = -1;
            }
            else if (InputHelper.InputDownPressed())
            {
                Direction = 1;
            }

            if (Direction == 0)
            {
                return;
            }

            FocusedFieldIndex = (FocusedFieldIndex + Direction + ListField.Count) % ListField.Count;
            Sounds.PlayListMove(Direction);
            PictureFadeIn.Restart();
        }

        private void UpdateFocusedChoice()
        {
            int Direction = ListChoiceBox[FocusedFieldIndex].UpdateSelection();
            if (Direction == 0)
            {
                return;
            }

            Sounds.PlayListMove(Direction);
            ShowChangedChoice(ListField[FocusedFieldIndex]);
            StoreChoices();
        }

        /// <summary>
        /// Shows what follows from a box's new value: the event's or location's picture fading in again, the location's courses and conditions,
        /// and the course's track.
        /// </summary>
        private void ShowChangedChoice(Fields ChangedField)
        {
            switch (ChangedField)
            {
                case Fields.Event:
                    PictureFadeIn.Restart();
                    break;

                case Fields.Location:
                    PictureFadeIn.Restart();
                    ShowLocation();
                    break;

                case Fields.Course:
                    ShowTrack();
                    break;

                case Fields.Condition:
                    PictureFadeIn.Restart();
                    ShowTrack();
                    break;
            }
        }

        /// <summary>
        /// Each step chooses the event, the location, the course and the condition at random, as the original's Randomize loop.
        /// </summary>
        private void UpdateRandomize(float DeltaTime)
        {
            if (RandomizeStepsLeft == 0)
            {
                return;
            }

            RandomizeTimeLeft -= DeltaTime;
            if (RandomizeTimeLeft > 0f)
            {
                return;
            }

            --RandomizeStepsLeft;
            RandomizeTimeLeft = RandomizeDelay;

            GetChoiceBox(Fields.Event).SelectValue(ChoiceRandom.Next(ListEvent.Count));
            GetChoiceBox(Fields.Location).SelectValue(ChoiceRandom.Next(Catalog.ListLocation.Count));
            RacingQuickRaceLocation SelectedLocation = GetSelectedLocation();
            Settings.CourseIndex = ChoiceRandom.Next(SelectedLocation.ListCourseName.Count);
            Settings.ConditionIndex = ChoiceRandom.Next(SelectedLocation.ListCondition.Count);
            ShowLocation();
            PictureFadeIn.Restart();
            StoreChoices();
        }

        private void OpenRace()
        {
            string MapPath = GetSelectedMapPath();
            switch (PlayerSetup)
            {
                case PlayerSetups.SinglePlayer:
                    PushScreen(new RacingShipSelectScreen(Sounds, Art, MapPath, Settings.Difficulty, Settings.RaceMode));
                    break;

                case PlayerSetups.NoPlayer:
                    PushScreen(new RacingLoadingScreen(new RacingMap(MapPath, new List<RaceLocalPlayer>(), Settings.Difficulty, Settings.RaceMode, Sounds, Art)));
                    break;

                case PlayerSetups.SplitScreen:
                    PushScreen(new RacingShipSelectScreen(Sounds, Art, MapPath, Settings.Difficulty, Settings.RaceMode, SecondPlayerPadIndex));
                    break;
            }

            IsRaceOpen = true;
        }

        public override void Draw(CustomSpriteBatch g)
        {
            g.End();
            Frame.Draw(g);
            float Opacity = SceneFadeIn.GetOpacity();
            Fields FocusedField = ListField[FocusedFieldIndex];

            Art.UseText(RacingMenuTextMaterial.Plain);
            Rectangle HeadingRegion = RacingMenuFrame.HeadingRegion;
            float HeadingHeight = HeadingTextScale * RaceHudLayout.GetCellHeight(Art.TitleFont);
            RaceHudLayout.DrawTopLeftText(g, Art.TitleFont, "QUICK RACE", new Vector2(HeadingRegion.Left, HeadingRegion.Top), HeadingHeight, Color.White * Opacity);

            if (FocusedField == Fields.Course)
            {
                TrackDisplay.Draw(g, Art, Opacity * TrackFadeIn.GetOpacity());
            }

            TrackInfo.Draw(g, Art, ShownRecord, Opacity);

            for (int F = 0; F < ListField.Count; ++F)
            {
                ListChoiceBox[F].Draw(g, Art, F == FocusedFieldIndex, Opacity);
            }

            float LabelHeight = LabelTextScale * RaceHudLayout.GetCellHeight(Art.RegularFont);
            for (int L = 0; L < ListLabel.Count; ++L)
            {
                RacingMenuTextMaterial LabelMaterial = RacingMenuTextMaterial.Plain;
                if (L == FocusedFieldIndex)
                {
                    LabelMaterial = RacingMenuTextMaterial.GlowPurple;
                }

                Art.UseText(LabelMaterial);
                RaceHudLayout.DrawTopLeftText(g, Art.RegularFont, ListLabel[L], ListLabelPosition[L], LabelHeight, Color.White * Opacity);
            }

            DrawPictures(g, FocusedField);
            ButtonBar.Draw(g, Art, 1f);

            g.End();
            g.Begin(SpriteSortMode.Deferred, null);
        }

        /// <summary>
        /// The event_img, map_img and Difficulty images, as the focused box shows them.
        /// </summary>
        private void DrawPictures(CustomSpriteBatch g, Fields FocusedField)
        {
            if (FocusedField == Fields.Course)
            {
                return;
            }

            float PictureOpacity = PictureFadeIn.GetOpacity();
            Texture2D sprPicture = ListEvent[GetChoiceBox(Fields.Event).SelectedIndex].sprPicture;
            if (FocusedField == Fields.Location || FocusedField == Fields.Condition)
            {
                sprPicture = GetSelectedLocation().ListConditionPicture[GetChoiceBox(Fields.Condition).SelectedIndex];
            }

            Art.UsePictureBox();
            RacingMenuArt.DrawFaces(g, sprPicture, new Rectangle(0, 0, sprPicture.Width, sprPicture.Height), PictureLeft, PictureTop, PictureRight, PictureBottom, 0f, PictureOpacity);

            Texture2D sprBadge = Catalog.ListLeague[GetChoiceBox(Fields.League).SelectedIndex].sprBadge;
            Art.UsePicture();
            RacingMenuArt.DrawFaces(g, sprBadge, new Rectangle(0, 0, sprBadge.Width, sprBadge.Height), BadgeLeft, BadgeTop, BadgeRight, BadgeBottom, 0f, PictureOpacity);
        }
    }
}
