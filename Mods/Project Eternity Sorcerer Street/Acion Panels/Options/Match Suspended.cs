using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// Saves the match, then leaves it once the player has read the notice.
    /// </summary>
    public class ActionPanelMatchSuspended : ActionPanelSorcererStreet
    {
        public ActionPanelMatchSuspended(SorcererStreetMap Map)
            : base("Match Suspended", Map, false)
        {
        }

        public override void OnSelect()
        {
            Map.SaveTemporaryMap();
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (ActiveInputManager.InputConfirmPressed())
            {
                SorcererStreetAudio.PlayMenuConfirm(Map);
                Map.LeaveMatch();
            }
        }

        protected override void OnCancelPanel()
        {
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelMatchSuspended(Map);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            MenuHelper.DrawMenuNotice(g, Map.fntMenuText, "Match saved. Resume it from the lobby.", MenuHelper.ButtonHints.Confirm, "Leave");
        }
    }
}
