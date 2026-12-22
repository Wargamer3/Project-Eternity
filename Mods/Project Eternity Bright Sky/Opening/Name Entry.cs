using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The board a character is named on (NAME_SELECT and NameEnterKey in game/battle_globals.cpp, the US branch): the name's ten places, the
    /// tabs over the keyboard and its two keyboards, letters and symbols. It starts on the character's own name, takes no blank name, which
    /// gives that name back, nor one an earlier character has. NameEntryBoard draws it.
    /// </summary>
    public class NameEntry
    {
        public enum Areas { Keyboard, Tabs, Help, Confirm, EmptyNotice }

        public enum States { Idle, FadeIn, FadeOut, TabFlash, Help, Done }

        public enum Keyboards { Alphabet = 2, Symbols = 3 }

        private enum Actions { None, Decide, Finish, Input, Delete, Backspace, Insert, NextKeyboard, PreviousKeyboard, Left, Right, DefaultName, Help }

        public const int PadUp = 1;
        public const int PadDown = 2;
        public const int PadLeft = 4;
        public const int PadRight = 8;
        public const int PadL1 = 16;
        public const int PadR1 = 32;
        public const int PadCross = 64;
        public const int PadCircle = 128;
        public const int PadStart = 256;
        public const int PadL2 = 512;
        public const int PadR2 = 1024;

        public const int NoSound = -1;

        /// <summary>
        /// The tabs by the number the cursor has on them; the two first are the Japanese keyboards'.
        /// </summary>
        public const int TabAlphabet = 2;
        public const int TabSymbols = 3;
        public const int TabDefaultName = 4;
        public const int TabOk = 5;
        public const int TabLeft = 6;
        public const int TabRight = 7;
        public const int TabDelete = 8;
        public const int TabInsert = 9;
        public const int TabHelp = 10;

        public const int AlphabetKeysPerRow = 13;
        public const int SymbolKeysPerRow = 10;
        public const int KeyRows = 4;

        private const int StoredLength = 33;
        private const int FirstSymbolCode = 214;

        /// <summary>
        /// GamePad.SetAutoRepeat(PAD_DPAD, 30, 9).
        /// </summary>
        private const int RepeatedPads = PadUp | PadDown | PadLeft | PadRight;
        private const int RepeatDelay = 30;
        private const int RepeatInterval = 9;

        private const int FadeInStep = 5;
        private const int StillFadeStep = 6;
        private const int FadeOutStep = 3;
        private const int FadeOutTicks = 84;
        private const int TabFlashTicks = 8;
        private const int FrameLimit = 80000;
        private const int SwayLimit = 100000;
        private const float HandEaseDivisor = 4f;
        private const float HandJump = 324f;
        private const float HandSwayX = 5f;
        private const float HandSwayY = 3f;
        private const double HandRateX = 0.07853981852531433;
        private const double HandRateY = 0.13089969754219055;

        /// <summary>
        /// menu_kigoutbl: the symbol each key of the symbol keyboard writes, counted from the apostrophe.
        /// </summary>
        private static readonly int[] ArrayKeySymbol =
        {
            0, 1, 2, 3, 4, 5, 6, 7, 8, 9,
            10, 11, 13, 14, 15, 17, 18, 19, 20, 21,
            41, 42, 43, 44, 16, 16, 16, 16, 16, 16,
            28, 29, 30, 31, 32, 33, 34, 35, 36, 37
        };

        private static readonly int[] ArrayKeyBelowTab = { 0, 0, 1, 2, 3 };
        private static readonly int[] ArrayTabX = { 88, 88, 88, 256, 350, 436, 88, 114, 154, 216, 268 };
        private const int UpperTabY = 164;
        private const int OkTabY = 168;
        private const int LowerTabY = 188;
        private const int KeyboardLeft = 0x62;
        private const int KeyboardTop = 0xEE;
        private const int AlphabetHandOffset = 14;
        private const int AlphabetKeyWidth = 0x22;
        private const int SymbolKeyWidth = 0x26;
        private const int KeyHeight = 0x1A;

        public readonly int CharacterNumber;
        private readonly string DefaultName;
        private readonly List<string> ListTakenName;
        private readonly int[] ArrayCode;

        private int HeldBits;
        private int HeldTicks;
        private int StateTicks;
        private int SwayTicks;
        private float HandRestX;
        private float HandRestY;

        public Areas Area;
        public States State;
        public Keyboards Keyboard;

        /// <summary>
        /// The key or tab the hand is on, the place of the name the next letter takes, 10 past its end, and the tab last pushed.
        /// </summary>
        public int Cursor;
        public int NamePosition;
        public int PushedTab;

        /// <summary>
        /// The menu sound of the last tick (DungeonSoundNumbers), or NoSound.
        /// </summary>
        public int Sound;

        /// <summary>
        /// The ticks drawn, the fullness of the board and of the black over it, 128 whole.
        /// </summary>
        public int Frame;
        public int Alpha;
        public int Cover;

        /// <summary>
        /// Where the hand is drawn, and the place it goes to, which the key's frame stands on.
        /// </summary>
        public float HandX;
        public float HandY;
        public float HandTargetX;
        public float HandTargetY;
        public bool IsKeyFramed;

        /// <summary>
        /// The character's number from 0, the name the character has without another, and the names the characters before have.
        /// </summary>
        public NameEntry(int CharacterNumber, string DefaultName, List<string> ListTakenName)
        {
            this.CharacterNumber = CharacterNumber;
            this.DefaultName = DefaultName;
            this.ListTakenName = ListTakenName;
            ArrayCode = new int[StoredLength];
            // What is held as the board opens counts once let go and pressed again.
            HeldBits = ~0;
            HeldTicks = 0;
            StateTicks = 0;
            SwayTicks = 0;
            HandRestX = 100f;
            HandRestY = 242f;
            Area = Areas.Keyboard;
            State = States.FadeIn;
            Keyboard = Keyboards.Alphabet;
            Cursor = 0;
            PushedTab = 0;
            Sound = NoSound;
            Frame = 0;
            Alpha = 0;
            Cover = 0;
            HandX = HandRestX;
            HandY = HandRestY;
            HandTargetX = HandRestX;
            HandTargetY = HandRestY;
            IsKeyFramed = false;
            CharacterNameLetters.SetText(ArrayCode, DefaultName);
            NamePosition = 0;
        }

        /// <summary>
        /// Whether the name is accepted and the board gone to black.
        /// </summary>
        public bool IsDone
        {
            get
            {
                return State == States.Done;
            }
        }

        public string Name
        {
            get
            {
                return CharacterNameLetters.GetText(ArrayCode);
            }
        }

        /// <summary>
        /// Whether a window covers the board: the help, the confirmation or the blank name's notice.
        /// </summary>
        public bool IsWindowOpen
        {
            get
            {
                return Area == Areas.Help || Area == Areas.Confirm || Area == Areas.EmptyNotice;
            }
        }

        public int KeysPerRow
        {
            get
            {
                if (Keyboard == Keyboards.Alphabet)
                {
                    return AlphabetKeysPerRow;
                }

                return SymbolKeysPerRow;
            }
        }

        public int GetCode(int Place)
        {
            return ArrayCode[Place];
        }

        /// <summary>
        /// The symbol a key of the symbol keyboard writes, counted from the apostrophe.
        /// </summary>
        public static int GetKeySymbol(int Key)
        {
            return ArrayKeySymbol[Key];
        }

        /// <summary>
        /// The places up to the name's last letter that is not blank.
        /// </summary>
        public int GetWrittenLength()
        {
            int Length = CharacterNameLetters.NameLength;
            while (Length > 0 && (ArrayCode[Length - 1] == CharacterNameLetters.NoLetter || ArrayCode[Length - 1] == CharacterNameLetters.BlankCode))
            {
                --Length;
            }

            return Length;
        }

        /// <summary>
        /// A tick with the pads held now: NameEnterKey, then what NameEnterDraw moves.
        /// </summary>
        public void Step(int Pad)
        {
            Sound = NoSound;
            StepKeys(GetDownBits(Pad));
            if (State != States.Done)
            {
                StepPicture();
            }
        }

        private int GetDownBits(int Pad)
        {
            int PressedBits = Pad & ~HeldBits;
            int HeldRepeated = Pad & RepeatedPads;
            if (HeldRepeated != 0 && (HeldBits & RepeatedPads) == HeldRepeated)
            {
                ++HeldTicks;
            }
            else
            {
                HeldTicks = 0;
            }

            HeldBits = Pad;
            if (HeldTicks >= RepeatDelay && (HeldTicks - RepeatDelay) % RepeatInterval == 0)
            {
                PressedBits |= HeldRepeated;
            }

            return PressedBits;
        }

        private void StepKeys(int DownBits)
        {
            if (State == States.FadeOut)
            {
                if (StateTicks >= FadeOutTicks)
                {
                    State = States.Done;
                    Alpha = 0;
                    Cover = BrightSkyInterface.FullIntensity;
                }

                return;
            }

            if (State == States.TabFlash && StateTicks > TabFlashTicks)
            {
                State = States.Idle;
            }

            int OldCursor = Cursor;
            int OldPosition = NamePosition;
            Keyboards OldKeyboard = Keyboard;
            Actions Action = Actions.None;
            switch (Area)
            {
                case Areas.Help:
                    if ((DownBits & (PadCross | PadCircle)) != 0)
                    {
                        Area = Areas.Tabs;
                        State = States.Idle;
                    }
                    break;

                case Areas.Confirm:
                case Areas.EmptyNotice:
                    if ((DownBits & PadCross) != 0)
                    {
                        State = States.Idle;
                        Action = Actions.Finish;
                    }
                    else if ((DownBits & PadCircle) != 0)
                    {
                        Area = Areas.Keyboard;
                        State = States.Idle;
                    }
                    break;

                case Areas.Keyboard:
                    Action = StepKeyboard(DownBits);
                    break;

                case Areas.Tabs:
                    Action = StepTabs(DownBits);
                    break;
            }

            if ((DownBits & PadStart) != 0 && !IsWindowOpen)
            {
                Action = Actions.Decide;
            }

            if ((DownBits & PadL1) != 0)
            {
                Action = Actions.Left;
            }

            if ((DownBits & PadR1) != 0)
            {
                Action = Actions.Right;
            }

            if (!IsWindowOpen)
            {
                if ((DownBits & PadR2) != 0)
                {
                    Action = Actions.NextKeyboard;
                }

                if ((DownBits & PadL2) != 0)
                {
                    Action = Actions.PreviousKeyboard;
                }
            }

            Keyboards ActionKeyboard = Keyboard;
            Run(Action);
            if (ActionKeyboard != Keyboard && Area != Areas.Tabs)
            {
                MoveCursorToKeyboard();
            }

            while (Cursor >= KeysPerRow * KeyRows)
            {
                Cursor -= KeysPerRow;
            }

            ChooseSound(DownBits, Action, OldCursor != Cursor, OldPosition != NamePosition || OldKeyboard != Keyboard);
        }

        private void ChooseSound(int DownBits, Actions Action, bool IsCursorMoved, bool IsNameMoved)
        {
            if (IsCursorMoved)
            {
                Sound = DungeonSoundNumbers.MenuCursor;
            }

            if (IsNameMoved || (DownBits & PadCross) != 0)
            {
                Sound = DungeonSoundNumbers.MenuConfirm;
            }

            if ((DownBits & PadCircle) != 0 || Action == Actions.Delete || Action == Actions.Backspace)
            {
                Sound = DungeonSoundNumbers.MenuRefuse;
            }
        }

        private Actions StepKeyboard(int DownBits)
        {
            int RowKeys = KeysPerRow;
            if ((DownBits & PadDown) != 0)
            {
                // The row past the last one is cut back with the cursor's limit.
                Cursor += RowKeys;
            }
            else if ((DownBits & PadLeft) != 0)
            {
                if (Cursor % RowKeys != 0)
                {
                    --Cursor;
                }
                else
                {
                    Cursor += RowKeys - 1;
                }
            }
            else if ((DownBits & PadRight) != 0)
            {
                if (Cursor % RowKeys != RowKeys - 1)
                {
                    ++Cursor;
                }
                else
                {
                    Cursor -= RowKeys - 1;
                }
            }
            else if ((DownBits & PadUp) != 0)
            {
                if (Cursor >= RowKeys)
                {
                    Cursor -= RowKeys;
                }
                else
                {
                    Area = Areas.Tabs;
                    if (Cursor < 4)
                    {
                        Cursor += TabLeft;
                    }
                    else if (Cursor < 7)
                    {
                        Cursor = TabHelp;
                    }
                    else
                    {
                        Cursor = TabOk;
                    }
                }
            }

            if ((DownBits & PadCross) != 0)
            {
                return Actions.Input;
            }

            if ((DownBits & PadCircle) != 0)
            {
                return Actions.Backspace;
            }

            return Actions.None;
        }

        private Actions StepTabs(int DownBits)
        {
            if ((DownBits & PadUp) != 0)
            {
                if (Cursor >= TabHelp)
                {
                    Cursor = TabSymbols;
                }
                else if (Cursor >= TabLeft)
                {
                    Cursor = TabAlphabet;
                }
            }
            else if ((DownBits & PadDown) != 0)
            {
                StepTabsDown();
            }

            if ((DownBits & PadLeft) != 0)
            {
                if (Cursor == TabAlphabet || Cursor == TabLeft)
                {
                    Cursor = TabOk;
                }
                else if (Cursor == TabOk)
                {
                    Cursor = TabHelp;
                }
                else
                {
                    --Cursor;
                }
            }
            else if ((DownBits & PadRight) != 0)
            {
                if (Cursor == TabOk)
                {
                    Cursor = TabAlphabet;
                }
                else if (Cursor == TabHelp)
                {
                    Cursor = TabOk;
                }
                else
                {
                    ++Cursor;
                }
            }

            if ((DownBits & PadCircle) != 0)
            {
                return Actions.Backspace;
            }

            if ((DownBits & PadCross) != 0)
            {
                return PushTab();
            }

            return Actions.None;
        }

        private void StepTabsDown()
        {
            if (Cursor >= TabLeft)
            {
                Area = Areas.Keyboard;
                Cursor = ArrayKeyBelowTab[Cursor - TabLeft];
                return;
            }

            switch (Cursor)
            {
                case TabAlphabet:
                    Cursor = TabLeft;
                    break;

                case TabSymbols:
                    Cursor = TabInsert;
                    break;

                case TabOk:
                    Cursor = 8;
                    Area = Areas.Keyboard;
                    break;

                default:
                    Cursor = TabHelp;
                    break;
            }
        }

        private Actions PushTab()
        {
            PushedTab = Cursor;
            if (Cursor == TabAlphabet)
            {
                Keyboard = Keyboards.Alphabet;
                return Actions.None;
            }

            if (Cursor == TabSymbols)
            {
                Keyboard = Keyboards.Symbols;
                return Actions.None;
            }

            State = States.TabFlash;
            StateTicks = 0;
            switch (Cursor)
            {
                case TabDefaultName:
                    return Actions.DefaultName;

                case TabOk:
                    return Actions.Decide;

                case TabLeft:
                    return Actions.Left;

                case TabRight:
                    return Actions.Right;

                case TabDelete:
                    return Actions.Delete;

                case TabInsert:
                    return Actions.Insert;
            }

            return Actions.Help;
        }

        private void Run(Actions Action)
        {
            switch (Action)
            {
                case Actions.Input:
                    WriteKey();
                    break;

                case Actions.Delete:
                    for (int C = NamePosition + 1; C <= CharacterNameLetters.NameLength + 1; ++C)
                    {
                        ArrayCode[C - 1] = ArrayCode[C];
                    }
                    break;

                case Actions.Backspace:
                    if (NamePosition >= CharacterNameLetters.NameLength)
                    {
                        --NamePosition;
                        ArrayCode[NamePosition] = CharacterNameLetters.BlankCode;
                    }
                    else
                    {
                        ArrayCode[NamePosition] = CharacterNameLetters.BlankCode;
                        NamePosition = Math.Max(NamePosition - 1, 0);
                    }
                    break;

                case Actions.Insert:
                    for (int C = CharacterNameLetters.NameLength - 1; C >= NamePosition; --C)
                    {
                        ArrayCode[C + 1] = ArrayCode[C];
                    }

                    ArrayCode[NamePosition] = CharacterNameLetters.BlankCode;
                    for (int C = CharacterNameLetters.NameLength; C < StoredLength - 1; ++C)
                    {
                        ArrayCode[C] = CharacterNameLetters.BlankCode;
                    }
                    break;

                case Actions.NextKeyboard:
                case Actions.PreviousKeyboard:
                    if (Keyboard == Keyboards.Alphabet)
                    {
                        Keyboard = Keyboards.Symbols;
                    }
                    else
                    {
                        Keyboard = Keyboards.Alphabet;
                    }
                    break;

                case Actions.Left:
                    if (NamePosition >= CharacterNameLetters.NameLength)
                    {
                        --NamePosition;
                    }

                    NamePosition = Math.Max(NamePosition - 1, 0);
                    break;

                case Actions.Right:
                    NamePosition = Math.Min(NamePosition + 1, CharacterNameLetters.NameLength);
                    break;

                case Actions.Help:
                    Area = Areas.Help;
                    State = States.Help;
                    break;

                case Actions.DefaultName:
                    SetDefaultName();
                    break;

                case Actions.Decide:
                    Decide();
                    break;

                case Actions.Finish:
                    Area = Areas.Keyboard;
                    State = States.FadeOut;
                    StateTicks = 0;
                    break;
            }
        }

        private void WriteKey()
        {
            int Code = CharacterNameLetters.FirstCode + Cursor;
            if (Keyboard == Keyboards.Symbols)
            {
                Code = FirstSymbolCode + ArrayKeySymbol[Cursor];
            }

            ArrayCode[Math.Min(NamePosition, CharacterNameLetters.NameLength - 1)] = Code;
            NamePosition = Math.Min(NamePosition + 1, CharacterNameLetters.NameLength);
        }

        /// <summary>
        /// NameDefaultSet: the name's place goes past its last letter.
        /// </summary>
        private void SetDefaultName()
        {
            NamePosition = CharacterNameLetters.SetText(ArrayCode, DefaultName);
        }

        /// <summary>
        /// CheckName: a blank name gives the character's own back and says so, a taken one is wiped, another asks to be confirmed, its inner
        /// empty places blank and those past it empty.
        /// </summary>
        private void Decide()
        {
            int Length = GetWrittenLength();
            if (Length == 0)
            {
                SetDefaultName();
                Area = Areas.EmptyNotice;
                return;
            }

            for (int C = 0; C < StoredLength; ++C)
            {
                if (C >= Length)
                {
                    ArrayCode[C] = CharacterNameLetters.NoLetter;
                }
                else if (ArrayCode[C] == CharacterNameLetters.NoLetter)
                {
                    ArrayCode[C] = CharacterNameLetters.BlankCode;
                }
            }

            if (ListTakenName.Contains(Name))
            {
                CharacterNameLetters.SetText(ArrayCode, string.Empty);
                NamePosition = 0;
                return;
            }

            Area = Areas.Confirm;
        }

        /// <summary>
        /// The key nearest the hand on the other keyboard, whose rows are wider or narrower.
        /// </summary>
        private void MoveCursorToKeyboard()
        {
            if (Keyboard == Keyboards.Symbols)
            {
                int Row = Cursor / AlphabetKeysPerRow;
                int Column = Cursor % AlphabetKeysPerRow;
                if (Column >= 5)
                {
                    --Column;
                }

                Cursor = Math.Min(Row, KeyRows - 1) * SymbolKeysPerRow + Math.Min(Column, SymbolKeysPerRow - 1);
            }
            else
            {
                int Row = Cursor / SymbolKeysPerRow;
                int Column = Cursor % SymbolKeysPerRow;
                if (Column >= 5)
                {
                    ++Column;
                }

                Cursor = Row * AlphabetKeysPerRow + Column;
            }
        }

        private void StepPicture()
        {
            Alpha = BrightSkyInterface.FullIntensity;
            Cover = 0;
            if (State == States.FadeIn)
            {
                Alpha = StateTicks * FadeInStep;
                if (Alpha > BrightSkyInterface.FullIntensity)
                {
                    Alpha = BrightSkyInterface.FullIntensity;
                    State = States.Idle;
                }

                // An ally's board comes up under the still of the event, which goes at its own pace (FrameImageDraw).
                if (CharacterNumber != 0)
                {
                    Alpha = Alpha * Math.Min(StateTicks * StillFadeStep, BrightSkyInterface.FullIntensity) / BrightSkyInterface.FullIntensity;
                }
            }
            else if (State == States.FadeOut)
            {
                Cover = Math.Min(StateTicks * FadeOutStep, BrightSkyInterface.FullIntensity);
            }

            StepHand();
            Frame = (Frame + 1) % FrameLimit;
            if (State != States.Idle)
            {
                ++StateTicks;
            }
        }

        private void StepHand()
        {
            if (Area == Areas.Tabs)
            {
                HandTargetX = ArrayTabX[Cursor];
                HandTargetY = LowerTabY;
                if (Cursor == TabOk)
                {
                    HandTargetY = OkTabY;
                }
                else if (Cursor < TabLeft)
                {
                    HandTargetY = UpperTabY;
                }
            }
            else if (Area == Areas.Keyboard)
            {
                int RowKeys = KeysPerRow;
                HandTargetX = SymbolKeyWidth * (Cursor % RowKeys) + KeyboardLeft;
                if (Keyboard == Keyboards.Alphabet)
                {
                    HandTargetX = AlphabetKeyWidth * (Cursor % RowKeys) + KeyboardLeft - AlphabetHandOffset;
                }

                HandTargetY = KeyHeight * (Cursor / RowKeys) + KeyboardTop;
            }

            if (!IsWindowOpen)
            {
                if (Math.Abs(HandTargetX - HandRestX) < HandJump)
                {
                    HandRestX += (HandTargetX - HandRestX) / HandEaseDivisor;
                    HandRestY += (HandTargetY - HandRestY) / HandEaseDivisor;
                }
                else
                {
                    HandRestX = HandTargetX;
                }
            }

            IsKeyFramed = Area == Areas.Keyboard && HandRestY >= 230f;
            if (State == States.FadeIn || State == States.FadeOut)
            {
                return;
            }

            // The hand stands still while a tab flashes.
            if (State != States.TabFlash)
            {
                SwayTicks = (SwayTicks + 1) % SwayLimit;
            }

            HandX = HandRestX + HandSwayX * (float)Math.Cos(HandRateX * SwayTicks);
            HandY = HandRestY + HandSwayY * (float)Math.Sin(HandRateY * SwayTicks);
        }
    }
}
