using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The save board (InitMenuSave, MenuSaveKey and DrawMenuSave of memcard.cpp, the SaveMenuKey states and DrawSaveBoard of menu_save.cpp),
    /// on files instead of a memory card, so it opens straight on the twelve files with the hand on the one last used. Up and Down move the
    /// list (no wrap); Circle closes it with a 32 frame fade. Saving, Cross writes an empty file at once and asks 264 before replacing one;
    /// "Saving..." (261) shows with the boards hidden, then SE 12 and "Saving completed." (262) until Cross or Circle. Loading, Cross on a save
    /// asks 270, "Loading..." (271) shows, then the board fades out and answers Loaded. The screen does the writing and reading: it sees
    /// IsWriteRequested or IsReadRequested and answers FinishSave or FinishLoad.
    /// Every board fades over the top and bottom 128 rows (GetSaveBoardAlphaInfo); an empty file is drawn as the NEW FILE frame.
    /// </summary>
    public class SaveBoardMenu
    {
        public enum MenuModes { Load, Save }

        public enum MenuResults { None, Loaded, Closed }

        private enum MenuStates { Closed, FileSelect, SaveDecide, Saving, EndSave, LoadDecide, Loading, Alert, FadeOut }

        public const string TexturePrefix = "savetex_";
        public static readonly string[] ArrayTextureName = { "save", "alphabet" };

        public const int NoSound = -1;

        private const int ReplaceMessage = 264;
        private const int SavingMessage = 261;
        private const int SavedMessage = 262;
        private const int SaveFailedMessage = 266;
        private const int LoadQuestion = 270;
        private const int LoadingMessage = 271;
        private const int LoadFailedMessage = 274;

        /// <summary>
        /// The ticks "Saving..." and "Loading..." show before the file is written or read, as the card took its time.
        /// </summary>
        private const int AccessTicks = 30;
        private const int FadeOutTicks = 32;
        private const int FadeOutStep = 4;
        private const int FullAlpha = 0x80;
        private const int EdgeRows = 128;

        private const int BoardX = 140;
        private const int BoardWidth = 0x180;
        private const int BoardHeight = 0x87;
        private const int BoardSpacing = 150;
        private const int SelectedBoardY = 150;
        private const int DigitWidth = 0xC;
        private const int DigitStep = 0xB;
        private const int NumberDigitV = 0xCA;
        private const int NumberDigitHeight = 0x10;
        private const int TimeDigitV = 0xB8;
        private const int TimeDigitHeight = 0x12;
        private const int DigitU = 0x88;
        private const int FaceSize = 0x30;
        private const int MapNameWidth = 0x88;
        private const int MapNameHeight = 0x14;
        private const int NameCell = 0x16;
        private const int NameStep = 0x14;
        private const int NameCellsPerRow = 10;
        private const int HandX = 0x78;
        private const int HandY = 0xBC;
        private const int HandResetTicks = 105299;
        private const string AutoFileText = "Auto";
        private const int AutoFileTextX = 0x42;
        private const int AutoFileTextY = 7;
        private const float HandRateX = 0.0805536583f;
        private const float HandRateY = 0.116355285f;

        /// <summary>
        /// map_name[map_no] for the game's maps 0 to 61: the town name picture each board shows.
        /// </summary>
        private static readonly int[] ArrayMapName = { 0, 1, 2, 3, 6, 0, 0, 0, 0, 0, 0, 1, 1, 1, 9, 9, 9, 9, 9, 2, 2, 4, 10, 4, 13, 13, 13, 10, 9, 4,
            4, 4, 4, 1, 10, 12, 10, 5, 13, 12, 13, 4, 10, 2, 2, 2, 13, 4, 13, 13, 13, 0, 0, 0, 0, 0, 0, 0, 0, 0, 14, 14 };

        private readonly BrightSkyInterface Interface;
        private Texture2D SaveSheet;
        private Texture2D AlphabetSheet;
        private byte[] ArrayMessage;
        private BrightSkySaveFile[] ArrayFile;
        private MenuStates State;
        private MenuModes Mode;
        private int BoardY;
        private int StepTicks;
        private int HandTicks;
        private int MessageNumber;
        private bool IsLoaded;

        public int FileCursor;
        public MenuResults Result;
        public int SoundToPlay;
        public bool IsWriteRequested;
        public bool IsReadRequested;

        public SaveBoardMenu(BrightSkyInterface Interface)
        {
            this.Interface = Interface;
            ArrayFile = new BrightSkySaveFile[BrightSkySaveFile.FileCount];
            for (int S = 0; S < ArrayFile.Length; ++S)
            {
                ArrayFile[S] = new BrightSkySaveFile(S);
            }

            State = MenuStates.Closed;
            Result = MenuResults.None;
            SoundToPlay = NoSound;
            BoardY = 0;
        }

        /// <summary>
        /// The board's sheet, which the Continue row of the entrance board draws from.
        /// </summary>
        public Texture2D Sheet
        {
            get
            {
                return SaveSheet;
            }
        }

        public bool IsOpen
        {
            get
            {
                return State != MenuStates.Closed;
            }
        }

        /// <summary>
        /// SaveMenuEffectFadeOut: the board is fading out, which lets the edit menu bring its icons back.
        /// </summary>
        public bool IsFadingOut
        {
            get
            {
                return State == MenuStates.FadeOut;
            }
        }

        /// <summary>
        /// The sheets, once: the board's (save) and the name letters (alphabet) of saveimg.img.
        /// </summary>
        public void LoadSheets(GraphicsDevice Device, List<string> ListLoadError)
        {
            if (Device == null || SaveSheet != null)
            {
                return;
            }

            SaveSheet = Interface.GetCharacterSheet(Device, TexturePrefix + ArrayTextureName[0], ListLoadError);
            AlphabetSheet = Interface.GetCharacterSheet(Device, TexturePrefix + ArrayTextureName[1], ListLoadError);
        }

        /// <summary>
        /// InitMenuSave: the board opens on the files given with the hand on the last used one. The list keeps where it last was and eases
        /// from there. ArrayMessage is allmenu.mes, whose messages 250 to 299 are the board's.
        /// </summary>
        public void Open(MenuModes Mode, BrightSkySaveFile[] ArrayFile, int LastSlot, byte[] ArrayMessage)
        {
            this.Mode = Mode;
            this.ArrayFile = ArrayFile;
            this.ArrayMessage = ArrayMessage;
            FileCursor = Math.Max(0, Math.Min(ArrayFile.Length - 1, LastSlot));
            State = MenuStates.FileSelect;
            Result = MenuResults.None;
            SoundToPlay = NoSound;
            StepTicks = 0;
            MessageNumber = 0;
            IsLoaded = false;
            IsWriteRequested = false;
            IsReadRequested = false;
        }

        public void Close()
        {
            State = MenuStates.Closed;
            IsWriteRequested = false;
            IsReadRequested = false;
        }

        /// <summary>
        /// The write ended: SE 12, the list read again and "Saving completed."; or "Saving failed.".
        /// </summary>
        public void FinishSave(bool IsSaved, BrightSkySaveFile[] NewArrayFile)
        {
            IsWriteRequested = false;
            ArrayFile = NewArrayFile;
            if (IsSaved)
            {
                SoundToPlay = DungeonSoundNumbers.SaveStart;
                State = MenuStates.EndSave;
                MessageNumber = SavedMessage;
            }
            else
            {
                State = MenuStates.Alert;
                MessageNumber = SaveFailedMessage;
            }
        }

        /// <summary>
        /// The read ended: the board fades out and answers Loaded; or "Loading failed.".
        /// </summary>
        public void FinishLoad(bool IsRead)
        {
            IsReadRequested = false;
            if (IsRead)
            {
                IsLoaded = true;
                State = MenuStates.FadeOut;
                StepTicks = 0;
                MessageNumber = 0;
            }
            else
            {
                State = MenuStates.Alert;
                MessageNumber = LoadFailedMessage;
            }
        }

        /// <summary>
        /// One frame with the pads pressed this frame (ShopBoardMenu's bits). The list eases a quarter of the way to its place each frame,
        /// kept whole as the game's s32 keeps it.
        /// </summary>
        public void Update(int PadBits)
        {
            if (State == MenuStates.Closed)
            {
                return;
            }

            int TargetY = SelectedBoardY - BoardSpacing * FileCursor;
            BoardY = (int)(BoardY + (TargetY - BoardY) / 4f);
            HandTicks = (HandTicks + 1) % HandResetTicks;
            switch (State)
            {
                case MenuStates.FileSelect:
                    UpdateFileSelect(PadBits);
                    break;

                case MenuStates.SaveDecide:
                    if ((PadBits & ShopBoardMenu.PadCross) != 0)
                    {
                        SoundToPlay = DungeonSoundNumbers.MenuConfirm;
                        StartSaving();
                    }
                    else if ((PadBits & ShopBoardMenu.PadCircle) != 0)
                    {
                        SoundToPlay = DungeonSoundNumbers.MenuRefuse;
                        State = MenuStates.FileSelect;
                        MessageNumber = 0;
                    }
                    break;

                case MenuStates.LoadDecide:
                    if ((PadBits & ShopBoardMenu.PadCross) != 0)
                    {
                        SoundToPlay = DungeonSoundNumbers.MenuConfirm;
                        State = MenuStates.Loading;
                        MessageNumber = LoadingMessage;
                        StepTicks = 0;
                    }
                    else if ((PadBits & ShopBoardMenu.PadCircle) != 0)
                    {
                        SoundToPlay = DungeonSoundNumbers.MenuRefuse;
                        State = MenuStates.FileSelect;
                        MessageNumber = 0;
                    }
                    break;

                case MenuStates.Saving:
                case MenuStates.Loading:
                    ++StepTicks;
                    if (StepTicks == AccessTicks)
                    {
                        if (State == MenuStates.Saving)
                        {
                            IsWriteRequested = true;
                        }
                        else
                        {
                            IsReadRequested = true;
                        }
                    }
                    break;

                case MenuStates.EndSave:
                case MenuStates.Alert:
                    if ((PadBits & (ShopBoardMenu.PadCross | ShopBoardMenu.PadCircle)) != 0)
                    {
                        if (State == MenuStates.Alert)
                        {
                            SoundToPlay = DungeonSoundNumbers.MenuRefuse;
                        }

                        State = MenuStates.FileSelect;
                        MessageNumber = 0;
                    }
                    break;

                case MenuStates.FadeOut:
                    ++StepTicks;
                    if (StepTicks > FadeOutTicks)
                    {
                        Result = MenuResults.Closed;
                        if (IsLoaded)
                        {
                            Result = MenuResults.Loaded;
                        }

                        State = MenuStates.Closed;
                    }
                    break;
            }
        }

        /// <summary>
        /// SaveMenuKeyFileSelect: Up and Down move one file and stop at the ends (SE 0); Circle leaves (SE 2); Cross saves (SE 1), asking
        /// first over a save, or asks whether to load a save (an empty file is refused).
        /// </summary>
        private void UpdateFileSelect(int PadBits)
        {
            int OldCursor = FileCursor;
            if ((PadBits & ShopBoardMenu.PadUp) != 0)
            {
                FileCursor = Math.Max(FileCursor - 1, 0);
            }
            else if ((PadBits & ShopBoardMenu.PadDown) != 0)
            {
                FileCursor = Math.Min(FileCursor + 1, ArrayFile.Length - 1);
            }

            if (OldCursor != FileCursor)
            {
                SoundToPlay = DungeonSoundNumbers.MenuCursor;
            }

            if ((PadBits & ShopBoardMenu.PadCircle) != 0)
            {
                SoundToPlay = DungeonSoundNumbers.MenuRefuse;
                State = MenuStates.FadeOut;
                StepTicks = 0;
                return;
            }

            if ((PadBits & ShopBoardMenu.PadCross) == 0)
            {
                return;
            }

            bool IsPresent = ArrayFile[FileCursor].IsPresent;
            if (Mode == MenuModes.Save)
            {
                SoundToPlay = DungeonSoundNumbers.MenuConfirm;
                if (IsPresent)
                {
                    State = MenuStates.SaveDecide;
                    MessageNumber = ReplaceMessage;
                }
                else
                {
                    StartSaving();
                }
            }
            else if (IsPresent)
            {
                SoundToPlay = DungeonSoundNumbers.MenuConfirm;
                State = MenuStates.LoadDecide;
                MessageNumber = LoadQuestion;
            }
            else
            {
                SoundToPlay = DungeonSoundNumbers.MenuRefuse;
            }
        }

        private void StartSaving()
        {
            State = MenuStates.Saving;
            MessageNumber = SavingMessage;
            StepTicks = 0;
        }

        private int GetAlpha()
        {
            if (State == MenuStates.FadeOut)
            {
                return Math.Max(FullAlpha - FadeOutStep * StepTicks, 0);
            }

            return FullAlpha;
        }

        /// <summary>
        /// DrawMenuSave: the boards (not while writing, nor behind an alert), the message window, the hand in the file choice and, loading,
        /// the card and the LOAD title.
        /// </summary>
        public void Draw(CustomSpriteBatch g)
        {
            if (State == MenuStates.Closed || SaveSheet == null)
            {
                return;
            }

            int Alpha = GetAlpha();
            bool AreBoardsShown = State != MenuStates.Saving && State != MenuStates.Alert && (State != MenuStates.FadeOut || IsLoaded);
            if (AreBoardsShown)
            {
                for (int S = 0; S < ArrayFile.Length; ++S)
                {
                    int Y = BoardY + BoardSpacing * S;
                    if (Y > BrightSkyInterface.ScreenHeight || Y + BoardHeight < 0)
                    {
                        continue;
                    }

                    if (ArrayFile[S].IsPresent)
                    {
                        DrawSaveBoard(g, ArrayFile[S], BoardX, Y, Alpha);
                    }
                    else
                    {
                        DrawNewFile(g, BoardX, Y + (Y & 1));
                    }
                }
            }

            DrawMessage(g, Alpha);
            if (State == MenuStates.FileSelect)
            {
                int X = (int)(HandX + 7 * Math.Cos(HandRateX * HandTicks));
                int Y = (int)(HandY + 5 * Math.Sin(HandRateY * HandTicks));
                Interface.DrawSprite(g, SaveSheet, X + 5, Y + 3, 0x160, 0xD6, 0x20, 0x20, BrightSkyInterface.GetColor(0, 0, 0, Alpha));
                Interface.DrawSprite(g, SaveSheet, X, Y, 0x160, 0xD6, 0x20, 0x20, BrightSkyInterface.GetAlpha(Alpha));
            }

            if (Mode == MenuModes.Load)
            {
                Interface.DrawStretchedSprite(g, SaveSheet, new Rectangle(0x46, 0x32, 0x3A, 0x27), 0x110, 0xD8, 0x3A, 0x28, BrightSkyInterface.GetAlpha(Alpha));
                Interface.DrawStretchedSprite(g, SaveSheet, new Rectangle(0x86, 0x37, 0x4A, 0x1E), 0x110, 0x100, 0x4A, 0x1E, BrightSkyInterface.GetAlpha(Alpha));
            }
        }

        /// <summary>
        /// DrawSaveBoard: the board, the file's number, the leader's name, the play time, the dungeon count, the town's name and the party's
        /// faces, three a row.
        /// </summary>
        private void DrawSaveBoard(CustomSpriteBatch g, BrightSkySaveFile File, int X, int Y, int Alpha)
        {
            DrawRamped(g, SaveSheet, new Rectangle(X, Y, BoardWidth, BoardHeight), new Rectangle(0, 0, BoardWidth, 0x88), Y, 0x88, Alpha, Color.White);
            if (File.Slot == BrightSkySaveFile.AutoSlot)
            {
                Interface.DrawText(g, AutoFileText, X + AutoFileTextX, Y + AutoFileTextY, GaijiFont.MenuStyle, Alpha);
            }
            else
            {
                DrawNumber(g, File.Slot + 1, X + 0x54, Y + 8, NumberDigitV, NumberDigitHeight, Y, NumberDigitHeight, Alpha);
            }

            DrawName(g, File.LeaderName, X + 0x22, Y + 0x1C, Y, Alpha);

            int Hours;
            int Minutes;
            int Seconds;
            BrightSkySaveFile.GetPlayTime(File.PlayFrames, out Hours, out Minutes, out Seconds);
            int[] ArrayTimeX = { 0x60, 0x6C, 0x7E, 0x8A, 0x9C, 0xA8 };
            int[] ArrayTimeDigit = { Hours / 10, Hours % 10, Minutes / 10, Minutes % 10, Seconds / 10, Seconds % 10 };
            for (int D = 0; D < ArrayTimeX.Length; ++D)
            {
                DrawRamped(g, SaveSheet, new Rectangle(X + ArrayTimeX[D], Y + 0x36, DigitWidth, TimeDigitHeight),
                    new Rectangle(DigitU + DigitWidth * ArrayTimeDigit[D], TimeDigitV, DigitWidth, TimeDigitHeight), Y + 0x36, TimeDigitHeight, Alpha, Color.White);
            }

            DrawRamped(g, SaveSheet, new Rectangle(X + 0x76, Y + 0x36, DigitWidth, TimeDigitHeight), new Rectangle(0x100, TimeDigitV, DigitWidth, TimeDigitHeight),
                Y + 0x36, TimeDigitHeight, Alpha, Color.White);
            DrawRamped(g, SaveSheet, new Rectangle(X + 0x94, Y + 0x36, DigitWidth, TimeDigitHeight), new Rectangle(0x100, TimeDigitV, DigitWidth, TimeDigitHeight),
                Y + 0x36, TimeDigitHeight, Alpha, Color.White);

            DrawNumber(g, Math.Min(File.DungeonCount, BrightSkySaveFile.DungeonCountLimit), X + 0x88, Y + 0x52, NumberDigitV, NumberDigitHeight, Y + 0x52,
                TimeDigitHeight, Alpha);

            if (File.MapNumber >= 0 && File.MapNumber < ArrayMapName.Length)
            {
                int Name = ArrayMapName[File.MapNumber];
                int V = 0xB8;
                if (Name >= 14)
                {
                    Name -= 14;
                    V = 0x144;
                }

                DrawRamped(g, SaveSheet, new Rectangle(X + 0x23, Y + 0x63, MapNameWidth, 0x15),
                    new Rectangle((Name / 7) * MapNameWidth, (Name % 7) * MapNameHeight + V, MapNameWidth, MapNameHeight), Y + 0x63, MapNameHeight, Alpha, Color.White);
            }

            for (int M = 0; M < File.PartySize && M < 6; ++M)
            {
                int Row = M / 3;
                int Column = M % 3;
                int FaceY = Y + 0x1A + 0x34 * Row;
                DrawRamped(g, SaveSheet, new Rectangle(X + 0xCF + 0x38 * Column, FaceY, FaceSize, 0x31), new Rectangle(FaceSize * M, 0x88, FaceSize, FaceSize),
                    FaceY, FaceSize, Alpha, Color.White);
            }
        }

        /// <summary>
        /// The number's digits from the last one leftwards, each 11 to the left of the one before it, drawn a row shorter than their texels.
        /// </summary>
        private void DrawNumber(CustomSpriteBatch g, int Number, int RightX, int Y, int V, int Height, int RampY, int RampHeight, int Alpha)
        {
            string Digits = Math.Max(Number, 0).ToString();
            for (int D = Digits.Length - 1; D >= 0; --D)
            {
                RightX -= DigitStep;
                int Digit = Digits[D] - '0';
                DrawRamped(g, SaveSheet, new Rectangle(RightX, Y, DigitWidth, Height - 1), new Rectangle(DigitU + DigitWidth * Digit, V, DigitWidth, Height),
                    RampY, RampHeight, Alpha, Color.White);
            }
        }

        /// <summary>
        /// DrawSaveBoardCharaName2 for the leader's name: its letters of the alphabet sheet, centred on x + 0x36, drawn right to left 0x14
        /// apart, each with a shadow at (+2, +2).
        /// </summary>
        private void DrawName(CustomSpriteBatch g, string LeaderName, int X, int Y, int RampY, int Alpha)
        {
            if (AlphabetSheet == null)
            {
                return;
            }

            int Width = LeaderName.Length * NameCell;
            int LetterX = X + 0x36 + Width / 2 - NameCell / 2;
            for (int L = LeaderName.Length - 1; L >= 0; --L)
            {
                int Cell = GetAlphabetCell(LeaderName[L]);
                if (Cell >= 0)
                {
                    Rectangle Source = new Rectangle((Cell % NameCellsPerRow) * NameCell, (Cell / NameCellsPerRow) * NameCell, NameCell, NameCell + 1);
                    DrawRamped(g, AlphabetSheet, new Rectangle(LetterX + 2, Y + 2, NameCell, NameCell - 1), Source, RampY, NameCell, Alpha,
                        new Color(10 * 2, 10 * 2, 10 * 2));
                    DrawRamped(g, AlphabetSheet, new Rectangle(LetterX, Y, NameCell, NameCell - 1), Source, RampY, NameCell, Alpha, Color.White);
                }

                LetterX -= NameStep;
            }
        }

        /// <summary>
        /// The alphabet sheet's cell of a letter: capitals from 0, small letters from 26, then the name board's symbols; -1 for another.
        /// </summary>
        public static int GetAlphabetCell(char Letter)
        {
            return CharacterNameLetters.Letters.IndexOf(Letter);
        }

        /// <summary>
        /// DrawNewFileTemplete: the rounded frame's nine pieces and NEW FILE, at full alpha whatever the fade.
        /// </summary>
        private void DrawNewFile(CustomSpriteBatch g, int X, int Y)
        {
            DrawRamped(g, SaveSheet, new Rectangle(X, Y, 0x10, 0xF), new Rectangle(0x120, 0x88, 0x10, 0x10), Y, 0x10, FullAlpha, Color.White);
            DrawRamped(g, SaveSheet, new Rectangle(X + 0x170, Y, 0x10, 0xF), new Rectangle(0x140, 0x88, 0x10, 0x10), Y, 0x10, FullAlpha, Color.White);
            DrawRamped(g, SaveSheet, new Rectangle(X + 0x10, Y, 0x160, 0xF), new Rectangle(0x130, 0x88, 0x10, 0x10), Y, 0x10, FullAlpha, Color.White);
            int BottomY = Y + 0x78;
            DrawRamped(g, SaveSheet, new Rectangle(X, BottomY, 0x10, 0xF), new Rectangle(0x120, 0xA8, 0x10, 0x10), BottomY, 0x10, FullAlpha, Color.White);
            DrawRamped(g, SaveSheet, new Rectangle(X + 0x170, BottomY, 0x10, 0xF), new Rectangle(0x140, 0xA8, 0x10, 0x10), BottomY, 0x10, FullAlpha, Color.White);
            DrawRamped(g, SaveSheet, new Rectangle(X + 0x10, BottomY, 0x160, 0xF), new Rectangle(0x130, 0xA8, 0x10, 0x10), BottomY, 0x10, FullAlpha, Color.White);
            DrawRamped(g, SaveSheet, new Rectangle(X, Y + 0xF, 0x10, 0x69), new Rectangle(0x120, 0x98, 0x10, 0x10), Y + 0x10, 0x68, FullAlpha, Color.White);
            DrawRamped(g, SaveSheet, new Rectangle(X + 0x170, Y + 0xF, 0x10, 0x69), new Rectangle(0x140, 0x98, 0x10, 0x10), Y + 0x10, 0x68, FullAlpha, Color.White);
            DrawRamped(g, SaveSheet, new Rectangle(X + 0x86, Y + 0x35, 0x74, 0x1E), new Rectangle(0x10C, 0xB8, 0x74, 0x1E), Y + 0x35, 0x1E, FullAlpha, Color.White);
        }

        /// <summary>
        /// GetSaveBoardAlphaInfo: the alpha at a screen row: Alpha between the top and bottom 128 rows, ramping to nothing across them.
        /// </summary>
        public static int GetEdgeAlpha(int Row, int Alpha)
        {
            int Height = BrightSkyInterface.ScreenHeight;
            if (Row < 0 || Row > Height)
            {
                return 0;
            }

            if (Row <= EdgeRows)
            {
                return (Row * Alpha) >> 7;
            }

            if (Row > Height - EdgeRows)
            {
                return ((Height - Row) * Alpha) >> 7;
            }

            return Alpha;
        }

        /// <summary>
        /// A sprite whose top takes the edge alpha at RampY and its bottom at RampY + RampHeight, blended between as the game's vertex colours
        /// are: drawn in bands of a few rows.
        /// </summary>
        private void DrawRamped(CustomSpriteBatch g, Texture2D Sheet, Rectangle Screen, Rectangle Source, int RampY, int RampHeight, int Alpha, Color Tint)
        {
            int TopAlpha = GetEdgeAlpha(RampY, Alpha);
            int BottomAlpha = GetEdgeAlpha(RampY + RampHeight, Alpha);
            if (TopAlpha <= 0 && BottomAlpha <= 0)
            {
                return;
            }

            if (TopAlpha == BottomAlpha || Screen.Height <= 4)
            {
                int Shown = (TopAlpha + BottomAlpha) / 2;
                Interface.DrawStretchedSprite(g, Sheet, Screen, Source.X, Source.Y, Source.Width, Source.Height, BrightSkyInterface.GetColor(Tint.R / 2, Tint.G / 2,
                    Tint.B / 2, Shown));
                return;
            }

            const int Band = 4;
            for (int Top = 0; Top < Screen.Height; Top += Band)
            {
                int Rows = Math.Min(Band, Screen.Height - Top);
                int Middle = Top + Rows / 2;
                int Shown = TopAlpha + (BottomAlpha - TopAlpha) * Middle / Screen.Height;
                int SourceTop = Source.Y + Top * Source.Height / Screen.Height;
                int SourceBottom = Source.Y + (Top + Rows) * Source.Height / Screen.Height;
                Interface.DrawStretchedSprite(g, Sheet, new Rectangle(Screen.X, Screen.Y + Top, Screen.Width, Rows), Source.X, SourceTop, Source.Width,
                    Math.Max(SourceBottom - SourceTop, 1), BrightSkyInterface.GetColor(Tint.R / 2, Tint.G / 2, Tint.B / 2, Shown));
            }
        }

        /// <summary>
        /// CommonMenuMes2 with the system window, centred, the file's number written in place of the value code.
        /// </summary>
        private void DrawMessage(CustomSpriteBatch g, int Alpha)
        {
            Interface.DrawCentredMessage(g, ArrayMessage, MessageNumber, (FileCursor + 1).ToString(), Alpha);
        }
    }
}
