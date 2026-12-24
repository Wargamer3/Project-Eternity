using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// Leaves a match that can't be suspended. It ends without a winner.
    /// </summary>
    public class ActionPanelGiveUpMatch : ActionPanelSorcererStreet
    {
        private int CursorIndex;

        public ActionPanelGiveUpMatch(SorcererStreetMap Map)
            : base("Give Up Match", Map, true)
        {
        }

        public override void OnSelect()
        {
            CursorIndex = 0;
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (ActiveInputManager.InputUpPressed() || ActiveInputManager.InputDownPressed())
            {
                SorcererStreetAudio.PlayMenuCursor(Map);
                CursorIndex = 1 - CursorIndex;
            }
            else if (ActiveInputManager.InputConfirmPressed())
            {
                if (CursorIndex == 0)
                {
                    SorcererStreetAudio.PlayMenuConfirm(Map);
                    Map.LeaveMatch();
                }
                else
                {
                    SorcererStreetAudio.PlayMenuCancel(Map);
                    RemoveFromPanelList(this);
                }
            }
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelGiveUpMatch(Map);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            MenuHelper.DrawConfirmationWindow(g, Map.fntMenuText, "Give up the match?", CursorIndex);
        }

        public override string ToString()
        {
            return "Leave the match now. It can't be continued later.";
        }
    }
}
