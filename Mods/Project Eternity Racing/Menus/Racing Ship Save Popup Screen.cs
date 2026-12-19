using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The customization's 11_ShipSave, SAVE CHANGES?, as the player leaves a craft whose accepted changes are not saved. Yes writes the craft
    /// to its file, as the original's SaveVehicle; No goes back to the craft as its file keeps it, as RevertAllVehicleChanges. Either answer
    /// closes the customization.
    /// </summary>
    public sealed class RacingShipSavePopupScreen : GameScreen
    {
        private const string TitleText = "SAVE CHANGES?";

        private readonly RacingCraftShowroom Showroom;
        private readonly RacingCraftEdit Edit;
        private readonly GameScreen CustomizeScreen;
        private RacingMenuConfirmPopup Popup;

        public RacingShipSavePopupScreen(RacingCraftShowroom Showroom, RacingCraftEdit Edit, GameScreen CustomizeScreen)
            : base()
        {
            RequireDrawFocus = false;
            RequireFocus = true;
            this.Showroom = Showroom;
            this.Edit = Edit;
            this.CustomizeScreen = CustomizeScreen;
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

            if (Popup.IsYesChosen)
            {
                Edit.SaveChanges();
            }
            else
            {
                Edit.RevertAllChanges();
            }

            RemoveScreen(this);
            RemoveScreen(CustomizeScreen);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            g.End();
            Popup.Draw(g);
            g.Begin(SpriteSortMode.Deferred, null);
        }
    }
}
