using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One of the lists of the village's building menu (GEORAMA_PARTS_LIST): its lines, its cursor, and its board on its way in or out of the screen.
    /// </summary>
    public class VillageMenuList
    {
        public const int ShownLineCount = 8;
        public const int LineHeight = 24;
        public const int NoCount = -1;
        private const float BarHeight = 186f;
        private const float SlideRate = 4f;
        private const float ScrollRate = 3.5f;

        /// <summary>
        /// The menu script's form of the board, and its title's rectangle on the menu's sheet with where it goes on the board.
        /// </summary>
        public readonly string FormName;
        public readonly Rectangle TitleSource;
        public readonly int TitleLeft;

        /// <summary>
        /// What the keys do, under the list.
        /// </summary>
        public readonly List<string> ListHint;
        public readonly int HintLeft;
        public readonly bool IsPaint;

        public readonly List<string> ListName;
        public readonly List<int> ListCount;
        public int Cursor;
        public int Top;
        public Vector2 Position;
        public Vector2 InPlace;
        public Vector2 OutPlace;
        public float ShownTop;

        public VillageMenuList(string FormName, Rectangle TitleSource, int TitleLeft, int HintLeft, bool IsPaint)
        {
            this.FormName = FormName;
            this.TitleSource = TitleSource;
            this.TitleLeft = TitleLeft;
            this.HintLeft = HintLeft;
            this.IsPaint = IsPaint;
            ListHint = new List<string>();
            ListName = new List<string>();
            ListCount = new List<int>();
            Cursor = 0;
            Top = 0;
            ShownTop = 0f;
        }

        public void Clear()
        {
            ListName.Clear();
            ListCount.Clear();
        }

        public void Add(string Name, int Count)
        {
            ListName.Add(Name);
            ListCount.Add(Count);
        }

        /// <summary>
        /// CheckMenuLine: the cursor stays on a line, and its line on the board. Whether it moved.
        /// </summary>
        public bool Move(int Step)
        {
            int OldCursor = Cursor;
            Cursor = Math.Max(0, Math.Min(Cursor + Step, ListName.Count - 1));
            if (Cursor < Top)
            {
                Top = Cursor;
            }

            if (Cursor >= Top + ShownLineCount)
            {
                Top = Cursor - ShownLineCount + 1;
            }

            Top = Math.Max(0, Math.Min(Top, ListName.Count - ShownLineCount));
            return OldCursor != Cursor;
        }

        public void Step(bool IsIn)
        {
            Vector2 Target = OutPlace;
            if (IsIn)
            {
                Target = InPlace;
            }

            Position += (Target - Position) / SlideRate;
            ShownTop += (Top - ShownTop) / ScrollRate;
        }

        public float GetBarHeight()
        {
            return BarHeight * ShownLineCount / Math.Max(ShownLineCount, ListName.Count);
        }

        public float GetBarTop()
        {
            if (ListName.Count <= ShownLineCount)
            {
                return 0f;
            }

            return (BarHeight - GetBarHeight()) * ShownTop / (ListName.Count - ShownLineCount);
        }
    }
}
