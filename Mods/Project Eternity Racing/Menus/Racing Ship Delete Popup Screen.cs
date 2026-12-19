using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The garage's 11_ShipDelete, DELETE CRAFT?, over the garage. Yes deletes the chosen craft's file, which the garage no longer lists as it
    /// comes back; No keeps it.
    /// </summary>
    public sealed class RacingShipDeletePopupScreen : GameScreen
    {
        private const string TitleText = "DELETE CRAFT?";

        private readonly RacingCraftShowroom Showroom;
        private readonly string CraftFilePath;
        private RacingMenuConfirmPopup Popup;

        public RacingShipDeletePopupScreen(RacingCraftShowroom Showroom, string CraftFilePath)
            : base()
        {
            RequireDrawFocus = false;
            RequireFocus = true;
            this.Showroom = Showroom;
            this.CraftFilePath = CraftFilePath;
        }

        public override void Load()
        {
            Popup = RacingMenuConfirmPopup.CreateGaragePopup(Showroom.Art, Showroom.Sounds, TitleText);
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
                File.Delete(CraftFilePath);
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
