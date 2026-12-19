using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The training menu, the original's 00_Training_Select: its title and its series, each shown with its picture in Trainingpic, the square
    /// picture right of the list in the rounded box of Box_Mat. Confirm opens the series' menu on top and cancel goes back to the single
    /// player menu.
    /// </summary>
    public sealed class RacingTrainingSelectScreen : GameScreen
    {
        public const float PictureLeft = 0.71562f * RacingMenuArt.ReferenceWidth;
        public const float PictureTop = 0.16545f * RacingMenuArt.ReferenceHeight;
        public const float PictureRight = 0.93437f * RacingMenuArt.ReferenceWidth;
        /// <summary>
        /// Trainingpic adjusts its height to its picture's shape, square for every training picture.
        /// </summary>
        public const float PictureBottom = PictureTop + PictureRight - PictureLeft;

        private readonly RacingMenuSounds Sounds;

        private readonly RacingMenuArt Art;
        private readonly RacingTrainingCatalog Catalog;
        private RacingMenuScene Scene;
        private bool IsSeriesOpen;

        public RacingTrainingSelectScreen(RacingMenuSounds Sounds, RacingMenuArt Art)
            : base()
        {
            RequireDrawFocus = true;
            RequireFocus = true;
            this.Sounds = Sounds;
            this.Art = Art;
            Catalog = new RacingTrainingCatalog();
            IsSeriesOpen = false;
        }

        public override void Load()
        {

            List<RacingMenuEntry> ListEntry = new List<RacingMenuEntry>();
            foreach (RacingTrainingSeries TrainingSeries in Catalog.ListSeries)
            {
                ListEntry.Add(new RacingMenuEntry(TrainingSeries.Label, true, Content.Load<Texture2D>(RacingMenuArt.MenuFolder + TrainingSeries.PicturePath)));
            }

            List<RacingMenuButtonHint> ListButtonHint = new List<RacingMenuButtonHint>();
            ListButtonHint.Add(new RacingMenuButtonHint(RacingMenuButtonHint.ButtonACoordinates, "Select"));
            ListButtonHint.Add(new RacingMenuButtonHint(RacingMenuButtonHint.ButtonBCoordinates, "Back"));

            RacingMenuPicture Picture = new RacingMenuPicture(PictureLeft, PictureTop, PictureRight, PictureBottom, true);
            Scene = new RacingMenuScene(Art, Sounds, Catalog.Title, ListEntry, ListButtonHint, Picture);
            Scene.Activate();
        }

        public override void Update(GameTime gameTime)
        {
            if (IsSeriesOpen)
            {
                IsSeriesOpen = false;
                Scene.Activate();
            }

            Scene.Update(gameTime);
            if (InputHelper.InputConfirmPressed())
            {
                InputHelper.ResetState();
                Sounds.PlaySceneOpened();
                PushScreen(new RacingTrainingSeriesScreen(Sounds, Art, Catalog, Catalog.ListSeries[Scene.MenuList.SelectedIndex]));
                IsSeriesOpen = true;
            }
            else if (InputHelper.InputCancelPressed())
            {
                Sounds.PlaySceneClosed();
                RemoveScreen(this);
            }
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
