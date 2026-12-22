using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ActionPanelSystemMessage : ActionPanelSorcererStreet
    {
        private const string PanelName = "SystemMessage";
        private const double AIMessageSeconds = 50d / 60;

        private int ActivePlayerIndex;
        private Player ActivePlayer;
        private string Text;
        private SystemMessage Message;
        private readonly ActionPanelSorcererStreet NextPanel;
        private double AITimer;

        public ActionPanelSystemMessage(SorcererStreetMap Map)
            : base(PanelName, Map, false)
        {
        }

        public ActionPanelSystemMessage(SorcererStreetMap Map, int ActivePlayerIndex, string Text, ActionPanelSorcererStreet NextPanel)
            : base(PanelName, Map, false)
        {
            this.ActivePlayerIndex = ActivePlayerIndex;
            this.Text = Text;
            this.NextPanel = NextPanel;
            ActivePlayer = Map.ListPlayer[ActivePlayerIndex];
            _ActiveInputManager = ActivePlayer.InputManager;
            Message = new SystemMessage(Text, Map.Symbols);
        }

        public override void OnSelect()
        {
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (!ActivePlayer.IsPlayerControlled)
            {
                AITimer += gameTime.ElapsedGameTime.TotalSeconds;
                if (AITimer >= AIMessageSeconds)
                {
                    CloseMessage();
                }

                return;
            }

            if (ActiveInputManager.InputConfirmPressed())
            {
                SorcererStreetAudio.PlayMenuConfirm(Map);
                CloseMessage();
            }
        }

        private void CloseMessage()
        {
            RemoveFromPanelList(this);
            if (NextPanel != null)
            {
                AddToPanelListAndSelect(NextPanel);
            }
        }

        protected override void OnCancelPanel()
        {
        }

        public override void DoRead(ByteReader BR)
        {
            ActivePlayerIndex = BR.ReadInt32();
            ActivePlayer = Map.ListPlayer[ActivePlayerIndex];
            Text = BR.ReadString();
            Message = new SystemMessage(Text, Map.Symbols);
        }

        public override void DoWrite(ByteWriter BW)
        {
            BW.AppendInt32(ActivePlayerIndex);
            BW.AppendString(Text);
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelSystemMessage(Map);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            Message.Draw(g, Map.fntMenuText);
        }
    }
}
