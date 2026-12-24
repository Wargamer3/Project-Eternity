using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// How one of the message windows an event script opens (EdEventInfo.messages, 8 ClsMes) stands and looks: a speech bubble unless the script
    /// says otherwise (_SET_MES_FUKIDASHI), its place (_SET_MES_POS), its tail (_SET_MES_SHIPPO) and its page arrow (_SET_MES_OKURI). The game's
    /// windows are globals: a script's changes last for the scripts after it.
    /// In a dungeon (GameInit) 1 is BtEventMes0 and 2 BtEventMes1, whose taller letters tell the Dark Genie's legend out of a file of their own
    /// (font18). In a town (EdInitMesParam) 0 is EditMes1, the villagers' own messages, 1 EditEventMes1 and 4 EditSystemMes, a framed line shown
    /// at once.
    /// </summary>
    public class DungeonMessageWindowSetting
    {
        public const int WindowCount = 8;
        public const int TalkWindow = 0;
        public const int EventWindow = 1;
        public const int LegendWindow = 2;
        public const int SystemWindow = 4;

        /// <summary>
        /// The dungeon's window 2 messages (dun/message/ww_mes/font18_language.mes).
        /// </summary>
        public const string LegendMessagePath = "dun/message/font18.mes";

        /// <summary>
        /// SetMesFukidashi's styles; any other number is the bubble.
        /// </summary>
        public const int StyleBubble = 0;
        public const int StyleNoBubble = 1;
        public const int StyleSmallDoubleEdge = 2;
        public const int StyleSmallFramed = 3;
        public const int StyleLargeTableEdge = 4;
        public const int StyleLargeBlackEdge = 5;

        private const int SmallLetterWidth = 0xB;
        private const int LargeLetterWidth = 0xD;
        private const int LetterHeight = 0x14;
        private const int DungeonLetterWidth = 12;
        private const int LegendLetterHeight = 24;
        private const int EventRowCount = 4;
        private const int LegendRowCount = 5;
        private const int NarrowColumns = 4;
        private const int FrameMarginX = 0x10;
        private const int FrameMarginY = 0xE;
        private const int AreaX = 0x10;
        private const int AreaY = 0x10;
        private const int AreaWidth = 0x260;
        private const int AreaHeight = 0x1A0;
        private const int PlacesAcross = 3;
        private const int FrameAlpha = 100;

        public GaijiTextStyle TextStyle;
        public bool IsBubble;

        /// <summary>
        /// stay_frame: a window without a bubble in the menus' dark box.
        /// </summary>
        public bool IsFramed;
        public bool IsPageArrowShown;

        /// <summary>
        /// auto_pos: 0 the best of the nine places, 1 to 9 one of them.
        /// </summary>
        public int AutoPlace;
        public bool IsTailOn;
        public int TailLength;
        public int TailHalfWidth;

        /// <summary>
        /// The rows a window without a bubble centres its text in (rows, centre_rows); 0 for a text left at its top.
        /// </summary>
        public int CenteredRowCount;

        public DungeonMessageWindowSetting(GaijiTextStyle TextStyle, int CenteredRowCount)
        {
            this.TextStyle = TextStyle;
            this.CenteredRowCount = CenteredRowCount;
            IsBubble = true;
            IsFramed = false;
            IsPageArrowShown = true;
            AutoPlace = MessageBubble.AutoPlaceBest;
            IsTailOn = true;
            TailLength = MessageBubble.DefaultTailLength;
            TailHalfWidth = MessageBubble.DefaultTailHalfWidth;
        }

        /// <summary>
        /// The dungeon's windows, null where it has none.
        /// </summary>
        public static DungeonMessageWindowSetting[] CreateDungeonWindows()
        {
            DungeonMessageWindowSetting[] ArraySetting = new DungeonMessageWindowSetting[WindowCount];
            ArraySetting[EventWindow] = new DungeonMessageWindowSetting(CreateBubbleStyle(DungeonLetterWidth, LetterHeight), EventRowCount);
            ArraySetting[LegendWindow] = new DungeonMessageWindowSetting(CreateBubbleStyle(DungeonLetterWidth, LegendLetterHeight), LegendRowCount);
            return ArraySetting;
        }

        /// <summary>
        /// The towns' windows, null where they have none.
        /// </summary>
        public static DungeonMessageWindowSetting[] CreateTownWindows()
        {
            DungeonMessageWindowSetting[] ArraySetting = new DungeonMessageWindowSetting[WindowCount];
            ArraySetting[TalkWindow] = new DungeonMessageWindowSetting(CreateBubbleStyle(SmallLetterWidth, LetterHeight), EventRowCount);
            ArraySetting[EventWindow] = new DungeonMessageWindowSetting(CreateBubbleStyle(SmallLetterWidth, LetterHeight), EventRowCount);
            ArraySetting[SystemWindow] = new DungeonMessageWindowSetting(new GaijiTextStyle(SmallLetterWidth, LetterHeight, false, false,
                GaijiTextStyle.Edges.Table, GaijiFont.White), 0);
            ArraySetting[SystemWindow].IsBubble = false;
            ArraySetting[SystemWindow].IsFramed = true;
            ArraySetting[SystemWindow].IsPageArrowShown = false;
            return ArraySetting;
        }

        /// <summary>
        /// The letters of a talk balloon: brown, without an edge.
        /// </summary>
        public static GaijiTextStyle CreateBubbleStyle(int Width, int Height)
        {
            return new GaijiTextStyle(Width, Height, false, false, GaijiTextStyle.Edges.None, GaijiFont.Brown);
        }

        /// <summary>
        /// SetMesFukidashi: the letters, their edge and colour, the bubble or the frame, and the page arrow.
        /// </summary>
        public void SetStyle(int Style)
        {
            IsBubble = false;
            IsPageArrowShown = true;
            switch (Style)
            {
                case StyleNoBubble:
                    IsPageArrowShown = false;
                    break;

                case StyleSmallDoubleEdge:
                    IsFramed = false;
                    TextStyle = new GaijiTextStyle(SmallLetterWidth, LetterHeight, false, false, GaijiTextStyle.Edges.Double, GaijiFont.White);
                    break;

                case StyleSmallFramed:
                    IsFramed = true;
                    IsPageArrowShown = false;
                    TextStyle = new GaijiTextStyle(SmallLetterWidth, LetterHeight, false, false, GaijiTextStyle.Edges.Black, GaijiFont.White);
                    break;

                case StyleLargeTableEdge:
                    IsFramed = false;
                    TextStyle = new GaijiTextStyle(LargeLetterWidth, LetterHeight, false, false, GaijiTextStyle.Edges.Table, GaijiFont.White);
                    break;

                case StyleLargeBlackEdge:
                    IsFramed = false;
                    TextStyle = new GaijiTextStyle(LargeLetterWidth, LetterHeight, false, false, GaijiTextStyle.Edges.Black, GaijiFont.Brown);
                    break;

                default:
                    IsBubble = true;
                    IsFramed = false;
                    TextStyle = CreateBubbleStyle(SmallLetterWidth, LetterHeight);
                    break;
            }
        }

        /// <summary>
        /// The bubble takes the window's letters, place and tail.
        /// </summary>
        public void SetUpBubble(MessageBubble Bubble)
        {
            Bubble.LetterWidth = TextStyle.CharWidth;
            Bubble.LetterHeight = TextStyle.CharHeight;
            Bubble.AutoPlace = AutoPlace;
            Bubble.IsTailOn = IsTailOn;
            Bubble.TailLength = TailLength;
            Bubble.TailHalfWidth = TailHalfWidth;
        }

        /// <summary>
        /// The rows' shift of a text without a bubble, centred in the window's rows.
        /// </summary>
        public int GetRowShift(int TextRows)
        {
            if (IsBubble || CenteredRowCount == 0)
            {
                return 0;
            }

            return TextStyle.CharHeight * (CenteredRowCount - TextRows) >> 1;
        }

        /// <summary>
        /// ClsMes::DrawMesWin: the bubble then its text once it is whole; the text alone; or the text in the dark box, placed by
        /// GetPos_AbsPosSet when a place is forced.
        /// </summary>
        public void Draw(CustomSpriteBatch g, BrightSkyInterface Interface, DungeonEventWindow Window, MessageBubble Bubble)
        {
            int TextX = Bubble.TextX;
            int TextY = Bubble.TextY + GetRowShift(Bubble.TextRows);
            if (IsBubble)
            {
                Bubble.Draw(g);
                if (!Bubble.IsGrown)
                {
                    return;
                }

                if (Bubble.TextColumns < NarrowColumns)
                {
                    TextX += (NarrowColumns - Bubble.TextColumns) * TextStyle.CharWidth >> 1;
                }
            }
            else if (IsFramed)
            {
                int FrameWidth = TextStyle.CharWidth * Bubble.TextColumns + FrameMarginX * 2;
                int FrameHeight = TextStyle.CharHeight * Bubble.TextRows + FrameMarginY * 2;
                int FrameX = TextX - FrameMarginX;
                int FrameY = TextY - FrameMarginY;
                if (AutoPlace > MessageBubble.AutoPlaceBest)
                {
                    FrameX = FishingMessages.GetPlace(AreaX, AreaWidth, FrameWidth, (AutoPlace - 1) % PlacesAcross);
                    FrameY = FishingMessages.GetPlace(AreaY, AreaHeight, FrameHeight, (AutoPlace - 1) / PlacesAcross);
                }

                Interface.DrawWindow(g, FrameX, FrameY, FrameWidth, FrameHeight, FrameAlpha);
                TextX = FrameX + FrameMarginX;
                TextY = FrameY + FrameMarginY;
            }

            Window.DrawText(g, Interface, TextX, TextY, Bubble.TextColumns, Bubble.TextRows, TextStyle);
        }
    }
}
