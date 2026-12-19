using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class ActionPanelViewCharacterBiography : ActionPanelLifeSimPlayer
    {
        private const string PanelName = "ViewCharacterBiography";

        private readonly PlayerCharacter ActiveCharacter;

        public ActionPanelViewCharacterBiography(PlayerOverseer Owner, PlayerCharacter ActiveCharacter, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice)
            : base(PanelName, Owner, MapManager, ListActionMenuChoice, true)
        {
            this.ActiveCharacter = ActiveCharacter;
        }

        public override void OnSelect()
        {
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (ActiveInputManager.InputLeftPressed())
            {
                RemoveFromPanelList(this);
                AddToPanelListAndSelect(new ActionPanelViewCharacterSpells(Owner, ActiveCharacter, MapManager, ListActionMenuChoice));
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
            return new ActionPanelViewCharacterBiography(Owner, ActiveCharacter, MapManager, ListActionMenuChoice);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            ActionPanelViewCharacter.DrawHeader(g, ActiveCharacter);
            ActionPanelViewCharacter.DrawLeftPart(g, ActiveCharacter);

            int MenuWidth = 600;
            int MenuX = 200;
            int MenuY = 30;
            List<string> ListAppearance = new List<string>();
            if (ActiveCharacter.Ancestry != null)
            {
                ListAppearance.Add(ActiveCharacter.CreatureSize.GetSize().ToString());
            }

            List<string> ListBackstory = new List<string>();
            if (ActiveCharacter.Description != null && ActiveCharacter.Description.Length > 0)
            {
                ListBackstory.Add(ActiveCharacter.Description);
            }
            else if (ActiveCharacter.Background != null && ActiveCharacter.Background.Description != null && ActiveCharacter.Background.Description.Length > 0)
            {
                ListBackstory.Add(ActiveCharacter.Background.Description);
            }

            MenuY = ActionPanelViewCharacter.DrawLines(g, MenuX, MenuY, MenuWidth, "Appearance", ListAppearance);
            ActionPanelViewCharacter.DrawLines(g, MenuX, MenuY, MenuWidth, "Backstory", ListBackstory);
        }
    }
}
