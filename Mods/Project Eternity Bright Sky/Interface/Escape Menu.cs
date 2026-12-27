using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The Leave dungeon page of the dungeon menu (MENU_MOVE_DUNGEON_ESCAPE in MenuMoveKey and DrawMenuMove). It asks whether to leave, the
    /// question depending on how (EscapeDungeonMode): free once no monster is left on the floor, else with an Escape Powder, else for half
    /// the money. Up or Down moves between Yes and No, No first; Yes leaves, No or Cancel go back to the icon bar. The money plate and the
    /// count of Escape Powder show at the bottom left.
    /// </summary>
    public class EscapeMenu
    {
        public enum EscapeModes { Pay, Powder, Free }

        public enum PageResults { None, Leave, Back }

        public const int YesRow = 0;
        public const int NoRow = 1;

        private const int RowHeight = 0x1C;
        private const int CursorX = 0xF6;
        private const int CursorTop = 0xD2;
        private const int OpeningCursorTop = 174;
        private const int OpeningRowHeight = 26;
        private const float CursorEase = 4f;
        private const int BracketWidth = 98;
        private const int BracketHeight = 0x1A;
        private const int YesNoX = 0x118;
        private const int YesNoY = 0xDC;
        private const int YesNoWidth = 0x60;
        private const int YesNoHeight = 0x20;
        private const int QuestionCenterX = 0x140;
        private const int QuestionShiftX = 0xA;
        private const int QuestionY = 0x7E;
        private const int TownQuestionY = 0x92;
        private const int TownYesNoY = 0xD8;
        private const int QuestionRows = 3;
        private const int QuestionFrameX = 16;
        private const int QuestionFrameY = 14;
        private const int PanelX = 0x32;
        private const int PanelY = 0x140;
        private const float PanelColumns = 9f;
        private const float PanelRows = 1f;
        private const int CountDigitWidth = 12;
        private const int CountDigitHeight = 18;
        private const int CountDigitV = 158;
        private const int CountDigitOverlap = 2;

        //allmenu.mes 0x131, 0x130 and 0x12F, with their colour codes as GaijiFont's marks.
        private const string PayQuestion = "No ~4Escape Powder~0.\nDefeat all monsters,\nOr ask Fairy King to \nescape?~4(leave 1/2 the $)~0";
        private const string PowderQuestion = "Mind Connect\nhindered by monster.\nUse ~4EscapePowder~0?";
        private const string FreeQuestion = "No sign of monsters.\nMind Connect to Fairy\nKing & leave?";
        private const string PowderFirstLine = "Escape";
        private const string PowderSecondLine = "Powder";

        private readonly BrightSkyInterface Interface;
        private readonly PlayerPad Pad;
        private readonly ItemPack Pack;
        private readonly Item EscapePowder;

        private DungeonPlayer Player;
        private int MonsterCount;
        private int BracketPhase;

        /// <summary>
        /// The town's Move page asking a yes/no question instead (MENU_MOVE_INTERIOR_OUT, "Go outside the building?"): no cost, no powder panel,
        /// its question 2 higher (0x92) and the plates 4 higher (0xD8); null on the dungeon's page.
        /// </summary>
        private string TownQuestion;

        public int Row;
        public Vector2 CursorPosition;

        /// <summary>
        /// EscapePowder is the item the page counts and spends; without one, leaving costs half the money unless the floor is clear.
        /// </summary>
        public EscapeMenu(BrightSkyInterface Interface, PlayerPad Pad, ItemPack Pack, Item EscapePowder)
        {
            this.Pad = Pad;
            this.Interface = Interface;
            this.Pack = Pack;
            this.EscapePowder = EscapePowder;
            Row = NoRow;
            CursorPosition = Vector2.Zero;
        }

        /// <summary>
        /// InitMenuMove: the hand starts where the icon bar left it, at the height of row No in the game's opening layout.
        /// </summary>
        public void Open(DungeonPlayer Player, int MonsterCount, Vector2 StartCursor)
        {
            this.Player = Player;
            this.MonsterCount = MonsterCount;
            TownQuestion = null;
            Row = NoRow;
            CursorPosition = new Vector2(StartCursor.X, Row * OpeningRowHeight + OpeningCursorTop);
        }

        /// <summary>
        /// InitMenuMove for the town's yes/no pages: the question, the hand on No.
        /// </summary>
        public void OpenTownQuestion(DungeonPlayer Player, string Question, Vector2 StartCursor)
        {
            Open(Player, 0, StartCursor);
            TownQuestion = Question;
        }

        /// <summary>
        /// EscapeDungeonMode: free when no monster is left, else with Escape Powder when some is carried, else for half the money.
        /// </summary>
        public static EscapeModes GetMode(int MonsterCount, int PowderCount)
        {
            if (MonsterCount <= 0)
            {
                return EscapeModes.Free;
            }

            if (PowderCount > 0)
            {
                return EscapeModes.Powder;
            }

            return EscapeModes.Pay;
        }

        /// <summary>
        /// Leaving for money keeps the half the money rounds up to (money - money / 2).
        /// </summary>
        public static int GetMoneyAfterPaying(int Money)
        {
            return Money - (Money >> 1);
        }

        public EscapeModes Mode
        {
            get
            {
                return GetMode(MonsterCount, GetPowderCount());
            }
        }

        private int GetPowderCount()
        {
            if (EscapePowder == null)
            {
                return 0;
            }

            return Pack.CountItem(EscapePowder);
        }

        /// <summary>
        /// The game finds a powder in the quick-use slots too, but LostItem only takes one from the pack's cells: a powder held only in a
        /// quick-use slot lets Toan leave without spending it.
        /// </summary>
        public PageResults Update()
        {
            int PreviousRow = Row;
            if (Pad.InputUpPressed() || Pad.InputDownPressed())
            {
                if (Row != YesRow)
                {
                    Row = YesRow;
                }
                else
                {
                    Row = NoRow;
                }
            }

            PageResults Result = PageResults.None;
            if (Pad.InputConfirmPressed())
            {
                if (Row == YesRow && TownQuestion != null)
                {
                    Player.Sounds.Play(DungeonSoundNumbers.MenuConfirm);
                    return PageResults.Leave;
                }

                if (Row == YesRow)
                {
                    switch (Mode)
                    {
                        case EscapeModes.Powder:
                            Pack.LoseItem(EscapePowder);
                            break;

                        case EscapeModes.Pay:
                            Player.Money = GetMoneyAfterPaying(Player.Money);
                            break;
                    }

                    Player.Sounds.Play(DungeonSoundNumbers.MenuConfirm);
                    return PageResults.Leave;
                }

                Player.Sounds.Play(DungeonSoundNumbers.MenuRefuse);
                return PageResults.Back;
            }

            if (PreviousRow != Row)
            {
                Player.Sounds.Play(DungeonSoundNumbers.MenuCursor);
            }

            if (Pad.InputCancelPressed())
            {
                Player.Sounds.Play(DungeonSoundNumbers.MenuRefuse);
                Result = PageResults.Back;
            }

            return Result;
        }

        /// <summary>
        /// The hand eases a quarter of the way to its row each frame, whether the page is opening, asking or closing.
        /// </summary>
        public void UpdateCursor()
        {
            Vector2 Target = new Vector2(CursorX, Row * RowHeight + CursorTop);
            CursorPosition += (Target - CursorPosition) / CursorEase;
        }

        /// <summary>
        /// Alpha fades the page in as it opens and out as it closes. The brackets and the hand only show while it asks.
        /// </summary>
        public void Draw(CustomSpriteBatch g, int Alpha, bool IsAsking, int VibeTicks)
        {
            int PlateY = YesNoY;
            if (TownQuestion == null)
            {
                DrawPowderPanel(g, Alpha);
            }
            else
            {
                PlateY = TownYesNoY;
            }

            DrawQuestion(g, Alpha);

            Color PlateColor = BrightSkyInterface.GetAlpha(Alpha);
            Interface.DrawSprite(g, Interface.BattleStatusSheet, YesNoX, PlateY, 0, 0, YesNoWidth, YesNoHeight, PlateColor);
            Interface.DrawSprite(g, Interface.BattleStatusSheet, YesNoX, PlateY + RowHeight, 0, YesNoHeight, YesNoWidth, YesNoHeight, PlateColor);

            if (!IsAsking)
            {
                return;
            }

            Interface.DrawMenuBrackets(g, CursorX + 0x1A, Row * RowHeight + CursorTop - 2, BracketWidth, BracketHeight, BracketPhase, BrightSkyInterface.FullIntensity);
            BracketPhase = (BracketPhase + 1) % BrightSkyInterface.BracketCycle;
            Interface.DrawHand(g, (int)CursorPosition.X, (int)CursorPosition.Y, VibeTicks, BrightSkyInterface.PointingHandU);
        }

        /// <summary>
        /// CommonMenuMes3 in its own frame: its text starts at 0x140 - char_width / 2 - width / 2 + 10, 0x7E, its lines centred in 3 rows.
        /// </summary>
        private void DrawQuestion(CustomSpriteBatch g, int Alpha)
        {
            string Question = PayQuestion;
            int Top = QuestionY;
            if (TownQuestion != null)
            {
                Question = TownQuestion;
                Top = TownQuestionY;
            }
            else
            {
                switch (Mode)
                {
                    case EscapeModes.Powder:
                        Question = PowderQuestion;
                        break;

                    case EscapeModes.Free:
                        Question = FreeQuestion;
                        break;
                }
            }

            GaijiTextStyle Style = GaijiFont.MenuStyle;
            int LineCount = Question.Split('\n').Length;
            int QuestionWidth = Interface.Font.MeasureWidth(Question, Style);
            int QuestionX = QuestionCenterX - Style.CharWidth / 2 - QuestionWidth / 2 + QuestionShiftX;
            int TextY = Top + Style.CharHeight * (QuestionRows - LineCount) / 2;
            Interface.DrawWindow(g, QuestionX - QuestionFrameX, TextY - QuestionFrameY, QuestionWidth + QuestionFrameX * 2,
                LineCount * Style.CharHeight + QuestionFrameY * 2, Alpha * 100 / BrightSkyInterface.FullIntensity);

            Interface.DrawText(g, Question, QuestionX, TextY, Style, Alpha);
        }

        /// <summary>
        /// DrawEscapeItem: a help window with the money plate above it, the Escape Powder's icon, its name on two lines and how many are carried.
        /// </summary>
        private void DrawPowderPanel(CustomSpriteBatch g, int Alpha)
        {
            Interface.DrawHelpWindow(g, PanelX, PanelY, PanelColumns, PanelRows, Alpha);
            Interface.DrawMoneyBoard(g, PanelX, PanelY - 0x1E, Player.Money, Alpha);

            int RowY = PanelY + 0x10;
            if (EscapePowder != null && EscapePowder.IconIndex >= 0)
            {
                int IconIndex = EscapePowder.IconIndex;
                Interface.DrawSprite(g, Interface.ItemIconSheet, PanelX + 0x14, RowY, (IconIndex % BrightSkyInterface.IconsPerRow) * BrightSkyInterface.IconSize,
                    (IconIndex / BrightSkyInterface.IconsPerRow) * BrightSkyInterface.IconSize, BrightSkyInterface.IconSize, BrightSkyInterface.IconSize,
                    BrightSkyInterface.GetAlpha(Alpha));
            }

            Interface.DrawSprite(g, Interface.BattleStatusSheet, PanelX + 0x86, RowY + 8, 0x60, 0x58, 0x10, 0x10, BrightSkyInterface.GetAlpha(Alpha));
            int Count = GetPowderCount();
            int NumberX = PanelX + 0xA2 + Count.ToString().Length * 6;
            Interface.DrawNumber(g, Interface.StayFrameSheet, Count, NumberX + CountDigitOverlap, RowY + 8, 0, CountDigitV, CountDigitWidth, CountDigitHeight,
                CountDigitOverlap, BrightSkyInterface.GetAlpha(Alpha));

            //CommonMenuMes1's line_pos puts each line itself, without the 3 pixel lift of laid out text.
            Interface.DrawText(g, PowderFirstLine, PanelX + 0x38, RowY - 4 + GaijiFont.ScreenLift, GaijiFont.MenuStyle, Alpha);
            Interface.DrawText(g, PowderSecondLine, PanelX + 0x3C, RowY + 0x10 + GaijiFont.ScreenLift, GaijiFont.MenuStyle, Alpha);
        }
    }
}
