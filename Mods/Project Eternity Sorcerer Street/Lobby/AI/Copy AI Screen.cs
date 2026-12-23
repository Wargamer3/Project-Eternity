using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class CopyAIScreen : GameScreen
    {
        private enum CopySteps { ChoosingDestination, Naming, ConfirmingOverwrite }

        private const int YesChoice = 0;
        private const int NoChoice = 1;

        #region Ressources

        private readonly CardSymbols Symbols;
        private readonly IconHolder Icons;

        private SpriteFont fntOxanimumBoldTitle;
        private SpriteFont fntOxanimumRegular;
        private SpriteFont fntMenuText;

        private Texture2D sprExtraFrame;
        private Texture2D sprFrameTop;

        #endregion

        private readonly Player ActivePlayer;
        private readonly Bot SourceBot;
        private readonly List<Bot> ListDestinationBot;

        private LobbyMenuList DestinationList;
        private LobbyQuestionBox QuestionBox;
        private LobbyNamePrompt NamePrompt;
        private CopySteps CopyStep;
        private bool ShowsProfile;

        public CopyAIScreen(CardSymbols Symbols, IconHolder Icons, Player ActivePlayer, Bot SourceBot)
        {
            RequireFocus = true;
            RequireDrawFocus = true;
            this.Symbols = Symbols;
            this.Icons = Icons;
            this.ActivePlayer = ActivePlayer;
            this.SourceBot = SourceBot;

            ListDestinationBot = new List<Bot>();
        }

        public override void Load()
        {
            fntMenuText = Content.Load<SpriteFont>("Fonts/Arial18");
            fntOxanimumRegular = Content.Load<SpriteFont>("Fonts/Oxanium Regular");
            fntOxanimumBoldTitle = GameScreen.ContentFallback.Load<SpriteFont>("Fonts/Oxanium Bold Title");

            sprExtraFrame = Content.Load<Texture2D>("Deathmatch/Lobby Menu/Extra Frame 2");
            sprFrameTop = Content.Load<Texture2D>("Deathmatch/Lobby Menu/Room/Frame Top");

            DestinationList = new LobbyMenuList(sprFrameTop, fntOxanimumRegular);
            QuestionBox = new LobbyQuestionBox(sprFrameTop, fntOxanimumRegular);
            FillDestinationRows();
        }

        private void FillDestinationRows()
        {
            ListDestinationBot.Clear();
            DestinationList.ListRow.Clear();
            foreach (Bot OwnedBot in ActivePlayer.Inventory.DicOwnedBot.Values)
            {
                if (OwnedBot != SourceBot)
                {
                    ListDestinationBot.Add(OwnedBot);
                    DestinationList.ListRow.Add(OwnedBot.Name);
                }
            }

            DestinationList.ListRow.Add("New");
            DestinationList.ListRow.Add("Return");
        }

        public override void Update(GameTime gameTime)
        {
            SorcererStreetInventoryScreen.CubeBackground.Update(gameTime);

            switch (CopyStep)
            {
                case CopySteps.ChoosingDestination:
                    UpdateDestinationChoice(gameTime);
                    break;

                case CopySteps.Naming:
                    UpdateCopyName();
                    break;

                case CopySteps.ConfirmingOverwrite:
                    UpdateOverwriteConfirmation();
                    break;
            }
        }

        private void UpdateDestinationChoice(GameTime gameTime)
        {
            DestinationList.Update(gameTime);

            if (InputHelper.InputConfirmPressed())
            {
                if (DestinationList.CursorIndex < ListDestinationBot.Count)
                {
                    Bot DestinationBot = ListDestinationBot[DestinationList.CursorIndex];
                    QuestionBox.Ask("Overwrite \"" + DestinationBot.Name + "\"\nwith a copy of \"" + SourceBot.Name + "\"?", NoChoice);
                    QuestionBox.ListChoice.Add("Yes");
                    QuestionBox.ListChoice.Add("No");
                    CopyStep = CopySteps.ConfirmingOverwrite;
                }
                else if (DestinationList.CursorIndex == ListDestinationBot.Count)
                {
                    string DefaultName = ActivePlayer.Inventory.GetUnusedBotName(SourceBot.Name, 2);
                    NamePrompt = new LobbyNamePrompt(CreateAIScreen.AINameKeyboardTitle, "Enter a name for this copied AI character.", CreateAIScreen.AINameConfirmationText, ActivePlayer.Inventory.GetUsedBotNames(null), DefaultName, QuestionBox);
                    CopyStep = CopySteps.Naming;
                }
                else
                {
                    RemoveScreen(this);
                }
            }
            else if (InputHelper.InputCancelPressed())
            {
                RemoveScreen(this);
            }
            else if (InputHelper.InputRButtonPressed())
            {
                ShowsProfile = !ShowsProfile;
            }
        }

        private void UpdateCopyName()
        {
            NamePrompt.Update();

            if (NamePrompt.IsFinished())
            {
                Bot CopiedBot = new Bot(SourceBot, NamePrompt.ChosenName, PlayerManager.DicRequirement, PlayerManager.DicEffect, PlayerManager.DicAutomaticSkillTarget, PlayerManager.DicManualSkillTarget);
                ActivePlayer.Inventory.AddBot(CopiedBot);
                ActivePlayer.SaveLocally();
                RemoveScreen(this);
            }
            else if (NamePrompt.IsCancelled())
            {
                CopyStep = CopySteps.ChoosingDestination;
            }
        }

        private void UpdateOverwriteConfirmation()
        {
            QuestionBox.Update();

            if (QuestionBox.ChosenIndex == YesChoice)
            {
                Bot DestinationBot = ListDestinationBot[DestinationList.CursorIndex];
                Bot CopiedBot = new Bot(SourceBot, DestinationBot.Name, PlayerManager.DicRequirement, PlayerManager.DicEffect, PlayerManager.DicAutomaticSkillTarget, PlayerManager.DicManualSkillTarget);
                ActivePlayer.Inventory.ReplaceBot(DestinationBot, CopiedBot);
                ActivePlayer.SaveLocally();
                RemoveScreen(this);
            }
            else if (QuestionBox.ChosenIndex == NoChoice)
            {
                CopyStep = CopySteps.ChoosingDestination;
            }
        }

        public override void BeginDraw(CustomSpriteBatch g)
        {
            SorcererStreetInventoryScreen.CubeBackground.BeginDraw(g);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            float Ratio = Constants.Height / 2160f;
            Color ColorText = Color.FromNonPremultiplied(65, 70, 65, 255);

            SorcererStreetInventoryScreen.CubeBackground.Draw(g, true);

            g.DrawString(fntOxanimumBoldTitle, "AI EDIT", new Vector2((int)(210 * Ratio), (int)(58 * Ratio)), ColorText);
            SorcererStreetInventoryScreen.DrawBookIsReady(g, fntMenuText, SourceBot.Name, SourceBot.ActiveBook);

            DestinationList.Draw(g);

            if (DestinationList.CursorIndex < ListDestinationBot.Count)
            {
                ChooseAIScreen.DrawAIInformation(g, sprExtraFrame, fntMenuText, Symbols, Icons, ListDestinationBot[DestinationList.CursorIndex], ShowsProfile);
            }

            g.DrawString(fntOxanimumRegular, "Choose copy destination", new Vector2((int)(212 * Ratio), (int)(2008 * Ratio)), ColorText);
            SorcererStreetInventoryScreen.DrawBookEditHints(g, fntMenuText, "Select", ColorText);

            if (CopyStep == CopySteps.Naming)
            {
                NamePrompt.Draw(g);
            }
            else if (CopyStep == CopySteps.ConfirmingOverwrite)
            {
                QuestionBox.Draw(g);
            }
        }
    }
}
