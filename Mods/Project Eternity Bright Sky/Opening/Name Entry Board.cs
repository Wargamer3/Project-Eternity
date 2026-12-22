using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The pictures of the name board (NameEnterDraw, DrawCharaNameUp and DrawNameTemplete in game/battle_globals.cpp): the character's face and
    /// title over the name's ten places, the keyboard with its tabs, the hand, and the windows, all from the texels of nametemp.
    /// </summary>
    public class NameEntryBoard
    {
        private const int FirstTitleMessage = 0x3C;
        private const int KeyHelpMessage = 0;
        private const int FirstHelpMessage = 100;
        private const int ConfirmMessage = 91;
        private const int EmptyNoticeMessage = 95;
        private const int NoMessage = -1;
        private const int Full = BrightSkyInterface.FullIntensity;
        private const int Dimmed = 0x38;
        private const int WindowShade = 0x64;
        private const int ShadowShare = 0x50;
        private const int ShadowShift = 7;

        private const int LetterSize = 22;
        private const int LettersPerRow = 10;
        private const int FirstSymbolCell = 52;
        private const int KeyWidth = 34;
        private const int SymbolKeyWidth = 38;
        private const int KeyHeight = 26;

        private const int FaceSize = 106;
        private const int DrawnFaceSize = 88;
        private const int FacesPerColumn = 3;

        private const int TopX = 0x3E;
        private const int TopY = 0x36;
        private const int KeyboardX = 0x42;
        private const int KeyboardY = 0x9E;
        private const int TitleY = 82;
        private const float TitleCentre = 290f;
        private const float TitleLetterWidth = 12f;

        private const int NameWindowPiece = 24;
        private const float NameWindowColumns = 8.6f;

        private const int FrameCycle = 29;
        private const float FrameInset = 0.1f;
        private const int FrameCorner = 12;
        private const int FrameCornerTexels = 16;
        private const int NameFrameSize = 30;
        private const int KeyFrameSize = 0x1C;
        private const int ArrowCycle = 31;
        private const int ArrowDelay = 15;
        private const double ArrowRate = 0.20943952;
        private const double ArrowSway = 4.0;

        private const int UpperTabV = 0x148;
        private const int LowerTabV = 0x160;
        private const int TabHeight = 0x18;
        private const int OkTabHeight = 0x28;
        private const int LowerTabDrop = 27;
        private const int HandSize = 0x20;

        /// <summary>
        /// The tabs' places and widths in the US keyboard, by their numbers.
        /// </summary>
        private static readonly int[] ArrayTabX = { 0, 0, 40, 223, 303, 384, 40, 74, 111, 168, 223 };
        private static readonly int[] ArrayTabWidth = { 0, 0, 176, 75, 74, 70, 24, 24, 48, 48, 112 };

        private static readonly GaijiTextStyle BoardStyle = new GaijiTextStyle(11, 20, true, false, GaijiTextStyle.Edges.Double, GaijiFont.White);

        private readonly BrightSkyInterface Interface;
        private readonly NameEntry Entry;
        private readonly Texture2D BoardSheet;
        private readonly Texture2D FaceSheet;
        private readonly Texture2D LetterSheet;
        private readonly Texture2D WindowSheet;
        private readonly byte[] ArrayMessageFile;
        private readonly string[] ArrayCharacterName;
        private readonly OpeningText TitleText;
        private readonly OpeningText KeyHelpText;
        private OpeningText WindowText;
        private int WindowMessage;

        /// <summary>
        /// ArrayHelpFile holds the board's own messages (nameregi.bin), ArrayMessageFile its windows' (nameregi2.bin), ArraySystemMessage the
        /// characters' titles.
        /// </summary>
        public NameEntryBoard(BrightSkyInterface Interface, NameEntry Entry, Texture2D BoardSheet, Texture2D FaceSheet, Texture2D LetterSheet, Texture2D WindowSheet,
            byte[] ArrayHelpFile, byte[] ArrayMessageFile, byte[] ArraySystemMessage, string[] ArrayCharacterName)
        {
            this.Interface = Interface;
            this.Entry = Entry;
            this.BoardSheet = BoardSheet;
            this.FaceSheet = FaceSheet;
            this.LetterSheet = LetterSheet;
            this.WindowSheet = WindowSheet;
            this.ArrayMessageFile = ArrayMessageFile;
            this.ArrayCharacterName = ArrayCharacterName;
            TitleText = new OpeningText(Interface, ArraySystemMessage, FirstTitleMessage + Entry.CharacterNumber, ArrayCharacterName, BoardStyle);
            KeyHelpText = new OpeningText(Interface, ArrayHelpFile, KeyHelpMessage, ArrayCharacterName, BoardStyle);
            WindowText = null;
            WindowMessage = NoMessage;
        }

        /// <summary>
        /// Whether every picture is there.
        /// </summary>
        public bool IsLoaded
        {
            get
            {
                return BoardSheet != null && FaceSheet != null && LetterSheet != null && WindowSheet != null;
            }
        }

        public void Draw(CustomSpriteBatch g)
        {
            if (!IsLoaded)
            {
                return;
            }

            int Alpha = Entry.Alpha;
            int Brightness = Full;
            if (Entry.IsWindowOpen)
            {
                Brightness = Dimmed;
            }

            DrawPiece(g, new Rectangle(0x30, 0x21, 0x3C, 0x27), 0x1C0, 0x100, 0x3C, 0x28, Full, Alpha);
            DrawPiece(g, new Rectangle(0x6E, 0x24, 0xAE, 0x1F), 0xC0, 0x178, 0xAE, 0x20, Full, Alpha);
            DrawTop(g, Alpha);
            DrawKeyboard(g, Brightness, Alpha);
            bool IsFading = Entry.State == NameEntry.States.FadeIn || Entry.State == NameEntry.States.FadeOut;
            if (!IsFading)
            {
                DrawHand(g, Brightness, Alpha);
            }

            DrawPiece(g, new Rectangle(0x1A3, 0x46, 0xB8, 0x51), 0, 0x178, 0xC0, 0x61, WindowShade, Alpha);
            KeyHelpText.Draw(g, Interface, 0x1B6, 0x58, 2, Alpha);
            DrawWindow(g, Alpha);
            if (Entry.Cover > 0)
            {
                Interface.FillBox(g, 0, 0, BrightSkyInterface.ScreenWidth, BrightSkyInterface.ScreenHeight, BrightSkyInterface.GetColor(0, 0, 0, Entry.Cover));
            }
        }

        private void DrawPiece(CustomSpriteBatch g, Rectangle Target, int U, int V, int Width, int Height, int Brightness, int Alpha)
        {
            Interface.DrawStretchedSprite(g, BoardSheet, Target, U, V, Width, Height, BrightSkyInterface.GetColor(Brightness, Brightness, Brightness, Alpha));
        }

        /// <summary>
        /// DrawCharaNameUp.
        /// </summary>
        private void DrawTop(CustomSpriteBatch g, int Alpha)
        {
            int Left = TopX - 2;
            int Top = TopY + 14;
            Rectangle Face = new Rectangle(Left, Top, DrawnFaceSize, DrawnFaceSize);
            Interface.DrawStretchedSprite(g, FaceSheet, Face, Entry.CharacterNumber / FacesPerColumn * FaceSize, Entry.CharacterNumber % FacesPerColumn * FaceSize,
                FaceSize, FaceSize, BrightSkyInterface.GetAlpha(Alpha));
            DrawNameWindow(g, Left + 102, Top + 16, Alpha);
            DrawPiece(g, new Rectangle(Left + 97, Top + 16, 26, 23), 0, 256, 26, 24, Full, Alpha);
            DrawPiece(g, new Rectangle(Left + 123, Top + 16, 210, 23), 26, 256, 172, 24, Full, Alpha);
            DrawPiece(g, new Rectangle(Left + 333, Top + 16, 26, 23), 198, 256, 26, 24, Full, Alpha);
            int TitleX = (int)(TitleCentre - TitleLetterWidth * TitleText.LetterCount / 2f);
            TitleText.Draw(g, Interface, TitleX, TitleY, 1, Alpha);
            if (!Entry.IsWindowOpen)
            {
                DrawPiece(g, new Rectangle(Left + 89, Top + 25, 24, 24), 24, 472, 24, 24, Full, Alpha);
                DrawPiece(g, new Rectangle(Left + 331, Top + 25, 24, 24), 49, 472, 24, 24, Full, Alpha);
            }

            int WrittenLength = CharacterNameLetters.NameLength;
            if (Entry.Area == NameEntry.Areas.Confirm)
            {
                WrittenLength = Entry.GetWrittenLength();
            }

            for (int C = 0; C < CharacterNameLetters.NameLength; ++C)
            {
                int Code = Entry.GetCode(C);
                if (Code == CharacterNameLetters.NoLetter)
                {
                    Code = CharacterNameLetters.BlankCode;
                }

                DrawLetter(g, Code - CharacterNameLetters.FirstCode, TopX + 120 + C * LetterSize, TopY + 58, Full, Alpha);
                int LineBrightness = Full;
                if (C >= WrittenLength)
                {
                    LineBrightness = Dimmed;
                }

                DrawPiece(g, new Rectangle(TopX + 122 + C * LetterSize, TopY + 82, 18, 2), 470, 328, 18, 2, LineBrightness, Alpha);
            }

            if (!Entry.IsWindowOpen && Entry.State != NameEntry.States.FadeIn && Entry.State != NameEntry.States.FadeOut)
            {
                int Place = Math.Min(Entry.NamePosition, CharacterNameLetters.NameLength - 1);
                int FrameX = TopX + 110 + Place * LetterSize;
                int FrameY = TopY + 48;
                DrawFrame(g, FrameX, FrameY, NameFrameSize, Full, Alpha);
                int ArrowY = FrameY - 20 + (int)(ArrowSway * Math.Sin(ArrowRate * ((Entry.Frame - ArrowDelay) % ArrowCycle)));
                DrawPiece(g, new Rectangle(FrameX + 20, ArrowY, 24, 24), 488, 328, 24, 24, Full, Alpha);
            }
        }

        /// <summary>
        /// DrawMenuHelpWindow: nine pieces of 24 texels, the middle ones stretched.
        /// </summary>
        private void DrawNameWindow(CustomSpriteBatch g, int X, int Y, int Alpha)
        {
            Color WindowColor = BrightSkyInterface.GetAlpha(Alpha);
            int MiddleWidth = (int)(NameWindowPiece * NameWindowColumns);
            int PieceY = Y;
            for (int R = 0; R < 3; ++R)
            {
                int V = R * NameWindowPiece;
                // Style -1: the top left corner without the window's sign, which stands on the first two.
                int CornerU = NameWindowPiece;
                if (R == 0)
                {
                    CornerU = 2 * NameWindowPiece;
                }

                Interface.DrawStretchedSprite(g, WindowSheet, new Rectangle(X, PieceY, NameWindowPiece, NameWindowPiece), CornerU, V, NameWindowPiece, NameWindowPiece,
                    WindowColor);
                Interface.DrawStretchedSprite(g, WindowSheet, new Rectangle(X + NameWindowPiece, PieceY, MiddleWidth, NameWindowPiece), 2 * NameWindowPiece, V,
                    NameWindowPiece, NameWindowPiece, WindowColor);
                Interface.DrawStretchedSprite(g, WindowSheet, new Rectangle(X + NameWindowPiece + MiddleWidth, PieceY, NameWindowPiece, NameWindowPiece),
                    3 * NameWindowPiece, V, NameWindowPiece, NameWindowPiece, WindowColor);
                PieceY += NameWindowPiece;
            }
        }

        /// <summary>
        /// A letter of the alphabet picture. The keys' are 23 texels high in the game, whose half height frame never reaches the last one, the
        /// first of the letter below.
        /// </summary>
        private void DrawLetter(CustomSpriteBatch g, int Cell, int X, int Y, int Brightness, int Alpha)
        {
            Interface.DrawStretchedSprite(g, LetterSheet, new Rectangle(X, Y, LetterSize, LetterSize), Cell % LettersPerRow * LetterSize, Cell / LettersPerRow * LetterSize,
                LetterSize, LetterSize, BrightSkyInterface.GetColor(Brightness, Brightness, Brightness, Alpha));
        }

        /// <summary>
        /// DrawNameRegiWaku: four corners that draw in as the frames pass.
        /// </summary>
        private void DrawFrame(CustomSpriteBatch g, int X, int Y, int Size, int Brightness, int Alpha)
        {
            float Inset = FrameInset * (Entry.Frame % FrameCycle);
            int Left = (int)(X + Inset);
            int Top = (int)(Y + Inset);
            int Right = (int)(X + Size - Inset);
            int Bottom = (int)(Y + Size - Inset);
            DrawPiece(g, new Rectangle(Left, Top, FrameCorner, FrameCorner), 480, 296, FrameCornerTexels, FrameCornerTexels, Brightness, Alpha);
            DrawPiece(g, new Rectangle(Right, Top, FrameCorner, FrameCorner), 496, 296, FrameCornerTexels, FrameCornerTexels, Brightness, Alpha);
            DrawPiece(g, new Rectangle(Left, Bottom, FrameCorner, FrameCorner), 480, 312, FrameCornerTexels, FrameCornerTexels, Brightness, Alpha);
            DrawPiece(g, new Rectangle(Right, Bottom, FrameCorner, FrameCorner), 496, 312, FrameCornerTexels, FrameCornerTexels, Brightness, Alpha);
        }

        /// <summary>
        /// DrawNameTemplete.
        /// </summary>
        private void DrawKeyboard(CustomSpriteBatch g, int Brightness, int Alpha)
        {
            DrawPiece(g, new Rectangle(KeyboardX, KeyboardY, 0x200, 0x100), 0, 0, 0x200, 0x100, Brightness, Alpha);
            if (Entry.State == NameEntry.States.TabFlash)
            {
                DrawTab(g, Entry.PushedTab, Brightness, Alpha);
            }

            DrawTab(g, (int)Entry.Keyboard, Brightness, Alpha);
            int KeyX = KeyboardX + 0x38;
            int KeyY = KeyboardY + 0x54;
            int KeyCount = Entry.KeysPerRow * NameEntry.KeyRows;
            int ShadowAlpha = (Alpha * ShadowShare) >> ShadowShift;
            for (int K = 0; K < KeyCount; ++K)
            {
                int Column = K % Entry.KeysPerRow;
                int Row = K / Entry.KeysPerRow;
                if (Entry.Keyboard == NameEntry.Keyboards.Alphabet)
                {
                    int X = KeyX - 0xE + Column * KeyWidth;
                    int Y = KeyY + Row * KeyHeight;
                    DrawLetter(g, K, X + 1, Y + 1, 0, ShadowAlpha);
                    DrawLetter(g, K, X, Y, Brightness, Alpha);
                }
                else
                {
                    DrawLetter(g, FirstSymbolCell + NameEntry.GetKeySymbol(K), KeyX + Column * SymbolKeyWidth, KeyY + Row * KeyHeight, Brightness, Alpha);
                }
            }
        }

        /// <summary>
        /// A tab lit, over its own place on the board.
        /// </summary>
        private void DrawTab(CustomSpriteBatch g, int Tab, int Brightness, int Alpha)
        {
            int FirstTab = 0;
            int V = UpperTabV;
            int Y = KeyboardY + 6;
            if (Tab >= NameEntry.TabLeft)
            {
                FirstTab = NameEntry.TabLeft;
                V = LowerTabV;
                Y += LowerTabDrop;
            }

            int Height = TabHeight;
            if (Tab == NameEntry.TabOk)
            {
                Y += 4;
                Height = OkTabHeight;
            }

            int U = 0;
            for (int T = FirstTab; T < Tab; ++T)
            {
                U += ArrayTabWidth[T];
            }

            DrawPiece(g, new Rectangle(KeyboardX + ArrayTabX[Tab], Y, ArrayTabWidth[Tab], Height), U, V, ArrayTabWidth[Tab], Height, Brightness, Alpha);
        }

        private void DrawHand(CustomSpriteBatch g, int Brightness, int Alpha)
        {
            if (Entry.IsKeyFramed)
            {
                DrawFrame(g, (int)(16f + Entry.HandTargetX), (int)(Entry.HandTargetY - 6f), KeyFrameSize, Brightness, Alpha);
            }

            if (Entry.Area == NameEntry.Areas.EmptyNotice)
            {
                return;
            }

            DrawPiece(g, new Rectangle((int)(2f + Entry.HandX), (int)(2f + Entry.HandY), HandSize, HandSize), 0x1C0, 0x128, HandSize, HandSize, 0,
                (Alpha * ShadowShare) >> ShadowShift);
            DrawPiece(g, new Rectangle((int)Entry.HandX, (int)Entry.HandY, HandSize, HandSize), 0x1C0, 0x128, HandSize, HandSize, Brightness, Alpha);
        }

        private void DrawWindow(CustomSpriteBatch g, int Alpha)
        {
            int X = 0xAE;
            int Y = 0xAA;
            int Width = 0x12C;
            int Message = FirstHelpMessage + Entry.CharacterNumber;
            switch (Entry.Area)
            {
                case NameEntry.Areas.Keyboard:
                case NameEntry.Areas.Tabs:
                    return;

                case NameEntry.Areas.Confirm:
                    X = 0xD8;
                    Y = 0xB8;
                    Width = 0xDA;
                    Message = ConfirmMessage;
                    break;

                case NameEntry.Areas.EmptyNotice:
                    X = 0xBA;
                    Y = 0xB8;
                    Width = 0x116;
                    Message = EmptyNoticeMessage;
                    break;
            }

            if (WindowMessage != Message)
            {
                WindowMessage = Message;
                WindowText = new OpeningText(Interface, ArrayMessageFile, Message, ArrayCharacterName, BoardStyle);
            }

            DrawPiece(g, new Rectangle(X, Y, Width, 0x60), 0, 0x178, 0xC0, 0x61, WindowShade, Alpha);
            WindowText.Draw(g, Interface, X + 0x10, Y + 0xE, 3, Alpha);
        }
    }
}
