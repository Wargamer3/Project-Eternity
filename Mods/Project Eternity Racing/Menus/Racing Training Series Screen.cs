using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A training series' menu, the original's 01_Flight_Training_Select to 03_Event_Training_Select: the series' title, Play All, then its
    /// events, each shown with its picture in Trainingpic. Confirm starts the training the entry chooses with the tutorial's loading screen;
    /// the series' menu shows again after it. Cancel goes back to the training menu.
    /// </summary>
    public sealed class RacingTrainingSeriesScreen : GameScreen
    {
        private const int PlayAllIndex = 0;

        private readonly RacingMenuSounds Sounds;

        private readonly RacingMenuArt Art;
        private readonly RacingTrainingCatalog Catalog;
        private readonly RacingTrainingSeries Series;
        private RacingMenuScene Scene;
        private bool IsTrainingOpen;

        public RacingTrainingSeriesScreen(RacingMenuSounds Sounds, RacingMenuArt Art, RacingTrainingCatalog Catalog, RacingTrainingSeries Series)
            : base()
        {
            RequireDrawFocus = true;
            RequireFocus = true;
            this.Sounds = Sounds;
            this.Art = Art;
            this.Catalog = Catalog;
            this.Series = Series;
            IsTrainingOpen = false;
        }

        public override void Load()
        {

            List<RacingMenuEntry> ListEntry = new List<RacingMenuEntry>();
            ListEntry.Add(new RacingMenuEntry(Series.PlayAllLabel, true, Content.Load<Texture2D>(RacingMenuArt.MenuFolder + Series.PlayAllPicturePath)));
            for (int E = 0; E < Series.ListEvent.Count; ++E)
            {
                ListEntry.Add(new RacingMenuEntry(Series.ListEventLabel[E], true, Content.Load<Texture2D>(RacingMenuArt.MenuFolder + Series.ListEventPicturePath[E])));
            }

            List<RacingMenuButtonHint> ListButtonHint = new List<RacingMenuButtonHint>();
            ListButtonHint.Add(new RacingMenuButtonHint(RacingMenuButtonHint.ButtonACoordinates, "Select"));
            ListButtonHint.Add(new RacingMenuButtonHint(RacingMenuButtonHint.ButtonBCoordinates, "Back"));

            RacingMenuPicture Picture = new RacingMenuPicture(RacingTrainingSelectScreen.PictureLeft, RacingTrainingSelectScreen.PictureTop, RacingTrainingSelectScreen.PictureRight,
                RacingTrainingSelectScreen.PictureBottom, true);
            Scene = new RacingMenuScene(Art, Sounds, Series.Title, ListEntry, ListButtonHint, Picture);
            Scene.Activate();
        }

        public override void Update(GameTime gameTime)
        {
            if (IsTrainingOpen)
            {
                IsTrainingOpen = false;
                Scene.Activate();
            }

            Scene.Update(gameTime);
            if (InputHelper.InputConfirmPressed())
            {
                InputHelper.ResetState();
                Sounds.PlaySceneOpened();
                StartTraining(Scene.MenuList.SelectedIndex);
                IsTrainingOpen = true;
            }
            else if (InputHelper.InputCancelPressed())
            {
                Sounds.PlaySceneClosed();
                RemoveScreen(this);
            }
        }

        /// <summary>
        /// Play All starts from the series' first event; an event's entry comes after Play All's.
        /// </summary>
        private void StartTraining(int EntryIndex)
        {
            bool IsPlayingAll = EntryIndex == PlayAllIndex;
            int EventIndex = 0;
            if (!IsPlayingAll)
            {
                EventIndex = EntryIndex - 1;
            }

            RacingTrainingRun TrainingRun = new RacingTrainingRun(Catalog, Series, EventIndex, IsPlayingAll);

            PushScreen(new RacingTrainingLoadingScreen(new RacingMap(TrainingRun, Sounds, Art), TrainingRun.GetCurrentLoadingScene()));
        }

        public override void Draw(CustomSpriteBatch g)
        {
            g.End();
            Scene.Draw(g);
            g.End();
            g.Begin(SpriteSortMode.Deferred, null);
        }
    }
}
