using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The customization's 11_KeepChanges and 11_KeepDecal, SAVE CHANGES?, as the player backs out of an upgrade, paint or emblem list after
    /// trying another one. Yes keeps the tried craft, as the original's AcceptVehicleChanges; No goes back to the craft as last accepted, as
    /// RevertVehicleChanges. Either answer closes the list.
    /// </summary>
    public sealed class RacingKeepChangesPopupScreen : GameScreen
    {
        private const string TitleText = "SAVE CHANGES?";

        private readonly RacingCraftShowroom Showroom;
        private readonly RacingCraftEdit Edit;
        private readonly GameScreen ClosedScreen;
        private RacingMenuConfirmPopup Popup;

        public RacingKeepChangesPopupScreen(RacingCraftShowroom Showroom, RacingCraftEdit Edit, GameScreen ClosedScreen)
            : base()
        {
            RequireDrawFocus = false;
            RequireFocus = true;
            this.Showroom = Showroom;
            this.Edit = Edit;
            this.ClosedScreen = ClosedScreen;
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
                Edit.AcceptChanges();
            }
            else
            {
                Edit.RevertChanges();
                Showroom.ShowEditedCraft(Edit);
            }

            RemoveScreen(this);
            RemoveScreen(ClosedScreen);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            g.End();
            Popup.Draw(g);
            g.Begin(SpriteSortMode.Deferred, null);
        }
    }
}
