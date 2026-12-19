using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The item page of the dungeon menu (ItemMenuMainKey and ItemMenuModeDraw). The player picks a copy up from the board and drops it
    /// where it should go: on another cell, a quick-use slot, the character (to use it), the weapon (Repair or Powerup Powder, or an
    /// attachment to put in it) or the trash. Triangle sends a copy to a quick-use slot, Square sorts the board or empties a slot.
    /// The dungeon waits while the page is open.
    /// </summary>
    public class ItemMenu
    {
        public enum MenuAreas { QuickSlots, Character, Weapon, Board, Trash }

        public enum BoardPages { Items, Weapons, Attachments }

        public enum HeldOrigins { None, Board, QuickSlot }

        private const int BoardColumnCount = 5;
        private const int VisibleRowCount = 4;
        private const int CellSize = 40;
        private const int BoardLeft = 0x167;
        private const int BoardTop = 0x7E;
        private const int WeaponBoardSize = WeaponStock.Capacity;
        private const int NoticeTicks = 90;
        private const int BreathTicks = 30;
        private const int HelpWindowX = 0x36;
        private const int HelpWindowY = 0x16C;
        private const int HelpWindowWidth = 640 - 2 * 0x36;
        private const int HelpWindowHeight = 0x48;
        private const int CharacterBarScale = 153;

        private readonly BrightSkyInterface Interface;
        private readonly ItemPack Pack;
        private readonly Random MenuRandom;

        private WeaponStock Stock;
        private DungeonLimitZone.LimitZones LimitZone;
        private Weapon RepairedBrokenWeapon;
        private string CharacterName;
        private DungeonPlayer Player;
        private MenuAreas Area;
        private BoardPages Page;
        private int QuickSlotIndex;
        private int BoardCell;
        private int TopRow;
        private OwnedItem HeldItem;
        private Attachment HeldAttachment;
        private HeldOrigins HeldOrigin;
        private int HeldOriginIndex;
        private Item.ItemCategories NextSortCategory;
        private string Notice;
        private int NoticeTicksLeft;
        private int MenuTicks;
        private Vector2 CursorPosition;

        public bool IsOpen;

        /// <summary>
        /// Stock holds the character's weapons, shown on the weapon page. RepairedBrokenWeapon is what Repair Powder turns the character's
        /// broken weapon into.
        /// </summary>
        public ItemMenu(BrightSkyInterface Interface, ItemPack Pack, WeaponStock Stock, Weapon RepairedBrokenWeapon, Random MenuRandom, string CharacterName)
        {
            this.Interface = Interface;
            this.Pack = Pack;
            this.Stock = Stock;
            this.RepairedBrokenWeapon = RepairedBrokenWeapon;
            this.MenuRandom = MenuRandom;
            this.CharacterName = CharacterName;
            Notice = string.Empty;
            NextSortCategory = Item.ItemCategories.Food;
        }

        /// <summary>
        /// The controlled character changed: the pages show its weapons, name and broken weapon from now on.
        /// </summary>
        public void SetCharacter(WeaponStock Stock, Weapon RepairedBrokenWeapon, string CharacterName)
        {
            this.Stock = Stock;
            this.RepairedBrokenWeapon = RepairedBrokenWeapon;
            this.CharacterName = CharacterName;
        }

        /// <summary>
        /// The Item icon opens the board on its items, the Weapon icon on its weapons. LimitZone is the floor's zone, which may keep the weapon.
        /// </summary>
        public void Open(DungeonPlayer Player, BoardPages StartPage, DungeonLimitZone.LimitZones LimitZone)
        {
            this.Player = Player;
            this.LimitZone = LimitZone;
            IsOpen = true;
            Area = MenuAreas.Board;
            Page = StartPage;
            BoardCell = 0;
            TopRow = 0;
            NoticeTicksLeft = 0;
            CursorPosition = GetCursorTarget();
        }

        /// <summary>
        /// A copy still held goes back where it came from before the page closes, and the menu's icon bar takes over again.
        /// </summary>
        public void Close()
        {
            ReturnHeld();
            IsOpen = false;
        }

        public void Update()
        {
            ++MenuTicks;
            if (NoticeTicksLeft > 0)
            {
                --NoticeTicksLeft;
            }

            if (InputHelper.InputCommand2Pressed())
            {
                Close();
                return;
            }

            if (InputHelper.InputCancelPressed())
            {
                if (IsHolding())
                {
                    ReturnHeld();
                }
                else
                {
                    Close();
                }

                return;
            }

            if (InputHelper.InputLButtonPressed())
            {
                ChangePage(-1);
            }
            else if (InputHelper.InputRButtonPressed())
            {
                ChangePage(1);
            }
            else if (InputHelper.InputLeftPressed())
            {
                MoveLeft();
            }
            else if (InputHelper.InputRightPressed())
            {
                MoveRight();
            }
            else if (InputHelper.InputUpPressed())
            {
                MoveUp();
            }
            else if (InputHelper.InputDownPressed())
            {
                MoveDown();
            }
            else if (InputHelper.InputConfirmPressed())
            {
                PressConfirm();
            }
            else if (InputHelper.InputCommand1Pressed())
            {
                PressTriangle();
            }
            else if (InputHelper.InputSkipPressed())
            {
                PressSquare();
            }

            CursorPosition += (GetCursorTarget() - CursorPosition) * 0.25f;
        }

        private bool IsHolding()
        {
            return HeldItem != null || HeldAttachment != null;
        }

        private void ShowNotice(string NewNotice)
        {
            Notice = NewNotice;
            NoticeTicksLeft = NoticeTicks;
        }

        /// <summary>
        /// L and R switch the board between items, weapons and attachments. A held copy has to be put down first.
        /// </summary>
        private void ChangePage(int Step)
        {
            if (IsHolding())
            {
                return;
            }

            int PageCount = (int)BoardPages.Attachments + 1;
            Page = (BoardPages)(((int)Page + Step + PageCount) % PageCount);
            BoardCell = 0;
            TopRow = 0;
            if (Area == MenuAreas.Trash)
            {
                Area = MenuAreas.Board;
            }
        }

        private int GetBoardCellCount()
        {
            switch (Page)
            {
                case BoardPages.Items:
                    return Pack.Size;

                case BoardPages.Weapons:
                    return WeaponBoardSize;

                default:
                    return ItemPack.AttachmentCapacity;
            }
        }

        private int GetBoardRowCount()
        {
            return (GetBoardCellCount() + BoardColumnCount - 1) / BoardColumnCount;
        }

        private void SelectBoardCell(int Cell)
        {
            Area = MenuAreas.Board;
            BoardCell = Math.Max(0, Math.Min(GetBoardCellCount() - 1, Cell));
            int Row = BoardCell / BoardColumnCount;
            if (Row < TopRow)
            {
                TopRow = Row;
            }
            else if (Row >= TopRow + VisibleRowCount)
            {
                TopRow = Row - VisibleRowCount + 1;
            }
        }

        private void MoveLeft()
        {
            switch (Area)
            {
                case MenuAreas.QuickSlots:
                    QuickSlotIndex = Math.Max(0, QuickSlotIndex - 1);
                    break;

                case MenuAreas.Character:
                    Area = MenuAreas.Weapon;
                    break;

                case MenuAreas.Board:
                    if (BoardCell % BoardColumnCount > 0)
                    {
                        SelectBoardCell(BoardCell - 1);
                    }
                    else if (BoardCell / BoardColumnCount - TopRow <= 0)
                    {
                        Area = MenuAreas.QuickSlots;
                        QuickSlotIndex = ItemPack.QuickSlotCount - 1;
                    }
                    else
                    {
                        Area = MenuAreas.Character;
                    }
                    break;

                case MenuAreas.Trash:
                    SelectBoardCell((TopRow + VisibleRowCount - 1) * BoardColumnCount + BoardColumnCount - 1);
                    break;
            }
        }

        private void MoveRight()
        {
            switch (Area)
            {
                case MenuAreas.QuickSlots:
                    if (QuickSlotIndex < ItemPack.QuickSlotCount - 1)
                    {
                        ++QuickSlotIndex;
                    }
                    else
                    {
                        SelectBoardCell(TopRow * BoardColumnCount);
                    }
                    break;

                case MenuAreas.Weapon:
                    Area = MenuAreas.Character;
                    break;

                case MenuAreas.Character:
                    SelectBoardCell((TopRow + 1) * BoardColumnCount);
                    break;

                case MenuAreas.Board:
                    if (BoardCell % BoardColumnCount < BoardColumnCount - 1 && BoardCell + 1 < GetBoardCellCount())
                    {
                        SelectBoardCell(BoardCell + 1);
                    }
                    else if (BoardCell % BoardColumnCount == BoardColumnCount - 1)
                    {
                        Area = MenuAreas.Trash;
                    }
                    break;
            }
        }

        private void MoveUp()
        {
            switch (Area)
            {
                case MenuAreas.Character:
                    Area = MenuAreas.QuickSlots;
                    QuickSlotIndex = 1;
                    break;

                case MenuAreas.Weapon:
                    Area = MenuAreas.QuickSlots;
                    QuickSlotIndex = 0;
                    break;

                case MenuAreas.Board:
                    if (BoardCell >= BoardColumnCount)
                    {
                        SelectBoardCell(BoardCell - BoardColumnCount);
                    }
                    break;

                case MenuAreas.Trash:
                    SelectBoardCell((TopRow + VisibleRowCount - 1) * BoardColumnCount + BoardColumnCount - 1);
                    break;
            }
        }

        private void MoveDown()
        {
            switch (Area)
            {
                case MenuAreas.QuickSlots:
                    Area = MenuAreas.Character;
                    break;

                case MenuAreas.Board:
                    if (BoardCell + BoardColumnCount < GetBoardCellCount())
                    {
                        SelectBoardCell(BoardCell + BoardColumnCount);
                    }
                    break;
            }
        }

        private void Hold(OwnedItem Copy, HeldOrigins Origin, int OriginIndex)
        {
            HeldItem = Copy;
            HeldOrigin = Origin;
            HeldOriginIndex = OriginIndex;
        }

        private void HoldAttachment(Attachment HeldCopy, int OriginIndex)
        {
            HeldAttachment = HeldCopy;
            HeldOrigin = HeldOrigins.Board;
            HeldOriginIndex = OriginIndex;
        }

        private void PressConfirm()
        {
            switch (Area)
            {
                case MenuAreas.QuickSlots:
                    PressQuickSlot();
                    break;

                case MenuAreas.Character:
                    UseOnCharacter();
                    break;

                case MenuAreas.Weapon:
                    UseOnWeapon();
                    break;

                case MenuAreas.Board:
                    PressBoardCell();
                    break;

                case MenuAreas.Trash:
                    ThrowAway();
                    break;
            }
        }

        /// <summary>
        /// With nothing held, one copy is picked up from the slot. A held copy is put in it by the slot rules, and any copy it swaps out is held.
        /// </summary>
        private void PressQuickSlot()
        {
            if (HeldAttachment != null)
            {
                return;
            }

            if (HeldItem == null)
            {
                OwnedItem TakenCopy = Pack.TakeFromQuickSlot(QuickSlotIndex);
                if (TakenCopy != null)
                {
                    Hold(TakenCopy, HeldOrigins.QuickSlot, QuickSlotIndex);
                }

                return;
            }

            OwnedItem SwappedCopy;
            if (!Pack.PlaceInQuickSlot(HeldItem, QuickSlotIndex, out SwappedCopy))
            {
                ShowNotice(HeldItem.Definition.Name + " can't go there.");
                return;
            }

            HeldItem = null;
            if (SwappedCopy != null)
            {
                Hold(SwappedCopy, HeldOrigins.Board, -1);
            }
        }

        private void UseOnCharacter()
        {
            if (HeldItem == null)
            {
                return;
            }

            if (!ItemUse.UseOnCharacter(HeldItem.Definition, Player, Pack, MenuRandom))
            {
                ShowNotice(CharacterName + " can't use " + HeldItem.Definition.Name + " now.");
                return;
            }

            ShowNotice(CharacterName + " used " + HeldItem.Definition.Name + ".");
            HeldItem = null;
        }

        /// <summary>
        /// A cell of the weapon page: what is held goes onto the equipped weapon, and another weapon of the stock is equipped in its place,
        /// unless a curse or a zone without weapon change keeps the weapon (WEP_ACTION_EQUIP's warnings 3 and 4, with the refusal sound).
        /// </summary>
        private void PressWeaponCell()
        {
            OwnedWeapon CellWeapon = Stock.ArrayWeapon[BoardCell];
            if (CellWeapon == null)
            {
                return;
            }

            if (CellWeapon == Player.Weapon || IsHolding())
            {
                UseOnWeapon();
                return;
            }

            if (Player.HasAilment(DungeonPlayer.Ailments.Curse))
            {
                Player.Sounds.Play(DungeonSoundNumbers.MenuRefuse);
                ShowNotice(DungeonLimitZone.CursedWeaponNotice);
                return;
            }

            if (LimitZone == DungeonLimitZone.LimitZones.NoWeaponChange)
            {
                Player.Sounds.Play(DungeonSoundNumbers.MenuRefuse);
                ShowNotice(DungeonLimitZone.NoWeaponChangeNotice);
                return;
            }

            Player.Weapon = CellWeapon;
            ShowNotice(CellWeapon.Name + " is equipped.");
        }

        /// <summary>
        /// Repair Powder or Powerup Powder on the weapon; Repair Powder turns a broken weapon back into the character's own.
        /// A held attachment goes into a free socket.
        /// </summary>
        private void UseOnWeapon()
        {
            if (HeldAttachment != null)
            {
                if (!Player.Weapon.CanAttach(HeldAttachment))
                {
                    ShowNotice(HeldAttachment.Name + " doesn't fit " + Player.Weapon.Name + ".");
                    return;
                }

                Player.Weapon.ListAttachment.Add(HeldAttachment);
                ShowNotice(HeldAttachment.Name + " is set on " + Player.Weapon.Name + ".");
                HeldAttachment = null;
                return;
            }

            if (HeldItem == null)
            {
                return;
            }

            if (Player.Weapon.IsBroken && HeldItem.Definition.SpecialEffect == Item.SpecialEffects.RepairWeapon)
            {
                OwnedWeapon RepairedWeapon = new OwnedWeapon(RepairedBrokenWeapon, false);
                Stock.Replace(Player.Weapon, RepairedWeapon);
                Player.Weapon = RepairedWeapon;
                ShowNotice(Player.Weapon.Name + " is repaired.");
                HeldItem = null;
                return;
            }

            if (!ItemUse.UseOnWeapon(HeldItem.Definition, Player.Weapon, MenuRandom))
            {
                ShowNotice(HeldItem.Definition.Name + " can't be used on " + Player.Weapon.Name + " now.");
                return;
            }

            ShowNotice(HeldItem.Definition.Name + " was used on " + Player.Weapon.Name + ".");
            HeldItem = null;
        }

        private void PressBoardCell()
        {
            switch (Page)
            {
                case BoardPages.Items:
                    PressItemCell();
                    break;

                case BoardPages.Weapons:
                    PressWeaponCell();
                    break;

                case BoardPages.Attachments:
                    PressAttachmentCell();
                    break;
            }
        }

        /// <summary>
        /// PersonalBoardItemGetorSwap: a copy is picked up, put down in an empty cell, or swapped with the cell's copy.
        /// A cell marked for a copy in a quick-use slot takes nothing.
        /// </summary>
        private void PressItemCell()
        {
            if (HeldAttachment != null)
            {
                return;
            }

            OwnedItem CellCopy = Pack.ArrayItem[BoardCell];
            if (HeldItem == null)
            {
                if (CellCopy != null)
                {
                    Pack.ArrayItem[BoardCell] = null;
                    Hold(CellCopy, HeldOrigins.Board, BoardCell);
                }

                return;
            }

            if (Pack.IsMarkedCell(BoardCell))
            {
                ShowNotice("That cell is kept for the quick-use slots.");
                return;
            }

            Pack.ArrayItem[BoardCell] = HeldItem;
            HeldItem = null;
            if (CellCopy != null)
            {
                Hold(CellCopy, HeldOrigins.Board, -1);
            }
        }

        private void PressAttachmentCell()
        {
            if (HeldItem != null)
            {
                return;
            }

            Attachment CellAttachment = Pack.ArrayAttachment[BoardCell];
            if (HeldAttachment == null)
            {
                if (CellAttachment != null)
                {
                    Pack.ArrayAttachment[BoardCell] = null;
                    HoldAttachment(CellAttachment, BoardCell);
                }

                return;
            }

            Pack.ArrayAttachment[BoardCell] = HeldAttachment;
            HeldAttachment = null;
            if (CellAttachment != null)
            {
                HoldAttachment(CellAttachment, -1);
            }
        }

        /// <summary>
        /// The trash takes any attachment, and any item that is not kept.
        /// </summary>
        private void ThrowAway()
        {
            if (HeldAttachment != null)
            {
                ShowNotice(HeldAttachment.Name + " was thrown away.");
                HeldAttachment = null;
                return;
            }

            if (HeldItem == null)
            {
                return;
            }

            if (HeldItem.Definition.HasKind(Item.ItemKinds.Kept))
            {
                ShowNotice(HeldItem.Definition.Name + " can't be thrown away.");
                return;
            }

            ShowNotice(HeldItem.Definition.Name + " was thrown away.");
            HeldItem = null;
        }

        /// <summary>
        /// Triangle: a board copy goes to a quick-use slot, or a slot pulls one more copy of its item from the pack.
        /// </summary>
        private void PressTriangle()
        {
            if (IsHolding())
            {
                return;
            }

            if (Area == MenuAreas.Board && Page == BoardPages.Items)
            {
                if (Pack.ArrayItem[BoardCell] != null && !Pack.SendToQuickSlot(BoardCell))
                {
                    ShowNotice(Pack.ArrayItem[BoardCell].Definition.Name + " can't go in a quick-use slot.");
                }
            }
            else if (Area == MenuAreas.QuickSlots)
            {
                Pack.PullToQuickSlot(QuickSlotIndex);
            }
        }

        /// <summary>
        /// Square: the board is sorted, each press putting the next group first, or a quick-use slot empties back into the pack.
        /// </summary>
        private void PressSquare()
        {
            if (IsHolding())
            {
                return;
            }

            if (Area == MenuAreas.Board && Page == BoardPages.Items)
            {
                Pack.SortItems(NextSortCategory);
                int CategoryCount = (int)Item.ItemCategories.Rotten + 1;
                NextSortCategory = (Item.ItemCategories)(((int)NextSortCategory + 1) % CategoryCount);
            }
            else if (Area == MenuAreas.Board && Page == BoardPages.Attachments)
            {
                Pack.SortAttachments();
            }
            else if (Area == MenuAreas.QuickSlots)
            {
                Pack.ReturnQuickSlot(QuickSlotIndex);
            }
        }

        /// <summary>
        /// WepAttachHaveCancel and its item twin: the held copy goes back to its slot or cell, or to the first empty cell when that one is taken.
        /// </summary>
        private void ReturnHeld()
        {
            if (HeldAttachment != null)
            {
                if (HeldOriginIndex >= 0 && Pack.ArrayAttachment[HeldOriginIndex] == null)
                {
                    Pack.ArrayAttachment[HeldOriginIndex] = HeldAttachment;
                }
                else
                {
                    Pack.AddAttachment(HeldAttachment);
                }

                HeldAttachment = null;
            }

            if (HeldItem == null)
            {
                return;
            }

            if (HeldOrigin == HeldOrigins.QuickSlot)
            {
                OwnedItem SwappedCopy;
                QuickSlot OriginSlot = Pack.ArrayQuickSlot[HeldOriginIndex];
                if ((OriginSlot.IsEmpty || OriginSlot.Definition == HeldItem.Definition) && Pack.PlaceInQuickSlot(HeldItem, HeldOriginIndex, out SwappedCopy))
                {
                    HeldItem = null;
                    return;
                }
            }

            if (HeldOrigin == HeldOrigins.Board && HeldOriginIndex >= 0 && Pack.ArrayItem[HeldOriginIndex] == null)
            {
                Pack.ArrayItem[HeldOriginIndex] = HeldItem;
            }
            else
            {
                Pack.ArrayItem[Pack.GetFirstEmptyCell()] = HeldItem;
            }

            HeldItem = null;
        }

        private Vector2 GetCursorTarget()
        {
            switch (Area)
            {
                case MenuAreas.QuickSlots:
                    return new Vector2(64 * QuickSlotIndex + 0x3E, 0x68);

                case MenuAreas.Character:
                    return new Vector2(0xB2, 0xE2);

                case MenuAreas.Weapon:
                    return new Vector2(0x2D, 0xBF);

                case MenuAreas.Trash:
                    return new Vector2(0x216, 0x110);

                default:
                    return new Vector2(0x148 + CellSize * (BoardCell % BoardColumnCount), 0x7C + CellSize * (BoardCell / BoardColumnCount - TopRow));
            }
        }

        /// <summary>
        /// The dungeon menu darkens the scene under the page.
        /// </summary>
        public void Draw(CustomSpriteBatch g)
        {
            DrawActiveItemPanel(g);
            DrawBoard(g);
            DrawTrash(g);
            DrawMoney(g);
            DrawCharacterPanel(g);
            DrawPageArrows(g);
            DrawHelpWindow(g);
            DrawCursor(g);
        }

        /// <summary>
        /// ActiveItemDraw: the Active Item panel with a plate, icon and count for each filled quick-use slot.
        /// </summary>
        private void DrawActiveItemPanel(CustomSpriteBatch g)
        {
            Interface.DrawStretchedSprite(g, Interface.StatusSheet, new Rectangle(0x48, 0x4B, 0xE0, 0x4F), 0, 0, 0xE0, 0x50, Color.White);

            for (int S = 0; S < ItemPack.QuickSlotCount; ++S)
            {
                QuickSlot ActiveSlot = Pack.ArrayQuickSlot[S];
                if (ActiveSlot.IsEmpty)
                {
                    continue;
                }

                int PlateX = 0x5C + 64 * S;
                int PlateY = 0x69;
                Interface.DrawSprite(g, Interface.StatusSheet, PlateX, PlateY, 0x128, 0, 0x2C, 0x2C);
                Interface.DrawItemIcon(g, ActiveSlot.Definition, PlateX + 6, PlateY + 6, BrightSkyInterface.IconSize, BrightSkyInterface.FullIntensity);
                if (ActiveSlot.Count > 1)
                {
                    Interface.DrawNumber(g, Interface.PersonalBoardSheet, ActiveSlot.Count, PlateX + 0x26, PlateY + 0x1E, 0x90, 0xDC, 12, 12, 0, Color.White);
                }
            }
        }

        /// <summary>
        /// DrawPersonalBoard: the tabs, the cells of the visible rows with their icons, the frame, the scroll bar and the count plate.
        /// </summary>
        private void DrawBoard(CustomSpriteBatch g)
        {
            DrawBoardTabs(g);

            int CellCount = GetBoardCellCount();
            for (int R = TopRow; R < TopRow + VisibleRowCount; ++R)
            {
                int RowY = BoardTop + CellSize * (R - TopRow);
                for (int C = 0; C < BoardColumnCount; ++C)
                {
                    int Cell = R * BoardColumnCount + C;
                    if (Cell >= CellCount)
                    {
                        continue;
                    }

                    int CellX = BoardLeft + CellSize * C;
                    Interface.DrawSprite(g, Interface.PersonalBoardSheet, CellX, RowY, 0x20, 0x14, 0x28, 0x28);
                    DrawBoardIcon(g, Cell, CellX, RowY);
                }
            }

            Interface.DrawSprite(g, Interface.PersonalBoardSheet, 0x154, 0x79, 0, 0, 0x14, 0xC0);
            Interface.DrawSprite(g, Interface.PersonalBoardSheet, 0x168, 0x79, 0x14, 0, 0xC8, 0x14);
            Interface.DrawSprite(g, Interface.PersonalBoardSheet, 0x230, 0x79, 0xDC, 0, 0x24, 0xC0);
            Interface.DrawSprite(g, Interface.PersonalBoardSheet, 0x168, 0x119, 0x14, 0xA0, 0xC8, 0x20);

            DrawScrollBar(g);
            DrawCountPlate(g);
        }

        private void DrawBoardIcon(CustomSpriteBatch g, int Cell, int CellX, int RowY)
        {
            int IconX = CellX + 2;
            int IconY = RowY + 6;

            switch (Page)
            {
                case BoardPages.Items:
                    if (Pack.ArrayItem[Cell] != null)
                    {
                        Interface.DrawItemIcon(g, Pack.ArrayItem[Cell].Definition, IconX, IconY, BrightSkyInterface.IconSize, BrightSkyInterface.FullIntensity);
                    }
                    else if (Pack.IsMarkedCell(Cell))
                    {
                        Interface.DrawSprite(g, Interface.PersonalBoardSheet, IconX, IconY, 0x13C, 0xC0, 32, 32);
                    }
                    break;

                case BoardPages.Weapons:
                    OwnedWeapon CellWeapon = Stock.ArrayWeapon[Cell];
                    if (CellWeapon != null)
                    {
                        Interface.DrawWeaponIcon(g, CellWeapon.Definition, IconX, IconY, BrightSkyInterface.IconSize, BrightSkyInterface.FullIntensity);
                    }

                    if (CellWeapon != null && CellWeapon == Player.Weapon)
                    {
                        Interface.DrawSprite(g, Interface.PersonalBoardSheet, CellX, RowY, 0x114, 0xC0, 0x28, 0x28);
                    }
                    break;

                case BoardPages.Attachments:
                    if (Pack.ArrayAttachment[Cell] != null)
                    {
                        Interface.DrawAttachmentIcon(g, Pack.ArrayAttachment[Cell], IconX, IconY, BrightSkyInterface.IconSize, BrightSkyInterface.FullIntensity);
                    }
                    break;
            }
        }

        /// <summary>
        /// PersonalBoardTagDraw: three tab plates, the selected one drawn last, and the yellow labels.
        /// </summary>
        private void DrawBoardTabs(CustomSpriteBatch g)
        {
            int[] ArrayLabelWidth = new int[] { 0x34, 0x45, 0x4E };
            int[] ArrayLabelU = new int[] { 0, 0x34, 0x79 };
            int[] ArrayLabelOffset = new int[] { 2, -8, -16 };
            int SelectedTab = (int)Page;

            for (int T = 0; T < ArrayLabelWidth.Length; ++T)
            {
                if (T != SelectedTab)
                {
                    Interface.DrawStretchedSprite(g, Interface.PersonalBoardSheet, new Rectangle(0x154, 0x4A, 0x100, 0x2F), 0x100, T * 0x30, 0x100, 0x30, Color.White);
                }
            }

            Interface.DrawStretchedSprite(g, Interface.PersonalBoardSheet, new Rectangle(0x154, 0x4A, 0x100, 0x2F), 0x100, SelectedTab * 0x30, 0x100, 0x30, Color.White);

            for (int T = 0; T < ArrayLabelWidth.Length; ++T)
            {
                Color LabelColor = Color.White;
                if (T != SelectedTab)
                {
                    LabelColor = BrightSkyInterface.GetColor(0x60, 0x60, 0x60, 0x80);
                }

                Interface.DrawSprite(g, Interface.PersonalBoardSheet, 0x154 + 0x12 + T * 0x44 + ArrayLabelOffset[T], 0x2D, ArrayLabelU[T], 0xC0, ArrayLabelWidth[T], 0x1C, LabelColor);
            }
        }

        private void DrawScrollBar(CustomSpriteBatch g)
        {
            int RowCount = GetBoardRowCount();
            if (RowCount <= VisibleRowCount)
            {
                return;
            }

            int MiddleHeight = Math.Min(456 / RowCount - 8, 105);
            int BarY = 0x8E + 114 * TopRow / RowCount;
            Interface.DrawSprite(g, Interface.PersonalBoardSheet, 0x23C, BarY, 0xAE, 0x14, 8, 4);
            Interface.DrawStretchedSprite(g, Interface.PersonalBoardSheet, new Rectangle(0x23C, BarY + 4, 8, MiddleHeight), 0xAE, 0x18, 8, 4, Color.White);
            Interface.DrawSprite(g, Interface.PersonalBoardSheet, 0x23C, BarY + 4 + MiddleHeight, 0xAE, 0x1C, 8, 4);
        }

        /// <summary>
        /// The count plate: how many the board holds over its capacity, the count in the second digit row while there is room.
        /// </summary>
        private void DrawCountPlate(CustomSpriteBatch g)
        {
            int Count = 1;
            int Capacity = WeaponBoardSize;
            if (Page == BoardPages.Items)
            {
                Count = Pack.HeldCount;
                Capacity = Pack.Size;
            }
            else if (Page == BoardPages.Attachments)
            {
                Count = Pack.AttachmentCount;
                Capacity = ItemPack.AttachmentCapacity;
            }

            int CountRowV = 0xDC;
            if (Count < Capacity)
            {
                CountRowV = 0xE8;
            }

            Interface.DrawSprite(g, Interface.PersonalBoardSheet, 0x226, 0x51, 0x100, 0x90, 0x30, 0x30);
            Interface.DrawNumber(g, Interface.PersonalBoardSheet, Capacity, 0x24B, 0x6A, 0x90, 0xDC, 12, 12, 0, Color.White);
            Interface.DrawNumber(g, Interface.PersonalBoardSheet, Count, 0x248, 0x56, 0x90, CountRowV, 12, 12, 0, Color.White);
        }

        private void DrawTrash(CustomSpriteBatch g)
        {
            int TrashU = 0x190;
            if (Area == MenuAreas.Trash)
            {
                TrashU = 0x130;
            }

            Interface.DrawStretchedSprite(g, Interface.PersonalBoardSheet, new Rectangle(0x232, 0x10D, 0x30, 0x2F), TrashU, 0x90, 0x30, 0x30, Color.White);
        }

        private void DrawMoney(CustomSpriteBatch g)
        {
            Interface.DrawMoneyBoard(g, 0x163, 0x120, Player.Money, BrightSkyInterface.FullIntensity);
        }

        /// <summary>
        /// ItemMenuCharaStatusDraw: the character panel with the weapon, the defense, the HP and WHP bars and the water drops.
        /// The game shows the character's model in the window; Bright Sky writes the name there.
        /// </summary>
        private void DrawCharacterPanel(CustomSpriteBatch g)
        {
            Interface.DrawStretchedSprite(g, Interface.StatusSheet, new Rectangle(0x3A, 0xB5, 0xFC, 0x86), 0, 0x50, 0xFC, 0x86, Color.White);
            Interface.DrawWeaponIcon(g, Player.Weapon.Definition, 0x50, 0xC4, BrightSkyInterface.IconSize, BrightSkyInterface.FullIntensity);
            Interface.DrawNumber(g, Interface.StatusSheet, Player.Defense, 0x9E, 0xD8, 0x100, 0x60, 12, 14, 0, Color.White);
            Interface.DrawText(g, CharacterName, 0xC4, 0xC0, GaijiFont.MenuNameStyle, BrightSkyInterface.FullIntensity);

            int HPWidth = Math.Max(4, Player.MaximumHP * CharacterBarScale / 200);
            float HPRatio = Player.HP / (float)Math.Max(1, Player.MaximumHP);
            Color HPLeftColor = BrightSkyInterface.GetColor(0x40, 0xC1, 0x82, 0x80);
            Color HPRightColor = BrightSkyInterface.GetColor(0x00, 0x81, 0xFF, 0x80);
            DrawCharacterBar(g, 0xF5, HPWidth, 0x154, HPRatio, HPLeftColor, HPRightColor);
            DrawCharacterValues(g, 0x5C + HPWidth + 0xE, 0xF7, Player.HP, Player.MaximumHP, HPRatio);

            OwnedWeapon Weapon = Player.Weapon;
            int WHPWidth = Math.Max(4, CharacterBarScale * Weapon.MaximumWHP / 99);
            float WHPRatio = Weapon.WHP / Math.Max(1, Weapon.MaximumWHP);
            Color WHPLeftColor = BrightSkyInterface.GetColor(0xFF, 0x80, 0x00, 0x80);
            Color WHPRightColor = BrightSkyInterface.GetColor(0xFF, 0x20, 0x00, 0x80);
            DrawCharacterBar(g, 0x106, WHPWidth, 0x158, WHPRatio, WHPLeftColor, WHPRightColor);
            DrawCharacterValues(g, 0x5C + WHPWidth + 0xE, 0x108, (int)Math.Ceiling(Weapon.WHP), Weapon.MaximumWHP, WHPRatio);

            DrawCharacterWater(g);
        }

        private void DrawCharacterBar(CustomSpriteBatch g, int Y, int Width, int CapU, float Ratio, Color LeftColor, Color RightColor)
        {
            Interface.DrawStretchedSprite(g, Interface.StatusSheet, new Rectangle(0x5C, Y, Width, 16), 0x154, 0, 4, 16, Color.White);
            Interface.DrawSprite(g, Interface.StatusSheet, 0x5C + Width, Y, CapU, 0, 0xA, 0x10);

            if (Ratio < 0.15f)
            {
                LeftColor = BrightSkyInterface.GetColor(0xFF, 0x00, 0x00, 0x80);
                RightColor = BrightSkyInterface.GetColor(0x3F, 0x00, 0x00, 0x80);
            }
            else if (Ratio < 0.3f)
            {
                LeftColor = BrightSkyInterface.GetColor(0xFF, 0x00, 0xC6, 0x80);
                RightColor = BrightSkyInterface.GetColor(0x3F, 0x00, 0x31, 0x80);
            }

            int FillWidth = (int)((Width + 3) * MathHelper.Clamp(Ratio, 0f, 1f));
            Interface.DrawGradient(g, 0x59 + 3, Y + 4, FillWidth, 6, LeftColor, RightColor);
        }

        /// <summary>
        /// DrawStatusNumberNowAndMax: the stay frame digits, in their second row under 30%.
        /// </summary>
        private void DrawCharacterValues(CustomSpriteBatch g, int X, int Y, int Value, int MaximumValue, float Ratio)
        {
            int DigitRowV = 176;
            if (Ratio < 0.3f)
            {
                DigitRowV += 12;
            }

            string ValueText = Math.Max(0, Value) + "/" + MaximumValue;
            for (int D = 0; D < ValueText.Length; ++D)
            {
                int DigitU = 0x78;
                if (ValueText[D] != '/')
                {
                    DigitU = (ValueText[D] - '0') * 12;
                }

                Interface.DrawSprite(g, Interface.StayFrameSheet, X + D * 10, Y, DigitU, DigitRowV, 12, 12);
            }
        }

        private void DrawCharacterWater(CustomSpriteBatch g)
        {
            int MaximumDrops = (int)Player.MaximumWater / 10;
            for (int D = 0; D < MaximumDrops - 1; ++D)
            {
                Interface.DrawSprite(g, Interface.StatusSheet, 0x58 + 18 * D, 0x118, 0x154, 0x10, 0x12, 0x14);
            }

            Interface.DrawSprite(g, Interface.StatusSheet, 0x58 + 18 * Math.Max(0, MaximumDrops - 1), 0x118, 0x166, 0x10, 0x18, 0x14);

            int WaterValue = (int)Player.Water;
            int FullDrops = WaterValue / 10;
            for (int D = 0; D < FullDrops; ++D)
            {
                Interface.DrawSprite(g, Interface.StatusSheet, 0x5A + 18 * D, 0x114, 0x128, 0x2C, 16, 20);
            }

            int Remainder = WaterValue % 10;
            if (Remainder > 0)
            {
                Interface.DrawSprite(g, Interface.StatusSheet, 0x5A + 18 * FullDrops, 0x114, 0x128 + (3 - (int)(Remainder / 2.5f)) * 16, 0x2C, 16, 20);
            }
        }

        /// <summary>
        /// DrawBtlMenuLRCursor: the L and R arrows on each side of the tabs, bobbing 4 pixels.
        /// </summary>
        private void DrawPageArrows(CustomSpriteBatch g)
        {
            int Bob = (int)(4 * Math.Sin(MenuTicks * MathHelper.TwoPi / BreathTicks));
            Interface.DrawSprite(g, Interface.PersonalBoardSheet, 0x146 - 0x1A - Bob, 0x2A, 0x62, 0x14, 0x1A, 0x18);
            Interface.DrawSprite(g, Interface.PersonalBoardSheet, 0x146 + 0xE6 + Bob, 0x2A, 0x7C, 0x14, 0x1A, 0x18);
        }

        /// <summary>
        /// The help window under the page: the name and description of what the cursor or the hand holds, or the last notice.
        /// </summary>
        private void DrawHelpWindow(CustomSpriteBatch g)
        {
            Interface.DrawWindow(g, HelpWindowX, HelpWindowY, HelpWindowWidth, HelpWindowHeight, 100);

            string Title;
            string Description;
            GetHelpText(out Title, out Description);
            if (NoticeTicksLeft > 0)
            {
                Title = Notice;
                Description = string.Empty;
            }

            GaijiTextStyle Style = GaijiFont.ItemStyle;
            Interface.DrawText(g, Title, 0x4A, HelpWindowY + 10, Style, GaijiFont.Gold, BrightSkyInterface.FullIntensity);
            List<string> ListLine = Interface.Font.FitToWidth(Description, HelpWindowWidth - 40, Style);
            for (int L = 0; L < ListLine.Count && L < 2; ++L)
            {
                Interface.DrawText(g, ListLine[L], 0x4A, HelpWindowY + 10 + (L + 1) * Style.CharHeight, Style, BrightSkyInterface.FullIntensity);
            }
        }

        private void GetHelpText(out string Title, out string Description)
        {
            Title = string.Empty;
            Description = string.Empty;

            if (HeldItem != null)
            {
                Title = HeldItem.Definition.Name;
                Description = HeldItem.Definition.Description;
                return;
            }

            if (HeldAttachment != null)
            {
                Title = HeldAttachment.Name;
                Description = HeldAttachment.Description;
                return;
            }

            switch (Area)
            {
                case MenuAreas.QuickSlots:
                    QuickSlot ActiveSlot = Pack.ArrayQuickSlot[QuickSlotIndex];
                    if (!ActiveSlot.IsEmpty)
                    {
                        Title = ActiveSlot.Definition.Name + " x" + ActiveSlot.Count;
                        Description = ActiveSlot.Definition.Description;
                    }
                    break;

                case MenuAreas.Character:
                    Title = CharacterName;
                    Description = "HP " + Player.HP + "/" + Player.MaximumHP + "   Water " + (int)Player.Water + "/" + (int)Player.MaximumWater + "   Defense " + Player.Defense;
                    break;

                case MenuAreas.Weapon:
                    GetWeaponHelpText(Player.Weapon, out Title, out Description);
                    break;

                case MenuAreas.Trash:
                    Title = "Trash";
                    Description = "Throw away the item you hold.";
                    break;

                case MenuAreas.Board:
                    GetBoardHelpText(out Title, out Description);
                    break;
            }
        }

        private void GetBoardHelpText(out string Title, out string Description)
        {
            Title = string.Empty;
            Description = string.Empty;

            if (Page == BoardPages.Items && Pack.ArrayItem[BoardCell] != null)
            {
                Title = Pack.ArrayItem[BoardCell].Definition.Name;
                Description = Pack.ArrayItem[BoardCell].Definition.Description;
            }
            else if (Page == BoardPages.Attachments && Pack.ArrayAttachment[BoardCell] != null)
            {
                Title = Pack.ArrayAttachment[BoardCell].Name;
                Description = Pack.ArrayAttachment[BoardCell].Description;
            }
            else if (Page == BoardPages.Weapons && Stock.ArrayWeapon[BoardCell] != null)
            {
                GetWeaponHelpText(Stock.ArrayWeapon[BoardCell], out Title, out Description);
            }
        }

        private void GetWeaponHelpText(OwnedWeapon Weapon, out string Title, out string Description)
        {
            Title = Weapon.Name + "  Lv " + Weapon.Level;
            Description = "Attack " + Weapon.GetTotalAttack() + "   WHP " + (int)Math.Ceiling(Weapon.WHP) + "/" + Weapon.MaximumWHP + "   ABS " + (int)Weapon.Abs + "/" + Weapon.AbsForNextLevel;
            foreach (Attachment ActiveAttachment in Weapon.ListAttachment)
            {
                Description += "   + " + ActiveAttachment.Name;
            }
        }

        /// <summary>
        /// DrawMenuWaku and DrawMenuObjectVibe: breathing brackets around the target and the hand, pointing, or holding the held copy.
        /// The brackets are set to frame the cells and slot plates the cursor points at.
        /// </summary>
        private void DrawCursor(CustomSpriteBatch g)
        {
            int CursorX = (int)CursorPosition.X;
            int CursorY = (int)CursorPosition.Y;
            int BracketWidth = 0x2E;
            int BracketHeight = 0x2E;
            if (Area == MenuAreas.Character)
            {
                BracketWidth = 0x68;
                BracketHeight = 0x68;
            }

            int Inset = (int)(3 - 3 * Math.Cos(MenuTicks * MathHelper.TwoPi / BreathTicks));
            int BracketX = CursorX + 0x1C;
            int BracketY = CursorY;
            Interface.DrawSprite(g, Interface.StayFrameSheet, BracketX + Inset, BracketY + Inset, 0x4A, 0x48, 16, 16);
            Interface.DrawSprite(g, Interface.StayFrameSheet, BracketX + BracketWidth - 16 - Inset, BracketY + Inset, 0x5A, 0x48, 16, 16);
            Interface.DrawSprite(g, Interface.StayFrameSheet, BracketX + Inset, BracketY + BracketHeight - 16 - Inset, 0x4A, 0x58, 16, 16);
            Interface.DrawSprite(g, Interface.StayFrameSheet, BracketX + BracketWidth - 16 - Inset, BracketY + BracketHeight - 16 - Inset, 0x5A, 0x58, 16, 16);

            int HandX = CursorX + (int)(7 * Math.Cos(0.0806 * MenuTicks));
            int HandY = CursorY + (int)(5 * Math.Sin(0.1164 * MenuTicks));
            int HandU = 0x40;
            if (HeldItem != null)
            {
                Interface.DrawItemIcon(g, HeldItem.Definition, HandX + 14, HandY - 10, BrightSkyInterface.IconSize, BrightSkyInterface.FullIntensity);
                HandU = 0x80;
            }
            else if (HeldAttachment != null)
            {
                Interface.DrawAttachmentIcon(g, HeldAttachment, HandX + 14, HandY - 10, BrightSkyInterface.IconSize, BrightSkyInterface.FullIntensity);
                HandU = 0x80;
            }

            Interface.DrawSprite(g, Interface.StayFrameSheet, HandX + 5, HandY + 3, HandU, 0x28, 32, 32, BrightSkyInterface.GetColor(0, 0, 0, 100));
            Interface.DrawSprite(g, Interface.StayFrameSheet, HandX, HandY, HandU, 0x28, 32, 32);
        }
    }
}
