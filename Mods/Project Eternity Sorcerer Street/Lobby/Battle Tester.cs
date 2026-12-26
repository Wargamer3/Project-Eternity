using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.GameScreens.SorcererStreetScreen.Rendering;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class BattleTesterScreen : GameScreen
    {
        private enum MenuChoices { Invader, Defender, TerrainElement, TerrainHPBonus, CurrentRound, StartBattle, ShowPhase, Return }

        private const int InvaderX = 1850;
        private const int DefenderX = 2800;
        private const int SideY = 400;
        private const int FirstLandTypeIndex = 2;
        private const int LandTypeCount = 5;

        #region Ressources

        private SpriteFont fntOxanimumBoldTitle;
        private SpriteFont fntOxanimumRegular;
        private SpriteFont fntMenuText;

        #endregion

        private readonly Player ActivePlayer;
        private readonly LobbyNumberInput NumberInput;
        private readonly List<MenuChoices> ListMenuChoice;
        private readonly List<BattleTesterBattleScreen.BattleStops> ListBattleStop;

        private BattleTesterSetup Setup;
        private BattleBackground Arena;
        private LobbyMenuList MenuList;
        private LobbyQuestionBox Question;
        private bool IsAsking;
        private MenuChoices ActiveChoice;

        public BattleTesterScreen(Player ActivePlayer)
        {
            RequireFocus = true;
            RequireDrawFocus = true;
            this.ActivePlayer = ActivePlayer;
            NumberInput = new LobbyNumberInput();
            ListMenuChoice = new List<MenuChoices>();
            foreach (MenuChoices MenuChoice in Enum.GetValues(typeof(MenuChoices)))
            {
                ListMenuChoice.Add(MenuChoice);
            }

            ListBattleStop = new List<BattleTesterBattleScreen.BattleStops>();
            foreach (BattleTesterBattleScreen.BattleStops BattleStop in Enum.GetValues(typeof(BattleTesterBattleScreen.BattleStops)))
            {
                ListBattleStop.Add(BattleStop);
            }
        }

        public override void Load()
        {
            fntMenuText = Content.Load<SpriteFont>("Fonts/Arial18");
            fntOxanimumRegular = Content.Load<SpriteFont>("Fonts/Oxanium Regular");
            fntOxanimumBoldTitle = GameScreen.ContentFallback.Load<SpriteFont>("Fonts/Oxanium Bold Title");

            Setup = new BattleTesterSetup(ActivePlayer.Inventory.ActiveBook, Content);
            Setup.Invader.Creature.LoadCardAssets(GameScreen.ContentFallback);
            Setup.Defender.Creature.LoadCardAssets(GameScreen.ContentFallback);
            Arena = new BattleBackground(GraphicsDevice);

            Texture2D sprFrameTop = Content.Load<Texture2D>("Deathmatch/Lobby Menu/Room/Frame Top");
            Question = new LobbyQuestionBox(sprFrameTop, fntOxanimumRegular);
            MenuList = new LobbyMenuList(sprFrameTop, fntOxanimumRegular);
            UpdateRows();
        }

        public override void Unload()
        {
            Arena.Dispose();
        }

        private void UpdateRows()
        {
            int TerrainHPBonus = Setup.TerrainHPBonus;
            int CurrentRound = Setup.Context.CurrentTurn;
            if (NumberInput.IsOpen && ActiveChoice == MenuChoices.TerrainHPBonus)
            {
                TerrainHPBonus = NumberInput.Value;
            }
            else if (NumberInput.IsOpen)
            {
                CurrentRound = NumberInput.Value;
            }

            MenuList.ListRow.Clear();
            MenuList.ListRow.Add("Invader");
            MenuList.ListRow.Add("Defender");
            MenuList.ListRow.Add("Territory: " + GetTerrainElement());
            MenuList.ListRow.Add("Terrain HP Bonus (x10): " + TerrainHPBonus);
            MenuList.ListRow.Add("Current Round: " + CurrentRound);
            MenuList.ListRow.Add("Start Battle");
            MenuList.ListRow.Add("Show a Phase");
            MenuList.ListRow.Add("Return");
        }

        private string GetTerrainElement()
        {
            return Setup.Context.TerrainHolder.ListTerrainType[Setup.Context.BattleTerritory.TerrainTypeIndex];
        }

        public override void Update(GameTime gameTime)
        {
            SorcererStreetInventoryScreen.CubeBackground.Update(gameTime);

            if (IsAsking)
            {
                UpdateQuestion();
                return;
            }

            if (NumberInput.IsOpen)
            {
                UpdateNumberInput();
                return;
            }

            UpdateRows();
            MenuList.Update(gameTime);
            ActiveChoice = ListMenuChoice[MenuList.CursorIndex];

            if (InputHelper.InputConfirmPressed())
            {
                OpenActiveChoice();
            }
            else if (InputHelper.InputCancelPressed())
            {
                RemoveScreen(this);
            }
        }

        private void OpenActiveChoice()
        {
            switch (ActiveChoice)
            {
                case MenuChoices.Invader:
                    PushScreen(new BattleTesterSideScreen(Setup, Setup.Invader));
                    break;

                case MenuChoices.Defender:
                    PushScreen(new BattleTesterSideScreen(Setup, Setup.Defender));
                    break;

                case MenuChoices.TerrainElement:
                    AskTerrainElement();
                    break;

                case MenuChoices.TerrainHPBonus:
                    NumberInput.Open(Setup.TerrainHPBonus, 0, 5, 1);
                    break;

                case MenuChoices.CurrentRound:
                    NumberInput.Open(Setup.Context.CurrentTurn, 1, 999, 1);
                    break;

                case MenuChoices.StartBattle:
                    StartBattle(BattleTesterBattleScreen.BattleStops.BattleEnd);
                    break;

                case MenuChoices.ShowPhase:
                    AskPhase();
                    break;

                case MenuChoices.Return:
                    RemoveScreen(this);
                    break;
            }
        }

        private void AskTerrainElement()
        {
            IsAsking = true;
            Question.Ask("Element of the territory", LandTypeCount);
            for (int T = 0; T < LandTypeCount; ++T)
            {
                Question.ListChoice.Add(Setup.Context.TerrainHolder.ListTerrainType[FirstLandTypeIndex + T]);
            }

            Question.ListChoice.Add("Return");
        }

        private void AskPhase()
        {
            IsAsking = true;
            Question.Ask("Stop the battle after", ListBattleStop.Count - 1);
            Question.ListChoice.Add("Introduction");
            Question.ListChoice.Add("Terrain Bonuses");
            Question.ListChoice.Add("Defender Creature");
            Question.ListChoice.Add("Defender Enchant");
            Question.ListChoice.Add("Defender Item");
            Question.ListChoice.Add("Board Boosts");
            Question.ListChoice.Add("Return");
        }

        private void UpdateQuestion()
        {
            Question.Update();
            if (Question.ChosenIndex == LobbyQuestionBox.NothingChosen)
            {
                return;
            }

            IsAsking = false;
            if (Question.ChosenIndex == Question.CancelChoiceIndex)
            {
                return;
            }

            if (ActiveChoice == MenuChoices.TerrainElement)
            {
                Setup.Context.BattleTerritory.TerrainTypeIndex = Convert.ToByte(FirstLandTypeIndex + Question.ChosenIndex);
            }
            else
            {
                StartBattle(ListBattleStop[Question.ChosenIndex]);
            }
        }

        private void UpdateNumberInput()
        {
            NumberInput.Update();
            if (!NumberInput.IsOpen)
            {
                if (ActiveChoice == MenuChoices.TerrainHPBonus)
                {
                    Setup.TerrainHPBonus = NumberInput.Value;
                }
                else
                {
                    Setup.Context.CurrentTurn = NumberInput.Value;
                }
            }

            UpdateRows();
        }

        private void StartBattle(BattleTesterBattleScreen.BattleStops BattleStop)
        {
            Arena.ShowArena(GetTerrainElement());
            PushScreen(new BattleTesterBattleScreen(Setup, Arena, BattleStop));
        }

        private string GetHelpText()
        {
            if (NumberInput.IsOpen)
            {
                return NumberInput.GetHelpText();
            }

            switch (ActiveChoice)
            {
                case MenuChoices.Invader:
                    return "Choose the invader's cards and values";

                case MenuChoices.Defender:
                    return "Choose the defender's cards and values";

                case MenuChoices.TerrainElement:
                    return "Choose the element of the territory";

                case MenuChoices.StartBattle:
                    return "Fight the battle to the end";

                case MenuChoices.ShowPhase:
                    return "Fight the battle up to a phase";

                case MenuChoices.Return:
                    return "Return to the inventory";

                default:
                    return "Change this value";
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

            g.DrawString(fntOxanimumBoldTitle, "BATTLE TESTER", new Vector2((int)(210 * Ratio), (int)(58 * Ratio)), ColorText);
            MenuList.Draw(g);
            Setup.Invader.Draw(g, fntOxanimumRegular, InvaderX, SideY, ColorText);
            Setup.Defender.Draw(g, fntOxanimumRegular, DefenderX, SideY, ColorText);

            g.DrawString(fntOxanimumRegular, GetHelpText(), new Vector2((int)(212 * Ratio), (int)(2008 * Ratio)), ColorText);
            SorcererStreetInventoryScreen.DrawConfirmCancelHints(g, fntMenuText, "Confirm", "Return", ColorText);

            if (IsAsking)
            {
                Question.Draw(g);
            }
        }
    }
}
