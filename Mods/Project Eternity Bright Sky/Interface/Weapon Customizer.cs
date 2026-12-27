using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The weapon page once Customize is chosen (WEP_MENU_ATTACH_WEAPON to WEP_MENU_ATTACH_TAGS): the weapon with its sockets and the boards of its
    /// values on the left, the attachments the party holds on the right. The hand carries an attachment from one to the other.
    /// </summary>
    public class WeaponCustomizer
    {
        private enum Areas { Weapon, Sockets, Board, Trash, Tags }

        private const int NoOrigin = -1;
        private const int StatusRowCount = 6;
        private const int GaugeRowCount = 2;
        private const int MonsterRowCount = 5;
        private const int WeaponSideRow = 2;

        private const int SynthesisSocketMessage = 112;
        private const int EmptySocketMessage = 113;
        private const int SelectedWeaponMessage = 115;
        private const int FirstStatusMessage = 120;
        private const int FirstElementMessage = 130;
        private const int FirstMonsterMessage = 140;
        private const int FirstActiveElementMessage = 151;
        private const int TrashMessage = 190;
        private const int EmptyElementMessage = 161;
        private const int NeededElementMessage = 171;

        private const int AttachmentsTab = 2;
        private const int HiddenTabBrightness = 0x40;
        private const int ArrowsY = 0xE6;
        private const int ArrowsWidth = 0xD4;
        private const int TagBoardY = 0xF0;
        private const int SocketsY = 0xB8;
        private const float CursorEase = 0.25f;
        private const int CellFrameSize = 0x26;
        private const int SocketFrameSize = 0x28;
        private const int WeaponFrameSize = 0x6E;
        private const int TagFrameHeight = 0x18;

        private readonly BrightSkyInterface Interface;
        private readonly PlayerPad Pad;
        private readonly ItemPack Pack;
        private readonly MenuMessages Messages;
        private readonly WeaponValueBoard ValueBoard;
        private readonly WeaponStatusBoard StatusBoard;
        private readonly PersonalBoard Board;

        private DungeonPlayer Player;
        private OwnedWeapon CustomizedWeapon;
        private Areas Area;
        private int Socket;
        private int Cell;
        private int TopRow;
        private int TagPage;
        private int TagRow;
        private Attachment HeldAttachment;
        private int HeldOriginCell;
        private bool IsHeldFromSocket;
        private int MenuTicks;
        private int BracketPhase;
        private Vector2 CursorPosition;

        public bool IsOpen;

        /// <summary>
        /// The message of a refused element, over the page until a button is pressed; MenuMessages.NoMessage without one.
        /// </summary>
        public int ShownMessage;

        public WeaponCustomizer(BrightSkyInterface Interface, PlayerPad Pad, ItemPack Pack, MenuMessages Messages)
        {
            this.Pad = Pad;
            this.Interface = Interface;
            this.Pack = Pack;
            this.Messages = Messages;
            ValueBoard = new WeaponValueBoard(Interface);
            StatusBoard = new WeaponStatusBoard(Interface, Messages);
            Board = new PersonalBoard(Interface);
        }

        public void Open(DungeonPlayer Player, OwnedWeapon CustomizedWeapon, Vector2 CursorPosition)
        {
            this.Player = Player;
            this.CustomizedWeapon = CustomizedWeapon;
            this.CursorPosition = CursorPosition;
            IsOpen = true;
            Area = Areas.Board;
            Socket = 0;
            Cell = 0;
            TopRow = 0;
            TagPage = WeaponValueBoard.StatusPage;
            TagRow = 0;
            HeldAttachment = null;
            ShownMessage = MenuMessages.NoMessage;
        }

        private int SocketCount
        {
            get
            {
                return WeaponStatusBoard.GetSocketCount(CustomizedWeapon.Definition);
            }
        }

        public void Update()
        {
            ++MenuTicks;
            if (ShownMessage != MenuMessages.NoMessage)
            {
                if (Pad.InputConfirmPressed() || Pad.InputCancelPressed())
                {
                    ShownMessage = MenuMessages.NoMessage;
                }

                return;
            }

            if (Pad.InputCancelPressed())
            {
                Player.Sounds.Play(DungeonSoundNumbers.MenuRefuse);
                if (HeldAttachment != null)
                {
                    ReturnHeld();
                }
                else
                {
                    IsOpen = false;
                }

                return;
            }

            if (MenuKeys.IsPreviousPressed(Pad))
            {
                ChangeTagPage(WeaponValueBoard.PageCount - 1);
            }
            else if (MenuKeys.IsNextPressed(Pad))
            {
                ChangeTagPage(1);
            }
            else if (Pad.InputConfirmPressed())
            {
                PressConfirm();
            }
            else if (Pad.InputSkipPressed())
            {
                PressSquare();
            }
            else
            {
                MoveCursor();
            }

            Rectangle Frame;
            int HandU;
            CursorPosition += (GetCursorTarget(out Frame, out HandU) - CursorPosition) * CursorEase;
        }

        private int GetTagRowCount()
        {
            switch (TagPage)
            {
                case WeaponValueBoard.StatusPage:
                    return StatusRowCount;

                case WeaponValueBoard.ElementPage:
                    return WeaponAttributes.ElementCount;

                default:
                    return WeaponAttributes.AttributeCount - WeaponAttributes.ElementCount;
            }
        }

        private void ChangeTagPage(int Step)
        {
            TagPage = (TagPage + Step) % WeaponValueBoard.PageCount;
            TagRow = Math.Min(TagRow, GetTagRowCount() - 1);
            Player.Sounds.Play(DungeonSoundNumbers.MenuCursor);
        }

        private void MoveCursor()
        {
            Areas LastArea = Area;
            int LastSocket = Socket;
            int LastCell = Cell;
            int LastTagRow = TagRow;
            switch (Area)
            {
                case Areas.Weapon:
                    if (Pad.InputRightPressed())
                    {
                        SelectCell((TopRow + WeaponSideRow) * PersonalBoard.ColumnCount);
                    }
                    else if (Pad.InputDownPressed())
                    {
                        SelectTags();
                    }
                    break;

                case Areas.Sockets:
                    MoveInSockets();
                    break;

                case Areas.Board:
                    MoveInBoard();
                    break;

                case Areas.Trash:
                    if (Pad.InputLeftPressed() || Pad.InputUpPressed())
                    {
                        SelectCell((TopRow + PersonalBoard.VisibleRowCount) * PersonalBoard.ColumnCount - 1);
                    }
                    break;

                case Areas.Tags:
                    MoveInTags();
                    break;
            }

            if (Area != LastArea || Socket != LastSocket || Cell != LastCell || TagRow != LastTagRow)
            {
                Player.Sounds.Play(DungeonSoundNumbers.MenuCursor);
            }
        }

        /// <summary>
        /// A weapon without a socket is pointed at itself.
        /// </summary>
        private void SelectSockets(int NewSocket)
        {
            if (SocketCount == 0)
            {
                Area = Areas.Weapon;
                Socket = 0;
                return;
            }

            Area = Areas.Sockets;
            Socket = Math.Max(0, Math.Min(SocketCount - 1, NewSocket));
        }

        private void SelectTags()
        {
            Area = Areas.Tags;
            TagRow = 0;
        }

        private void SelectCell(int NewCell)
        {
            Area = Areas.Board;
            Cell = Math.Max(0, Math.Min(ItemPack.AttachmentCapacity - 1, NewCell));
            int Row = Cell / PersonalBoard.ColumnCount;
            if (Row < TopRow)
            {
                TopRow = Row;
            }
            else if (Row >= TopRow + PersonalBoard.VisibleRowCount)
            {
                TopRow = Row - PersonalBoard.VisibleRowCount + 1;
            }
        }

        private void MoveInSockets()
        {
            if (Pad.InputLeftPressed())
            {
                Socket = Math.Max(0, Socket - 1);
            }
            else if (Pad.InputRightPressed())
            {
                if (Socket < SocketCount - 1)
                {
                    ++Socket;
                }
                else
                {
                    SelectCell(TopRow * PersonalBoard.ColumnCount);
                }
            }
            else if (Pad.InputDownPressed())
            {
                SelectTags();
            }
        }

        private void MoveInBoard()
        {
            int Column = Cell % PersonalBoard.ColumnCount;
            if (Pad.InputLeftPressed())
            {
                if (Column > 0)
                {
                    SelectCell(Cell - 1);
                }
                else
                {
                    SelectSockets(SocketCount - 1);
                }
            }
            else if (Pad.InputRightPressed())
            {
                if (Column < PersonalBoard.ColumnCount - 1)
                {
                    SelectCell(Cell + 1);
                }
                else
                {
                    Area = Areas.Trash;
                }
            }
            else if (Pad.InputUpPressed() && Cell >= PersonalBoard.ColumnCount)
            {
                SelectCell(Cell - PersonalBoard.ColumnCount);
            }
            else if (Pad.InputDownPressed() && Cell + PersonalBoard.ColumnCount < ItemPack.AttachmentCapacity)
            {
                SelectCell(Cell + PersonalBoard.ColumnCount);
            }
        }

        private bool IsMonsterPage()
        {
            return TagPage != WeaponValueBoard.StatusPage && TagPage != WeaponValueBoard.ElementPage;
        }

        /// <summary>
        /// WeaponMenuAttachTagKey: the monster values stand in two columns of five.
        /// </summary>
        private void MoveInTags()
        {
            bool IsFirstRow = TagRow == 0 || (IsMonsterPage() && TagRow % MonsterRowCount == 0);
            bool IsLastRow = TagRow == GetTagRowCount() - 1 || (IsMonsterPage() && TagRow % MonsterRowCount == MonsterRowCount - 1);
            if (Pad.InputUpPressed())
            {
                if (IsFirstRow)
                {
                    SelectSockets(0);
                }
                else
                {
                    --TagRow;
                }
            }
            else if (Pad.InputDownPressed() && !IsLastRow)
            {
                ++TagRow;
            }
            else if (Pad.InputLeftPressed() && IsMonsterPage() && TagRow >= MonsterRowCount)
            {
                TagRow -= MonsterRowCount;
            }
            else if (Pad.InputRightPressed())
            {
                if (IsMonsterPage() && TagRow < MonsterRowCount)
                {
                    TagRow += MonsterRowCount;
                }
                else
                {
                    SelectCell((TopRow + WeaponSideRow) * PersonalBoard.ColumnCount);
                }
            }
        }

        private void PressConfirm()
        {
            switch (Area)
            {
                case Areas.Sockets:
                    PressSocket();
                    break;

                case Areas.Board:
                    PressCell();
                    break;

                case Areas.Trash:
                    //WeaponMenuAttachKey plays the refusal's sound for the trash too.
                    HeldAttachment = null;
                    Player.Sounds.Play(DungeonSoundNumbers.MenuRefuse);
                    break;

                case Areas.Tags:
                    if (TagPage == WeaponValueBoard.ElementPage)
                    {
                        ChooseElement();
                    }
                    else
                    {
                        Player.Sounds.Play(DungeonSoundNumbers.MenuRefuse);
                    }
                    break;
            }
        }

        private void PressSquare()
        {
            if (Area == Areas.Board || Area == Areas.Trash)
            {
                Pack.SortAttachments();
                Player.Sounds.Play(DungeonSoundNumbers.MenuConfirm);
            }
            else if (Area == Areas.Sockets)
            {
                Player.Sounds.Play(DungeonSoundNumbers.MenuRefuse);
            }
        }

        /// <summary>
        /// WeaponMenuCheckEnableSetElem: the element under the hand becomes the weapon's, or is taken away when it already is.
        /// </summary>
        private void ChooseElement()
        {
            if (CustomizedWeapon.Element == TagRow)
            {
                if (Player.Character.NeedsWeaponElement(CustomizedWeapon.Definition))
                {
                    Refuse(NeededElementMessage);
                    return;
                }

                CustomizedWeapon.Element = OwnedWeapon.NoElement;
            }
            else if (CustomizedWeapon.GetTotalAttribute(TagRow) > 0)
            {
                CustomizedWeapon.Element = TagRow;
            }
            else
            {
                Refuse(EmptyElementMessage);
                return;
            }

            Player.Sounds.Play(DungeonSoundNumbers.MenuConfirm);
        }

        private void Refuse(int Message)
        {
            Player.Sounds.Play(DungeonSoundNumbers.MenuRefuse);
            ShownMessage = Message;
        }

        /// <summary>
        /// WEP_MENU_ATTACH_SOCKETS: what is set in the socket is picked up, and a held attachment is set, taking the place of the socket's.
        /// </summary>
        private void PressSocket()
        {
            Attachment SocketAttachment = CustomizedWeapon.GetSocketAttachments()[Socket];
            if (HeldAttachment == null && SocketAttachment == null)
            {
                Player.Sounds.Play(DungeonSoundNumbers.MenuRefuse);
                return;
            }

            if (SocketAttachment != null)
            {
                CustomizedWeapon.ListAttachment.Remove(SocketAttachment);
            }

            if (HeldAttachment != null)
            {
                bool IsSphereMisplaced = HeldAttachment.Category == Attachment.AttachmentCategories.SynthesisSphere
                    && CustomizedWeapon.Definition.GetSlots()[Socket] != Weapon.SlotKinds.Synthesis;
                if (IsSphereMisplaced || !CustomizedWeapon.CanAttach(HeldAttachment))
                {
                    if (SocketAttachment != null)
                    {
                        CustomizedWeapon.ListAttachment.Add(SocketAttachment);
                    }

                    Player.Sounds.Play(DungeonSoundNumbers.MenuRefuse);
                    return;
                }

                CustomizedWeapon.ListAttachment.Add(HeldAttachment);
                Player.Sounds.Play(DungeonSoundNumbers.AttachmentSet);
            }
            else
            {
                Player.Sounds.Play(DungeonSoundNumbers.AttachmentRemove);
            }

            HeldAttachment = SocketAttachment;
            IsHeldFromSocket = true;
            HeldOriginCell = NoOrigin;
            CheckElement();
        }

        private void CheckElement()
        {
            CustomizedWeapon.CheckElement(Player.Character.NeedsWeaponElement(CustomizedWeapon.Definition));
        }

        private void PressCell()
        {
            Attachment CellAttachment = Pack.ArrayAttachment[Cell];
            if (HeldAttachment == null && CellAttachment == null)
            {
                Player.Sounds.Play(DungeonSoundNumbers.MenuRefuse);
                return;
            }

            Pack.ArrayAttachment[Cell] = HeldAttachment;
            HeldAttachment = CellAttachment;
            IsHeldFromSocket = false;
            HeldOriginCell = Cell;
            Player.Sounds.Play(DungeonSoundNumbers.MenuConfirm);
        }

        /// <summary>
        /// What the hand holds goes back.
        /// </summary>
        public void PutDown()
        {
            if (HeldAttachment != null)
            {
                ReturnHeld();
            }
        }

        /// <summary>
        /// WepAttachHaveCancel: the held attachment goes back to its socket or its cell, or to the first empty cell when that one is taken.
        /// </summary>
        private void ReturnHeld()
        {
            if (IsHeldFromSocket && CustomizedWeapon.CanAttach(HeldAttachment))
            {
                CustomizedWeapon.ListAttachment.Add(HeldAttachment);
                CheckElement();
            }
            else if (!IsHeldFromSocket && HeldOriginCell != NoOrigin && Pack.ArrayAttachment[HeldOriginCell] == null)
            {
                Pack.ArrayAttachment[HeldOriginCell] = HeldAttachment;
            }
            else
            {
                Pack.AddAttachment(HeldAttachment);
            }

            HeldAttachment = null;
        }

        /// <summary>
        /// Where the hand goes and how it is drawn, and the brackets around what it points at (cursor_pos and frames of WeaponMenuDraw).
        /// </summary>
        private Vector2 GetCursorTarget(out Rectangle Frame, out int HandU)
        {
            int CursorX = 0;
            int CursorY = 0;
            Attachment PointedAttachment = null;
            switch (Area)
            {
                case Areas.Weapon:
                    CursorX = 0x58;
                    CursorY = 0xAA;
                    Frame = new Rectangle(CursorX + 0x12, CursorY - 0x18, WeaponFrameSize, WeaponFrameSize);
                    break;

                case Areas.Sockets:
                    CursorX = 0x90 - SocketCount * 0x12 + Socket * 0x2A;
                    CursorY = SocketsY;
                    Frame = new Rectangle(CursorX + 0xC, CursorY - 8, SocketFrameSize, SocketFrameSize);
                    PointedAttachment = CustomizedWeapon.GetSocketAttachments()[Socket];
                    break;

                case Areas.Board:
                    CursorX = Cell % PersonalBoard.ColumnCount * PersonalBoard.CellSize + 0x154;
                    CursorY = (Cell / PersonalBoard.ColumnCount - TopRow) * PersonalBoard.CellSize + 0x7E;
                    Frame = new Rectangle(CursorX + 0xC, CursorY - 8, CellFrameSize, CellFrameSize);
                    PointedAttachment = Pack.ArrayAttachment[Cell];
                    break;

                case Areas.Trash:
                    CursorX = 0x220;
                    CursorY = 0x110;
                    Frame = new Rectangle(CursorX + 0xC, CursorY - 8, CellFrameSize, CellFrameSize);
                    break;

                default:
                    int FrameWidth = 0xC4;
                    CursorX = 0x2A;
                    CursorY = TagRow * 0x18 + 0x112;
                    if (IsMonsterPage())
                    {
                        CursorX = TagRow / MonsterRowCount * 0x68 + 0x28;
                        CursorY = TagRow % MonsterRowCount * 0x18 + 0x112;
                        FrameWidth = 0x66;
                    }
                    else if (TagPage == WeaponValueBoard.StatusPage && TagRow < GaugeRowCount)
                    {
                        CursorX = 0x24;
                        CursorY = TagRow * 0x14 + 0x114;
                        FrameWidth = 0xCA;
                    }
                    else if (TagPage == WeaponValueBoard.StatusPage)
                    {
                        CursorY = (TagRow - GaugeRowCount) * 0x10 + 0x148;
                    }

                    Frame = new Rectangle(CursorX + 0x1C, CursorY - 6, FrameWidth, TagFrameHeight);
                    break;
            }

            HandU = BrightSkyInterface.PointingHandU;
            if (HeldAttachment != null)
            {
                CursorX += 0x12;
                CursorY += 0xE;
                HandU = BrightSkyInterface.HoldingHandU;
            }
            else if (PointedAttachment != null)
            {
                CursorX += 10;
                CursorY += 0x18;
                HandU = BrightSkyInterface.OpenHandU;
            }

            return new Vector2(CursorX, CursorY);
        }

        /// <summary>
        /// The page's help window: what the hand holds or points at. Empty over a cell without an attachment.
        /// </summary>
        public List<string> GetHelpLines()
        {
            Attachment HelpAttachment = HeldAttachment;
            if (HelpAttachment == null && Area == Areas.Sockets)
            {
                HelpAttachment = CustomizedWeapon.GetSocketAttachments()[Socket];
            }
            else if (HelpAttachment == null && Area == Areas.Board)
            {
                HelpAttachment = Pack.ArrayAttachment[Cell];
            }

            if (HelpAttachment != null)
            {
                return MenuMessages.GetDescriptionLines(Interface, HelpAttachment.Name, HelpAttachment.ValueMark, HelpAttachment.Description);
            }

            switch (Area)
            {
                case Areas.Weapon:
                    return Messages.GetLines(SelectedWeaponMessage);

                case Areas.Sockets:
                    if (CustomizedWeapon.Definition.GetSlots()[Socket] == Weapon.SlotKinds.Synthesis)
                    {
                        return Messages.GetLines(SynthesisSocketMessage);
                    }

                    return Messages.GetLines(EmptySocketMessage);

                case Areas.Trash:
                    return Messages.GetLines(TrashMessage);

                case Areas.Tags:
                    return Messages.GetLines(GetTagMessage());

                default:
                    return new List<string>();
            }
        }

        private int GetTagMessage()
        {
            if (TagPage == WeaponValueBoard.StatusPage)
            {
                return FirstStatusMessage + TagRow;
            }

            if (IsMonsterPage())
            {
                return FirstMonsterMessage + TagRow;
            }

            if (CustomizedWeapon.Element == TagRow)
            {
                return FirstActiveElementMessage + TagRow;
            }

            return FirstElementMessage + TagRow;
        }

        /// <summary>
        /// The weapon stands at WeaponX: its sockets and boards follow it, the attachments' board stays on the right.
        /// </summary>
        public void Draw(CustomSpriteBatch g, int WeaponX)
        {
            StatusBoard.DrawSockets(g, WeaponX + 0x52, SocketsY, CustomizedWeapon, BrightSkyInterface.FullIntensity);
            Interface.DrawPageArrows(g, WeaponX - 0x1C, ArrowsY, ArrowsWidth, MenuTicks, BrightSkyInterface.FullIntensity);
            ValueBoard.Draw(g, WeaponX - 0xC, TagBoardY, CustomizedWeapon, null, TagPage);
            DrawBoard(g);
            Board.DrawTrash(g, Area == Areas.Trash, BrightSkyInterface.FullIntensity);
            if (ShownMessage == MenuMessages.NoMessage)
            {
                DrawCursor(g);
            }
        }

        private void DrawBoard(CustomSpriteBatch g)
        {
            Board.DrawTabs(g, AttachmentsTab, HiddenTabBrightness, BrightSkyInterface.FullIntensity);
            Board.DrawCells(g, BrightSkyInterface.FullIntensity);
            for (int C = TopRow * PersonalBoard.ColumnCount; C < (TopRow + PersonalBoard.VisibleRowCount) * PersonalBoard.ColumnCount; ++C)
            {
                if (C < ItemPack.AttachmentCapacity && Pack.ArrayAttachment[C] != null)
                {
                    Point CellPosition = PersonalBoard.GetCellPosition(C, TopRow);
                    Interface.DrawAttachmentIcon(g, Pack.ArrayAttachment[C], CellPosition.X + 2, CellPosition.Y + 6, BrightSkyInterface.IconSize, BrightSkyInterface.FullIntensity);
                }
            }

            Board.DrawFrame(g, BrightSkyInterface.FullIntensity);
            Board.DrawScrollBar(g, TopRow, (ItemPack.AttachmentCapacity + PersonalBoard.ColumnCount - 1) / PersonalBoard.ColumnCount, BrightSkyInterface.FullIntensity);
            Board.DrawCountPlate(g, Pack.AttachmentCount, ItemPack.AttachmentCapacity, BrightSkyInterface.FullIntensity);
        }

        private void DrawCursor(CustomSpriteBatch g)
        {
            Rectangle Frame;
            int HandU;
            GetCursorTarget(out Frame, out HandU);
            Interface.DrawMenuBrackets(g, Frame.X, Frame.Y, Frame.Width, Frame.Height, BracketPhase, BrightSkyInterface.FullIntensity);
            BracketPhase = (BracketPhase + 1) % BrightSkyInterface.BracketCycle;
            if (HeldAttachment != null)
            {
                Point HandPosition = BrightSkyInterface.GetHandPosition((int)CursorPosition.X, (int)CursorPosition.Y, MenuTicks);
                Interface.DrawAttachmentIcon(g, HeldAttachment, HandPosition.X + 2, HandPosition.Y - 0xC, BrightSkyInterface.IconSize, BrightSkyInterface.FullIntensity);
            }

            Interface.DrawHand(g, (int)CursorPosition.X, (int)CursorPosition.Y, MenuTicks, HandU);
        }
    }
}
