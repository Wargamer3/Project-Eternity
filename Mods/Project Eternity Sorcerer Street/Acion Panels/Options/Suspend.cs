using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ActionPanelSuspend : ActionPanelSorcererStreet
    {
        private int CursorIndex;

        public ActionPanelSuspend(SorcererStreetMap Map)
            : base("Suspend", Map, true)
        {
        }

        public override void OnSelect()
        {
            CursorIndex = 0;
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (Map.IsOnlineClient)
            {
                return;
            }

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
                    if (SuspendedMatch.Exists())
                    {
                        AddToPanelListAndSelect(new ActionPanelReplaceSuspendedMatch(Map));
                    }
                    else
                    {
                        AddToPanelListAndSelect(new ActionPanelMatchSuspended(Map));
                    }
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
            return new ActionPanelSuspend(Map);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            if (Map.IsOnlineClient)
            {
                MenuHelper.DrawMenuNotice(g, Map.fntMenuText, "An online match cannot be suspended.", MenuHelper.ButtonHints.Cancel, "Return");
                return;
            }

            MenuHelper.DrawConfirmationWindow(g, Map.fntMenuText, "Suspend the match?", CursorIndex);
        }

        public override string ToString()
        {
            return "Save the current state and end the game. You can continue the game from this point next time.";
        }
    }
}
