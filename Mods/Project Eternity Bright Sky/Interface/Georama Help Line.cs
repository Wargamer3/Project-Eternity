using System;
using System.Collections.Generic;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The building mode's help at the bottom of the screen (EdEditMainHelpMes, EdEditBuildHelpMes and EdEditMoveHelpMes, in editsys.bin): the
    /// buttons that open the menu and end building with nothing chosen, the part held and its buttons, or those that move and remove parts. A
    /// second after coming to a town, its button that starts building shows for two (EdWalkToEditMes).
    /// </summary>
    public static class GeoramaHelpLine
    {
        private const int MainHelp = 100;
        private const int MainHelpWalkable = 101;
        private const int WalkHelp = 110;
        private const int BuildHelp = 120;
        private const int MoveHelp = 130;

        /// <summary>
        /// Where each text starts (SystemMesX and SystemMesY).
        /// </summary>
        private const int TextY = 380;
        private const int MainTextX = 100;
        private const int MoveTextX = 230;
        private const int BuildTextX = 40;
        private const int WalkTextX = 40;

        private const int WalkHelpDelay = 60;
        private const int WalkHelpTicks = 120;

        /// <summary>
        /// EdSetHelpMes(120): a window of a set size, the part's name centred in its first 16 characters and the buttons 180 past its start.
        /// </summary>
        private const int BuildWindowX = 24;
        private const int BuildWindowY = 366;
        private const int BuildWindowWidth = 560;
        private const int BuildWindowHeight = 50;
        private const int BuildWindowAlpha = 100;
        private const int BuildButtonOffsetX = 180;
        private const int BuildPaddingColumns = 30;
        private const int BuildNameColumns = 16;

        /// <summary>
        /// A line with its own place (line_pos) is drawn without the lift the others have.
        /// </summary>
        private const int BuildTextY = TextY + GaijiFont.ScreenLift;

        /// <summary>
        /// The gauge at the window's right (EditLoop): the part's copies left out of those the town has, a point for each hundredth, their
        /// count over it.
        /// </summary>
        private const int StockBackX = 458;
        private const int StockBackY = 383;
        private const int StockBackWidth = 104;
        private const int StockBackHeight = 14;
        private const int StockBarX = 460;
        private const int StockBarY = 385;
        private const int StockBarWidth = 100;
        private const int StockBarHeight = 10;

        /// <summary>
        /// The help's number while the editor is in that mode. The main one shows whether the party can walk from the cursor's place.
        /// </summary>
        public static int GetMessageNumber(GeoramaEditor.EditModes Mode, bool CanWalk)
        {
            if (Mode == GeoramaEditor.EditModes.Move)
            {
                return MoveHelp;
            }

            if (Mode == GeoramaEditor.EditModes.Place || Mode == GeoramaEditor.EditModes.Replace)
            {
                return BuildHelp;
            }

            if (CanWalk)
            {
                return MainHelpWalkable;
            }

            return MainHelp;
        }

        /// <summary>
        /// Whether the walking mode's reminder shows that many ticks after the town came up.
        /// </summary>
        public static bool IsWalkHelpShown(int WalkTicks)
        {
            return WalkTicks >= WalkHelpDelay && WalkTicks < WalkHelpDelay + WalkHelpTicks;
        }

        /// <summary>
        /// How far in a line of so many characters, its padding included, starts.
        /// </summary>
        public static int GetNameOffsetX(int ColumnCount, int CharWidth)
        {
            return (Math.Max(0, BuildNameColumns - (ColumnCount - BuildPaddingColumns)) * CharWidth) >> 1;
        }

        /// <summary>
        /// How much of the gauge is full for a part with that many copies placed, 0 for one the town has none of.
        /// </summary>
        public static int GetStockWidth(GeoramaPartState State)
        {
            if (State.Stock <= 0)
            {
                return 0;
            }

            return (State.Stock - State.Placed) * StockBarWidth / State.Stock;
        }

        public static void DrawWalkHelp(CustomSpriteBatch g, BrightSkyInterface Interface, byte[] ArrayMessage)
        {
            FishingMessages.DrawFramed(g, Interface, FishingMessages.Create(ArrayMessage, WalkHelp, string.Empty, new int[0]), WalkTextX, TextY,
                GaijiFont.TownHelpStyle, BrightSkyInterface.FullIntensity);
        }

        public static void Draw(CustomSpriteBatch g, BrightSkyInterface Interface, byte[] ArrayMessage, GeoramaEditor.EditModes Mode, bool CanWalk, string PartName,
            GeoramaPartState HeldState)
        {
            int MessageNumber = GetMessageNumber(Mode, CanWalk);
            DungeonEventMessage Message = FishingMessages.Create(ArrayMessage, MessageNumber, PartName, new int[0]);
            if (Message == null || Message.ListPage.Count == 0)
            {
                return;
            }

            if (MessageNumber == MoveHelp)
            {
                FishingMessages.DrawFramed(g, Interface, Message, MoveTextX, TextY, GaijiFont.TownHelpStyle, BrightSkyInterface.FullIntensity);
                return;
            }

            if (MessageNumber != BuildHelp)
            {
                FishingMessages.DrawFramed(g, Interface, Message, MainTextX, TextY, GaijiFont.TownHelpStyle, BrightSkyInterface.FullIntensity);
                return;
            }

            GaijiTextStyle Style = GaijiFont.TownHelpStyle;
            List<DungeonEventLine> ListLine = Message.ListPage[0];
            Interface.DrawWindow(g, BuildWindowX, BuildWindowY, BuildWindowWidth, BuildWindowHeight, BuildWindowAlpha);
            int ColumnCount = Interface.Font.MeasureWidth(ListLine[0].Text, Style) / Style.CharWidth;
            Interface.DrawText(g, ListLine[0].Text, BuildTextX + GetNameOffsetX(ColumnCount, Style.CharWidth), BuildTextY, Style, BrightSkyInterface.FullIntensity);
            if (ListLine.Count > 1)
            {
                Interface.DrawText(g, ListLine[1].Text, BuildTextX + BuildButtonOffsetX, BuildTextY, Style, BrightSkyInterface.FullIntensity);
            }

            if (HeldState != null && HeldState.Stock > 0)
            {
                DrawStock(g, Interface, HeldState);
            }
        }

        private static void DrawStock(CustomSpriteBatch g, BrightSkyInterface Interface, GeoramaPartState HeldState)
        {
            Interface.FillBox(g, StockBackX, StockBackY, StockBackWidth, StockBackHeight, BrightSkyInterface.GetPlainColor(0x14, 0x14, 0x14, BrightSkyInterface.FullIntensity));
            Interface.FillBox(g, StockBarX, StockBarY, StockBarWidth, StockBarHeight, BrightSkyInterface.GetPlainColor(0x64, 0x64, 0x64, BrightSkyInterface.FullIntensity));
            Interface.FillBox(g, StockBarX, StockBarY, GetStockWidth(HeldState), StockBarHeight,
                BrightSkyInterface.GetPlainColor(0xB4, 0x64, 0x28, BrightSkyInterface.FullIntensity));
            Interface.DrawPartCount(g, StockBarX, StockBarY, HeldState.Stock - HeldState.Placed, HeldState.Stock, BrightSkyInterface.GetAlpha(BrightSkyInterface.FullIntensity));
        }
    }
}
