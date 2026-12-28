using System;
using System.Collections.Generic;
using FMOD;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// The level and the rank of a sorcerer, and what their body learns with each level: the choices on the left, what each one can be beside them.
    /// </summary>
    public sealed class GrowthScreen : GameScreen
    {
        private static readonly Color BackgroundColor = Color.FromNonPremultiplied(24, 20, 34, 244);
        private static readonly Color BandColor = new Color(24, 20, 34);
        private static readonly Color MissingColor = new Color(255, 214, 110);
        private static readonly Color ChosenColor = new Color(150, 230, 150);
        private static readonly Color GaugeColor = new Color(120, 90, 190);

        // Measured on a screen 1080 pixels high.
        private const int TitleX = 48;
        private const int TitleY = 36;
        private const int TitleBandHeight = 150;
        private const int GaugeY = 100;
        private const int GaugeWidth = 520;
        private const int GaugeHeight = 26;
        private const int ColumnY = 176;
        private const int ColumnHeight = 800;
        private const int ChoiceWidth = 640;
        private const int OptionX = 712;
        private const int OptionWidth = 520;
        private const int TextX = 1256;
        private const int TextWidth = 616;
        private const int RowHeight = 44;
        private const int TextMargin = 14;
        private const int LineHeight = 28;
        private const int HintY = 1020;

        private readonly Sorcerer GrowingSorcerer;
        private readonly PlayerOverseer Reader;
        private readonly Growth BodyGrowth;
        private readonly ScreenScale Scale;
        private readonly ScrolledRows ChoiceRows;
        private readonly ScrolledRows OptionRows;
        private readonly TextWrapCache DescriptionWrap;
        private bool AreChoicesListed;
        // The cursor is among the options of the choice.
        private bool IsChoosing;
        private bool IsLeaving;
        private SpriteFont fntTitle;
        private SpriteFont fntText;
        private FMODSound sndMove;
        private FMODSound sndConfirm;

        public GrowthScreen(Sorcerer GrowingSorcerer, PlayerOverseer Reader)
        {
            this.GrowingSorcerer = GrowingSorcerer;
            this.Reader = Reader;
            BodyGrowth = new Growth(GrowingSorcerer.Body);
            Scale = new ScreenScale();
            ChoiceRows = new ScrolledRows(Scale.GetBounds(TitleX, ColumnY, ChoiceWidth, ColumnHeight), Scale.GetLength(RowHeight));
            OptionRows = new ScrolledRows(Scale.GetBounds(OptionX, ColumnY, OptionWidth, ColumnHeight), Scale.GetLength(RowHeight));
            DescriptionWrap = new TextWrapCache();
        }

        public override void Load()
        {
            fntTitle = Content.Load<SpriteFont>("Fonts/Arial30");
            fntText = Content.Load<SpriteFont>("Fonts/Arial18");
            sndMove = new FMODSound(FMODSystem, "Content/SFX/Selection.mp3");
            sndConfirm = new FMODSound(FMODSystem, "Content/SFX/Confirm.mp3");
        }

        public override void Unload()
        {
            SoundSystem.ReleaseSound(sndMove);
            SoundSystem.ReleaseSound(sndConfirm);
        }

        private LevelUpChoice GetSelectedChoice()
        {
            return BodyGrowth.ListChoice[ChoiceRows.CursorIndex];
        }

        private void ShowOptions()
        {
            LevelUpChoice SelectedChoice = GetSelectedChoice();
            int ChosenIndex = 0;
            for (int O = 0; O < SelectedChoice.ListOption.Count; O++)
            {
                if (SelectedChoice.ListOption[O].Value == BodyGrowth.GetSelection(SelectedChoice))
                {
                    ChosenIndex = O;
                }
            }

            OptionRows.ShowRows(SelectedChoice.ListOption.Count, ChosenIndex);
        }

        public override void Update(GameTime gameTime)
        {
            if (IsLeaving)
            {
                // The world updates in the same frame as the screen that leaves, and the key would mean something else there: the screen stays for one more.
                Close();
                return;
            }

            if (KeyboardHelper.KeyPressed(SorcererSimWorld.GrowthKey))
            {
                IsLeaving = true;
                return;
            }

            if (!AreChoicesListed)
            {
                ReadChoices();
                return;
            }

            UpdateMouse();
            ScrolledRows CursorRows = ChoiceRows;
            if (IsChoosing)
            {
                CursorRows = OptionRows;
            }

            if (InputHelper.InputUpPressed())
            {
                Move(CursorRows, -1);
            }
            else if (InputHelper.InputDownPressed())
            {
                Move(CursorRows, 1);
            }
            else if (KeyboardHelper.InputCancelPressed() || KeyboardHelper.KeyPressed(Keys.Escape) || (IsChoosing && InputHelper.InputLeftPressed()))
            {
                GoBack();
            }
            else if (KeyboardHelper.InputConfirmPressed() || KeyboardHelper.KeyPressed(Keys.Enter) || (!IsChoosing && InputHelper.InputRightPressed()))
            {
                Confirm();
            }
        }

        private void ReadChoices()
        {
            if (Growth.IsReady())
            {
                AreChoicesListed = true;
                BodyGrowth.ListChoices();
                ChoiceRows.ShowRows(BodyGrowth.ListChoice.Count, 0);
                ShowOptions();
                GrowingSorcerer.HasNewLevel = false;
            }
            else if (KeyboardHelper.InputCancelPressed() || KeyboardHelper.KeyPressed(Keys.Escape))
            {
                IsLeaving = true;
            }
        }

        private void UpdateMouse()
        {
            int WheelSteps = MouseHelper.MouseStateCurrent.ScrollWheelValue.CompareTo(MouseHelper.MouseStateLast.ScrollWheelValue);
            if (ChoiceRows.IsPointed())
            {
                ChoiceRows.Scroll(-WheelSteps);
            }
            else if (OptionRows.IsPointed())
            {
                OptionRows.Scroll(-WheelSteps);
            }

            if (!MouseHelper.InputLeftButtonPressed())
            {
                return;
            }

            if (ChoiceRows.GetPointedRow() >= 0)
            {
                IsChoosing = false;
                Move(ChoiceRows, ChoiceRows.GetPointedRow() - ChoiceRows.CursorIndex);
            }
            else if (OptionRows.GetPointedRow() >= 0 && OptionRows.GetPointedRow() == OptionRows.CursorIndex && IsChoosing)
            {
                // The first click reads what it is, the second one chooses it.
                Confirm();
            }
            else if (OptionRows.GetPointedRow() >= 0)
            {
                IsChoosing = true;
                Move(OptionRows, OptionRows.GetPointedRow() - OptionRows.CursorIndex);
            }
        }

        private void Move(ScrolledRows MovedRows, int RowStep)
        {
            MovedRows.MoveCursor(RowStep);
            sndMove.Play();
            if (MovedRows == ChoiceRows)
            {
                ShowOptions();
            }
        }

        private void Confirm()
        {
            sndConfirm.Play();
            if (!IsChoosing)
            {
                IsChoosing = true;
                return;
            }

            // The next choices can depend on this one.
            string ChangedChoiceName = GetSelectedChoice().Name;
            BodyGrowth.Choose(GetSelectedChoice(), GetSelectedChoice().ListOption[OptionRows.CursorIndex]);
            BodyGrowth.ListChoices();
            IsChoosing = false;
            int NextIndex = 0;
            for (int C = 0; C < BodyGrowth.ListChoice.Count; C++)
            {
                if (BodyGrowth.ListChoice[C].Name == ChangedChoiceName && BodyGrowth.IsMade(BodyGrowth.ListChoice[0]))
                {
                    NextIndex = C;
                }
            }

            ChoiceRows.ShowRows(BodyGrowth.ListChoice.Count, NextIndex);
            ShowOptions();
        }

        private void GoBack()
        {
            if (IsChoosing)
            {
                IsChoosing = false;
                sndMove.Play();
                ShowOptions();
            }
            else
            {
                IsLeaving = true;
            }
        }

        private void Close()
        {
            if (BodyGrowth.HasChanges)
            {
                Reader.UpdateCharacterSave(true, false);
            }

            GrowingSorcerer.Save();
            Reader.EndKeys();
            RemoveScreen(this);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            g.End();
            g.BeginUnscaled(SpriteSortMode.Deferred, BlendState.AlphaBlend);
            g.Draw(sprPixel, new Rectangle(0, 0, Constants.Width, Constants.Height), BackgroundColor);
            g.Draw(sprPixel, new Rectangle(0, 0, Constants.Width, Scale.GetLength(TitleBandHeight)), BandColor);
            DrawLevel(g);
            string Hints = "Enter: choose      Escape: leave      Every choice can be made again";
            if (IsChoosing)
            {
                Hints = "Enter or a second click: learn it      Escape: back to the choices";
            }

            g.DrawString(fntText, Hints, Scale.GetPoint(TitleX, HintY), Color.LightGray);
            if (!AreChoicesListed)
            {
                g.DrawString(fntText, LifeSimCharacterParams.FeatCatalog.GetReadingText(), Scale.GetPoint(TitleX, ColumnY), Color.LightGray);
                return;
            }

            for (int C = ChoiceRows.GetFirstVisibleRow(); C < ChoiceRows.GetEndVisibleRow(); C++)
            {
                DrawChoice(g, C);
            }

            for (int O = OptionRows.GetFirstVisibleRow(); O < OptionRows.GetEndVisibleRow(); O++)
            {
                DrawOption(g, O);
            }

            DrawMore(g, ChoiceRows, TitleX);
            DrawMore(g, OptionRows, OptionX);
            DrawDescription(g);
        }

        private void DrawLevel(CustomSpriteBatch g)
        {
            g.DrawString(fntTitle, GrowingSorcerer.Name + "      Level " + GrowingSorcerer.Level, Scale.GetPoint(TitleX, TitleY), Color.White);
            g.Draw(sprPixel, Scale.GetBounds(TitleX, GaugeY, GaugeWidth, GaugeHeight), BookScreen.RowColor);
            g.Draw(sprPixel, Scale.GetBounds(TitleX, GaugeY, GaugeWidth * GrowingSorcerer.EXP / Experience.LevelEXP, GaugeHeight), GaugeColor);
            string EXPText = GrowingSorcerer.EXP + " / " + Experience.LevelEXP + " EXP";
            if (GrowingSorcerer.Level >= Experience.HighestLevel)
            {
                EXPText = "Highest level";
            }

            g.DrawString(fntText, EXPText, Scale.GetPoint(TitleX + GaugeWidth + 20, GaugeY), Color.LightGray);
            CepterRank.Ranks Rank = GrowingSorcerer.GetRank();
            g.DrawString(fntTitle, "Rank: " + Rank, Scale.GetPoint(TextX, TitleY), MissingColor);
            string RankText = "The highest rank";
            if (Rank < CepterRank.Ranks.Master)
            {
                CepterRank.Ranks NextRank = Enum.GetValues<CepterRank.Ranks>()[Convert.ToInt32(Rank) + 1];
                RankText = GrowingSorcerer.RankPoints + " / " + CepterRank.GetNeededPoints(NextRank) + " points to " + NextRank + ", by beating other Cepters";
            }

            g.DrawString(fntText, RankText, Scale.GetPoint(TextX, GaugeY), Color.LightGray);
        }

        private void DrawChoice(CustomSpriteBatch g, int ChoiceIndex)
        {
            LevelUpChoice DrawnChoice = BodyGrowth.ListChoice[ChoiceIndex];
            Rectangle RowBounds = ChoiceRows.GetRowBounds(ChoiceIndex);
            DrawRow(g, RowBounds, ChoiceIndex == ChoiceRows.CursorIndex, !IsChoosing);
            Vector2 TextPosition = new Vector2(RowBounds.X + Scale.GetLength(TextMargin), RowBounds.Y + Scale.GetLength(6));
            g.DrawString(fntText, DrawnChoice.Name, TextPosition, Color.White);
            string SelectionText = "To choose";
            Color SelectionColor = MissingColor;
            if (BodyGrowth.IsMade(DrawnChoice))
            {
                SelectionText = GetShortText(DrawnChoice.GetLabel(BodyGrowth.GetSelection(DrawnChoice)), RowBounds.Width / 2);
                SelectionColor = ChosenColor;
            }

            g.DrawStringRightAligned(fntText, SelectionText, new Vector2(RowBounds.Right - Scale.GetLength(TextMargin), TextPosition.Y), SelectionColor);
        }

        private void DrawOption(CustomSpriteBatch g, int OptionIndex)
        {
            LevelUpChoiceOption DrawnOption = GetSelectedChoice().ListOption[OptionIndex];
            Rectangle RowBounds = OptionRows.GetRowBounds(OptionIndex);
            DrawRow(g, RowBounds, OptionIndex == OptionRows.CursorIndex, IsChoosing);
            Color OptionColor = Color.White;
            if (DrawnOption.Value == BodyGrowth.GetSelection(GetSelectedChoice()))
            {
                OptionColor = ChosenColor;
            }

            string OptionText = GetShortText(DrawnOption.Label, RowBounds.Width - Scale.GetLength(TextMargin * 2));
            g.DrawString(fntText, OptionText, new Vector2(RowBounds.X + Scale.GetLength(TextMargin), RowBounds.Y + Scale.GetLength(6)), OptionColor);
        }

        private void DrawRow(CustomSpriteBatch g, Rectangle RowBounds, bool IsSelected, bool HasCursor)
        {
            Color RowColor = BookScreen.RowColor;
            if (IsSelected && HasCursor)
            {
                RowColor = BookScreen.SelectionColor;
            }
            else if (IsSelected)
            {
                RowColor = Color.Lerp(BookScreen.RowColor, BookScreen.SelectionColor, 0.45f);
            }

            g.Draw(sprPixel, RowBounds, RowColor);
        }

        private void DrawMore(CustomSpriteBatch g, ScrolledRows DrawnRows, int ColumnX)
        {
            if (DrawnRows.HasRowsBelow())
            {
                g.DrawString(fntText, (DrawnRows.RowCount - DrawnRows.GetEndVisibleRow()) + " more below", Scale.GetPoint(ColumnX, ColumnY + ColumnHeight + 2), Color.Gray);
            }
        }

        private void DrawDescription(CustomSpriteBatch g)
        {
            LevelUpChoiceOption DescribedOption = GetSelectedChoice().ListOption[OptionRows.CursorIndex];
            Vector2 LinePosition = Scale.GetPoint(TextX, ColumnY);
            g.DrawString(fntTitle, GetShortText(DescribedOption.Label, Scale.GetLength(TextWidth) * 2 / 3), LinePosition, Color.White);
            LinePosition.Y += Scale.GetLength(56);
            List<string> ListLine = DescriptionWrap.WrapToWidth(fntText, Growth.GetDescription(DescribedOption), Scale.GetLength(TextWidth));
            foreach (string DescriptionLine in ListLine)
            {
                if (LinePosition.Y > Scale.GetLength(ColumnY + ColumnHeight))
                {
                    return;
                }

                g.DrawString(fntText, DescriptionLine, LinePosition, Color.LightGray);
                LinePosition.Y += Scale.GetLength(LineHeight);
            }
        }

        private string GetShortText(string Text, int MaximumWidth)
        {
            string ShortText = Text;
            while (ShortText.Length > 4 && fntText.MeasureString(ShortText).X > MaximumWidth)
            {
                ShortText = ShortText.Substring(0, ShortText.Length - 4) + "...";
            }

            return ShortText;
        }
    }
}
