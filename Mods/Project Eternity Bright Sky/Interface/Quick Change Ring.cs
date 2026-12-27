using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The quick change ring (StartQuickChange, CharaChangeKey and CharaChangeDraw of menu_dungeon.cpp). Select opens it with two members or
    /// more while the leader stands free (mode 0); a fallen leader opens it on the prompt (mode 1), which asks whether to use a Stand-in
    /// Powder or to leave the dungeon for half the money. The world waits behind it.
    /// The members' 48 by 48 portraits sit on a circle of 60 around (0x128, 0xD8), the chosen one in front, at the left: member i sits at
    /// slot (i - chosen) mod size, at the angle pi + slot x 2 pi / size. Up or Right choose the member before, Down or Left the one after,
    /// and the ring turns a twentieth of a step a frame for 21 frames. Confirm on a living member other than the leader changes to it (a
    /// Stand-in Powder goes in mode 1) and the ring opens wide and fades for 18 frames; Cancel closes it, or goes back to the prompt in mode 1.
    /// A zone for one character (change_blocked 1) or Osmond over a drop (change_blocked 2) refuses the change with its message.
    /// </summary>
    public class QuickChangeRing
    {
        public enum RingSteps { Select, Turning, ItemPrompt, Blocked, Loading }

        public enum RingModes { Change, Fallen }

        public enum Blocks { None, LimitZone, OverDrop }

        public enum RingResults { None, Back, Changed, Leave }

        public const int CenterX = 0x128;
        public const int CenterY = 0xD8;
        public const float StartRadius = 60f;
        public const int TurnFrames = 21;
        public const float TurnDivisions = 20f;
        public const int LoadingFrames = 0x10;
        public const int PortraitSize = 0x30;
        public const int PortraitsPerRow = 3;
        public const int FallenShade = 0x40;
        public const int LoadingFade = 4;
        public const int PowderRow = 0;
        public const int LeaveRow = 1;

        private const int MaximumMembers = 6;
        private const float FrameShiftX = 11f;
        private const int FrameShiftY = 12;
        private const int FrameSize = 0x34;
        private const float HandShiftX = 32f;
        private const int HandShiftY = 6;
        private const int PromptFade = 0x40;
        private const int PromptHandShiftX = 0x1E;
        private const int PromptHandShiftY = 0x10;
        private const int PromptRowHeight = 0x18;
        private const float HandEase = 4f;
        private const int OpeningTextX = 200;
        private const int OpeningTextY = 190;
        private const int OpeningHandShiftX = 0x1C;
        private const int OpeningHandShiftY = 4;
        private const int AreaX = 0x10;
        private const int AreaY = 0x10;
        private const int AreaWidth = 0x260;
        private const int AreaHeight = 0x1A0;
        private const int WindowEdgeWidth = 0x20;
        private const int WindowEdgeHeight = 0x1C;
        private const int WindowTextX = 0x10;
        private const int WindowTextY = 0xE;
        private const int WindowAlpha = 100;
        private const int MoneyPlateY = 0x124;
        private const int MoneyPlateHeight = 0x1B;
        private const int MoneyRightX = 0xB7;
        private const int MoneyY = 0x12C;
        private const int MoneyDigitU = 0x70;
        private const int MoneyDigitV = 0x74;
        private const int MoneyDigitSize = 0xC;
        private const int PanelX = 100;
        private const int PanelY = 0x140;
        private const float PanelColumns = 10.6f;
        private const float PanelRows = 0.9f;
        private const int PowderIconX = 0x76;
        private const int PowderIconY = 0x150;
        private const int PowderIconV = 0x60;
        private const int PowderIconSize = 0x20;
        private const int TimesX = 0x104;
        private const int TimesY = 0x158;
        private const int TimesSize = 0x10;
        private const int CountX = 0x122;
        private const int CountY = 0x158;
        private const int CountDigitWidth = 12;
        private const int CountDigitHeight = 18;
        private const int CountDigitV = 0x9E;
        private const int CountDigitOverlap = 2;
        private const int PowderFirstLineX = 0xA0;
        private const int PowderFirstLineY = 0x14A;
        private const int PowderSecondLineX = 0xAA;
        private const int PowderSecondLineY = 0x15E;

        //qchr.mes 1 to 5 of commenu/a_usa/quickchr.pac, with its colour codes as GaijiFont's marks (-0x3F9 is grey, -0x400 the default).
        public const string PromptMessage = " Use Stand-in Powder.\n Leave (1/2 the $)";
        public const string BlockedPromptMessage = "~8 Use Stand-in Powder~0\n Leave (1/2 the $)";
        public const string PowderFirstLine = "Stand-in";
        public const string PowderSecondLine = "Powder";
        public const string LimitZoneMessage = "Limited Zone. Can't\nchange characters.";
        public const string OverDropMessage = "Too risky to change\ncharacters here.";

        private readonly BrightSkyInterface Interface;
        private readonly ItemPack Pack;
        private readonly Item StandInPowder;
        private readonly int[] ArraySlot;
        private readonly int[] ArrayPortrait;
        private readonly bool[] ArrayAlive;

        private DungeonPlayer Player;
        private int PartySize;
        private int LeaderMember;
        private float TurnDirection;
        private int BracketPhase;
        private int VibeTicks;
        private bool IsHandPlaced;

        public bool IsOpen;
        public RingSteps Step;
        public RingModes Mode;
        public Blocks Block;
        public int SelectedMember;
        public int TurnFrame;
        public int LoadingTicks;
        public int CursorRow;
        public float Radius;
        public Vector2 HandPosition;

        /// <summary>
        /// True once a Stand-in Powder was spent for the change, so the new member stands in for the fallen one.
        /// </summary>
        public bool IsStandIn;

        public QuickChangeRing(BrightSkyInterface Interface, ItemPack Pack, Item StandInPowder)
        {
            this.Interface = Interface;
            this.Pack = Pack;
            this.StandInPowder = StandInPowder;
            ArraySlot = new int[MaximumMembers];
            ArrayPortrait = new int[MaximumMembers];
            ArrayAlive = new bool[MaximumMembers];
            HandPosition = Vector2.Zero;
        }

        /// <summary>
        /// change_blocked: a zone for one character first, then Osmond hovering over a drop.
        /// </summary>
        public static Blocks GetBlock(DungeonLimitZone.LimitZones Zone, DungeonPlayer Leader)
        {
            if (DungeonLimitZone.IsSingleCharacter(Zone))
            {
                return Blocks.LimitZone;
            }

            if (Leader.IsOverDrop)
            {
                return Blocks.OverDrop;
            }

            return Blocks.None;
        }

        public void Open(DungeonPlayer Player, DungeonPartyMember[] ArrayMember, int CurrentMember, RingModes Mode, Blocks Block)
        {
            int[] ArrayMemberPortrait = new int[ArrayMember.Length];
            bool[] ArrayMemberAlive = new bool[ArrayMember.Length];
            for (int M = 0; M < ArrayMember.Length; ++M)
            {
                ArrayMemberPortrait[M] = ArrayMember[M].Character.Number;
                ArrayMemberAlive[M] = ArrayMember[M].CanBeChosen;
            }

            Open(Player, ArrayMemberPortrait, ArrayMemberAlive, CurrentMember, Mode, Block);
        }

        /// <summary>
        /// StartQuickChange: ArrayMemberPortrait gives each member's place on the portrait sheet (its character's number) and ArrayMemberAlive
        /// whether it still has HP. Mode 1 starts on the prompt, its hand coming from beside the window's first place.
        /// </summary>
        public void Open(DungeonPlayer Player, int[] ArrayMemberPortrait, bool[] ArrayMemberAlive, int CurrentMember, RingModes Mode, Blocks Block)
        {
            this.Player = Player;
            this.Mode = Mode;
            this.Block = Block;
            PartySize = Math.Min(MaximumMembers, ArrayMemberPortrait.Length);
            LeaderMember = CurrentMember;
            SelectedMember = CurrentMember;
            IsOpen = true;
            IsStandIn = false;
            TurnFrame = 0;
            TurnDirection = 0f;
            LoadingTicks = 0;
            CursorRow = 0;
            Radius = StartRadius;
            BracketPhase = 0;

            for (int M = 0; M < PartySize; ++M)
            {
                ArrayPortrait[M] = ArrayMemberPortrait[M];
                ArrayAlive[M] = ArrayMemberAlive[M];
                ArraySlot[M] = M - SelectedMember;
                if (ArraySlot[M] < 0)
                {
                    ArraySlot[M] += PartySize;
                }
            }

            if (Mode == RingModes.Fallen)
            {
                Step = RingSteps.ItemPrompt;
            }
            else
            {
                Step = RingSteps.Select;
                if (Block != Blocks.None)
                {
                    CursorRow = LeaveRow;
                }
            }

            HandPosition = new Vector2(OpeningTextX - OpeningHandShiftX, OpeningTextY - OpeningHandShiftY + CursorRow * PromptRowHeight);
            IsHandPlaced = true;
        }

        /// <summary>
        /// CharaChangeKey for one frame. Confirm is the pad's cross, Cancel its circle.
        /// </summary>
        public RingResults Update(bool IsConfirm, bool IsCancel, bool IsUp, bool IsDown, bool IsLeft, bool IsRight)
        {
            if (!IsOpen)
            {
                return RingResults.None;
            }

            RingResults Result = RingResults.None;
            switch (Step)
            {
                case RingSteps.Loading:
                    ++LoadingTicks;
                    Radius += LoadingTicks;
                    if (LoadingTicks > LoadingFrames + 1)
                    {
                        Result = RingResults.Changed;
                    }
                    break;

                case RingSteps.Blocked:
                    if (IsConfirm || IsCancel)
                    {
                        Step = RingSteps.Select;
                        if (Mode == RingModes.Fallen)
                        {
                            Step = RingSteps.ItemPrompt;
                        }

                        PlaySound(DungeonSoundNumbers.MenuRefuse);
                    }
                    break;

                case RingSteps.Turning:
                    UpdateTurning();
                    break;

                case RingSteps.ItemPrompt:
                    Result = UpdatePrompt(IsConfirm, IsCancel, IsUp, IsDown);
                    break;

                case RingSteps.Select:
                    Result = UpdateSelect(IsConfirm, IsCancel, IsUp || IsRight, IsDown || IsLeft);
                    break;
            }

            if (Result != RingResults.None)
            {
                IsOpen = false;
            }

            return Result;
        }

        private void UpdateTurning()
        {
            ++TurnFrame;
            if (TurnFrame < TurnFrames)
            {
                return;
            }

            for (int M = 0; M < PartySize; ++M)
            {
                if (TurnDirection > 0f)
                {
                    ArraySlot[M] = (ArraySlot[M] + 1) % PartySize;
                }
                else
                {
                    ArraySlot[M] = (ArraySlot[M] + PartySize - 1) % PartySize;
                }
            }

            Step = RingSteps.Select;
            TurnFrame = 0;
            TurnDirection = 0f;
        }

        /// <summary>
        /// CHARA_CHANGE_ITEM_PROMPT: Up or Down move between the powder and leaving; leaving needs nothing, the powder needs the change not to
        /// be refused and one powder in the pack.
        /// </summary>
        private RingResults UpdatePrompt(bool IsConfirm, bool IsCancel, bool IsUp, bool IsDown)
        {
            if (IsUp || IsDown)
            {
                if (CursorRow > PowderRow)
                {
                    CursorRow = PowderRow;
                }
                else
                {
                    CursorRow = LeaveRow;
                }

                PlaySound(DungeonSoundNumbers.MenuCursor);
            }

            if (IsConfirm)
            {
                if (CursorRow != PowderRow)
                {
                    PlaySound(DungeonSoundNumbers.MenuConfirm);
                    return RingResults.Leave;
                }

                if (Block != Blocks.None)
                {
                    PlaySound(DungeonSoundNumbers.MenuRefuse);
                    Step = RingSteps.Blocked;
                }
                else if (PowderCount > 0)
                {
                    Step = RingSteps.Select;
                    PlaySound(DungeonSoundNumbers.MenuConfirm);
                }
                else
                {
                    PlaySound(DungeonSoundNumbers.MenuRefuse);
                }
            }
            else if (IsCancel)
            {
                PlaySound(DungeonSoundNumbers.MenuRefuse);
            }

            return RingResults.None;
        }

        /// <summary>
        /// CHARA_CHANGE_SELECT.
        /// </summary>
        private RingResults UpdateSelect(bool IsConfirm, bool IsCancel, bool IsBefore, bool IsAfter)
        {
            if (IsConfirm)
            {
                if (Block != Blocks.None)
                {
                    PlaySound(DungeonSoundNumbers.MenuRefuse);
                    Step = RingSteps.Blocked;
                    return RingResults.None;
                }

                if (!ArrayAlive[SelectedMember])
                {
                    PlaySound(DungeonSoundNumbers.MenuRefuse);
                    return RingResults.None;
                }

                PlaySound(DungeonSoundNumbers.MenuConfirm);
                if (SelectedMember != LeaderMember)
                {
                    if (Mode == RingModes.Fallen)
                    {
                        Pack.LoseItem(StandInPowder);
                        IsStandIn = true;
                    }

                    LoadingTicks = 0;
                    Step = RingSteps.Loading;
                    Mode = RingModes.Change;
                    return RingResults.None;
                }
            }
            else if (IsCancel)
            {
                PlaySound(DungeonSoundNumbers.MenuRefuse);
                if (Mode == RingModes.Fallen)
                {
                    Step = RingSteps.ItemPrompt;
                    CursorRow = PowderRow;
                    IsHandPlaced = false;
                }
                else
                {
                    return RingResults.Back;
                }
            }

            int PreviousMember = SelectedMember;
            if (IsBefore)
            {
                TurnDirection = 1f;
                SelectedMember = (SelectedMember + PartySize - 1) % PartySize;
            }

            if (IsAfter)
            {
                TurnDirection = -1f;
                SelectedMember = (SelectedMember + 1) % PartySize;
            }

            if (PreviousMember != SelectedMember)
            {
                Step = RingSteps.Turning;
                TurnFrame = 0;
                PlaySound(DungeonSoundNumbers.MenuCursor);
            }

            return RingResults.None;
        }

        private void PlaySound(int SoundNumber)
        {
            if (Player != null)
            {
                Player.Sounds.Play(SoundNumber);
            }
        }

        public int PowderCount
        {
            get
            {
                if (StandInPowder == null || Pack == null)
                {
                    return 0;
                }

                return Pack.CountItem(StandInPowder);
            }
        }

        public int PartyCount
        {
            get
            {
                return PartySize;
            }
        }

        /// <summary>
        /// The ring's alpha: full, fading by 4 a frame while it opens wide after a change.
        /// </summary>
        public int Alpha
        {
            get
            {
                if (Step == RingSteps.Loading)
                {
                    return Math.Max(0, BrightSkyInterface.FullIntensity - LoadingTicks * LoadingFade);
                }

                return BrightSkyInterface.FullIntensity;
            }
        }

        /// <summary>
        /// Where a member's portrait has its top left corner: pi + step x slot around the centre, plus a twentieth of a step for each frame
        /// of a turn or of the change (backwards when turning to the member after).
        /// </summary>
        public Vector2 GetPortraitPosition(int Member)
        {
            double RingStep = MathHelper.TwoPi / PartySize;
            double Angle = Math.PI + RingStep * ArraySlot[Member];
            double Turn = RingStep / TurnDivisions;
            if (TurnDirection < 0f)
            {
                Turn = -Turn;
            }

            if (Step == RingSteps.Turning)
            {
                Angle += Turn * TurnFrame;
            }
            else if (Step == RingSteps.Loading)
            {
                Angle += Turn * LoadingTicks;
            }

            return new Vector2((float)(CenterX + Radius * Math.Cos(Angle)), (float)(CenterY + Radius * Math.Sin(Angle)));
        }

        /// <summary>
        /// The prompt's window: CommonMenuMes3 centred (MES_POS_CENTRE) in 0x10, 0x10, 0x260 by 0x1A0, 0x20 wider and 0x1C taller than its text.
        /// </summary>
        public Rectangle GetPromptWindow()
        {
            string Message = GetPromptMessage();
            GaijiTextStyle Style = GaijiFont.MenuStyle;
            int Width = Interface.Font.MeasureWidth(Message, Style) + WindowEdgeWidth;
            int Height = Message.Split('\n').Length * Style.CharHeight + WindowEdgeHeight;
            return new Rectangle(AreaX + (AreaWidth >> 1) - (Width >> 1), AreaY + (AreaHeight >> 1) - (Height >> 1), Width, Height);
        }

        public string GetPromptMessage()
        {
            if (Step == RingSteps.Blocked)
            {
                if (Block == Blocks.OverDrop)
                {
                    return OverDropMessage;
                }

                return LimitZoneMessage;
            }

            if (Block != Blocks.None)
            {
                return BlockedPromptMessage;
            }

            return PromptMessage;
        }

        private Vector2 GetPromptHandTarget()
        {
            Rectangle Window = GetPromptWindow();
            return new Vector2(Window.X + WindowTextX - PromptHandShiftX, Window.Y + WindowTextY + PromptHandShiftY + CursorRow * PromptRowHeight);
        }

        public void Draw(CustomSpriteBatch g)
        {
            if (!IsOpen)
            {
                return;
            }

            int RingAlpha = Alpha;
            for (int M = 0; M < PartySize; ++M)
            {
                Vector2 Position = GetPortraitPosition(M);
                int Shade = BrightSkyInterface.FullIntensity;
                if (!ArrayAlive[M])
                {
                    Shade = FallenShade;
                }

                int U = ArrayPortrait[M] * PortraitSize;
                int V = 0;
                if (ArrayPortrait[M] >= PortraitsPerRow)
                {
                    U = (ArrayPortrait[M] - PortraitsPerRow) * PortraitSize;
                    V = PortraitSize;
                }

                Interface.DrawSprite(g, Interface.QuickChangeSheet, (int)Position.X, (int)Position.Y, U, V, PortraitSize, PortraitSize,
                    BrightSkyInterface.GetColor(Shade, Shade, Shade, RingAlpha));
            }

            bool IsRingShown = Step != RingSteps.Loading && Step != RingSteps.Blocked;
            if (IsRingShown)
            {
                Interface.DrawMenuBrackets(g, CenterX - Radius - FrameShiftX, CenterY - FrameShiftY, FrameSize, FrameSize, BracketPhase, BrightSkyInterface.FullIntensity);
                BracketPhase = (BracketPhase + 1) % BrightSkyInterface.BracketCycle;
            }

            Vector2 HandTarget = new Vector2(CenterX - Radius - HandShiftX, CenterY + HandShiftY);
            if (Step == RingSteps.ItemPrompt || Step == RingSteps.Blocked)
            {
                DrawPrompt(g);
                Vector2 PromptTarget = GetPromptHandTarget();
                if (!IsHandPlaced)
                {
                    HandPosition = PromptTarget;
                    IsHandPlaced = true;
                }

                HandPosition += (PromptTarget - HandPosition) / HandEase;
                HandTarget = HandPosition;
            }

            ++VibeTicks;
            if (Mode == RingModes.Fallen)
            {
                DrawPowderPanel(g, RingAlpha);
            }

            if (IsRingShown)
            {
                Interface.DrawHand(g, (int)HandTarget.X, (int)HandTarget.Y, VibeTicks, BrightSkyInterface.PointingHandU);
            }
        }

        /// <summary>
        /// AllFadeForMenu(0x40) darkens the screen, then the message window with its stay frame.
        /// </summary>
        private void DrawPrompt(CustomSpriteBatch g)
        {
            Interface.FillBox(g, 0, 0, BrightSkyInterface.ScreenWidth, BrightSkyInterface.ScreenHeight, BrightSkyInterface.GetColor(0, 0, 0, PromptFade));
            Rectangle Window = GetPromptWindow();
            Interface.DrawWindow(g, Window.X, Window.Y, Window.Width, Window.Height, WindowAlpha);
            Interface.DrawText(g, GetPromptMessage(), Window.X + WindowTextX, Window.Y + WindowTextY, GaijiFont.MenuStyle, BrightSkyInterface.FullIntensity);
        }

        /// <summary>
        /// Mode 1's money plate, then a help window with the Stand-in Powder's icon, its name on two lines and how many are carried.
        /// </summary>
        private void DrawPowderPanel(CustomSpriteBatch g, int PanelAlpha)
        {
            Color PanelColor = BrightSkyInterface.GetAlpha(PanelAlpha);
            Interface.DrawStretchedSprite(g, Interface.QuickChangeSheet, new Rectangle(0x5C, MoneyPlateY, 0x1A, MoneyPlateHeight), 0xA6, 0, 0x1A, 0x1C, PanelColor);
            Interface.DrawStretchedSprite(g, Interface.QuickChangeSheet, new Rectangle(0x76, MoneyPlateY, 0x30, MoneyPlateHeight), 0xC0, 0, 0x20, 0x1C, PanelColor);
            Interface.DrawStretchedSprite(g, Interface.QuickChangeSheet, new Rectangle(0xA6, MoneyPlateY, 0x1A, MoneyPlateHeight), 0xE0, 0, 0x1A, 0x1C, PanelColor);
            int Money = 0;
            if (Player != null)
            {
                Money = Player.Money;
            }

            Interface.DrawNumber(g, Interface.QuickChangeSheet, Money, MoneyRightX, MoneyY, MoneyDigitU, MoneyDigitV, MoneyDigitSize, MoneyDigitSize, 0, PanelColor);

            Interface.DrawHelpWindow(g, PanelX, PanelY, PanelColumns, PanelRows, PanelAlpha);
            Interface.DrawSprite(g, Interface.QuickChangeSheet, PowderIconX, PowderIconY, 0, PowderIconV, PowderIconSize, PowderIconSize, PanelColor);
            Interface.DrawSprite(g, Interface.QuickChangeSheet, TimesX, TimesY, PowderIconSize, PowderIconV, TimesSize, TimesSize, PanelColor);

            //CommonMenuMes1's line_pos puts each line itself, without the 3 pixel lift of laid out text.
            Interface.DrawText(g, PowderFirstLine, PowderFirstLineX, PowderFirstLineY + GaijiFont.ScreenLift, GaijiFont.MenuStyle, PanelAlpha);
            Interface.DrawText(g, PowderSecondLine, PowderSecondLineX, PowderSecondLineY + GaijiFont.ScreenLift, GaijiFont.MenuStyle, PanelAlpha);

            int Count = PowderCount;
            int NumberX = CountX + (CountDigitWidth >> 1) * Count.ToString().Length;
            Interface.DrawNumber(g, Interface.StayFrameSheet, Count, NumberX + CountDigitOverlap, CountY, 0, CountDigitV, CountDigitWidth, CountDigitHeight,
                CountDigitOverlap, PanelColor);
        }
    }
}
