using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The pause menu's pop-up that forfeits the race, the original's Forfeit scene. Yes closes the pause menu and the player's ship explodes,
    /// out of the race for good.
    /// No closes the pop-up and the pause menu comes back.
    /// </summary>
    public sealed class RacingForfeitPopupScreen : GameScreen
    {
        private readonly RacingMap PausedRace;
        private readonly RacingPauseScreen PauseScreen;
        private readonly RaceSounds Sounds;
        private readonly RacingMenuArt Art;
        private RacingConfirmPopup Popup;

        public RacingForfeitPopupScreen(RacingMap PausedRace, RacingPauseScreen PauseScreen, RaceSounds Sounds, RacingMenuArt Art)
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
            RacingMenuCurve BandHeightCurve = new RacingMenuCurve().AddUserKey(0f, 0f, 1.0111f).AddKey(0.35f, 0.2347f);
            Popup = new RacingConfirmPopup(Art, Sounds, "FORFEIT?", "", 0.5056f, BandHeightCurve, 0.34015f, 0.47007f, 0.5317f, 0f);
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
                PauseScreen.ResumeRace();
                PausedRace.ForfeitPlayerRace();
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
