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
    /// The box of a menu that lists its choices in the player's pane. A list taller than the room it is given scrolls with the cursor, Page Up and Page Down, Q and E,
    /// the triggers of a pad or the mouse wheel. Its pinned choices, the last ones, stay in place under the lines that scroll.
    /// </summary>
    public class ScrollingChoiceList
    {
        public const int BoxLeft = 60;
        const int MinimumBoxWidth = 170;
        const int ShortPaneLineHeight = 22;
        const int BoxPadding = 6;
        const int TextMargin = 10;
        // The fewest lines that scroll: a choice between the lines that count the hidden ones.
        const int MinimumScrolledLines = 3;

        private readonly PlayerOverseer Owner;
        private readonly NavMapGameManager MapManager;
        // The menu the choices belong to. It has the cursor, the corner of the box and its width.
        private readonly ActionPanel Menu;
        private readonly List<ActionPanel> ListChoice;
        private int PinnedChoiceCount;
        // The choice behind the first line that scrolls. When it is not the first one, its line counts the choices hidden above instead.
        private int FirstShownChoice;
        // How many lines the choices that scroll have, once the pinned ones have theirs. It follows the pane and the bottom of the box.
        private int ScrolledLineCount;

        public ScrollingChoiceList(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanel Menu, List<ActionPanel> ListChoice)
        {
            this.Owner = Owner;
            this.MapManager = MapManager;
            this.Menu = Menu;
            this.ListChoice = ListChoice;
        }

        public void Clear()
        {
            ListChoice.Clear();
            PinnedChoiceCount = 0;
            Menu.ActionMenuWidth = MinimumBoxWidth;
        }

        // The pinned choices are added after all the others.
        public void PinLastChoice()
        {
            PinnedChoiceCount++;
        }

        private int GetLineHeight()
        {
            if (SplitLayout.IsShortPane(Owner.Pane.Height))
            {
                return ShortPaneLineHeight;
            }

            return ActionPanel.PannelHeight;
        }

        private int GetScrolledChoiceCount()
        {
            return ListChoice.Count - PinnedChoiceCount;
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
        public void KeepCursorReadable(int BoxBottom)
        {
            int LineCount = (BoxBottom - Menu.BaseMenuY - BoxPadding * 2) / GetLineHeight();
            ScrolledLineCount = Math.Min(GetScrolledChoiceCount(), Math.Max(MinimumScrolledLines, LineCount - PinnedChoiceCount));
            Menu.ActionMenuCursor = Math.Max(0, Math.Min(Menu.ActionMenuCursor, ListChoice.Count - 1));
            SetFirstShownChoice(FirstShownChoice);
            if (IsPinned(Menu.ActionMenuCursor))
            {
                return;
            }

            if (Menu.ActionMenuCursor < GetFirstReadableChoice())
            {
                SetFirstShownChoice(Menu.ActionMenuCursor - 1);
            }
            else if (Menu.ActionMenuCursor > GetLastReadableChoice())
            {
                SetFirstShownChoice(Menu.ActionMenuCursor - ScrolledLineCount + 2);
            }
        }

        // The box in the player's pane.
        private Rectangle GetBoxBounds()
        {
            return new Rectangle(Menu.BaseMenuX, Menu.BaseMenuY, Menu.ActionMenuWidth, (ScrolledLineCount + PinnedChoiceCount) * GetLineHeight() + BoxPadding * 2);
        }

        private Rectangle GetLineBounds(int LineIndex)
        {
            return new Rectangle(Menu.BaseMenuX, Menu.BaseMenuY + BoxPadding + LineIndex * GetLineHeight(), Menu.ActionMenuWidth, GetLineHeight());
        }

        private Rectangle GetChoiceBounds(int ChoiceIndex)
        {
            if (IsPinned(ChoiceIndex))
            {
                return GetLineBounds(ScrolledLineCount + ChoiceIndex - GetScrolledChoiceCount());
            }

            return GetLineBounds(ChoiceIndex - FirstShownChoice);
        }

        private bool IsPointed(Rectangle PaneBounds)
        {
            return Owner.ActiveInputManager.IsInZone(PaneBounds.Left, PaneBounds.Top, PaneBounds.Right, PaneBounds.Bottom - 1);
        }

        public bool IsBoxPointed()
        {
            return IsPointed(GetBoxBounds());
        }

        private void MoveCursorToPointedChoice()
        {
            for (int C = 0; C < ListChoice.Count; C++)
            {
                if (IsReadable(C) && IsPointed(GetChoiceBounds(C)))
                {
                    Menu.ActionMenuCursor = C;
                    return;
                }
            }
        }

        // Up from the first choice goes to the last one, which is pinned in the turn menu, and Down from the last one goes back to the first.
        public void Navigate(int BoxBottom)
        {
            int PreviousCursor = Menu.ActionMenuCursor;
            int WheelValue = MouseHelper.InputMouseWheelValue();
            bool BoxPointed = IsBoxPointed();
            if (BoxPointed)
            {
                Owner.EndWheel();
            }

            if (Owner.ActiveInputManager.InputUpPressed())
            {
                Menu.ActionMenuCursor = (Menu.ActionMenuCursor + ListChoice.Count - 1) % ListChoice.Count;
            }
            else if (Owner.ActiveInputManager.InputDownPressed())
            {
                Menu.ActionMenuCursor = (Menu.ActionMenuCursor + 1) % ListChoice.Count;
            }
            else if (Owner.KeyPressed(Keys.PageUp) || Owner.PreviousPressed())
            {
                Menu.ActionMenuCursor -= ScrolledLineCount;
            }
            else if (Owner.KeyPressed(Keys.PageDown) || Owner.NextPressed())
            {
                Menu.ActionMenuCursor += ScrolledLineCount;
            }
            else if (WheelValue != 0 && BoxPointed)
            {
                ScrollWithWheel(-Math.Sign(WheelValue));
            }
            else if (Owner.ActiveInputManager.InputMovePressed() || MouseHelper.InputLeftButtonPressed())
            {
                MoveCursorToPointedChoice();
            }

            KeepCursorReadable(BoxBottom);
            if (Menu.ActionMenuCursor != PreviousCursor)
            {
                MapManager.sndSelection.Play();
            }
        }

        // The cursor follows the lines the wheel brings under the mouse and never stays on a hidden one.
        private void ScrollWithWheel(int LineCount)
        {
            SetFirstShownChoice(FirstShownChoice + LineCount);
            if (!IsPinned(Menu.ActionMenuCursor))
            {
                Menu.ActionMenuCursor = Math.Max(GetFirstReadableChoice(), Math.Min(Menu.ActionMenuCursor, GetLastReadableChoice()));
            }

            MoveCursorToPointedChoice();
        }

        // Enter, the confirm button, or a click on the choice under the cursor. A grayed out choice can't be confirmed.
        public bool IsChoiceConfirmed()
        {
            if (!ListChoice[Menu.ActionMenuCursor].IsEnabled)
            {
                return false;
            }

            if (Owner.KeyPressed(Keys.Enter))
            {
                return true;
            }

            Rectangle ChoiceBounds = GetChoiceBounds(Menu.ActionMenuCursor);
            return Owner.ActiveInputManager.InputConfirmPressed(ChoiceBounds.Left, ChoiceBounds.Top, ChoiceBounds.Right, ChoiceBounds.Bottom - 1);
        }

        public void Draw(CustomSpriteBatch g)
        {
            Rectangle BoxBounds = GetBoxBounds();
            GameScreen.DrawBox(g, new Vector2(BoxBounds.X, BoxBounds.Y), BoxBounds.Width, BoxBounds.Height, Color.White);
            Rectangle CursorBounds = GetChoiceBounds(Menu.ActionMenuCursor);
            g.Draw(GameScreen.sprPixel, new Rectangle(CursorBounds.X + BoxPadding, CursorBounds.Y, CursorBounds.Width - BoxPadding * 2, CursorBounds.Height), new Color(80, 80, 80, 80));
            for (int C = 0; C < ListChoice.Count; C++)
            {
                if (IsReadable(C))
                {
                    DrawChoice(g, ListChoice[C], GetChoiceBounds(C));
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
