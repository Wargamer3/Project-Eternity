using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The garage's Popup_MaxShips, SHIP LIMIT REACHED, when the player asks for a new craft with as many crafts as the garage holds.
    /// Continue goes back to the garage.
    /// </summary>
    public sealed class RacingMaxShipsPopupScreen : GameScreen
    {
        private const string TitleText = "SHIP LIMIT REACHED";
        private const string BlurbText = "You have the maximum number of ships. Delete one of your others to make room.";

        private readonly RacingCraftShowroom Showroom;
        private RacingGarageNoticePopup Popup;

        public RacingMaxShipsPopupScreen(RacingCraftShowroom Showroom)
            : base()
        {
            RequireDrawFocus = false;
            RequireFocus = true;
            this.Showroom = Showroom;
        }

        public override void Load()
        {
            Popup = new RacingGarageNoticePopup(Showroom.Art, Showroom.Sounds, TitleText, BlurbText);
            Popup.Open();
        }

        public override void Update(GameTime gameTime)
        {
            Popup.Update((float)gameTime.ElapsedGameTime.TotalSeconds);
            if (Popup.IsClosed())
            {
                RemoveScreen(this);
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
