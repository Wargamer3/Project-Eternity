using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A panel of the encounter that lists choices in a box above the hit point bars of the player's pane. A list taller than that room scrolls with the cursor,
    /// Page Up and Page Down, Q and E, the shoulders of a pad or the mouse wheel. Its pinned choices, the last ones, stay in place under the lines that scroll.
    /// </summary>
    public abstract class OverworldEncounterMenu : OverworldEncounterPanel
    {
        const int MenuLeft = 60;
        const int MinimumMenuWidth = 170;
        const int ShortPaneLineHeight = 22;
        const int BoxPadding = 6;
        const int TextMargin = 10;
        // The space between the box and the hit point bars under it.
        const int BottomMargin = 8;
        // The fewest lines that scroll: a choice between the lines that count the hidden ones.
        const int MinimumScrolledLines = 3;

        // What the bottom of the screen says about a choice, written when the choice is added. A choice may have none.
        private readonly Dictionary<ActionPanel, EncounterChoiceCard> DicCardByChoice;
        private int PinnedChoiceCount;
        // The choice behind the first line that scrolls. When it is not the first one, its line counts the choices hidden above instead.
        private int FirstShownChoice;
        // How many lines the choices that scroll have, once the pinned ones have theirs. It follows the pane and the hit point bars.
        private int ScrolledLineCount;

        protected OverworldEncounterMenu(string Name, PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter, PlayerCharacter Character)
            : base(Name, Owner, MapManager, Panels, Encounter, Character)
        {
            DicCardByChoice = new Dictionary<ActionPanel, EncounterChoiceCard>();
            BaseMenuX = MenuLeft;
            ActionMenuWidth = MinimumMenuWidth;
        }

        public void ClearChoices()
        {
            ListNextChoice.Clear();
            DicCardByChoice.Clear();
            PinnedChoiceCount = 0;
            ActionMenuWidth = MinimumMenuWidth;
        }

        public void AddDescribedChoice(ActionPanel Choice, EncounterChoiceCard Card)
        {
            AddChoiceToCurrentPanel(Choice);
            DicCardByChoice[Choice] = Card;
        }

        // The pinned choices are added after all the others.
        protected void AddPinnedChoice(ActionPanel Choice, EncounterChoiceCard Card)
        {
            AddDescribedChoice(Choice, Card);
            PinnedChoiceCount++;
        }

        public bool HasChoices()
        {
            return ListNextChoice.Count > 0;
        }

        public bool HasHighlightedCard()
        {
            return ActionMenuCursor < ListNextChoice.Count && DicCardByChoice.ContainsKey(ListNextChoice[ActionMenuCursor]);
        }

        public EncounterChoiceCard GetHighlightedCard()
        {
            return DicCardByChoice[ListNextChoice[ActionMenuCursor]];
        }

        public string GetHighlightedName()
        {
            return ListNextChoice[ActionMenuCursor].ToString();
        }

        private int GetLineHeight()
        {
            if (SplitLayout.IsShortPane(Owner.Pane.Height))
            {
                return ShortPaneLineHeight;
            }

            return PannelHeight;
        }

        private int GetScrolledChoiceCount()
        {
            return ListNextChoice.Count - PinnedChoiceCount;
        }

        private bool HidesChoicesAbove()
        {
            return FirstShownChoice > 0;
        }

        private bool HidesChoicesBelow()
        {
            return FirstShownChoice + ScrolledLineCount < GetScrolledChoiceCount();
        }

        private int GetFirstReadableChoice()
        {
            if (HidesChoicesAbove())
            {
                return FirstShownChoice + 1;
            }

            return FirstShownChoice;
        }

        private int GetLastReadableChoice()
        {
            int LastReadableChoice = FirstShownChoice + ScrolledLineCount - 1;
            if (HidesChoicesBelow())
            {
                LastReadableChoice--;
            }

            return LastReadableChoice;
        }

        private bool IsPinned(int ChoiceIndex)
        {
            return ChoiceIndex >= GetScrolledChoiceCount();
        }

        private bool IsReadable(int ChoiceIndex)
        {
            return IsPinned(ChoiceIndex) || (ChoiceIndex >= GetFirstReadableChoice() && ChoiceIndex <= GetLastReadableChoice());
        }

        private void SetFirstShownChoice(int ChoiceIndex)
        {
            FirstShownChoice = Math.Max(0, Math.Min(ChoiceIndex, GetScrolledChoiceCount() - ScrolledLineCount));
        }

        // Scrolls just enough to read the choice under the cursor. The list, the pane and the hit point bars can change between two frames.
        protected void KeepCursorReadable()
        {
            int MenuBottom = HealthBars.GetRosterTop(Owner.Pane.Height, Encounter) - BottomMargin;
            int LineCount = (MenuBottom - BaseMenuY - BoxPadding * 2) / GetLineHeight();
            ScrolledLineCount = Math.Min(GetScrolledChoiceCount(), Math.Max(MinimumScrolledLines, LineCount - PinnedChoiceCount));
            ActionMenuCursor = Math.Max(0, Math.Min(ActionMenuCursor, ListNextChoice.Count - 1));
            SetFirstShownChoice(FirstShownChoice);
            if (IsPinned(ActionMenuCursor))
            {
                return;
            }

            if (ActionMenuCursor < GetFirstReadableChoice())
            {
                SetFirstShownChoice(ActionMenuCursor - 1);
            }
            else if (ActionMenuCursor > GetLastReadableChoice())
            {
                SetFirstShownChoice(ActionMenuCursor - ScrolledLineCount + 2);
            }
        }

        // The box of the menu in the player's pane.
        private Rectangle GetMenuBounds()
        {
            return new Rectangle(BaseMenuX, BaseMenuY, ActionMenuWidth, (ScrolledLineCount + PinnedChoiceCount) * GetLineHeight() + BoxPadding * 2);
        }

        public int GetMenuRight()
        {
            return BaseMenuX + ActionMenuWidth;
        }

        private Rectangle GetLineBounds(int LineIndex)
        {
            return new Rectangle(BaseMenuX, BaseMenuY + BoxPadding + LineIndex * GetLineHeight(), ActionMenuWidth, GetLineHeight());
        }

        private Rectangle GetChoiceBounds(int ChoiceIndex)
        {
            if (IsPinned(ChoiceIndex))
            {
                return GetLineBounds(ScrolledLineCount + ChoiceIndex - GetScrolledChoiceCount());
            }

            return GetLineBounds(ChoiceIndex - FirstShownChoice);
        }

        // The mouse is read in the window, where the pane of the player starts at its own corner.
        private bool IsPointed(Rectangle PaneBounds)
        {
            return ActiveInputManager.IsInZone(Owner.Pane.X + PaneBounds.Left, Owner.Pane.Y + PaneBounds.Top, Owner.Pane.X + PaneBounds.Right, Owner.Pane.Y + PaneBounds.Bottom - 1);
        }

        public bool IsMenuPointed()
        {
            return IsPointed(GetMenuBounds());
        }

        private void MoveCursorToPointedChoice()
        {
            for (int C = 0; C < ListNextChoice.Count; C++)
            {
                if (IsReadable(C) && IsPointed(GetChoiceBounds(C)))
                {
                    ActionMenuCursor = C;
                    return;
                }
            }
        }

        // Up from the first choice goes to the last one, which is pinned in the turn menu, and Down from the last one goes back to the first.
        protected void NavigateThroughShownChoices()
        {
            int PreviousCursor = ActionMenuCursor;
            int WheelValue = MouseHelper.InputMouseWheelValue();
            bool MenuPointed = IsMenuPointed();
            if (MenuPointed)
            {
                Owner.EndWheel();
            }

            if (ActiveInputManager.InputUpPressed())
            {
                ActionMenuCursor = (ActionMenuCursor + ListNextChoice.Count - 1) % ListNextChoice.Count;
            }
            else if (ActiveInputManager.InputDownPressed())
            {
                ActionMenuCursor = (ActionMenuCursor + 1) % ListNextChoice.Count;
            }
            else if (Owner.KeyPressed(Keys.PageUp) || Owner.PreviousPressed())
            {
                ActionMenuCursor -= ScrolledLineCount;
            }
            else if (Owner.KeyPressed(Keys.PageDown) || Owner.NextPressed())
            {
                ActionMenuCursor += ScrolledLineCount;
            }
            else if (WheelValue != 0 && MenuPointed)
            {
                ScrollWithWheel(-Math.Sign(WheelValue));
            }
            else if (ActiveInputManager.InputMovePressed() || MouseHelper.InputLeftButtonPressed())
            {
                MoveCursorToPointedChoice();
            }

            KeepCursorReadable();
            if (ActionMenuCursor != PreviousCursor)
            {
                MapManager.sndSelection.Play();
            }
        }

        // The cursor follows the lines the wheel brings under the mouse and never stays on a hidden one.
        private void ScrollWithWheel(int LineCount)
        {
            SetFirstShownChoice(FirstShownChoice + LineCount);
            if (!IsPinned(ActionMenuCursor))
            {
                ActionMenuCursor = Math.Max(GetFirstReadableChoice(), Math.Min(ActionMenuCursor, GetLastReadableChoice()));
            }

            MoveCursorToPointedChoice();
        }

        // Enter, the confirm button, or a click on the choice under the cursor.
        protected bool IsShownChoiceConfirmed()
        {
            if (Owner.KeyPressed(Keys.Enter))
            {
                return true;
            }

            Rectangle ChoiceBounds = GetChoiceBounds(ActionMenuCursor);
            int PaneX = Owner.Pane.X;
            int PaneY = Owner.Pane.Y;
            return ActiveInputManager.InputConfirmPressed(PaneX + ChoiceBounds.Left, PaneY + ChoiceBounds.Top, PaneX + ChoiceBounds.Right, PaneY + ChoiceBounds.Bottom - 1);
        }

        protected void ConfirmShownChoice()
        {
            if (IsShownChoiceConfirmed())
            {
                AddToPanelListAndSelect(ListNextChoice[ActionMenuCursor]);
                MapManager.sndConfirm.Play();
            }
        }

        public void DrawShownChoices(CustomSpriteBatch g)
        {
            if (!HasChoices())
            {
                return;
            }

            Rectangle MenuBounds = GetMenuBounds();
            GameScreen.DrawBox(g, new Vector2(MenuBounds.X, MenuBounds.Y), MenuBounds.Width, MenuBounds.Height, Color.White);
            Rectangle CursorBounds = GetChoiceBounds(ActionMenuCursor);
            g.Draw(GameScreen.sprPixel, new Rectangle(CursorBounds.X + BoxPadding, CursorBounds.Y, CursorBounds.Width - BoxPadding * 2, CursorBounds.Height), new Color(80, 80, 80, 80));
            for (int C = 0; C < ListNextChoice.Count; C++)
            {
                if (IsReadable(C))
                {
                    DrawChoice(g, ListNextChoice[C], GetChoiceBounds(C));
                }
            }

            if (HidesChoicesAbove())
            {
                DrawLine(g, GetFirstReadableChoice() + " more above", GetLineBounds(0), Color.LightGray);
            }
            if (HidesChoicesBelow())
            {
                DrawLine(g, (GetScrolledChoiceCount() - 1 - GetLastReadableChoice()) + " more below", GetLineBounds(ScrolledLineCount - 1), Color.LightGray);
            }
            if (PinnedChoiceCount > 0 && GetScrolledChoiceCount() > 0)
            {
                Rectangle FirstPinnedBounds = GetLineBounds(ScrolledLineCount);
                g.Draw(GameScreen.sprPixel, new Rectangle(FirstPinnedBounds.X + BoxPadding, FirstPinnedBounds.Y - 1, FirstPinnedBounds.Width - BoxPadding * 2, 1), Color.LightGray);
            }
        }

        private void DrawChoice(CustomSpriteBatch g, ActionPanel Choice, Rectangle ChoiceBounds)
        {
            Color TextColor = Color.White;
            if (!Choice.IsEnabled)
            {
                TextColor = Color.Gray;
            }

            DrawLine(g, Choice.ToString(), ChoiceBounds, TextColor);
        }

        private static void DrawLine(CustomSpriteBatch g, string Text, Rectangle LineBounds, Color TextColor)
        {
            int TextY = LineBounds.Y + (LineBounds.Height - TextHelper.fntShadowFont.LineSpacing) / 2;
            TextHelper.DrawText(g, Text, new Vector2(LineBounds.X + TextMargin, TextY), TextColor);
        }
    }
}
