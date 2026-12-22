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

        public static void DrawWalkHelp(CustomSpriteBatch g, BrightSkyInterface Interface, byte[] ArrayMessage)
        {
            FishingMessages.DrawFramed(g, Interface, FishingMessages.Create(ArrayMessage, WalkHelp, string.Empty, new int[0]), WalkTextX, TextY,
                BrightSkyInterface.FullIntensity);
        }

        public static void Draw(CustomSpriteBatch g, BrightSkyInterface Interface, byte[] ArrayMessage, GeoramaEditor.EditModes Mode, bool CanWalk, string PartName)
        {
            int MessageNumber = GetMessageNumber(Mode, CanWalk);
            DungeonEventMessage Message = FishingMessages.Create(ArrayMessage, MessageNumber, PartName, new int[0]);
            if (Message == null || Message.ListPage.Count == 0)
            {
                return;
            }

            if (MessageNumber == MoveHelp)
            {
                FishingMessages.DrawFramed(g, Interface, Message, MoveTextX, TextY, BrightSkyInterface.FullIntensity);
                return;
            }

            if (MessageNumber != BuildHelp)
            {
                FishingMessages.DrawFramed(g, Interface, Message, MainTextX, TextY, BrightSkyInterface.FullIntensity);
                return;
            }

            GaijiTextStyle Style = GaijiFont.MenuStyle;
            List<DungeonEventLine> ListLine = Message.ListPage[0];
            Interface.DrawWindow(g, BuildWindowX, BuildWindowY, BuildWindowWidth, BuildWindowHeight, BuildWindowAlpha);
            int ColumnCount = Interface.Font.MeasureWidth(ListLine[0].Text, Style) / Style.CharWidth;
            Interface.DrawText(g, ListLine[0].Text, BuildTextX + GetNameOffsetX(ColumnCount, Style.CharWidth), TextY, Style, BrightSkyInterface.FullIntensity);
            if (ListLine.Count > 1)
            {
                Interface.DrawText(g, ListLine[1].Text, BuildTextX + BuildButtonOffsetX, TextY, Style, BrightSkyInterface.FullIntensity);
            }
        }
    }
}
