using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class EditAIContentsScreen : GameScreen
    {
        private enum MenuChoices { Character, BattleSummonAlgorithm, MagicSpellSymbolAlgorithm, CardTerritoryMovementAlgorithm, Books, Return }

        private const int ReflectChoice = 0;
        private const int DiscardChoice = 1;
        private const int ReturnChoice = 2;

        #region Ressources

        private CardSymbols Symbols;
        private IconHolder Icons;

        private SpriteFont fntOxanimumBoldTitle;
        private SpriteFont fntOxanimumRegular;
        private SpriteFont fntMenuText;

        private Texture2D sprExtraFrame;
        private Texture2D sprFrameTop;

        #endregion

        private readonly Player ActivePlayer;
        private readonly Bot EditedBot;
        private readonly Bot WorkingBot;

        private LobbyMenuList MenuList;
        private LobbyQuestionBox QuestionBox;
        private bool IsAskingToClose;
        private bool ShowsProfile;

        public EditAIContentsScreen(CardSymbols Symbols, IconHolder Icons, Player ActivePlayer, Bot EditedBot)
        {
            RequireFocus = true;
            RequireDrawFocus = true;
            this.Symbols = Symbols;
            this.Icons = Icons;
            this.ActivePlayer = ActivePlayer;
            this.EditedBot = EditedBot;

            WorkingBot = new Bot(EditedBot, EditedBot.Name, PlayerManager.DicRequirement, PlayerManager.DicEffect, PlayerManager.DicAutomaticSkillTarget, PlayerManager.DicManualSkillTarget);
        }

        public override void Load()
        {
            fntMenuText = Content.Load<SpriteFont>("Fonts/Arial12");
            fntOxanimumRegular = Content.Load<SpriteFont>("Fonts/Oxanium Regular");
            fntOxanimumBoldTitle = GameScreen.ContentFallback.Load<SpriteFont>("Fonts/Oxanium Bold Title");

            sprExtraFrame = Content.Load<Texture2D>("Deathmatch/Lobby Menu/Extra Frame 2");
            sprFrameTop = Content.Load<Texture2D>("Deathmatch/Lobby Menu/Room/Frame Top");

            MenuList = new LobbyMenuList(sprFrameTop, fntOxanimumRegular);
            MenuList.ListRow.Add("Character");
            MenuList.ListRow.Add("Algorithm (Battle/Summon)");
            MenuList.ListRow.Add("Algorithm (Magic/Spell/Symbol)");
            MenuList.ListRow.Add("Algorithm (Card/Territory/Move)");
            MenuList.ListRow.Add("Books");
            MenuList.ListRow.Add("Return");

            QuestionBox = new LobbyQuestionBox(sprFrameTop, fntOxanimumRegular);
        }

        public override void Update(GameTime gameTime)
        {
            SorcererStreetInventoryScreen.CubeBackground.Update(gameTime);

            if (IsAskingToClose)
            {
                UpdateCloseQuestion();
                return;
            }

            MenuList.Update(gameTime);

            if (InputHelper.InputConfirmPressed())
            {
                switch ((MenuChoices)MenuList.CursorIndex)
                {
                    case MenuChoices.Character:
                        PushScreen(new ChangeAICharacterScreen(ActivePlayer, WorkingBot));
                        break;

                    case MenuChoices.BattleSummonAlgorithm:
                        PushScreen(new AIStrategyScreen(WorkingBot, "Algorithm (Battle/Summon)", AIStrategySetting.ListBattleSummonSetting));
                        break;

                    case MenuChoices.MagicSpellSymbolAlgorithm:
                        PushScreen(new AIStrategyScreen(WorkingBot, "Algorithm (Magic/Spell/Symbol)", AIStrategySetting.ListMagicSpellSymbolSetting));
                        break;

                    case MenuChoices.CardTerritoryMovementAlgorithm:
                        PushScreen(new AIStrategyScreen(WorkingBot, "Algorithm (Card/Territory/Movement/Alliance)", AIStrategySetting.ListCardTerritoryMovementSetting));
                        break;

                    case MenuChoices.Books:
                        PushScreen(new ChooseAIBookScreen(Symbols, Icons, ActivePlayer, WorkingBot));
                        break;

                    case MenuChoices.Return:
                        AskToClose();
                        break;
                }
            }
            else if (InputHelper.InputCancelPressed())
            {
                AskToClose();
            }
            else if (InputHelper.InputRButtonPressed())
            {
                ShowsProfile = !ShowsProfile;
            }
        }

        private void AskToClose()
        {
            QuestionBox.Ask("What would you like to do\nwith the edit results?", ReturnChoice);
            QuestionBox.ListChoice.Add("Reflect");
            QuestionBox.ListChoice.Add("Discard (Edit results will be lost)");
            QuestionBox.ListChoice.Add("Return to AI editing");
            IsAskingToClose = true;
        }

        private void UpdateCloseQuestion()
        {
            QuestionBox.Update();

            if (QuestionBox.ChosenIndex == ReflectChoice)
            {
                EditedBot.ApplyEdits(WorkingBot);
                ActivePlayer.SaveLocally();
                RemoveScreen(this);
            }
            else if (QuestionBox.ChosenIndex == DiscardChoice)
            {
                RemoveScreen(this);
            }
            else if (QuestionBox.ChosenIndex == ReturnChoice)
            {
                IsAskingToClose = false;
            }
        }

        private string GetChoiceHelp()
        {
            switch ((MenuChoices)MenuList.CursorIndex)
            {
                case MenuChoices.Character:
                    return "Change avatar";

                case MenuChoices.BattleSummonAlgorithm:
                    return "Adjust combat and creature placement algorithm parameters";

                case MenuChoices.MagicSpellSymbolAlgorithm:
                    return "Adjust magic management, spell use, and symbol algorithm parameters";

                case MenuChoices.CardTerritoryMovementAlgorithm:
                    return "Adjust other algorithm parameters";

                case MenuChoices.Books:
                    return "Edit this AI's books";

                default:
                    return "Exit editing mode";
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
            SorcererStreetInventoryScreen.DrawBookIsReady(g, fntMenuText, WorkingBot.Name, WorkingBot.ActiveBook);

            MenuList.Draw(g);

            ChooseAIScreen.DrawAIInformation(g, sprExtraFrame, fntMenuText, Symbols, Icons, WorkingBot, ShowsProfile);

            g.DrawString(fntOxanimumRegular, GetChoiceHelp(), new Vector2((int)(212 * Ratio), (int)(2008 * Ratio)), ColorText);
            SorcererStreetInventoryScreen.DrawBookEditHints(g, fntMenuText, "Select", ColorText);

            if (IsAskingToClose)
            {
                QuestionBox.Draw(g);
            }
        }
    }
}
