using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a choice the character makes again each day can be, as the feat of its flexibility. The character has the chosen one at once.
    public class ActionPanelDailyChoice : ActionPanelLifeSimPlayer
    {
        private const string PanelName = "DailyChoice";
        // The options shown at once around the cursor.
        private const int VisibleLineCount = 16;

        private readonly PlayerCharacter ActiveCharacter;
        private LevelUpChoice DailyChoice;
        private bool AreOptionsListed;

        public ActionPanelDailyChoice(PlayerOverseer Owner, PlayerCharacter ActiveCharacter, LevelUpChoice DailyChoice, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice)
            : base(PanelName, Owner, MapManager, ListActionMenuChoice, true)
        {
            this.ActiveCharacter = ActiveCharacter;
            this.DailyChoice = DailyChoice;
        }

        public override void OnSelect()
        {
            AreOptionsListed = false;
            LifeSimCharacterParams.PrepareChoices();
            ListOptions();
        }

        // The options are among every feat and spell, still being read right after the world opens.
        private void ListOptions()
        {
            if (!LifeSimCharacterParams.AreChoicesRead())
            {
                return;
            }

            AreOptionsListed = true;
            DailyChoice = ActiveCharacter.GetLevelUpChoice(DailyChoice.Name);
            string Selection = ActiveCharacter.GetLevelUpSelection(DailyChoice.Name);
            ActionMenuCursor = 0;
            for (int O = 0; O < DailyChoice.ListOption.Count; O++)
            {
                if (DailyChoice.ListOption[O].Value == Selection)
                {
                    ActionMenuCursor = O;
                }
            }
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (!AreOptionsListed)
            {
                ListOptions();
            }
            else if (Owner.KeyPressed(Keys.Enter) || ActiveInputManager.InputConfirmPressed())
            {
                if (ActionMenuCursor < DailyChoice.ListOption.Count)
                {
                    ActiveCharacter.DailyChoices.Change(DailyChoice, DailyChoice.ListOption[ActionMenuCursor].Value);
                    RemoveFromPanelList(this);
                }
            }
            else if (ActiveInputManager.InputUpPressed() && ActionMenuCursor > 0)
            {
                ActionMenuCursor--;
            }
            else if (ActiveInputManager.InputDownPressed() && ActionMenuCursor + 1 < DailyChoice.ListOption.Count)
            {
                ActionMenuCursor++;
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
            return new ActionPanelDailyChoice(Owner, ActiveCharacter, DailyChoice, MapManager, ListActionMenuChoice);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            ActionPanelViewCharacter.DrawHeader(g, ActiveCharacter);
            ActionPanelViewCharacter.DrawLeftPart(g, ActiveCharacter);

            if (!AreOptionsListed)
            {
                List<string> ListReadingLine = new List<string>();
                ListReadingLine.Add(LifeSimCharacterParams.FeatCatalog.GetReadingText());
                ListReadingLine.Add(LifeSimCharacterParams.SpellCatalog.GetReadingText());
                ActionPanelViewCharacter.DrawLines(g, 200, 30, 600, DailyChoice.Name, ListReadingLine);
                return;
            }

            int FirstLine = ActionMenuCursor - VisibleLineCount / 2;
            if (FirstLine + VisibleLineCount > DailyChoice.ListOption.Count)
            {
                FirstLine = DailyChoice.ListOption.Count - VisibleLineCount;
            }

            if (FirstLine < 0)
            {
                FirstLine = 0;
            }

            List<string> ListOptionLine = new List<string>();
            for (int O = FirstLine; O < DailyChoice.ListOption.Count && O < FirstLine + VisibleLineCount; O++)
            {
                string Line = DailyChoice.ListOption[O].Label;
                if (O == ActionMenuCursor)
                {
                    Line = "> " + Line;
                }

                ListOptionLine.Add(Line);
            }

            string Title = DailyChoice.Name + " (" + (ActionMenuCursor + 1) + "/" + DailyChoice.ListOption.Count + ")";
            ActionPanelViewCharacter.DrawLines(g, 200, 30, 600, Title, ListOptionLine);
        }
    }
}
