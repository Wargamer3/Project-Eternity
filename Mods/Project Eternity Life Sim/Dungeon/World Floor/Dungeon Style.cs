using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the floors of a dungeon that nobody drew are like: all of one theme, or of several. A floor of a mixed dungeon has two or three of them, and the last one is what the
    // next floor begins with.
    public sealed class DungeonStyle
    {
        const string MixedName = "Mixed";
        // The size of the floors of a mixed dungeon, in cells: the largest one that can be drawn by hand.
        const int MixedCells = DungeonDrawnFloor.Size;
        // One floor out of this many has a third theme between the two others.
        const int ThirdThemeEvery = 3;
        // The mixed one first.
        static readonly DungeonStyle[] ArrayStyle = CreateStyles();

        public readonly string Name;
        public readonly int FloorWidth;
        public readonly int FloorHeight;
        readonly List<DungeonTheme> ListTheme;

        DungeonStyle(string Name, int FloorWidth, int FloorHeight, List<DungeonTheme> ListTheme)
        {
            this.Name = Name;
            this.FloorWidth = FloorWidth;
            this.FloorHeight = FloorHeight;
            this.ListTheme = ListTheme;
        }

        static DungeonStyle[] CreateStyles()
        {
            List<DungeonStyle> ListStyle = new List<DungeonStyle>();
            ListStyle.Add(new DungeonStyle(MixedName, MixedCells, MixedCells, DungeonTheme.GetThemes()));
            List<DungeonTheme> ListOnlyTheme = DungeonTheme.GetThemes();
            ListOnlyTheme.AddRange(DungeonTheme.GetOpenThemes());
            foreach (DungeonTheme OnlyTheme in ListOnlyTheme)
            {
                ListStyle.Add(new DungeonStyle(OnlyTheme.Name, OnlyTheme.Architect.FloorWidth, OnlyTheme.Architect.FloorHeight, new List<DungeonTheme>() { OnlyTheme }));
            }

            return ListStyle.ToArray();
        }

        public static List<DungeonStyle> GetStyles()
        {
            return new List<DungeonStyle>(ArrayStyle);
        }

        // What a new dungeon is like, for whoever doesn't choose.
        public static DungeonStyle GetUsualStyle()
        {
            return ArrayStyle[0];
        }

        // The one a dungeon was saved with. The style of a single theme has its name.
        public static DungeonStyle GetNamedStyle(string Name)
        {
            foreach (DungeonStyle Style in ArrayStyle)
            {
                if (Style.Name == Name)
                {
                    return Style;
                }
            }

            return null;
        }

        // The themes of a floor, from where people arrive to where they leave.
        public List<DungeonTheme> GetFloorThemes(int Seed, int Index)
        {
            if (ListTheme.Count == 1)
            {
                return new List<DungeonTheme>(ListTheme);
            }

            List<DungeonTheme> ListOrder = GetOrder(Seed, Index + 2);
            List<DungeonTheme> ListFloorTheme = new List<DungeonTheme>();
            ListFloorTheme.Add(ListOrder[Index]);
            Random Dice = new Random(unchecked(Seed * 49979687 ^ Index * 86028121));
            if (Dice.Next(ThirdThemeEvery) == 0)
            {
                List<DungeonTheme> ListOtherTheme = new List<DungeonTheme>(ListTheme);
                ListOtherTheme.Remove(ListOrder[Index]);
                ListOtherTheme.Remove(ListOrder[Index + 1]);
                ListFloorTheme.Add(ListOtherTheme[Dice.Next(ListOtherTheme.Count)]);
            }

            ListFloorTheme.Add(ListOrder[Index + 1]);
            return ListFloorTheme;
        }

        // What each floor begins with. Every theme comes once before any comes again, and never twice in a row.
        List<DungeonTheme> GetOrder(int Seed, int FloorCount)
        {
            Random Dice = new Random(unchecked(Seed * 32452843));
            List<DungeonTheme> ListOrder = new List<DungeonTheme>();
            while (ListOrder.Count < FloorCount)
            {
                List<DungeonTheme> ListThemeLeft = new List<DungeonTheme>(ListTheme);
                while (ListThemeLeft.Count > 0)
                {
                    int ThemeIndex = Dice.Next(ListThemeLeft.Count);
                    if (ListOrder.Count > 0 && ListThemeLeft[ThemeIndex] == ListOrder[ListOrder.Count - 1])
                    {
                        ThemeIndex = (ThemeIndex + 1) % ListThemeLeft.Count;
                    }

                    ListOrder.Add(ListThemeLeft[ThemeIndex]);
                    ListThemeLeft.RemoveAt(ThemeIndex);
                }
            }

            return ListOrder;
        }
    }
}
