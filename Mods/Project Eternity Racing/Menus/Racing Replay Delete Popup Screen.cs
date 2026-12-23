using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// DELETE REPLAY?, in the garage's pop-up, over the replays. Yes deletes the chosen replay's file, which the replays no longer list as they come
    /// back; No keeps it.
    /// </summary>
    public sealed class RacingReplayDeletePopupScreen : GameScreen
    {
        private const string TitleText = "DELETE REPLAY?";

        private readonly RacingMenuArt Art;
        private readonly RacingMenuSounds Sounds;
        private readonly string ReplayFilePath;
        private RacingMenuConfirmPopup Popup;

        public RacingReplayDeletePopupScreen(RacingMenuArt Art, RacingMenuSounds Sounds, string ReplayFilePath)
            : base()
        {
            RequireDrawFocus = false;
            RequireFocus = true;
            this.Art = Art;
            this.Sounds = Sounds;
            this.ReplayFilePath = ReplayFilePath;
        }

        public override void Load()
        {
            Popup = RacingMenuConfirmPopup.CreateGaragePopup(Art, Sounds, TitleText);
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
                RaceReplayRecording.DeleteFile(ReplayFilePath);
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
