using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The pause menu's pop-up that quits the race, the original's QuitMenu scene, with its warning. Yes leaves the race and the pause menu
    /// for the menu the race was started from.
    /// No closes the pop-up and the pause menu comes back.
    /// </summary>
    public sealed class RacingQuitPopupScreen : GameScreen
    {
        private readonly RacingMap PausedRace;
        private readonly RacingPauseScreen PauseScreen;
        private readonly RaceSounds Sounds;
        private readonly RacingMenuArt Art;
        private RacingConfirmPopup Popup;

        public RacingQuitPopupScreen(RacingMap PausedRace, RacingPauseScreen PauseScreen, RaceSounds Sounds, RacingMenuArt Art)
            : base()
        {
            RequireDrawFocus = false;
            RequireFocus = true;
            this.PausedRace = PausedRace;
            this.PauseScreen = PauseScreen;
            this.Sounds = Sounds;
            this.Art = Art;
        }

        public override void Load()
        {
            RacingMenuCurve BandHeightCurve = new RacingMenuCurve().AddUserKey(-0.0016f, 0f, 1.0111f).AddKey(0.34839f, 0.3102f);
            Popup = new RacingConfirmPopup(Art, Sounds, "QUIT TO MENU", "Are you sure?", 0.5387f, BandHeightCurve, 0.32153f, 0.55411f, 0.61573f, 0.47014f);
            Popup.Open();
        }

        public override void Update(GameTime gameTime)
        {
            Popup.Update((float)gameTime.ElapsedGameTime.TotalSeconds);
            if (!Popup.IsClosed())
            {
                return;
            }

            RemoveScreen(this);
            if (Popup.IsYesChosen)
            {
                RemoveScreen(PausedRace);
                RemoveScreen(PauseScreen);
                PausedRace.MenuSounds.StartMenuMusic();
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
            g.End();
            Popup.Draw(g);
            g.Begin(SpriteSortMode.Deferred, null);
        }
    }
}
