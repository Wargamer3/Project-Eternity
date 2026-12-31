using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The weapon page of the menu (WeaponMenuMainKey and WeaponMenuDraw): the ten places of a character's weapons in a row, each weapon in 3D between
    /// its name and its values, under the party's faces. Left and Right go along the row, L and R change character, and a weapon opens its
    /// buttons (WeaponCommandMenu) or its attachments (WeaponCustomizer). The screen loads the weapons' models and draws them between DrawBack and
    /// DrawFront.
    /// </summary>
    public class WeaponMenu
    {
        public enum PageStates { Closed, Opening, Opened, List, Commands, Customize, Warning, ChangeCharacter, Closing }

        private const int FacePlaceCount = 6;
        private const int OpenTicks = 18;
        private const int AlphaStep = 9;
        private const int CharacterAlphaStep = 5;
        private const float Ease = 0.25f;

        private const int SlotStep = 0xD6;
        private const float SlotDepthStep = 16f;
        private const int SelectedX = 0xE8;
        private const int CustomizedX = 80;
        private const float SelectedDepth = 2f;
        private const float CustomizedDepth = -9f;
        private const int FirstShownX = -0x60;
        private const int LastShownX = 0x277;
        private const int RowY = 0xA0;

        private const int FaceStep = 0x6E;
        private const int FaceX = 0x10E;
        private const int FaceY = 0xE;
        private const int FaceSize = 100;
        private const int FaceTexelSize = 0x6A;
        private const int EmptyFaceTexel = 0x8C;
        private const int BlinkTicks = 50;
        private const int BlinkShownTicks = 30;

        private const int ShadowSize = 100;
        private const int NameCentreX = 22 + 0x42;
        private const int NameY = 0x72;
        private const int LevelDigitShift = 8;
        private const int NameBoardBrightness = BrightSkyInterface.FullIntensity;
        private const int PowdersX = 0x4E;
        private const int PowdersY = 0x144;

        private const int CursedMessage = 411;
        private const int NoWeaponChangeMessage = 412;

        /// <summary>
        /// DrawAallWeapon: the weapon stands up, leans and, once selected, turns around in 219 ticks. An equipped one hops as high as 1.
        /// </summary>
        private const float WeaponLean = 0.62831855f;
        private const float WeaponHeight = -1.3f;
        private const int SpinTicks = 219;
        private const int SpinCentre = 110;
        private const float HopStep = 0.34906587f;

        /// <summary>
        /// MGSetProjection(800) for a picture of 448 lines, whose middle is the line 224.
        /// </summary>
        private const float ProjectionDistance = 800f;
        private const float ScreenCentreY = 224f;

        private readonly BrightSkyInterface Interface;
        private readonly PlayerPad Pad;
        private readonly ItemPack Pack;
        private readonly MenuMessages Messages;
        private readonly WeaponStatusBoard StatusBoard;
        private readonly WeaponCustomizer Customizer;
        private readonly Item RepairPowder;
        private readonly Item PowerUpPowder;
        public readonly WeaponCommandMenu Commands;

        /// <summary>
        /// The models of the row's weapons by place, with the paths they were loaded from; the screen loads them.
        /// </summary>
        private readonly CharacterModel[] ArrayModel;
        private readonly string[] ArrayModelPath;

        private DungeonPartyMember[] ArrayMember;
        private DungeonLimitZone.LimitZones LimitZone;
        private int Member;
        private int Slot;
        private int Ticks;
        private int MenuTicks;
        private int BlinkCount;
        private int BracketPhase;
        private int ShownMessage;
        private float FacesX;
        private float RowX;
        private float RowDepth;
        private float HopAngle;
        private Vector2 CursorPosition;

        public PageStates State;

        public WeaponMenu(BrightSkyInterface Interface, PlayerPad Pad, ItemPack Pack, MenuMessages Messages, Random MenuRandom, Item RepairPowder, Item PowerUpPowder)
        {
            this.Pad = Pad;
            this.Interface = Interface;
            this.Pack = Pack;
            this.Messages = Messages;
            this.RepairPowder = RepairPowder;
            this.PowerUpPowder = PowerUpPowder;
            StatusBoard = new WeaponStatusBoard(Interface, Messages);
            Customizer = new WeaponCustomizer(Interface, Pad, Pack, Messages);
            Commands = new WeaponCommandMenu(Interface, Pad, Pack, Messages, MenuRandom);
            ArrayModel = new CharacterModel[WeaponStock.Capacity];
            ArrayModelPath = new string[WeaponStock.Capacity];
            ArrayMember = new DungeonPartyMember[0];
            State = PageStates.Closed;
        }

        private DungeonPartyMember ShownMember
        {
            get
            {
                return ArrayMember[Member];
            }
        }

        private OwnedWeapon SelectedWeapon
        {
            get
            {
                return ShownMember.Stock.ArrayWeapon[Slot];
            }
        }

        /// <summary>
        /// The page is on the screen, coming or going included.
        /// </summary>
        public bool IsOpen
        {
            get
            {
                return State != PageStates.Closed;
            }
        }

        /// <summary>
        /// The menu's own camera and light, for a picture of 448 lines.
        /// </summary>
        public static Matrix ProjectionMatrix
        {
            get
            {
                float Side = BrightSkyInterface.ScreenWidth / 2f / ProjectionDistance;
                return Matrix.CreatePerspectiveOffCenter(-Side, Side, -(BrightSkyInterface.ScreenHeight - ScreenCentreY) / ProjectionDistance, ScreenCentreY / ProjectionDistance,
                    1f, 1000f);
            }
        }

        /// <summary>
        /// Opens on the weapon held by CurrentMember. The party's members carry their stocks. LimitZone is the floor's zone, which may keep the
        /// weapons from changing; IsSerpentSwordFree is WeaponRules' story flag.
        /// </summary>
        public void Open(DungeonPartyMember[] ArrayMember, int CurrentMember, DungeonLimitZone.LimitZones LimitZone, bool IsSerpentSwordFree)
        {
            this.ArrayMember = ArrayMember;
            this.LimitZone = LimitZone;
            Commands.IsSerpentSwordFree = IsSerpentSwordFree;
            Commands.IsOpen = false;
            Customizer.IsOpen = false;
            State = PageStates.Opening;
            Ticks = 0;
            MenuTicks = 0;
            BlinkCount = 0;
            HopAngle = MathHelper.Pi;
            ShownMessage = MenuMessages.NoMessage;
            ShowMember(CurrentMember);
            FacesX = GetFacesTargetX();
            CursorPosition = GetCursorTarget();
        }

        /// <summary>
        /// The icons have arrived: the row takes the player's buttons from now on.
        /// </summary>
        public void StartSelect()
        {
            State = PageStates.List;
        }

        public void Close()
        {
            State = PageStates.Closed;
        }

        public void CloseAtOnce()
        {
            Customizer.PutDown();
            Close();
        }

        private void ShowMember(int NewMember)
        {
            Member = NewMember;
            Slot = Math.Max(0, Array.IndexOf(ShownMember.Stock.ArrayWeapon, ShownMember.Player.Weapon));
            for (int S = 0; S < ArrayModel.Length; ++S)
            {
                ArrayModel[S] = null;
                ArrayModelPath[S] = string.Empty;
            }

            RowX = GetRowTargetX();
            RowDepth = GetRowTargetDepth();
        }

        private bool IsRowAlone()
        {
            return Commands.IsOpen || Customizer.IsOpen;
        }

        private float GetRowTargetX()
        {
            if (Customizer.IsOpen)
            {
                return CustomizedX - Slot * SlotStep;
            }

            return SelectedX - Slot * SlotStep;
        }

        private float GetRowTargetDepth()
        {
            if (Customizer.IsOpen)
            {
                return CustomizedDepth - Slot * SlotDepthStep;
            }

            return SelectedDepth - Slot * SlotDepthStep;
        }

        private float GetFacesTargetX()
        {
            return FaceX - Member * FaceStep;
        }

        private Vector2 GetCursorTarget()
        {
            return new Vector2(0xC0, 0xA5);
        }

        public void Update()
        {
            ++MenuTicks;
            switch (State)
            {
                case PageStates.Opening:
                    ++Ticks;
                    if (Ticks > OpenTicks)
                    {
                        State = PageStates.Opened;
                    }
                    break;

                case PageStates.ChangeCharacter:
                    ++Ticks;
                    if (Ticks * CharacterAlphaStep >= BrightSkyInterface.FullIntensity)
                    {
                        State = PageStates.List;
                    }
                    break;

                case PageStates.List:
                    UpdateList();
                    break;

                case PageStates.Commands:
                    UpdateCommands();
                    break;

                case PageStates.Customize:
                    UpdateCustomize();
                    break;

                case PageStates.Warning:
                    if (Pad.InputConfirmPressed() || Pad.InputCancelPressed())
                    {
                        ShownMessage = MenuMessages.NoMessage;
                        State = PageStates.List;
                    }
                    break;

                case PageStates.Closing:
                    ++Ticks;
                    break;
            }

            FacesX += (GetFacesTargetX() - FacesX) * Ease;
            RowX += (GetRowTargetX() - RowX) * Ease;
            RowDepth += (GetRowTargetDepth() - RowDepth) * Ease;
            CursorPosition += (GetCursorTarget() - CursorPosition) * Ease;
            HopAngle = Math.Min(MathHelper.Pi, HopAngle + HopStep);
        }

        /// <summary>
        /// WEP_MENU_LIST: the row stops at its ends, and the characters follow each other around.
        /// </summary>
        private void UpdateList()
        {
            ++BlinkCount;
            if (Pad.InputCancelPressed())
            {
                ShownMember.Player.Sounds.Play(DungeonSoundNumbers.MenuRefuse);
                State = PageStates.Closing;
                Ticks = 0;
            }
            else if (Pad.InputConfirmPressed())
            {
                if (SelectedWeapon != null)
                {
                    ShownMember.Player.Sounds.Play(DungeonSoundNumbers.MenuConfirm);
                    OpenCommands(WeaponCommandMenu.Commands.Equip);
                }
            }
            else if (MenuKeys.IsPreviousPressed(Pad) && ArrayMember.Length > 1)
            {
                ChangeCharacter(ArrayMember.Length - 1);
            }
            else if (MenuKeys.IsNextPressed(Pad) && ArrayMember.Length > 1)
            {
                ChangeCharacter(1);
            }
            else if (Pad.InputLeftPressed() && Slot > 0)
            {
                --Slot;
                ShownMember.Player.Sounds.Play(DungeonSoundNumbers.MenuCursor);
            }
            else if (Pad.InputRightPressed() && Slot < WeaponStock.Capacity - 1)
            {
                ++Slot;
                ShownMember.Player.Sounds.Play(DungeonSoundNumbers.MenuCursor);
            }
        }

        private void ChangeCharacter(int Step)
        {
            ShowMember((Member + Step) % ArrayMember.Length);
            ShownMember.Player.Sounds.Play(DungeonSoundNumbers.MenuCursor);
            State = PageStates.ChangeCharacter;
            Ticks = 0;
        }

        private void OpenCommands(WeaponCommandMenu.Commands FirstCommand)
        {
            State = PageStates.Commands;
            Commands.Open(ShownMember.Player, ShownMember.Stock, ShownMember.StartingWeapon, SelectedWeapon, FirstCommand);
            Commands.CursorPosition = CursorPosition;
        }

        private void UpdateCommands()
        {
            switch (Commands.Update())
            {
                case WeaponCommandMenu.MenuResults.Equip:
                    Equip();
                    return;

                case WeaponCommandMenu.MenuResults.Customize:
                    State = PageStates.Customize;
                    Customizer.Open(ShownMember.Player, SelectedWeapon, Commands.CursorPosition);
                    return;
            }

            if (!Commands.IsOpen)
            {
                State = PageStates.List;
            }
        }

        /// <summary>
        /// WEP_ACTION_EQUIP: the weapon takes the held one's place, unless a curse or a zone without weapon change keeps the weapon.
        /// </summary>
        private void Equip()
        {
            DungeonPlayer Owner = ShownMember.Player;
            State = PageStates.Warning;
            if (Owner.HasAilment(DungeonPlayer.Ailments.Curse))
            {
                Owner.Sounds.Play(DungeonSoundNumbers.MenuRefuse);
                ShownMessage = CursedMessage;
            }
            else if (LimitZone == DungeonLimitZone.LimitZones.NoWeaponChange)
            {
                Owner.Sounds.Play(DungeonSoundNumbers.MenuRefuse);
                ShownMessage = NoWeaponChangeMessage;
            }
            else
            {
                State = PageStates.List;
                Owner.Weapon = SelectedWeapon;
                Owner.Sounds.Play(DungeonSoundNumbers.WeaponEquip);
                HopAngle = 0f;
            }
        }

        private void UpdateCustomize()
        {
            Customizer.Update();
            if (!Customizer.IsOpen)
            {
                OpenCommands(WeaponCommandMenu.Commands.Customize);
            }
        }

        private int GetPageAlpha()
        {
            switch (State)
            {
                case PageStates.Opening:
                    return Math.Min(BrightSkyInterface.FullIntensity, Ticks * AlphaStep);

                case PageStates.Closing:
                    return Math.Max(0, BrightSkyInterface.FullIntensity - Ticks * AlphaStep);

                default:
                    return BrightSkyInterface.FullIntensity;
            }
        }

        private int GetRowAlpha()
        {
            if (State == PageStates.ChangeCharacter)
            {
                return Math.Min(BrightSkyInterface.FullIntensity, Ticks * CharacterAlphaStep);
            }

            return GetPageAlpha();
        }

        private int GetSlotX(int ShownSlot)
        {
            return (int)RowX + ShownSlot * SlotStep;
        }

        /// <summary>
        /// The places on the screen; only the selected one once its buttons or its attachments are open.
        /// </summary>
        private bool IsSlotShown(int ShownSlot)
        {
            if (IsRowAlone() && ShownSlot != Slot)
            {
                return false;
            }

            int SlotX = GetSlotX(ShownSlot);
            return SlotX >= FirstShownX && SlotX < LastShownX;
        }

        /// <summary>
        /// The model path of the next weapon in sight whose model is not the one loaded for its place, the selected weapon's first; empty without one.
        /// </summary>
        public string GetWantedModelPath()
        {
            int WantedSlot = FindWantedSlot();
            if (WantedSlot < 0)
            {
                return string.Empty;
            }

            return GetModelPath(WantedSlot);
        }

        /// <summary>
        /// The model of GetWantedModelPath, or null when its file is missing.
        /// </summary>
        public void SetWantedModel(CharacterModel WantedModel)
        {
            int WantedSlot = FindWantedSlot();
            ArrayModel[WantedSlot] = WantedModel;
            ArrayModelPath[WantedSlot] = GetModelPath(WantedSlot);
        }

        private string GetModelPath(int ShownSlot)
        {
            return BrightSkyContent.GetHeldWeaponModelPath(ShownMember.Stock.ArrayWeapon[ShownSlot].Definition.ModelPath);
        }

        private int FindWantedSlot()
        {
            if (IsModelWanted(Slot))
            {
                return Slot;
            }

            for (int S = 0; S < ArrayModel.Length; ++S)
            {
                if (IsSlotShown(S) && IsModelWanted(S))
                {
                    return S;
                }
            }

            return -1;
        }

        private bool IsModelWanted(int ShownSlot)
        {
            return ShownMember.Stock.ArrayWeapon[ShownSlot] != null && ArrayModelPath[ShownSlot] != GetModelPath(ShownSlot);
        }

        /// <summary>
        /// The model the screen draws at a place, or null while there is nothing to draw there.
        /// </summary>
        public CharacterModel GetShownModel(int ShownSlot)
        {
            if (!IsSlotShown(ShownSlot) || ShownMember.Stock.ArrayWeapon[ShownSlot] == null || IsModelWanted(ShownSlot))
            {
                return null;
            }

            return ArrayModel[ShownSlot];
        }

        public float GetWeaponOpacity(int ShownSlot)
        {
            float Opacity = GetRowAlpha() / (float)BrightSkyInterface.FullIntensity;
            if (ShownSlot == Slot && Commands.Effect.IsShown)
            {
                Opacity *= Commands.Effect.GetWeaponOpacity();
            }

            return Opacity;
        }

        public Matrix GetWeaponWorld(int ShownSlot)
        {
            float Spin = 0f;
            if (ShownSlot == Slot)
            {
                Spin = MathHelper.Pi * (MenuTicks % SpinTicks - SpinCentre) / SpinCentre;
            }

            float Hop = 0f;
            if (IsEquipped(ShownSlot))
            {
                Hop = (float)Math.Sin(HopAngle);
            }

            PlayerCharacter Owner = ShownMember.Character;
            Vector3 Place = new Vector3(RowDepth + ShownSlot * SlotDepthStep + Owner.MenuWeaponX, WeaponHeight + Owner.MenuWeaponY + Hop, 0f);
            return Matrix.CreateScale(Owner.MenuWeaponScale) * Matrix.CreateRotationX(-MathHelper.PiOver2) * Matrix.CreateRotationY(Spin) * Matrix.CreateRotationZ(WeaponLean)
                * Matrix.CreateTranslation(Place);
        }

        private bool IsEquipped(int ShownSlot)
        {
            OwnedWeapon ShownWeapon = ShownMember.Stock.ArrayWeapon[ShownSlot];
            return ShownWeapon != null && ShownWeapon == ShownMember.Player.Weapon;
        }

        /// <summary>
        /// The menu's help window: what the open buttons or attachments say, else the selected weapon.
        /// </summary>
        public List<string> GetHelpLines()
        {
            if (Customizer.IsOpen)
            {
                return Customizer.GetHelpLines();
            }

            if (Commands.IsOpen)
            {
                List<string> ListLine = Commands.GetHelpLines();
                if (ListLine.Count > 0)
                {
                    return ListLine;
                }
            }

            if (SelectedWeapon == null)
            {
                return new List<string>();
            }

            return MenuMessages.GetDescriptionLines(Interface, SelectedWeapon.Name, SelectedWeapon.Level, Interface.GetWeaponDescription(SelectedWeapon));
        }

        /// <summary>
        /// Under the weapons: the faces, which the picture under the menu (Scene) covers toward the sides, and the outline behind the equipped weapon.
        /// </summary>
        public void DrawBack(CustomSpriteBatch g, Texture2D Scene)
        {
            int Alpha = GetPageAlpha();
            for (int F = 0; F < FacePlaceCount; ++F)
            {
                if (!Customizer.IsOpen || F == Member)
                {
                    DrawFace(g, F, Alpha);
                }
            }

            Interface.DrawSceneFade(g, Scene, 0, 0xDC, BrightSkyInterface.FullIntensity, BrightSkyInterface.FullIntensity);
            Interface.DrawSceneFade(g, Scene, 0xDC, 0x32, BrightSkyInterface.FullIntensity, 0);
            Interface.DrawSceneFade(g, Scene, 0x172, 0x32, 0, BrightSkyInterface.FullIntensity);
            Interface.DrawSceneFade(g, Scene, 0x172 + 0x32, BrightSkyInterface.ScreenWidth - 0x172 - 0x32, BrightSkyInterface.FullIntensity, BrightSkyInterface.FullIntensity);

            if (!IsRowAlone() && BlinkCount % BlinkTicks < BlinkShownTicks)
            {
                int Shift = BlinkCount % BlinkShownTicks / 10 * 2;
                Interface.DrawSprite(g, Interface.BattleStatusSheet, 0x102 - Shift, 0x48, 0x60, 0x68, 10, 0x18, BrightSkyInterface.GetAlpha(Alpha));
                Interface.DrawSprite(g, Interface.BattleStatusSheet, 0x174 + Shift, 0x48, 0x6A, 0x68, 10, 0x18, BrightSkyInterface.GetAlpha(Alpha));
            }

            for (int S = 0; S < WeaponStock.Capacity; ++S)
            {
                if (IsSlotShown(S) && IsEquipped(S) && ShownMember.ShadowSheet != null)
                {
                    Interface.DrawStretchedSprite(g, ShownMember.ShadowSheet, new Rectangle(GetSlotX(S) + 0x24, 0x96, ShadowSize, ShadowSize - 1), 0, 0, ShadowSize, ShadowSize,
                        BrightSkyInterface.GetAlpha(GetRowAlpha() * 9 / 40));
                }
            }
        }

        private void DrawFace(CustomSpriteBatch g, int Place, int Alpha)
        {
            Rectangle FaceRectangle = new Rectangle((int)FacesX + Place * FaceStep, FaceY, FaceSize, FaceSize);
            if (Place >= ArrayMember.Length)
            {
                Interface.DrawStretchedSprite(g, Interface.BattleStatusSheet, FaceRectangle, EmptyFaceTexel, EmptyFaceTexel, FaceTexelSize, FaceTexelSize,
                    BrightSkyInterface.GetAlpha(Alpha));
            }
            else if (ArrayMember[Place].FaceSheet != null)
            {
                PlayerCharacter FaceCharacter = ArrayMember[Place].Character;
                Interface.DrawStretchedSprite(g, ArrayMember[Place].FaceSheet, FaceRectangle, FaceCharacter.FaceX, FaceCharacter.FaceY, FaceTexelSize, FaceTexelSize,
                    BrightSkyInterface.GetAlpha(Alpha));
            }
        }

        /// <summary>
        /// Over the weapons: their boards and names, which the picture under the menu covers toward the sides, then the open buttons or attachments.
        /// </summary>
        public void DrawFront(CustomSpriteBatch g, Texture2D Scene)
        {
            int Alpha = GetRowAlpha();
            for (int S = 0; S < WeaponStock.Capacity; ++S)
            {
                if (IsSlotShown(S))
                {
                    DrawSlot(g, S, Alpha);
                }
            }

            if (Customizer.IsOpen)
            {
                Customizer.Draw(g, GetSlotX(Slot));
                if (Customizer.ShownMessage != MenuMessages.NoMessage)
                {
                    Interface.DrawCentredMessage(g, Messages.ArrayMenuMessage, Customizer.ShownMessage, string.Empty, BrightSkyInterface.FullIntensity);
                }

                return;
            }

            int MiddleAlpha = 0;
            if (Commands.IsOpen)
            {
                MiddleAlpha = BrightSkyInterface.FullIntensity / 2;
            }

            Interface.DrawSceneFade(g, Scene, 0, 0xCC, BrightSkyInterface.FullIntensity, MiddleAlpha);
            Interface.DrawSceneFade(g, Scene, 0x1AE, 0xD2, MiddleAlpha, BrightSkyInterface.FullIntensity);
            StatusBoard.DrawPowders(g, PowdersX, PowdersY, Pack, RepairPowder, PowerUpPowder, GetPageAlpha());
            if (Commands.IsOpen)
            {
                Commands.Draw(g);
                return;
            }

            if (ArrayMember.Length > 1)
            {
                Interface.DrawPageArrows(g, 0xE6, 0x12, 0x96, MenuTicks, GetPageAlpha());
            }

            if (State == PageStates.Warning)
            {
                Interface.DrawCentredMessage(g, Messages.ArrayMenuMessage, ShownMessage, string.Empty, BrightSkyInterface.FullIntensity);
            }
            else if (State == PageStates.List)
            {
                DrawCursor(g);
            }
        }

        private void DrawSlot(CustomSpriteBatch g, int ShownSlot, int Alpha)
        {
            int SlotX = GetSlotX(ShownSlot);
            OwnedWeapon ShownWeapon = ShownMember.Stock.ArrayWeapon[ShownSlot];
            if (ShownWeapon == null)
            {
                StatusBoard.DrawEmptyPlace(g, SlotX - 4, 0x82, 0xB4, 0x96, Alpha);
                return;
            }

            bool IsWeaponEquipped = IsEquipped(ShownSlot);
            if (!Customizer.IsOpen)
            {
                StatusBoard.DrawStatus(g, SlotX + 2, RowY + 0x66, ShownWeapon, IsWeaponEquipped, Alpha);
                StatusBoard.DrawValues(g, SlotX, RowY + 0x14, ShownWeapon, ShownMember.FaceSheet, Alpha);
            }

            StatusBoard.DrawNameBoard(g, SlotX - 0x11, RowY - 0x32, NameBoardBrightness, Alpha);
            if (IsWeaponEquipped)
            {
                Interface.DrawSprite(g, Interface.WeaponStatusSheet, SlotX + 10, RowY - 0x15, 0xD4, 0x141, 0x40, 0x17, BrightSkyInterface.GetAlpha(Alpha));
            }

            if (Commands.IsOpen)
            {
                StatusBoard.DrawAbilityPlates(g, SlotX + 0xA0, RowY + 0xE, ShownWeapon, ShownMember.FaceSheet, Alpha);
            }
            else
            {
                StatusBoard.DrawAbilityIcons(g, SlotX + 0x50, 0x8E, ShownWeapon, ShownMember.FaceSheet, Alpha);
            }

            if (Math.Abs(ShownSlot - Slot) <= 1 && !Commands.IsNameHidden)
            {
                int NameX = SlotX + NameCentreX - Interface.Font.MeasureWidth(ShownWeapon.Name, GaijiFont.WeaponNameStyle) / 2;
                if (ShownWeapon.Level > 0)
                {
                    NameX -= LevelDigitShift * ShownWeapon.Level.ToString().Length;
                }

                Interface.DrawText(g, MenuMessages.GetValueName(ShownWeapon.Name, ShownWeapon.Level), NameX, NameY, GaijiFont.WeaponNameStyle, Alpha);
            }
        }

        private void DrawCursor(CustomSpriteBatch g)
        {
            Rectangle Frame = new Rectangle(0xCD, 0x64, 0xCC, 0xC9);
            if (SelectedWeapon == null)
            {
                Frame = new Rectangle(0xD8, 0x76, 0xB8, 0x98);
            }

            Interface.DrawLargeMenuBrackets(g, Frame.X, Frame.Y, Frame.Width, Frame.Height, BracketPhase, BrightSkyInterface.FullIntensity);
            BracketPhase = (BracketPhase + 1) % BrightSkyInterface.BracketCycle;
            Interface.DrawHand(g, (int)CursorPosition.X, (int)CursorPosition.Y, MenuTicks, BrightSkyInterface.PointingHandU);
        }
    }
}
