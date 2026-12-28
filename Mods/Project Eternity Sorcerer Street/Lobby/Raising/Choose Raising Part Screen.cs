using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The parts of one type that the player owns, by category when they have some. The creature is shown as the selected part would make it.
    /// </summary>
    public class ChooseRaisingPartScreen : GameScreen
    {
        // The box of the selected part, measured on a screen 2160 pixels high.
        private const int BoxY = 1340;
        private const int BoxHeight = 460;
        private const int PartX = 50;
        private const int PartY = 50;
        private const int PartWidth = 240;
        private const int PartHeight = 300;
        private const int TextX = 330;
        private const int TextWidth = 600;
        private const int TextLineHeight = 60;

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
        private readonly RaisingPart.PartTypes PartType;
        private readonly RaisingSlot TargetSlot;//null for the growth parts.
        private readonly List<string> ListCategory;
        private readonly List<RaisingPart> ListOwnedPart;

        private LobbyMenuList RowList;
        private RaisedCreatureView CreatureView;
        private LobbyQuestionBox QuestionBox;
        private DynamicText RulesTextParser;
        private DynamicText RulesText;

        private bool HasOpenCategory;
        private string OpenCategory;
        private RaisingPart SelectedPart;//null on a category or on the last row.
        private RaisedCreature.PartRefusals Refusal;
        private int RemainingSkillPoints;
        private bool IsAsking;

        public ChooseRaisingPartScreen(CardSymbols Symbols, Player ActivePlayer, RaisedCreature ActiveCreature, RaisingPart.PartTypes PartType, RaisingSlot TargetSlot)
        {
            RequireFocus = true;
            RequireDrawFocus = true;
            this.Symbols = Symbols;
            this.ActivePlayer = ActivePlayer;
            this.ActiveCreature = ActiveCreature;
            this.PartType = PartType;
            this.TargetSlot = TargetSlot;
            ListCategory = new List<string>();
            ListOwnedPart = new List<RaisingPart>();
        }

        public override void Load()
        {
            fntMenuText = Content.Load<SpriteFont>("Fonts/Arial18");
            fntOxanimumRegular = Content.Load<SpriteFont>("Fonts/Oxanium Regular");
            fntOxanimumBoldTitle = GameScreen.ContentFallback.Load<SpriteFont>("Fonts/Oxanium Bold Title");

            Texture2D sprFrameTop = Content.Load<Texture2D>("Deathmatch/Lobby Menu/Room/Frame Top");
            RowList = new LobbyMenuList(sprFrameTop, fntOxanimumRegular);
            CreatureView = new RaisedCreatureView(Content, Symbols, ActivePlayer);
            QuestionBox = new LobbyQuestionBox(sprFrameTop, fntOxanimumRegular);
            RulesTextParser = Card.CreateTextParser(Content, Symbols, fntMenuText, SorcererStreetMap.TextColor, TextWidth * Constants.Height / 2160f);

            foreach (RaisingPart SpeciesPart in ActiveCreature.Species.ListPart)
            {
                if (IsOwnedPart(SpeciesPart) && !ListCategory.Contains(SpeciesPart.Category))
                {
                    ListCategory.Add(SpeciesPart.Category);
                }
            }

            if (ListCategory[0].Length == 0)
            {
                ShowParts(ListCategory[0]);
            }
            else
            {
                ShowCategories(0);
            }
        }

        private bool IsOwnedPart(RaisingPart SpeciesPart)
        {
            return SpeciesPart.PartType == PartType && ActivePlayer.Inventory.GetRaisingPartQuantity(SpeciesPart) > 0;
        }

        private void ShowCategories(int CategoryIndex)
        {
            HasOpenCategory = false;
            ListOwnedPart.Clear();
            RowList.ListUnavailableRowIndex.Clear();
            RowList.ListRow.Clear();
            RowList.ListRow.AddRange(ListCategory);
            RowList.ListRow.Add("Return");
            RowList.SelectRow(CategoryIndex);
            ShowSelectedPart();
        }

        private void ShowParts(string Category)
        {
            HasOpenCategory = true;
            OpenCategory = Category;
            ListOwnedPart.Clear();
            RowList.ListUnavailableRowIndex.Clear();
            RowList.ListRow.Clear();
            foreach (RaisingPart SpeciesPart in ActiveCreature.Species.ListPart)
            {
                if (!IsOwnedPart(SpeciesPart) || SpeciesPart.Category != Category)
                {
                    continue;
                }

                SpeciesPart.LoadCard(PlayerManager.DicRequirement, PlayerManager.DicEffect, PlayerManager.DicAutomaticSkillTarget, PlayerManager.DicManualSkillTarget);
                if (GetRefusal(SpeciesPart) != RaisedCreature.PartRefusals.None)
                {
                    RowList.ListUnavailableRowIndex.Add(RowList.ListRow.Count);
                }

                ListOwnedPart.Add(SpeciesPart);
                RowList.ListRow.Add(SpeciesPart.Card.Name + " x" + ActivePlayer.Inventory.GetRaisingPartQuantity(SpeciesPart));
            }

            RowList.ListRow.Add("Return");
            RowList.SelectRow(Math.Min(RowList.CursorIndex, RowList.ListRow.Count - 1));
            ShowSelectedPart();
        }

        private RaisedCreature.PartRefusals GetRefusal(RaisingPart NewPart)
        {
            if (TargetSlot == null)
            {
                return ActiveCreature.GetGrowthRefusal(NewPart);
            }

            return ActiveCreature.GetInstallationRefusal(NewPart, TargetSlot);
        }

        private void ShowSelectedPart()
        {
            SelectedPart = null;
            CreatureView.Show(ActiveCreature);
            if (RowList.CursorIndex >= ListOwnedPart.Count)
            {
                return;
            }

            SelectedPart = ListOwnedPart[RowList.CursorIndex];
            Refusal = GetRefusal(SelectedPart);
            RemainingSkillPoints = ActiveCreature.SkillPoints - ActiveCreature.GetSkillPointCost(SelectedPart);
            RulesText = RulesTextParser.Copy();
            RulesText.ParseText(SelectedPart.Card.Description);
            if (Refusal == RaisedCreature.PartRefusals.None)
            {
                RaisedCreature ChangedCreature = new RaisedCreature(ActiveCreature);
                BuildPart(ChangedCreature);
                CreatureView.Show(ChangedCreature, ChangedCreature.CreateCard(null, PlayerManager.DicRequirement, PlayerManager.DicEffect, PlayerManager.DicAutomaticSkillTarget, PlayerManager.DicManualSkillTarget));
            }
        }

        private void BuildPart(RaisedCreature ChangedCreature)
        {
            if (TargetSlot == null)
            {
                ChangedCreature.Grow(SelectedPart);
            }
            else
            {
                ChangedCreature.InstallPart(SelectedPart, ChangedCreature.ListSlot[ActiveCreature.ListSlot.IndexOf(TargetSlot)]);
            }
        }

        public override void Update(GameTime gameTime)
        {
            SorcererStreetInventoryScreen.CubeBackground.Update(gameTime);

            if (IsAsking)
            {
                QuestionBox.Update();
                if (QuestionBox.ChosenIndex != LobbyQuestionBox.NothingChosen)
                {
                    IsAsking = false;
                    if (QuestionBox.ChosenIndex == YesChoice)
                    {
                        UseSelectedPart();
                    }
                }

                return;
            }

            int PreviousCursorIndex = RowList.CursorIndex;
            RowList.Update(gameTime);
            if (RowList.CursorIndex != PreviousCursorIndex)
            {
                ShowSelectedPart();
            }

            if (InputHelper.InputConfirmPressed())
            {
                OpenSelectedRow();
            }
            else if (InputHelper.InputCancelPressed())
            {
                CloseList();
            }
        }

        private void OpenSelectedRow()
        {
            if (RowList.CursorIndex == RowList.ListRow.Count - 1)
            {
                CloseList();
            }
            else if (!HasOpenCategory)
            {
                string SelectedCategory = ListCategory[RowList.CursorIndex];
                RowList.CursorIndex = 0;
                ShowParts(SelectedCategory);
            }
            else if (Refusal == RaisedCreature.PartRefusals.None)
            {
                QuestionBox.Ask("Use 1 " + SelectedPart.Card.Name + "?\nSkill Points " + ActiveCreature.SkillPoints + " > " + RemainingSkillPoints, NoChoice);
                QuestionBox.ListChoice.Add("Yes");
                QuestionBox.ListChoice.Add("No");
                IsAsking = true;
            }
        }

        private void CloseList()
        {
            if (HasOpenCategory && OpenCategory.Length > 0)
            {
                ShowCategories(ListCategory.IndexOf(OpenCategory));
            }
            else
            {
                RemoveScreen(this);
            }
        }

        private void UseSelectedPart()
        {
            BuildPart(ActiveCreature);
            ActivePlayer.Inventory.UseRaisingPart(SelectedPart);
            ActivePlayer.Inventory.UpdateRaisedCreatureCard(ActiveCreature, PlayerManager.DicRequirement, PlayerManager.DicEffect, PlayerManager.DicAutomaticSkillTarget, PlayerManager.DicManualSkillTarget);
            ActivePlayer.SaveLocally();
            if (TargetSlot == null)
            {
                ShowParts(OpenCategory);
            }
            else
            {
                RemoveScreen(this);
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
            RowList.Draw(g);
            CreatureView.Draw(g);
            if (SelectedPart == null)
            {
                CreatureView.DrawSlots(g, TargetSlot);
            }
            else
            {
                DrawSelectedPart(g, Ratio);
            }

            Vector2 HelpPosition = new Vector2((int)(212 * Ratio), (int)(2008 * Ratio));
            if (!HasOpenCategory)
            {
                g.DrawString(fntOxanimumRegular, "Choose a kind of ability", HelpPosition, ColorText);
            }
            else if (SelectedPart != null && Refusal != RaisedCreature.PartRefusals.None)
            {
                g.DrawString(fntOxanimumRegular, RaisingRefusalText.GetText(ActiveCreature, Refusal), HelpPosition, Color.FromNonPremultiplied(190, 50, 20, 255));
            }
            else
            {
                g.DrawString(fntOxanimumRegular, "Choose a part to use", HelpPosition, ColorText);
            }

            SorcererStreetInventoryScreen.DrawConfirmCancelHints(g, fntMenuText, "Select", "Return", ColorText);

            if (IsAsking)
            {
                QuestionBox.Draw(g);
            }
        }

        private void DrawSelectedPart(CustomSpriteBatch g, float Ratio)
        {
            Vector2 BoxPosition = new Vector2(RaisedCreatureView.ColumnX, BoxY) * Ratio;
            MenuHelper.DrawBox(g, BoxPosition, (int)(RaisedCreatureView.ColumnWidth * Ratio), (int)(BoxHeight * Ratio));
            CreatureView.DrawPart(g, SelectedPart, new Rectangle((int)(BoxPosition.X + PartX * Ratio), (int)(BoxPosition.Y + PartY * Ratio), (int)(PartWidth * Ratio), (int)(PartHeight * Ratio)));

            Vector2 LinePosition = BoxPosition + new Vector2(TextX, PartY) * Ratio;
            Vector2 NextLine = new Vector2(0, TextLineHeight * Ratio);
            g.DrawString(fntMenuText, SelectedPart.Card.Name, LinePosition, SorcererStreetMap.TextColor);
            LinePosition += NextLine;
            g.DrawString(fntMenuText, "Skill Points -" + ActiveCreature.GetSkillPointCost(SelectedPart), LinePosition, SorcererStreetMap.TextColor);
            LinePosition += NextLine;
            if (SelectedPart.Card.MagicCost != 0)
            {
                g.DrawString(fntMenuText, "Cost " + SelectedPart.Card.MagicCost.ToString("+0;-0") + " G", LinePosition, SorcererStreetMap.TextColor);
                LinePosition += NextLine;
            }

            RulesText.Draw(g, LinePosition);
        }
    }
}
