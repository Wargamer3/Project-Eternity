using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class ActionPanelViewCharacterBiography : ActionPanelLifeSimPlayer
    {
        private const string PanelName = "ViewCharacterBiography";
        private const int MenuWidth = 600;
        private const int TextMargin = 10;

        private readonly PlayerCharacter ActiveCharacter;
        private readonly List<string> ListBackstoryLine;

        public ActionPanelViewCharacterBiography(PlayerOverseer Owner, PlayerCharacter ActiveCharacter, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice)
            : base(PanelName, Owner, MapManager, ListActionMenuChoice, true)
        {
            this.ActiveCharacter = ActiveCharacter;
            ListBackstoryLine = new List<string>();
        }

        public override void OnSelect()
        {
            ListBackstoryLine.Clear();
            ListBackstoryLine.AddRange(TextHelper.FitToWidth(TextHelper.fntShadowFont, GetBackstory(), MenuWidth - TextMargin * 2));
        }

        private string GetBackstory()
        {
            if (!string.IsNullOrEmpty(ActiveCharacter.Description))
            {
                return ActiveCharacter.Description;
            }

            if (ActiveCharacter.Background != null && !string.IsNullOrEmpty(ActiveCharacter.Background.Description))
            {
                return ActiveCharacter.Background.Description;
            }

            return "-";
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

            int MenuX = 200;
            int MenuY = 30;
            List<string> ListAppearance = new List<string>();
            if (ActiveCharacter.Ancestry != null)
            {
                ListAppearance.Add(ActiveCharacter.CreatureSize.GetSize().ToString());
            }

            MenuY = ActionPanelViewCharacter.DrawLines(g, MenuX, MenuY, MenuWidth, "Appearance", ListAppearance);
            DrawBackstory(g, MenuX, MenuY);
        }

        private void DrawBackstory(CustomSpriteBatch g, int MenuX, int MenuY)
        {
            int LineHeight = TextHelper.fntShadowFont.LineSpacing;
            int TextX = MenuX + TextMargin;
            int TextY = MenuY + TextMargin;

            GameScreen.DrawBox(g, new Vector2(MenuX, MenuY), MenuWidth, 50 + ListBackstoryLine.Count * LineHeight, Color.White);
            TextHelper.DrawText(g, "Backstory", new Vector2(TextX, TextY), Color.White);
            TextY += 30;

            foreach (string BackstoryLine in ListBackstoryLine)
            {
                TextHelper.DrawText(g, BackstoryLine, new Vector2(TextX, TextY), Color.White);
                TextY += LineHeight;
            }
        }
    }
}
