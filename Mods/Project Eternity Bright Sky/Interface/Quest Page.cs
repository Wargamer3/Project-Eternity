using System;
using System.Collections.Generic;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The notebook of the villagers' quests (VillagerQuests) in the menu: who asked for what and how far it is, two lines a villager, the quests that wait
    /// for their reward first. Cross or Circle closes it.
    /// </summary>
    public class QuestPage
    {
        private enum PageStates { Closed, Open, Closing }

        private const string EmptyText = "No quest for now. Ask the villagers whether they have any work for you.";
        private const int WindowX = 40;
        private const int WindowY = 78;
        private const int WindowWidth = 560;
        private const int WindowMarginX = 18;
        private const int WindowMarginY = 14;
        private const int LineIndent = 20;
        private const int EntryGap = 6;
        private const int FadeStep = 9;
        private const int WindowAlpha = 100;

        private readonly BrightSkyInterface Interface;
        private readonly List<string> ListLine;
        private readonly List<bool> ListIsTitle;
        private PageStates State;
        private int Alpha;
        public int SoundToPlay;

        public QuestPage(BrightSkyInterface Interface)
        {
            this.Interface = Interface;
            ListLine = new List<string>();
            ListIsTitle = new List<bool>();
            State = PageStates.Closed;
            Alpha = 0;
            SoundToPlay = SaveBoardMenu.NoSound;
        }

        public bool IsClosing
        {
            get
            {
                return State != PageStates.Open;
            }
        }

        /// <summary>
        /// Shows these quests, each a villager and what he asked for.
        /// </summary>
        public void Open(List<VillagerQuestEntry> ListEntry)
        {
            ListLine.Clear();
            ListIsTitle.Clear();
            foreach (VillagerQuestEntry ActiveEntry in ListEntry)
            {
                ListLine.Add(ActiveEntry.VillagerName);
                ListIsTitle.Add(true);
                AddLines(ActiveEntry.Text);
            }

            if (ListEntry.Count == 0)
            {
                AddLines(EmptyText);
            }

            State = PageStates.Open;
            Alpha = 0;
            SoundToPlay = SaveBoardMenu.NoSound;
        }

        private void AddLines(string Text)
        {
            foreach (string FittedLine in Interface.Font.FitToWidth(Text, WindowWidth - WindowMarginX * 2 - LineIndent, GaijiFont.MenuStyle))
            {
                ListLine.Add(FittedLine);
                ListIsTitle.Add(false);
            }
        }

        public void Update(int PadBits)
        {
            if (State == PageStates.Closing)
            {
                Alpha = Math.Max(0, Alpha - FadeStep);
                return;
            }

            Alpha = Math.Min(BrightSkyInterface.FullIntensity, Alpha + FadeStep);
            if ((PadBits & (ShopBoardMenu.PadCross | ShopBoardMenu.PadCircle)) != 0)
            {
                State = PageStates.Closing;
                SoundToPlay = DungeonSoundNumbers.MenuRefuse;
            }
        }

        public void Draw(CustomSpriteBatch g)
        {
            if (Alpha <= 0)
            {
                return;
            }

            int LineHeight = GaijiFont.MenuStyle.CharHeight;
            int TextHeight = 0;
            for (int L = 0; L < ListLine.Count; ++L)
            {
                TextHeight += LineHeight + GetGap(L);
            }

            Interface.DrawWindow(g, WindowX, WindowY, WindowWidth, TextHeight + WindowMarginY * 2, Alpha * WindowAlpha / BrightSkyInterface.FullIntensity);
            int Y = WindowY + WindowMarginY;
            for (int L = 0; L < ListLine.Count; ++L)
            {
                Y += GetGap(L);
                int X = WindowX + WindowMarginX;
                GaijiTextStyle Style = GaijiFont.MenuNameStyle;
                if (!ListIsTitle[L])
                {
                    X += LineIndent;
                    Style = GaijiFont.MenuStyle;
                }

                Interface.DrawText(g, ListLine[L], X, Y, Style, Alpha);
                Y += LineHeight;
            }
        }

        /// <summary>
        /// The room above a villager's name, but the first's.
        /// </summary>
        private int GetGap(int Line)
        {
            if (Line > 0 && ListIsTitle[Line])
            {
                return EntryGap;
            }

            return 0;
        }
    }
}
