using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// What can be done with a raised creature. The slots are in the menu, between the parts that make it grow and its name.
    /// </summary>
    public class RaiseCreatureScreen : GameScreen
    {
        private enum Questions { None, Message, Erasure, Reset }

        private const int GrowthRowIndex = 0;
        private const int FirstSlotRowIndex = 1;
        private const int YesChoice = 0;
        private const int NoChoice = 1;

        #region Ressources

        private readonly CardSymbols Symbols;

        private SpriteFont fntOxanimumBoldTitle;
        private SpriteFont fntOxanimumRegular;
        private SpriteFont fntMenuText;

        #endregion

        private readonly Player ActivePlayer;
        private readonly RaisedCreature ActiveCreature;
        private readonly int NameRowIndex;
        private readonly int ResetRowIndex;

        private LobbyMenuList MenuList;
        private RaisedCreatureView CreatureView;
        private LobbyQuestionBox QuestionBox;
        private Questions OpenQuestion;

        public RaiseCreatureScreen(CardSymbols Symbols, Player ActivePlayer, RaisedCreature ActiveCreature)
        {
            RequireFocus = true;
            RequireDrawFocus = true;
            this.Symbols = Symbols;
            this.ActivePlayer = ActivePlayer;
            this.ActiveCreature = ActiveCreature;
            NameRowIndex = FirstSlotRowIndex + ActiveCreature.ListSlot.Count;
            ResetRowIndex = NameRowIndex + 1;
        }

        public override void Load()
        {
            fntMenuText = Content.Load<SpriteFont>("Fonts/Arial18");
            fntOxanimumRegular = Content.Load<SpriteFont>("Fonts/Oxanium Regular");
            fntOxanimumBoldTitle = GameScreen.ContentFallback.Load<SpriteFont>("Fonts/Oxanium Bold Title");

            Texture2D sprFrameTop = Content.Load<Texture2D>("Deathmatch/Lobby Menu/Room/Frame Top");
            MenuList = new LobbyMenuList(sprFrameTop, fntOxanimumRegular);
            CreatureView = new RaisedCreatureView(Content, Symbols, ActivePlayer);
            QuestionBox = new LobbyQuestionBox(sprFrameTop, fntOxanimumRegular);
            FillRows();
        }

        private void FillRows()
        {
            MenuList.ListRow.Clear();
            MenuList.ListUnavailableRowIndex.Clear();
            MenuList.ListRow.Add("Use Parts");
            foreach (RaisingSlot ListedSlot in ActiveCreature.ListSlot)
            {
                if (ListedSlot.InstalledPart != null)
                {
                    MenuList.ListRow.Add(ListedSlot.InstalledPart.Card.Name);
                    continue;
                }

                if (ActiveCreature.Age < ListedSlot.RequiredAge)
                {
                    MenuList.ListUnavailableRowIndex.Add(MenuList.ListRow.Count);
                }

                MenuList.ListRow.Add("Add " + ListedSlot.PartType);
            }

            MenuList.ListRow.Add("Name");
            MenuList.ListRow.Add("Reset");
            MenuList.ListRow.Add("Return");
        }

        private RaisingSlot GetSelectedSlot()
        {
            int SlotIndex = MenuList.CursorIndex - FirstSlotRowIndex;
            if (SlotIndex < 0 || SlotIndex >= ActiveCreature.ListSlot.Count)
            {
                return null;
            }

            return ActiveCreature.ListSlot[SlotIndex];
        }

        public override void Update(GameTime gameTime)
        {
            SorcererStreetInventoryScreen.CubeBackground.Update(gameTime);

            if (OpenQuestion != Questions.None)
            {
                QuestionBox.Update();
                if (QuestionBox.ChosenIndex != LobbyQuestionBox.NothingChosen)
                {
                    CloseQuestion(QuestionBox.ChosenIndex == YesChoice);
                }

                return;
            }

            FillRows();
            MenuList.Update(gameTime);
            if (InputHelper.InputConfirmPressed())
            {
                OpenSelectedRow();
            }
            else if (InputHelper.InputCancelPressed())
            {
                RemoveScreen(this);
            }
        }

        private void OpenSelectedRow()
        {
            RaisingSlot SelectedSlot = GetSelectedSlot();
            if (MenuList.CursorIndex == GrowthRowIndex)
            {
                OpenPartChoice(RaisingPart.PartTypes.Growth, null);
            }
            else if (SelectedSlot != null)
            {
                OpenSlot(SelectedSlot);
            }
            else if (MenuList.CursorIndex == NameRowIndex)
            {
                PushScreen(new RenameRaisedCreatureScreen(ActivePlayer, ActiveCreature, this));
            }
            else if (MenuList.CursorIndex == ResetRowIndex)
            {
                Ask(Questions.Reset, "Reset " + ActiveCreature.GetName() + "?\nIt goes back to age 0 and its parts are lost.\nYou receive " + ActiveCreature.GetResetMoney() + " cr.");
            }
            else
            {
                RemoveScreen(this);
            }
        }

        private void OpenSlot(RaisingSlot SelectedSlot)
        {
            if (SelectedSlot.InstalledPart != null)
            {
                AskErasure(SelectedSlot);
            }
            else if (ActiveCreature.Age < SelectedSlot.RequiredAge)
            {
                ShowMessage("This slot opens at age " + SelectedSlot.RequiredAge + ".");
            }
            else
            {
                OpenPartChoice(SelectedSlot.PartType, SelectedSlot);
            }
        }

        private void OpenPartChoice(RaisingPart.PartTypes PartType, RaisingSlot TargetSlot)
        {
            if (GetOwnedPart(PartType) == null)
            {
                ShowMessage("You have no part of this kind.");
                return;
            }

            PushScreen(new ChooseRaisingPartScreen(Symbols, ActivePlayer, ActiveCreature, PartType, TargetSlot));
        }

        private RaisingPart GetOwnedPart(RaisingPart.PartTypes PartType)
        {
            foreach (RaisingPart SpeciesPart in ActiveCreature.Species.ListPart)
            {
                if (SpeciesPart.PartType == PartType && ActivePlayer.Inventory.GetRaisingPartQuantity(SpeciesPart) > 0)
                {
                    return SpeciesPart;
                }
            }

            return null;
        }

        private void AskErasure(RaisingSlot SelectedSlot)
        {
            RaisedCreature.PartRefusals Refusal = ActiveCreature.GetErasureRefusal(SelectedSlot);
            RaisingPart Eraser = GetOwnedPart(RaisingPart.PartTypes.Eraser);
            if (Refusal != RaisedCreature.PartRefusals.None)
            {
                ShowMessage(SelectedSlot.InstalledPart.Card.Name + " cannot be removed.\n" + RaisingRefusalText.GetText(ActiveCreature, Refusal));
            }
            else if (Eraser == null)
            {
                ShowMessage("You have no part\nthat removes another part.");
            }
            else
            {
                Ask(Questions.Erasure, "Remove " + SelectedSlot.InstalledPart.Card.Name + "?\nThis uses 1 " + Eraser.Name + ".\nThe part and its skill points are lost.");
            }
        }

        private void ShowMessage(string MessageText)
        {
            QuestionBox.Ask(MessageText, 0);
            QuestionBox.ListChoice.Add("Return");
            OpenQuestion = Questions.Message;
        }

        private void Ask(Questions AskedQuestion, string QuestionText)
        {
            QuestionBox.Ask(QuestionText, NoChoice);
            QuestionBox.ListChoice.Add("Yes");
            QuestionBox.ListChoice.Add("No");
            QuestionBox.CursorIndex = NoChoice;
            OpenQuestion = AskedQuestion;
        }

        private void CloseQuestion(bool IsAccepted)
        {
            Questions AnsweredQuestion = OpenQuestion;
            OpenQuestion = Questions.None;
            if (!IsAccepted || AnsweredQuestion == Questions.Message)
            {
                return;
            }

            if (AnsweredQuestion == Questions.Erasure)
            {
                GetSelectedSlot().InstalledPart = null;
                ActivePlayer.Inventory.UseRaisingPart(GetOwnedPart(RaisingPart.PartTypes.Eraser));
            }
            else
            {
                ActivePlayer.Records.CurrentMoney += (uint)ActiveCreature.GetResetMoney();
                ActiveCreature.Reset();
            }

            ActivePlayer.Inventory.UpdateRaisedCreatureCard(ActiveCreature, PlayerManager.DicRequirement, PlayerManager.DicEffect, PlayerManager.DicAutomaticSkillTarget, PlayerManager.DicManualSkillTarget);
            ActivePlayer.SaveLocally();
        }

        private string GetChoiceHelp()
        {
            RaisingSlot SelectedSlot = GetSelectedSlot();
            if (SelectedSlot != null)
            {
                return GetSlotHelp(SelectedSlot);
            }

            if (MenuList.CursorIndex == GrowthRowIndex)
            {
                return "Change ST and HP with growth parts";
            }

            if (MenuList.CursorIndex == NameRowIndex)
            {
                return "Change the name of this creature";
            }

            if (MenuList.CursorIndex == ResetRowIndex)
            {
                return "Return this creature to its original state";
            }

            return "Return to the creature list";
        }

        private string GetSlotHelp(RaisingSlot SelectedSlot)
        {
            if (SelectedSlot.InstalledPart != null)
            {
                return "Remove this part";
            }

            if (ActiveCreature.Age < SelectedSlot.RequiredAge)
            {
                return "This slot opens at age " + SelectedSlot.RequiredAge;
            }

            switch (SelectedSlot.PartType)
            {
                case RaisingPart.PartTypes.Element:
                    return "Give an element to this creature";

                case RaisingPart.PartTypes.Condition:
                    return "Lower the cost with a summoning condition";

                default:
                    return "Give an ability to this creature";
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

            g.DrawString(fntOxanimumBoldTitle, "RAISE CREATURE", new Vector2((int)(210 * Ratio), (int)(58 * Ratio)), ColorText);
            MenuList.Draw(g);
            CreatureView.Show(ActiveCreature);
            CreatureView.Draw(g);
            CreatureView.DrawSlots(g, GetSelectedSlot());

            g.DrawString(fntOxanimumRegular, GetChoiceHelp(), new Vector2((int)(212 * Ratio), (int)(2008 * Ratio)), ColorText);
            SorcererStreetInventoryScreen.DrawConfirmCancelHints(g, fntMenuText, "Select", "Return", ColorText);

            if (OpenQuestion != Questions.None)
            {
                QuestionBox.Draw(g);
            }
        }
    }
}
