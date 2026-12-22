using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ActionPanelReplaceSuspendedMatch : ActionPanelSorcererStreet
    {
        private int CursorIndex;

        public ActionPanelReplaceSuspendedMatch(SorcererStreetMap Map)
            : base("Replace Suspended Match", Map, true)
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
                    AddToPanelListAndSelect(new ActionPanelMatchSuspended(Map));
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
            return new ActionPanelReplaceSuspendedMatch(Map);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            MenuHelper.DrawConfirmationWindow(g, Map.fntMenuText, "Replace the suspended match?", CursorIndex);
        }
    }
}
