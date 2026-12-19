using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The Allies page of the dungeon menu (BTLMENU_PAGE_CHARA: InitMenuChara, BattleMenuCharaKey and DrawCharaSelect in battlemenu.cpp). The
    /// party's six places stand on a green ring, the current character in front; Up or Right brings the member on the lower left to the front,
    /// Down or Left the one on the upper left, one place every 21 frames while held. The front member shows its status panel and the others their
    /// small bars. Confirm changes to the front member when it is in the party, alive and not already controlled: the ring grows and fades for
    /// 21 frames and the whole menu closes at once. Cancel closes the page. A hovering character over a drop refuses any change with a message.
    /// </summary>
    public class AlliesMenu
    {
        public enum PageStates { Open, Select, Turn, Close, Change }

        public enum PageResults { None, Back, Change }

        /// <summary>
        /// The game's ring has six places; a larger party adds places, an empty place shows the unknown face.
        /// </summary>
        public const int MinimumSlotCount = 6;

        private const int OpenTicks = 20;
        private const int TurnTicks = 21;
        private const int ChangeTicks = 20;
        private const float RingRadius = 118f;
        private const int RingCentreX = 394;
        private const int RingCentreY = 120;
        private const int RingX = 0x12A;
        private const int RingY = 0x32;
        private const int RingSize = 0x118;
        private const int RingTextureSize = 128;
        private const int RingAlphaScale = 0x8C;
        private const int OpenBrightStep = 10;
        private const int CloseBrightStep = 12;
        private const int ChangeBrightStep = 3;
        private const int ChangeRingAlphaStep = 10;
        private const int ChangeFaceAlphaStep = 2;
        private const int TurnPanelAlphaStep = 10;
        private const int UpperLeftPlace = 1;
        private const int FaceSize = 90;
        private const int FrontFaceSize = 106;
        private const int FrontFaceShift = 14;
        private const float FaceGrowth = 0.6666667f;
        private const int FaceCell = 0x6A;
        private const int FallenShade = 0x50;
        private const int VisibleHeight = 448;
        private const int OtherStatusX = 23;
        private const int OtherStatusY = 86;
        private const int PanelOffsetX = 29;
        private const int PanelOffsetY = 3;
        private const int PanelMinimumX = -300;
        private const int PanelMaximumX = 0x28A;
        private const int PanelMinimumY = -130;
        private const int MemberBracketX = 92;
        private const int OtherBracketX = 246;
        private const int BracketY = 94;
        private const int MemberBracketWidth = 0x102;
        private const int OtherBracketWidth = 0x6E;
        private const int BracketHeight = 0x82;
        private const int MemberHandX = 0x3C;
        private const int OtherHandX = 0xA0;
        private const int HandY = 160;
        private const float HandEase = 4f;
        private const int NumberWidth = 12;
        private const int NumberHeight = 14;
        private const int NumberU = 0x40;
        private const int NumberV = 0x88;
        private const int NumberOverlap = 1;
        private const int StatusDigitV = 176;
        private const int LowStatusDigitV = 188;
        private const int StatusDigitSize = 12;
        private const int StatusSlashU = 0x78;
        private const float LowRatio = 0.3f;
        private const float VeryLowRatio = 0.15f;
        private const float FullHP = 200f;
        private const float FullWHP = 99f;
        private const float StatusBarLength = 148f;
        private const int NameCell = 0x16;
        private const int NameCellHeight = 0x17;
        private const int NameHeight = 0x15;
        private const int NameStep = 0x14;
        private const int NameLettersPerRow = 10;
        private const int NameShadow = 10;
        private const string NameLetters = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz";
        private const int AilmentWidth = 0x44;
        private const int AilmentHeight = 0x24;
        private const int AilmentScreenHeight = 0x23;
        private const int AilmentBob = 4;
        private const float AilmentBobStep = MathHelper.Pi / 50f;
        private const int NoAilmentIcon = -1;
        private const int StaminaIcon = 1;
        private const int CurseIcon = 2;
        private const int FreezeIcon = 3;
        private const int PoisonIcon = 4;
        private const int GooIcon = 5;
        private const int FallenIcon = 0;
        private const int SmallBarLength = 52;
        private const int SmallBarLowLength = 15;
        private const int SmallBackWidth = 58;
        private const int DropWidth = 0x12;
        private const int WaterPerDrop = 10;
        private const float WaterPerDropStage = 2.5f;
        private const int WaterDropAlpha = 0x50;
        private const string EmptyPlaceHelp = "???";

        /// <summary>
        /// BattleMenuCharaKey: Osmond over ground of kind 10 shows allmenu 0x1A1 on Confirm, with the refusal sound, in the menu's message
        /// place.
        /// </summary>
        public const string OverDropNotice = "Cannot change to\nother ally here.";
        private const int NoticeX = 0x44;
        private const int NoticeY = 0x156;

        private readonly BrightSkyInterface Interface;
        private int[] ArrayPlace;
        private float[] ArraySlotX;
        private float[] ArraySlotY;
        private int SlotCount;
        private float PlaceAngle;

        private DungeonPartyMember[] ArrayMember;
        private DungeonPlayer Player;
        private int CurrentMember;
        private int FrontMember;
        private int Ticks;
        private float TurnStep;
        private float ChangeRadius;
        private float HandX;
        private int BracketPhase;
        private float AilmentPhase;
        private string Notice;

        public PageStates State;

        /// <summary>
        /// The member Confirm changed to, once the page returns Change.
        /// </summary>
        public int ChosenMember;

        /// <summary>
        /// The town's page (BattleMenuCharaKey in town mode): the members turn and show, but Confirm is always refused.
        /// </summary>
        public bool IsViewOnly;

        public AlliesMenu(BrightSkyInterface Interface)
        {
            this.Interface = Interface;
            SetSlotCount(MinimumSlotCount);
            ArrayMember = new DungeonPartyMember[0];
            State = PageStates.Open;
            Notice = string.Empty;
        }

        /// <summary>
        /// InitMenuChara: every place counts from the current character, which stands in front; the ring grows out of its centre.
        /// ArrayMember holds the party in its order, one place each; the ring has six places or one per member when there are more.
        /// </summary>
        public void Open(DungeonPlayer Player, DungeonPartyMember[] ArrayMember, int CurrentMember)
        {
            this.Player = Player;
            this.ArrayMember = ArrayMember;
            IsViewOnly = false;
            SetSlotCount(Math.Max(MinimumSlotCount, ArrayMember.Length));
            this.CurrentMember = CurrentMember;
            FrontMember = CurrentMember;
            ChosenMember = CurrentMember;
            Notice = string.Empty;
            for (int S = 0; S < SlotCount; ++S)
            {
                ArrayPlace[S] = (S - CurrentMember + SlotCount) % SlotCount;
            }

            State = PageStates.Open;
            Ticks = 0;
            TurnStep = 0f;
            ChangeRadius = RingRadius;
            HandX = MemberHandX;
            PlaceSlots(0f, -PlaceAngle);
        }

        /// <summary>
        /// The help window's text: the front member's name and description, "???" for an empty place; nothing while the page changes character.
        /// </summary>
        public string GetHelpText()
        {
            if (!IsMember(FrontMember))
            {
                return EmptyPlaceHelp;
            }

            PlayerCharacter FrontCharacter = ArrayMember[FrontMember].Character;
            return "\"" + FrontCharacter.Name + "\"\n" + FrontCharacter.Description;
        }

        public bool IsHelpShown
        {
            get
            {
                return State != PageStates.Change;
            }
        }

        /// <summary>
        /// One frame of the page. The page only takes input while it selects; it says Back when Cancel closes it (the close keeps running while
        /// the menu brings its icons back) and Change once the change's frames are over.
        /// </summary>
        public PageResults Update()
        {
            switch (State)
            {
                case PageStates.Open:
                    Ticks = Math.Min(OpenTicks, Ticks + 1);
                    PlaceSlots(RingRadius / OpenTicks * Ticks, -PlaceAngle + PlaceAngle / OpenTicks * Ticks);
                    break;

                case PageStates.Select:
                    return UpdateSelect();

                case PageStates.Turn:
                    UpdateTurn();
                    break;

                case PageStates.Close:
                    ++Ticks;
                    break;

                case PageStates.Change:
                    ++Ticks;
                    ChangeRadius += Ticks;
                    PlaceSlots(ChangeRadius, 0f);
                    if (Ticks > ChangeTicks)
                    {
                        return PageResults.Change;
                    }

                    break;
            }

            return PageResults.None;
        }

        /// <summary>
        /// The page is ready once it has grown for 20 frames (the menu also waits for its icons).
        /// </summary>
        public bool IsOpened
        {
            get
            {
                return State == PageStates.Open && Ticks >= OpenTicks;
            }
        }

        public void StartSelect()
        {
            State = PageStates.Select;
            Ticks = 0;
        }

        private PageResults UpdateSelect()
        {
            if (InputHelper.InputUpHold() || InputHelper.InputRightHold())
            {
                StartTurn(1);
                return PageResults.None;
            }

            if (InputHelper.InputDownHold() || InputHelper.InputLeftHold())
            {
                StartTurn(-1);
                return PageResults.None;
            }

            if (InputHelper.InputCancelPressed())
            {
                Player.Sounds.Play(DungeonSoundNumbers.MenuRefuse);
                State = PageStates.Close;
                Ticks = 0;
                return PageResults.Back;
            }

            if (InputHelper.InputConfirmPressed())
            {
                if (Player.IsOverDrop)
                {
                    Notice = OverDropNotice;
                    Player.Sounds.Play(DungeonSoundNumbers.MenuRefuse);
                }
                else if (IsViewOnly || !IsMember(FrontMember) || !ArrayMember[FrontMember].IsAlive)
                {
                    Player.Sounds.Play(DungeonSoundNumbers.MenuRefuse);
                }
                else if (FrontMember != CurrentMember)
                {
                    Player.Sounds.Play(DungeonSoundNumbers.MenuConfirm);
                    ChosenMember = FrontMember;
                    State = PageStates.Change;
                    Ticks = 0;
                    ChangeRadius = RingRadius;
                }
            }

            return PageResults.None;
        }

        /// <summary>
        /// MenuCharaMove: a twentieth of a place each frame; Direction 1 brings the member on the lower left (the last place) to the front.
        /// </summary>
        private void StartTurn(int Direction)
        {
            TurnStep = Direction * PlaceAngle / OpenTicks;
            Notice = string.Empty;
            FrontMember = (FrontMember - Direction + SlotCount) % SlotCount;
            State = PageStates.Turn;
            Ticks = 0;
            Player.Sounds.Play(DungeonSoundNumbers.MenuCursor);
        }

        private void UpdateTurn()
        {
            ++Ticks;
            if (Ticks >= TurnTicks)
            {
                int Direction = 1;
                if (TurnStep < 0f)
                {
                    Direction = -1;
                }

                for (int S = 0; S < SlotCount; ++S)
                {
                    ArrayPlace[S] = (ArrayPlace[S] + Direction + SlotCount) % SlotCount;
                }

                Ticks = 0;
                TurnStep = 0f;
                State = PageStates.Select;
                PlaceSlots(RingRadius, 0f);
                return;
            }

            PlaceSlots(RingRadius, TurnStep * Ticks);
        }

        /// <summary>
        /// SysChara's x and y: each place at Radius from the centre, place 0 at pi (the left), the others a place's share of a turn further each.
        /// </summary>
        private void PlaceSlots(float Radius, float ExtraAngle)
        {
            for (int S = 0; S < SlotCount; ++S)
            {
                float Angle = MathHelper.Pi + PlaceAngle * ArrayPlace[S] + ExtraAngle;
                ArraySlotX[S] = (float)(Radius * Math.Cos(Angle));
                ArraySlotY[S] = (float)(Radius * Math.Sin(Angle));
            }
        }

        private bool IsMember(int Member)
        {
            return Member < ArrayMember.Length && ArrayMember[Member] != null && ArrayMember[Member].Player != null;
        }

        private void SetSlotCount(int NewSlotCount)
        {
            SlotCount = NewSlotCount;
            PlaceAngle = MathHelper.TwoPi / SlotCount;
            ArrayPlace = new int[SlotCount];
            ArraySlotX = new float[SlotCount];
            ArraySlotY = new float[SlotCount];
        }

        private int GetBright()
        {
            int Bright = BrightSkyInterface.FullIntensity;
            switch (State)
            {
                case PageStates.Open:
                    Bright = OpenBrightStep * Ticks;
                    break;

                case PageStates.Close:
                    Bright = BrightSkyInterface.FullIntensity - CloseBrightStep * Ticks;
                    break;

                case PageStates.Change:
                    Bright = BrightSkyInterface.FullIntensity - ChangeBrightStep * Ticks;
                    break;
            }

            return Math.Max(0, Math.Min(BrightSkyInterface.FullIntensity, Bright));
        }

        public void Draw(CustomSpriteBatch g, int VibeTicks)
        {
            int Bright = GetBright();
            int RingAlpha = Bright;
            if (State == PageStates.Change)
            {
                RingAlpha = Math.Max(0, Math.Min(BrightSkyInterface.FullIntensity, BrightSkyInterface.FullIntensity - ChangeRingAlphaStep * Ticks));
            }

            Interface.DrawAdditiveSprite(g, Interface.RingSheet, new Rectangle(RingX, RingY, RingSize, RingSize), 0, 0, RingTextureSize, RingTextureSize,
                RingAlpha * RingAlphaScale / BrightSkyInterface.FullIntensity);

            AilmentPhase += AilmentBobStep;
            for (int S = 0; S < SlotCount; ++S)
            {
                DrawSlot(g, S, Bright);
            }

            if (State == PageStates.Select || State == PageStates.Turn)
            {
                DrawBracketsAndHand(g, VibeTicks);
            }

            if (Notice.Length > 0 && State == PageStates.Select)
            {
                Interface.DrawText(g, Notice, NoticeX, NoticeY, GaijiFont.MenuStyle, BrightSkyInterface.FullIntensity);
            }
        }

        public string GetNotice()
        {
            return Notice;
        }

        private void DrawSlot(CustomSpriteBatch g, int Slot, int Bright)
        {
            int Place = ArrayPlace[Slot];
            float FaceX = RingCentreX + ArraySlotX[Slot];
            float FaceY = RingCentreY + ArraySlotY[Slot];
            float Size = FaceSize;
            float DrawX = FaceX;
            int FaceAlpha = Bright;
            int StatusAlpha = Bright;
            int PanelAlpha = 0;
            bool IsTurning = State == PageStates.Turn;

            if (IsTurning && ((TurnStep > 0f && Place == SlotCount - 1) || (TurnStep < 0f && Place == UpperLeftPlace)))
            {
                float Step = FaceGrowth * Ticks;
                DrawX = FaceX - Step;
                Size = FaceSize + Step;
                PanelAlpha = BrightSkyInterface.FullIntensity * Ticks / TurnTicks;
                StatusAlpha = BrightSkyInterface.FullIntensity - PanelAlpha;
            }

            if (Place == 0)
            {
                if (State == PageStates.Select || IsTurning)
                {
                    DrawX = FaceX + FaceGrowth * (Ticks - TurnTicks);
                    Size = FrontFaceSize - FaceGrowth * Ticks;
                    StatusAlpha = Bright * Ticks / TurnTicks;
                    if (TurnStep == 0f)
                    {
                        FaceAlpha = BrightSkyInterface.FullIntensity;
                        PanelAlpha = BrightSkyInterface.FullIntensity;
                    }
                    else
                    {
                        PanelAlpha = Math.Max(0, BrightSkyInterface.FullIntensity - TurnPanelAlphaStep * Ticks);
                    }
                }
                else
                {
                    Size = FrontFaceSize;
                    DrawX = FaceX - FrontFaceShift;
                    StatusAlpha = 0;
                    FaceAlpha = Bright;
                    PanelAlpha = Bright;
                }
            }

            if (State == PageStates.Change)
            {
                FaceAlpha = Math.Max(0, BrightSkyInterface.FullIntensity - ChangeFaceAlphaStep * Ticks);
            }

            if (IsMember(Slot))
            {
                DungeonPlayer Member = ArrayMember[Slot].Player;
                DrawOtherStatus(g, (int)FaceX + OtherStatusX, (int)FaceY + OtherStatusY, Member, StatusAlpha);
                float BoxX = RingCentreX + ArraySlotX[Slot] - PanelOffsetX;
                float BoxY = RingCentreY + ArraySlotY[Slot] - PanelOffsetY;
                if (BoxX >= PanelMinimumX && BoxX <= PanelMaximumX && FaceY >= PanelMinimumY && FaceY <= VisibleHeight)
                {
                    DrawSelectedStatus(g, BoxX, BoxY, ArrayMember[Slot], PanelAlpha);
                }
            }

            if (!(DrawX > 0f && DrawX < BrightSkyInterface.ScreenWidth && FaceY > 0f && FaceY < VisibleHeight))
            {
                return;
            }

            int SizeOnScreen = (int)Size;
            if (IsMember(Slot))
            {
                int Shade = BrightSkyInterface.FullIntensity;
                if (!ArrayMember[Slot].IsAlive)
                {
                    Shade = FallenShade;
                }

                DungeonPartyMember SlotMember = ArrayMember[Slot];
                if (SlotMember.FaceSheet != null)
                {
                    Interface.DrawStretchedSprite(g, SlotMember.FaceSheet, new Rectangle((int)DrawX, (int)FaceY, SizeOnScreen, SizeOnScreen), SlotMember.Character.FaceX,
                        SlotMember.Character.FaceY, FaceCell, FaceCell, BrightSkyInterface.GetColor(Shade, Shade, Shade, FaceAlpha));
                }
            }
            else if (Place == 0)
            {
                Interface.DrawStretchedSprite(g, Interface.FrontEmptyPlaceSheet, new Rectangle((int)DrawX, (int)FaceY, SizeOnScreen, SizeOnScreen), 0xC, 0xC, 0x6A, 0x6A,
                    BrightSkyInterface.GetAlpha(FaceAlpha));
            }
            else
            {
                Interface.DrawStretchedSprite(g, Interface.EmptyPlaceSheet, new Rectangle((int)DrawX, (int)FaceY, SizeOnScreen - 1, SizeOnScreen - 1), 0x13, 0x13, 0x5A,
                    0x5A, BrightSkyInterface.GetAlpha(FaceAlpha));
            }
        }

        /// <summary>
        /// DrawOtherCharaStatus: three slanted bars under a face for HP, WHP and water, each a dark back, a grey trough and its fill; the HP bar
        /// turns pink once 15 or less of its 52 texels are left.
        /// </summary>
        private void DrawOtherStatus(CustomSpriteBatch g, int X, int Y, DungeonPlayer Member, int Alpha)
        {
            if (Alpha <= 0)
            {
                return;
            }

            int BarX = X - 5;
            int BarY = Y + 3;
            if (BarY > 0xDC)
            {
                --BarY;
            }

            Color BackColor = BrightSkyInterface.GetColor(0x14, 0x14, 0x14, Alpha);
            Color TroughColor = BrightSkyInterface.GetColor(0x4F, 0x4F, 0x4F, Alpha);

            float MaximumHP = Math.Max(1f, Member.MaximumHP);
            int HPLength = (int)(SmallBarLength * Member.HP / MaximumHP);
            Color HPColor = BrightSkyInterface.GetColor(0x4D, 0xE7, 0xA5, Alpha);
            if (HPLength <= SmallBarLowLength)
            {
                HPColor = BrightSkyInterface.GetColor(0xD6, 0x76, 0xEA, Alpha);
            }

            Interface.FillBox(g, BarX - 3, ((BarY - 2) >> 1) * 2, SmallBackWidth, 6, BackColor);
            Interface.FillBox(g, BarX, (BarY >> 1) * 2, SmallBarLength, 4, TroughColor);
            Interface.FillBox(g, BarX, (BarY >> 1) * 2, HPLength, 4, HPColor);

            float MaximumWHP = Math.Max(1f, Member.Weapon.MaximumWHP);
            int WHPLength = (int)(SmallBarLength * Member.Weapon.WHP / MaximumWHP);
            Interface.FillBox(g, BarX + 1, ((BarY + 4) >> 1) * 2, SmallBackWidth, 6, BackColor);
            Interface.FillBox(g, BarX + 4, ((BarY + 6) >> 1) * 2, SmallBarLength, 4, TroughColor);
            Interface.FillBox(g, BarX + 4, ((BarY + 6) >> 1) * 2, WHPLength, 4, BrightSkyInterface.GetColor(0xFF, 0xB1, 0x49, Alpha));

            int MaximumWater = Math.Max(1, (int)Member.MaximumWater);
            int WaterLength = (int)Member.Water * SmallBarLength / MaximumWater;
            Interface.FillBox(g, BarX + 5, ((BarY + 10) >> 1) * 2, SmallBackWidth, 8, BackColor);
            Interface.FillBox(g, BarX + 8, ((BarY + 12) >> 1) * 2, SmallBarLength, 4, TroughColor);
            Interface.FillBox(g, BarX + 8, ((BarY + 12) >> 1) * 2, WaterLength, 4, BrightSkyInterface.GetColor(0xC8, 0xEF, 0xF2, Alpha));
        }

        /// <summary>
        /// DrawSelCharaStatus: the status panel of the front member, its defense, name, HP, WHP and water, its weapon with its attack, and the
        /// label of its worst ailment. X, Y is the box point beside the face (247, 117 at rest).
        /// </summary>
        private void DrawSelectedStatus(CustomSpriteBatch g, float X, float Y, DungeonPartyMember Member, int Alpha)
        {
            if (Alpha <= 0)
            {
                return;
            }

            DungeonPlayer Status = Member.Player;
            Color PanelColor = BrightSkyInterface.GetAlpha(Alpha);
            int PanelX = (int)(X - 144f);
            float Top = Y + 1f;
            int PanelY = (int)(Top - 24f);
            Interface.DrawSprite(g, Interface.CharacterStatusSheet, PanelX, PanelY - 1, 0, 0, 0x100, 0x88, PanelColor);
            DrawMenuNumber(g, Interface.CharacterStatusSheet, Status.Defense, PanelX + 0x5E, PanelY + 0x72, NumberU, NumberV, NumberWidth, NumberHeight, PanelColor);

            DrawCommonStatus(g, (int)(X - 132f), (int)(Y + 10f), Status, Alpha);
            DrawName(g, (int)(X - 110f), (int)(Top - 18f), Member.Character.Name, Alpha);

            int WeaponX = (int)(X - 130f);
            int WeaponY = (int)(Y + 70f);
            int IconIndex = Status.Weapon.Definition.IconIndex;
            if (IconIndex >= 0)
            {
                Interface.DrawSprite(g, Interface.WeaponIconSheet, WeaponX + 2, WeaponY + 2, (IconIndex % BrightSkyInterface.IconsPerRow) * BrightSkyInterface.IconSize,
                    (IconIndex / BrightSkyInterface.IconsPerRow) * BrightSkyInterface.IconSize, BrightSkyInterface.IconSize, BrightSkyInterface.IconSize, PanelColor);
                DrawMenuNumber(g, Interface.CharacterStatusSheet, Status.Weapon.GetTotalAttack(), WeaponX + 0x20, WeaponY + 0x14, NumberU, NumberV, NumberWidth,
                    NumberHeight, PanelColor);
            }

            DrawAilmentLabel(g, (int)(X - 40f), (int)(Y + 68f), Status, Alpha);
        }

        /// <summary>
        /// DngComStatus: the HP and WHP bars, each as long as its maximum against 200 and 99, filled by a gradient with the values beside it,
        /// then the water drops, one socket per 10 of maximum water.
        /// </summary>
        private void DrawCommonStatus(CustomSpriteBatch g, int X, int Y, DungeonPlayer Status, int Alpha)
        {
            int Left = X - 6;
            if (Y % 2 == 0)
            {
                --Y;
            }

            Color SheetColor = BrightSkyInterface.GetAlpha(Alpha);
            float MaximumHP = Status.MaximumHP;
            if (MaximumHP < 1f)
            {
                MaximumHP = 32f;
            }

            float MaximumWHP = Status.Weapon.MaximumWHP;
            if (MaximumWHP < 1f)
            {
                MaximumWHP = 32f;
            }

            for (int R = 0; R < 2; ++R)
            {
                float Value = Status.HP;
                float Maximum = MaximumHP;
                float Full = FullHP;
                Color LeftColor = BrightSkyInterface.GetColor(0x40, 0xC1, 0x82, Alpha);
                Color RightColor = BrightSkyInterface.GetColor(0x00, 0x81, 0xFF, Alpha);
                if (R == 1)
                {
                    Value = Status.Weapon.WHP;
                    Maximum = MaximumWHP;
                    Full = FullWHP;
                    LeftColor = BrightSkyInterface.GetColor(0xFF, 0x80, 0x00, Alpha);
                    RightColor = BrightSkyInterface.GetColor(0xFF, 0x20, 0x00, Alpha);
                }
                else if (Value < VeryLowRatio * Maximum)
                {
                    LeftColor = BrightSkyInterface.GetColor(0xFF, 0x00, 0x00, Alpha);
                    RightColor = BrightSkyInterface.GetColor(0x3F, 0x00, 0x00, Alpha);
                }
                else if (Value < LowRatio * Maximum)
                {
                    LeftColor = BrightSkyInterface.GetColor(0xFF, 0x00, 0xC6, Alpha);
                    RightColor = BrightSkyInterface.GetColor(0x3F, 0x00, 0x31, Alpha);
                }

                int Length = (int)(StatusBarLength * Maximum / Full);
                Interface.DrawStretchedSprite(g, Interface.CharacterStatusSheet, new Rectangle(Left + 0x10, Y + 5, 4, 0xF), 0x10, 0xB0, 4, 0x10, SheetColor);
                Interface.DrawStretchedSprite(g, Interface.CharacterStatusSheet, new Rectangle(Left + 0x14, Y + 5, Length, 0xF), 0x14, 0xB0, 4, 0x10, SheetColor);
                Interface.DrawStretchedSprite(g, Interface.CharacterStatusSheet, new Rectangle(Left + 0x13 + Length, Y + 5, 4, 0xF), 0x18, 0xB0, 4, 0x10, SheetColor);
                int Fill = (int)(Length * Value / Maximum);
                Interface.DrawGradient(g, Left + 0x14, Y + 6, Fill, 6, LeftColor, RightColor);

                int NumberX = Math.Min(Left + 0x4C + Length, X + 0x9A);
                int DigitV = StatusDigitV;
                int ShownValue = (int)Math.Ceiling(Value);
                int ShownMaximum = (int)Math.Ceiling(Maximum);
                if (ShownValue < LowRatio * ShownMaximum)
                {
                    DigitV = LowStatusDigitV;
                }

                int End = DrawMenuNumber(g, Interface.StayFrameSheet, ShownMaximum, NumberX, Y + 6, 0, DigitV, StatusDigitSize, StatusDigitSize + 1, SheetColor);
                Interface.DrawSprite(g, Interface.StayFrameSheet, End - 11, Y + 6, StatusSlashU, DigitV, StatusDigitSize, StatusDigitSize, SheetColor);
                DrawMenuNumber(g, Interface.StayFrameSheet, ShownValue, End - 11, Y + 6, 0, DigitV, StatusDigitSize, StatusDigitSize + 1, SheetColor);
                Y += 0x10;
            }

            int DropCount = (int)Status.MaximumWater / WaterPerDrop;
            int DropX = Left + 0x12;
            for (int D = 0; D < DropCount - 1; ++D)
            {
                Interface.DrawStretchedSprite(g, Interface.CharacterStatusSheet, new Rectangle(DropX, Y + 5, DropWidth, 0x13), 0x22, 0x9C, DropWidth, 0x14, SheetColor);
                DropX += DropWidth;
            }

            Interface.DrawSprite(g, Interface.CharacterStatusSheet, DropX, Y + 5, 0x34, 0x9C, 0x18, 0x14, SheetColor);

            Color WaterColor = BrightSkyInterface.GetAlpha((Alpha * WaterDropAlpha) >> 7);
            int Water = (int)Status.Water;
            int FullDrops = Water / WaterPerDrop;
            for (int D = 0; D < FullDrops; ++D)
            {
                Interface.DrawSprite(g, Interface.CharacterStatusSheet, Left + 0x13 + D * DropWidth, Y, 0, 0x88, 0x10, 0x14, WaterColor);
            }

            int Rest = Water % WaterPerDrop;
            if (Rest != 0)
            {
                Interface.DrawSprite(g, Interface.CharacterStatusSheet, Left + 0x13 + FullDrops * DropWidth, Y, (3 - (int)(Rest / WaterPerDropStage)) * 16, 0x88, 0x10, 0x14,
                    WaterColor);
            }
        }

        /// <summary>
        /// CharaSelectNameDraw2: the name in the 22 by 22 letters of the alphabet sheet, centred on X + 0x44 and drawn from its last letter
        /// leftward, 20 apart, each over a dark copy 2 right and 2 down. Letters the sheet lacks leave their cell empty.
        /// </summary>
        private void DrawName(CustomSpriteBatch g, int X, int Y, string Name, int Alpha)
        {
            int LetterCount = Name.Length;
            if (LetterCount == 0)
            {
                return;
            }

            int Width = LetterCount * NameCell;
            int DrawX = X + 0x44 + (Width >> 1) - ((Width / LetterCount) >> 1);
            Color ShadowColor = BrightSkyInterface.GetColor(NameShadow, NameShadow, NameShadow, Alpha);
            Color LetterColor = BrightSkyInterface.GetAlpha(Alpha);
            for (int L = LetterCount - 1; L >= 0; --L)
            {
                int Cell = NameLetters.IndexOf(Name[L]);
                if (Cell >= 0)
                {
                    int U = (Cell % NameLettersPerRow) * NameCell;
                    int V = (Cell / NameLettersPerRow) * NameCell;
                    Interface.DrawStretchedSprite(g, Interface.NameLetterSheet, new Rectangle(DrawX + 2, Y + 2, NameCell, NameHeight), U, V, NameCell, NameCellHeight, ShadowColor);
                    Interface.DrawStretchedSprite(g, Interface.NameLetterSheet, new Rectangle(DrawX, Y, NameCell, NameHeight), U, V, NameCell, NameCellHeight, LetterColor);
                }

                DrawX -= NameStep;
            }
        }

        /// <summary>
        /// CharaStatusMsgDraw: the label of the battle status sheet for the member's ailment, bobbing 4 up and down; when several apply the
        /// last of goo, curse, poison, stamina and freeze wins, and a fallen member shows "knocked out".
        /// </summary>
        private void DrawAilmentLabel(CustomSpriteBatch g, int X, int Y, DungeonPlayer Status, int Alpha)
        {
            int Icon = NoAilmentIcon;
            if (Status.HasAilment(DungeonPlayer.Ailments.Goo))
            {
                Icon = GooIcon;
            }

            if (Status.HasAilment(DungeonPlayer.Ailments.Curse))
            {
                Icon = CurseIcon;
            }

            if (Status.HasAilment(DungeonPlayer.Ailments.Poison))
            {
                Icon = PoisonIcon;
            }

            if (Status.HasAilment(DungeonPlayer.Ailments.Stamina))
            {
                Icon = StaminaIcon;
            }

            if (Status.HasAilment(DungeonPlayer.Ailments.Freeze))
            {
                Icon = FreezeIcon;
            }

            if (Status.HP <= 0)
            {
                Icon = FallenIcon;
            }

            if (Icon == NoAilmentIcon)
            {
                return;
            }

            int BobY = Y + (int)(AilmentBob * Math.Sin(AilmentPhase));
            Interface.DrawStretchedSprite(g, Interface.BattleStatusSheet, new Rectangle(X, BobY, AilmentWidth, AilmentScreenHeight), (Icon / 3) * AilmentWidth + 0x78,
                (Icon % 3) * AilmentHeight + 0x14, AilmentWidth, AilmentHeight, BrightSkyInterface.GetAlpha(Alpha));
        }

        /// <summary>
        /// The brackets around the front member's panel (or the empty place) and the hand easing beside them.
        /// </summary>
        private void DrawBracketsAndHand(CustomSpriteBatch g, int VibeTicks)
        {
            int TargetX = OtherHandX;
            if (IsMember(FrontMember))
            {
                TargetX = MemberHandX;
                Interface.DrawLargeMenuBrackets(g, MemberBracketX, BracketY, MemberBracketWidth, BracketHeight, BracketPhase, BrightSkyInterface.FullIntensity);
            }
            else
            {
                Interface.DrawLargeMenuBrackets(g, OtherBracketX, BracketY, OtherBracketWidth, BracketHeight, BracketPhase, BrightSkyInterface.FullIntensity);
            }

            BracketPhase = (BracketPhase + 1) % BrightSkyInterface.BracketCycle;
            HandX += (TargetX - HandX) / HandEase;
            Interface.DrawHand(g, (int)HandX, HandY, VibeTicks, BrightSkyInterface.PointingHandU);
        }

        /// <summary>
        /// DrawMenuNumber with its overlap of 1, returning where its leftmost digit starts.
        /// </summary>
        private int DrawMenuNumber(CustomSpriteBatch g, Texture2D Sheet, int Value, int RightX, int Y, int U, int V, int Width,
            int Height, Color DigitColor)
        {
            Interface.DrawNumber(g, Sheet, Value, RightX + NumberOverlap, Y, U, V, Width, Height, NumberOverlap, DigitColor);
            int DigitCount = Math.Max(1, Math.Max(0, Value).ToString().Length);
            return RightX - DigitCount * (Width - NumberOverlap);
        }
    }
}
