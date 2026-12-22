using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The building mode's cursor and name window (ParamDraw, EditNameMes): the cursor's picture over the point it stands on, and the name of
    /// the part under it in gold (MES_PRESET_NAME) over a plate that starts at the screen's middle. A name of fewer than 7 characters takes the short plate, the sheet's second.
    /// </summary>
    public static class GeoramaNamePlate
    {
        public const string CursorSheetName = "syst08";
        public const string PlateSheetName = "pnplate";

        /// <summary>
        /// The cursor's 32 by 32 picture stands 10 left of its point and 32 above it.
        /// </summary>
        private const int CursorSize = 32;
        private const int CursorOffsetX = -10;
        private const int CursorOffsetY = -32;

        /// <summary>
        /// The plate's place, its size on the sheet and on the screen, and its alpha on the PS2 scale.
        /// </summary>
        public const int PlateX = 320;
        public const int PlateY = 224;
        public const int PlateWidth = 220;
        public const int PlateHeight = 48;
        public const int PlateAlpha = 0x60;

        /// <summary>
        /// The English values: a name starts 10 in, and half of 10 further for each character it falls short of 12 on the short plate or of
        /// 18 on the long one (nearer the edge past that).
        /// </summary>
        public const int ShortNameLength = 7;
        private const int ShortPlateColumns = 12;
        private const int LongPlateColumns = 18;
        private const int ColumnStep = 10;

        /// <summary>
        /// The name's letters sit 14 below the plate's top with no lift, as a row placed by line_pos has none (GaijiFont.ScreenLift).
        /// </summary>
        private const int TextOffsetY = 14 + GaijiFont.ScreenLift;
        private const int TextAlpha = BrightSkyInterface.FullIntensity;

        /// <summary>
        /// The name the town's messages give a plot, empty for a part without one.
        /// </summary>
        public static string GetPartName(GeoramaGround Ground, int Plot, byte[] ArraySystemMessage)
        {
            if (Plot < 0 || Plot >= Ground.Town.ArrayPartData.Length)
            {
                return string.Empty;
            }

            return AtlaBoard.GetMessageText(ArraySystemMessage, AtlaBoard.MessageBase + AtlaBoard.MessagesPerTown * Ground.Town.TownNumber
                + Ground.GetPlotMessage(Plot));
        }

        /// <summary>
        /// Where a name of so many characters starts, from the plate's left edge.
        /// </summary>
        public static int GetTextOffsetX(int NameLength)
        {
            int Columns = LongPlateColumns;
            if (NameLength < ShortNameLength)
            {
                Columns = ShortPlateColumns;
            }

            return ColumnStep + ((ColumnStep * (Columns - NameLength)) >> 1);
        }

        public static int GetPlateSourceY(int NameLength)
        {
            if (NameLength < ShortNameLength)
            {
                return PlateHeight;
            }

            return 0;
        }

        /// <summary>
        /// The cursor over its point on the screen; nothing for a point behind the camera.
        /// </summary>
        public static void DrawCursor(CustomSpriteBatch g, BrightSkyInterface Interface, Texture2D CursorSheet, Vector3 ScreenPoint)
        {
            if (CursorSheet != null && ScreenPoint.Z < 1f)
            {
                Interface.DrawSprite(g, CursorSheet, (int)ScreenPoint.X + CursorOffsetX, (int)ScreenPoint.Y + CursorOffsetY, 0, 0, CursorSize, CursorSize);
            }
        }

        public static void Draw(CustomSpriteBatch g, BrightSkyInterface Interface, Texture2D PlateSheet, string Name)
        {
            GaijiTextStyle Style = GaijiFont.MenuNameStyle;
            int NameLength = Interface.Font.MeasureWidth(Name, Style) / Style.CharWidth;
            if (NameLength <= 0)
            {
                return;
            }

            if (PlateSheet != null)
            {
                Interface.DrawSprite(g, PlateSheet, PlateX, PlateY, 0, GetPlateSourceY(NameLength), PlateWidth, PlateHeight,
                    BrightSkyInterface.GetAlpha(PlateAlpha));
            }

            Interface.DrawText(g, Name, PlateX + GetTextOffsetX(NameLength), PlateY + TextOffsetY, Style, TextAlpha);
        }
    }
}
