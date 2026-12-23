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
    /// where it should go: on another cell, a quick-use slot, the character (to use it), the weapon (Repair or Powerup Powder) or the trash. Triangle sends a copy to a quick-use slot, Square sorts the board or empties a slot.
    /// The weapon tab shows the ten places of each character of the party: a weapon moves among its owner's, and the powders work on it there. On the left,
    /// L and R turn the panel from one member of the party to the next, and what is used there works on that one. The dungeon waits while the page is open.
    /// </summary>
    public class ItemMenu
    {
        public enum MenuAreas { QuickSlots, Character, Weapon, Defense, Board, Trash }

        public enum BoardPages { Items, Weapons, Attachments }

        public enum HeldOrigins { None, Board, QuickSlot }

        private const int NoOrigin = -1;

        private const int WeaponRowCount = WeaponStock.Capacity / PersonalBoard.ColumnCount;
        private const Item.ItemUses AilmentUses = Item.ItemUses.Freeze | Item.ItemUses.Poison | Item.ItemUses.Curse | Item.ItemUses.Goo;

        /// <summary>
        /// The window of the buttons' help on the left (AtoraNameMes): three rows, the lines in their middle. The description goes in the menu's own.
        /// </summary>
        private const int ButtonHelpX = 0x36;
        private const int ButtonHelpY = 0x154;
        private const float ButtonHelpColumns = 12.7f;
        private const float ButtonHelpRows = 1.2f;
        private const int ButtonHelpTextX = 0x4A;
        private const int ButtonHelpTextY = 0x158;
        private const int ButtonHelpLineCount = 3;
        private const int SlotButtonsMessage = 0xB4;
        private const int BoardButtonsMessage = 0xB5;
        private const int OrganizeButtonMessage = 0xB6;
        private const int DefenseMessage = 0xBD;
        private const int TrashMessage = 0xBE;
        private const int WeaponMessage = 0xBF;
        private const int CharacterMessage = 0xC1;

        /// <summary>
        /// DrawBtlMenuLRCursor's places: around the character's tabs, or around the board's.
        /// </summary>
        private const int MemberArrowsX = 0x32;
        private const int MemberArrowsY = 0x9C;
        private const int MemberArrowsWidth = 0xE8;
        private const int BoardArrowsX = 0x146;
        private const int BoardArrowsY = 0x2A;
        private const int BoardArrowsWidth = 0xE6;

        /// <summary>
        /// ItemNaviCursor: the blinking arrows over where the held item can go.
        /// </summary>
        private const int GuideCycle = 60;
        private const int GuideShownTicks = 30;
        private const int GuideWidth = 0x28;
        private const int GuideHeight = 0x14;
        private const int GuideTipU = 0xD8;

        /// <summary>
        /// The hand over something to take, and the hand holding: how far they move from the plain hand's place, and their pictures (DrawMenuObjectVibe).
        /// </summary>
        private const int OpenHandShift = 0x18;
        private const int HoldingHandShiftX = 0x1C;
        private const int HoldingHandShiftY = 0xD;
        private const int OpenHandU = 0x60;
        private const int HoldingHandU = 0x80;
        private const int HeldShiftX = 2;
        private const int HeldShiftY = -0xC;
        private const int SlotPlateX = 0x5C;
        private const int SlotPlateY = 0x69;
        private const int SlotPlateStep = 64;

        /// <summary>
        /// PersonalBoardKey: Left goes from the board's first two rows to the quick-use slots, from the others to the character.
        /// </summary>
        private const int CharacterFirstRow = 2;
        private const int YesRow = 0;
        private const int NoRow = 1;
        private const int PowerUpQuestionMessage = 188;
        private const int QuestionTextX = 0xE2;
        private const int QuestionTextY = 0x92;
        private const int QuestionSocketsX = 0x13C;
        private const int QuestionSocketsY = 0x5A;
        private const int YesNoX = 0x114;
        private const int YesNoY = 0xE6;
        private const int YesNoWidth = 0x60;
        private const int YesNoHeight = 0x20;
        private const int YesNoStep = 0x1C;

        private readonly BrightSkyInterface Interface;
        private readonly ItemPack Pack;
        private readonly Random MenuRandom;
        private readonly MenuMessages Messages;
        private readonly PersonalBoard Board;
        private readonly WeaponStatusBoard StatusBoard;
        private readonly List<ItemFlight> ListFlight;

        /// <summary>
        /// The panel of the member shown, whose figure the screen loads and draws.
        /// </summary>
        public readonly ItemCharacterPanel Panel;

        /// <summary>
        /// The effect of the item just used, which the screen loads and draws over the page.
        /// </summary>
        public readonly ItemUseEffect Effect;

        private DungeonPartyMember[] ArrayMember;
        private DungeonPlayer Player;
        private MenuAreas Area;
        private BoardPages Page;
        private int QuickSlotIndex;
        private int BoardCell;
        private int TopRow;
        private OwnedItem HeldItem;
        private Attachment HeldAttachment;
        private OwnedWeapon HeldWeapon;
        private int HeldWeaponOwner;
        private HeldOrigins HeldOrigin;
        private int HeldOriginIndex;
        private Item.ItemCategories NextSortCategory;
        private int MenuTicks;
        private Vector2 CursorPosition;

        /// <summary>
        /// The weapon a Powerup Powder is about to raise, or null while the question isn't asked, with the row of the answer under the hand.
        /// </summary>
        private OwnedWeapon AskedWeapon;
        private int AnswerRow;

        /// <summary>
        /// WeaponRules' story flag, given by the screen before the page opens.
        /// </summary>
        public bool IsSerpentSwordFree;

        public bool IsOpen;

        public ItemMenu(BrightSkyInterface Interface, ItemPack Pack, MenuMessages Messages, Random MenuRandom)
        {
            this.Messages = Messages;
            this.Interface = Interface;
            this.Pack = Pack;
            this.MenuRandom = MenuRandom;
            Board = new PersonalBoard(Interface);
            StatusBoard = new WeaponStatusBoard(Interface, Messages);
            Panel = new ItemCharacterPanel(Interface);
            ListFlight = new List<ItemFlight>();
            Effect = new ItemUseEffect();
            ArrayMember = new DungeonPartyMember[0];
            NextSortCategory = Item.ItemCategories.Food;
        }

        /// <summary>
        /// ArrayMember is the party, whose weapons the weapon tab shows; the panel starts on the member CurrentMember, whom Player controls.
        /// </summary>
        public void Open(DungeonPlayer Player, DungeonPartyMember[] ArrayMember, int CurrentMember)
        {
            this.Player = Player;
            this.ArrayMember = ArrayMember;
            Panel.Show(ArrayMember, CurrentMember);
            ListFlight.Clear();
            IsOpen = true;
            AskedWeapon = null;
            Effect.Stop();
            Board.Trash.Rest();
            QuickSlotIndex = 0;
            Area = MenuAreas.Board;
            Page = BoardPages.Items;
            BoardCell = 0;
            TopRow = 0;
            CursorPosition = GetCursorTarget();
        }

        /// <summary>
        /// A copy still held goes back where it came from before the page closes, and the menu's icon bar takes over again.
        /// </summary>
        public void Close()
        {
            ReturnHeld();
            ListFlight.Clear();
            IsOpen = false;
        }

        public void Update()
        {
            ++MenuTicks;
            Panel.Step();
            Board.Trash.Step();
            for (int F = ListFlight.Count - 1; F >= 0; --F)
            {
                if (ListFlight[F].Step())
                {
                    ListFlight.RemoveAt(F);
                }
            }

            if (Effect.IsShown)
            {
                UpdateEffect();
                return;
            }

            if (AskedWeapon != null)
            {
                UpdateQuestion();
                CursorPosition += (GetCursorTarget() - CursorPosition) * 0.25f;
                return;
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
                    Player.Sounds.Play(DungeonSoundNumbers.MenuRefuse);
                }
                else
                {
                    Close();
                }

                return;
            }

            MenuAreas LastArea = Area;
            BoardPages LastPage = Page;
            int LastCell = BoardCell;
            int LastQuickSlot = QuickSlotIndex;
            if (MenuKeys.IsPreviousPressed())
            {
                PressPageKey(-1);
            }
            else if (MenuKeys.IsNextPressed())
            {
                PressPageKey(1);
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

            if (Area != LastArea || Page != LastPage || BoardCell != LastCell || QuickSlotIndex != LastQuickSlot)
            {
                Player.Sounds.Play(DungeonSoundNumbers.MenuCursor);
            }

            CursorPosition += (GetCursorTarget() - CursorPosition) * 0.25f;
        }

        /// <summary>
        /// ITEM_MENU_STATE_EFFECT: the page waits for the end of the motion, then for a button when the effect has a message.
        /// </summary>
        private void UpdateEffect()
        {
            Effect.Step(Player.Sounds);
            if (Effect.IsFinished && (InputHelper.InputConfirmPressed() || InputHelper.InputCancelPressed()))
            {
                Effect.Stop();
            }
        }

        /// <summary>
        /// ITEM_MENU_STATE_POWERUP_CONFIRM: Yes raises the weapon a level with the attachments set in it, and the powder is spent.
        /// </summary>
        private void UpdateQuestion()
        {
            if (InputHelper.InputUpPressed() || InputHelper.InputDownPressed())
            {
                AnswerRow = NoRow - AnswerRow;
                Player.Sounds.Play(DungeonSoundNumbers.MenuCursor);
                return;
            }

            if (InputHelper.InputCancelPressed() || (InputHelper.InputConfirmPressed() && AnswerRow == NoRow))
            {
                AskedWeapon = null;
                Player.Sounds.Play(DungeonSoundNumbers.MenuRefuse);
                return;
            }

            if (!InputHelper.InputConfirmPressed())
            {
                return;
            }

            if (ItemUse.UseOnWeapon(HeldItem.Definition, AskedWeapon, MenuRandom))
            {
                HeldItem = null;
                ShowWeaponEffect();
            }

            AskedWeapon = null;
        }

        /// <summary>
        /// The effect of a powder, on the weapon of the character's panel or on the board's cell.
        /// </summary>
        private void ShowWeaponEffect()
        {
            if (Area == MenuAreas.Weapon)
            {
                Effect.StartOnEquippedWeapon(Player.Sounds);
            }
            else
            {
                Effect.StartOnBoardWeapon(BoardCell % PersonalBoard.ColumnCount, BoardCell / PersonalBoard.ColumnCount - TopRow, Player.Sounds);
            }
        }

        private bool IsHolding()
        {
            return HeldItem != null || HeldAttachment != null || HeldWeapon != null;
        }

        private void Refuse()
        {
            Player.Sounds.Play(DungeonSoundNumbers.MenuRefuse);
        }

        /// <summary>
        /// L and R turn the board's pages from the board and the trash, and the party's members from the areas on the left (ChangeMenuChara).
        /// </summary>
        private void PressPageKey(int Step)
        {
            if (Area == MenuAreas.Board || Area == MenuAreas.Trash)
            {
                ChangePage(Step);
            }
            else if (Panel.ChangeMember(Step))
            {
                Player.Sounds.Play(DungeonSoundNumbers.MenuCursor);
            }
            else if (Area == MenuAreas.Character)
            {
                Refuse();
            }
        }

        /// <summary>
        /// L and R switch the board between items, weapons and attachments. A held copy has to be put down first, but an item can be brought over the
        /// weapons, for the powders.
        /// </summary>
        private void ChangePage(int Step)
        {
            if (HeldAttachment != null || HeldWeapon != null)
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
                    return ArrayMember.Length * WeaponStock.Capacity;

                default:
                    return ItemPack.AttachmentCapacity;
            }
        }

        private int GetBoardRowCount()
        {
            return (GetBoardCellCount() + PersonalBoard.ColumnCount - 1) / PersonalBoard.ColumnCount;
        }

        private void SelectBoardCell(int Cell)
        {
            Area = MenuAreas.Board;
            BoardCell = Math.Max(0, Math.Min(GetBoardCellCount() - 1, Cell));
            int Row = BoardCell / PersonalBoard.ColumnCount;
            if (Row < TopRow)
            {
                TopRow = Row;
            }
            else if (Row >= TopRow + PersonalBoard.VisibleRowCount)
            {
                TopRow = Row - PersonalBoard.VisibleRowCount + 1;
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
                    Area = MenuAreas.Defense;
                    break;

                case MenuAreas.Defense:
                    Area = MenuAreas.Weapon;
                    break;

                case MenuAreas.Board:
                    if (BoardCell % PersonalBoard.ColumnCount > 0)
                    {
                        SelectBoardCell(BoardCell - 1);
                    }
                    else if (BoardCell / PersonalBoard.ColumnCount - TopRow < CharacterFirstRow)
                    {
                        Area = MenuAreas.QuickSlots;
                        QuickSlotIndex = Math.Max(0, ItemPack.QuickSlotCount - 1);
                    }
                    else
                    {
                        Area = MenuAreas.Character;
                    }
                    break;

                case MenuAreas.Trash:
                    SelectBoardCell((TopRow + PersonalBoard.VisibleRowCount - 1) * PersonalBoard.ColumnCount + PersonalBoard.ColumnCount - 1);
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
                        SelectBoardCell(TopRow * PersonalBoard.ColumnCount);
                    }
                    break;

                case MenuAreas.Weapon:
                    Area = MenuAreas.Defense;
                    break;

                case MenuAreas.Defense:
                    Area = MenuAreas.Character;
                    break;

                case MenuAreas.Character:
                    SelectBoardCell((TopRow + 1) * PersonalBoard.ColumnCount);
                    break;

                case MenuAreas.Board:
                    if (BoardCell % PersonalBoard.ColumnCount < PersonalBoard.ColumnCount - 1 && BoardCell + 1 < GetBoardCellCount())
                    {
                        SelectBoardCell(BoardCell + 1);
                    }
                    else if (BoardCell % PersonalBoard.ColumnCount == PersonalBoard.ColumnCount - 1)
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
                    QuickSlotIndex = Math.Max(0, Math.Min(1, ItemPack.QuickSlotCount - 1));
                    break;

                case MenuAreas.Weapon:
                case MenuAreas.Defense:
                    Area = MenuAreas.QuickSlots;
                    QuickSlotIndex = 0;
                    break;

                case MenuAreas.Board:
                    if (BoardCell >= PersonalBoard.ColumnCount)
                    {
                        SelectBoardCell(BoardCell - PersonalBoard.ColumnCount);
                    }
                    break;

                case MenuAreas.Trash:
                    SelectBoardCell((TopRow + PersonalBoard.VisibleRowCount - 1) * PersonalBoard.ColumnCount + PersonalBoard.ColumnCount - 1);
                    break;
            }
        }

        private void MoveDown()
        {
            switch (Area)
            {
                case MenuAreas.QuickSlots:
                    if (QuickSlotIndex == 0)
                    {
                        Area = MenuAreas.Weapon;
                    }
                    else
                    {
                        Area = MenuAreas.Character;
                    }
                    break;

                case MenuAreas.Weapon:
                case MenuAreas.Defense:
                    Area = MenuAreas.Character;
                    break;

                case MenuAreas.Board:
                    if (BoardCell + PersonalBoard.ColumnCount < GetBoardCellCount())
                    {
                        SelectBoardCell(BoardCell + PersonalBoard.ColumnCount);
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

                case MenuAreas.Defense:
                    Refuse();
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
            if (HeldAttachment != null || HeldWeapon != null || ListFlight.Count > 0)
            {
                Refuse();
                return;
            }

            if (HeldItem == null)
            {
                OwnedItem TakenCopy = Pack.TakeFromQuickSlot(QuickSlotIndex);
                if (TakenCopy != null)
                {
                    Hold(TakenCopy, HeldOrigins.QuickSlot, QuickSlotIndex);
                    Player.Sounds.Play(DungeonSoundNumbers.MenuConfirm);
                }
                else
                {
                    Player.Sounds.Play(DungeonSoundNumbers.MenuRefuse);
                }

                return;
            }

            OwnedItem SwappedCopy;
            if (!Pack.PlaceInQuickSlot(HeldItem, QuickSlotIndex, out SwappedCopy))
            {
                Refuse();
                return;
            }

            Player.Sounds.Play(DungeonSoundNumbers.MenuConfirm);
            HeldItem = null;
            if (SwappedCopy != null)
            {
                Hold(SwappedCopy, HeldOrigins.Board, NoOrigin);
            }
        }

        /// <summary>
        /// ItemUseFunc on the member shown, who may not be the one the player controls: only that one is told whether the party is in a town.
        /// </summary>
        private void UseOnCharacter()
        {
            if (HeldItem == null)
            {
                Refuse();
                return;
            }

            DungeonPlayer Target = Panel.ShownMember.Player;
            Target.IsInTown = Player.IsInTown;
            Item UsedItem = HeldItem.Definition;
            int Before = GetRaisedValue(UsedItem, Target);
            if (!ItemUse.UseOnCharacter(UsedItem, Target, Pack, MenuRandom))
            {
                Refuse();
                return;
            }

            HeldItem = null;
            if (UsedItem.HasKind(Item.ItemKinds.Thrown) && (UsedItem.Uses & AilmentUses) != Item.ItemUses.None)
            {
                Player.Sounds.Play(DungeonSoundNumbers.StatusAilment);
            }

            Effect.StartOnCharacter(UsedItem, Panel.ShownMember.Name, GetRaisedValue(UsedItem, Target) - Before, Player.Sounds);
        }

        /// <summary>
        /// GetMenuItemUseVolume: what the news of an item counts, the value it raises for good.
        /// </summary>
        private int GetRaisedValue(Item UsedItem, DungeonPlayer Target)
        {
            switch (UsedItem.SpecialEffect)
            {
                case Item.SpecialEffects.FavouriteFood:
                    return Target.Defense;

                case Item.SpecialEffects.AddMaximumHP:
                    return Target.MaximumHP;

                case Item.SpecialEffects.AddMaximumWater:
                    return (int)Target.MaximumWater;

                case Item.SpecialEffects.AddPackSlots:
                    return Pack.Size;

                default:
                    return 0;
            }
        }

        private DungeonPartyMember GetCellMember(int Cell)
        {
            return ArrayMember[Cell / WeaponStock.Capacity];
        }

        private OwnedWeapon GetCellWeapon(int Cell)
        {
            return GetCellMember(Cell).Stock.ArrayWeapon[Cell % WeaponStock.Capacity];
        }

        /// <summary>
        /// PersonalBoardWeaponPush: a powder works on the cell's weapon; a weapon is picked up, or put down among its owner's.
        /// </summary>
        private void PressWeaponCell()
        {
            OwnedWeapon CellWeapon = GetCellWeapon(BoardCell);
            if (HeldItem != null)
            {
                if (CellWeapon == null)
                {
                    Player.Sounds.Play(DungeonSoundNumbers.MenuRefuse);
                    return;
                }

                UsePowder(GetCellMember(BoardCell), CellWeapon);
                return;
            }

            int Owner = BoardCell / WeaponStock.Capacity;
            if ((HeldWeapon == null && CellWeapon == null) || (HeldWeapon != null && HeldWeaponOwner != Owner))
            {
                Player.Sounds.Play(DungeonSoundNumbers.MenuRefuse);
                return;
            }

            GetCellMember(BoardCell).Stock.ArrayWeapon[BoardCell % WeaponStock.Capacity] = HeldWeapon;
            HeldWeapon = CellWeapon;
            HeldWeaponOwner = Owner;
            HeldOriginIndex = BoardCell;
            Player.Sounds.Play(DungeonSoundNumbers.MenuConfirm);
        }

        /// <summary>
        /// A Repair Powder fills the weapon's WHP or turns the broken weapon into its owner's first one; a Powerup Powder asks first.
        /// </summary>
        private void UsePowder(DungeonPartyMember Owner, OwnedWeapon UsedWeapon)
        {
            Item Powder = HeldItem.Definition;
            if (Powder.SpecialEffect == Item.SpecialEffects.PowerUpWeapon && !UsedWeapon.IsBroken && !UsedWeapon.CanLevelUp && UsedWeapon.Level < OwnedWeapon.MaximumLevel
                && !WeaponRules.IsHeldBack(UsedWeapon.Definition, IsSerpentSwordFree))
            {
                AskedWeapon = UsedWeapon;
                AnswerRow = NoRow;
                Player.Sounds.Play(DungeonSoundNumbers.MenuConfirm);
                return;
            }

            if (Powder.SpecialEffect == Item.SpecialEffects.RepairWeapon && UsedWeapon.IsBroken)
            {
                OwnedWeapon RepairedWeapon = new OwnedWeapon(Owner.StartingWeapon, false);
                Owner.Stock.Replace(UsedWeapon, RepairedWeapon);
                if (Owner.Player.Weapon == UsedWeapon)
                {
                    Owner.Player.Weapon = RepairedWeapon;
                }
            }
            else if (Powder.SpecialEffect != Item.SpecialEffects.RepairWeapon || !ItemUse.UseOnWeapon(Powder, UsedWeapon, MenuRandom))
            {
                Refuse();
                return;
            }

            HeldItem = null;
            ShowWeaponEffect();
        }

        /// <summary>
        /// Repair Powder or Powerup Powder on the equipped weapon of the member shown; Repair Powder turns a broken weapon back into the character's own.
        /// </summary>
        private void UseOnWeapon()
        {
            if (HeldItem == null)
            {
                Refuse();
                return;
            }

            UsePowder(Panel.ShownMember, Panel.ShownMember.Player.Weapon);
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
            OwnedItem CellCopy = Pack.ArrayItem[BoardCell];
            if (HeldItem == null)
            {
                if (CellCopy != null)
                {
                    Pack.ArrayItem[BoardCell] = null;
                    Hold(CellCopy, HeldOrigins.Board, BoardCell);
                    Player.Sounds.Play(DungeonSoundNumbers.MenuConfirm);
                }
                else
                {
                    Player.Sounds.Play(DungeonSoundNumbers.MenuRefuse);
                }

                return;
            }

            if (Pack.IsMarkedCell(BoardCell))
            {
                Refuse();
                return;
            }

            Pack.ArrayItem[BoardCell] = HeldItem;
            HeldItem = null;
            Player.Sounds.Play(DungeonSoundNumbers.MenuConfirm);
            if (CellCopy != null)
            {
                Hold(CellCopy, HeldOrigins.Board, NoOrigin);
            }
        }

        private void PressAttachmentCell()
        {
            Attachment CellAttachment = Pack.ArrayAttachment[BoardCell];
            if (HeldItem != null || (HeldAttachment == null && CellAttachment == null))
            {
                Player.Sounds.Play(DungeonSoundNumbers.MenuRefuse);
                return;
            }

            Player.Sounds.Play(DungeonSoundNumbers.MenuConfirm);
            if (HeldAttachment == null)
            {
                Pack.ArrayAttachment[BoardCell] = null;
                HoldAttachment(CellAttachment, BoardCell);
                return;
            }

            Pack.ArrayAttachment[BoardCell] = HeldAttachment;
            HeldAttachment = null;
            if (CellAttachment != null)
            {
                HoldAttachment(CellAttachment, NoOrigin);
            }
        }

        /// <summary>
        /// The trash takes any attachment, any item that is not kept, and the weapons ItemTrushKey lets go: not the one equipped, nor the characters'
        /// first weapons, broken or not, nor the held back Serpent Sword.
        /// </summary>
        private void ThrowAway()
        {
            if (HeldAttachment != null)
            {
                HeldAttachment = null;
            }
            else if (HeldWeapon != null)
            {
                DungeonPartyMember Owner = ArrayMember[HeldWeaponOwner];
                if (HeldWeapon.IsBroken || HeldWeapon == Owner.Player.Weapon || HeldWeapon.Definition.RelativePath == Owner.StartingWeapon.RelativePath
                    || WeaponRules.IsHeldBack(HeldWeapon.Definition, IsSerpentSwordFree))
                {
                    Refuse();
                    return;
                }

                HeldWeapon = null;
            }
            else if (HeldItem != null)
            {
                if (HeldItem.Definition.HasKind(Item.ItemKinds.Kept))
                {
                    Refuse();
                    return;
                }

                HeldItem = null;
            }
            else
            {
                Player.Sounds.Play(DungeonSoundNumbers.MenuRefuse);
                return;
            }

            Board.Trash.Throw();
            Player.Sounds.Play(DungeonSoundNumbers.MenuConfirm);
        }

        /// <summary>
        /// Triangle: a board copy goes to a quick-use slot, or a slot pulls one more copy of its item from the pack.
        /// </summary>
        private void PressTriangle()
        {
            if (Area == MenuAreas.Board)
            {
                SendToSlot();
            }
            else if (Area == MenuAreas.QuickSlots)
            {
                PullToSlot();
            }
            else if (Area == MenuAreas.Trash)
            {
                Refuse();
            }
        }

        private void SendToSlot()
        {
            if (Page != BoardPages.Items || Pack.ArrayItem[BoardCell] == null || ListFlight.Count > 0)
            {
                Refuse();
                return;
            }

            int[] ArrayLastCount = new int[ItemPack.QuickSlotCount];
            for (int S = 0; S < ItemPack.QuickSlotCount; ++S)
            {
                ArrayLastCount[S] = Pack.ArrayQuickSlot[S].Count;
            }

            Item SentItem = Pack.ArrayItem[BoardCell].Definition;
            if (!Pack.SendToQuickSlot(BoardCell))
            {
                Refuse();
                return;
            }

            for (int S = 0; S < ItemPack.QuickSlotCount; ++S)
            {
                if (Pack.ArrayQuickSlot[S].Count != ArrayLastCount[S])
                {
                    StartFlight(SentItem, S, BoardCell);
                }
            }

            Player.Sounds.Play(DungeonSoundNumbers.MenuConfirm);
        }

        private void PullToSlot()
        {
            Item PulledItem = Pack.ArrayQuickSlot[QuickSlotIndex].Definition;
            int PulledCell = 0;
            while (PulledCell < Pack.Size && (Pack.ArrayItem[PulledCell] == null || !Pack.ArrayItem[PulledCell].Definition.IsSameItem(PulledItem)))
            {
                ++PulledCell;
            }

            if (!Pack.PullToQuickSlot(QuickSlotIndex))
            {
                Refuse();
                return;
            }

            StartFlight(PulledItem, QuickSlotIndex, PulledCell);
            Player.Sounds.Play(DungeonSoundNumbers.MenuConfirm);
        }

        /// <summary>
        /// IconMoveTarSet: an item that leaves a cell in sight goes to its slot on the screen.
        /// </summary>
        private void StartFlight(Item FlyingItem, int Slot, int Cell)
        {
            int Row = Cell / PersonalBoard.ColumnCount - TopRow;
            if (Page == BoardPages.Items && Row >= 0 && Row < PersonalBoard.VisibleRowCount)
            {
                Point CellPosition = PersonalBoard.GetCellPosition(Cell, TopRow);
                ListFlight.Add(new ItemFlight(FlyingItem, Slot, new Vector2(CellPosition.X, CellPosition.Y)));
            }
        }

        /// <summary>
        /// Square: the board is sorted, each press putting the next group first, from the character's panel too; a quick-use slot empties back into the
        /// pack.
        /// </summary>
        private void PressSquare()
        {
            if (Area == MenuAreas.QuickSlots)
            {
                ListFlight.Clear();
                Pack.ReturnQuickSlot(QuickSlotIndex);
                Refuse();
            }
            else if (Area != MenuAreas.Weapon && Page == BoardPages.Items)
            {
                Pack.SortItems(NextSortCategory);
                int CategoryCount = (int)Item.ItemCategories.Rotten + 1;
                NextSortCategory = (Item.ItemCategories)(((int)NextSortCategory + 1) % CategoryCount);
                Player.Sounds.Play(DungeonSoundNumbers.MenuConfirm);
            }
            else if (Area != MenuAreas.Weapon && Page == BoardPages.Attachments)
            {
                Pack.SortAttachments();
                Player.Sounds.Play(DungeonSoundNumbers.MenuConfirm);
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

            if (HeldWeapon != null)
            {
                WeaponStock OwnerStock = ArrayMember[HeldWeaponOwner].Stock;
                if (OwnerStock.ArrayWeapon[HeldOriginIndex % WeaponStock.Capacity] == null)
                {
                    OwnerStock.ArrayWeapon[HeldOriginIndex % WeaponStock.Capacity] = HeldWeapon;
                }
                else
                {
                    OwnerStock.Add(HeldWeapon);
                }

                HeldWeapon = null;
            }

            if (HeldItem == null)
            {
                return;
            }

            if (HeldOrigin == HeldOrigins.QuickSlot)
            {
                OwnedItem SwappedCopy;
                QuickSlot OriginSlot = Pack.ArrayQuickSlot[HeldOriginIndex];
                if ((OriginSlot.IsEmpty || OriginSlot.Definition.IsSameItem(HeldItem.Definition)) && Pack.PlaceInQuickSlot(HeldItem, HeldOriginIndex, out SwappedCopy))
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

        /// <summary>
        /// Where the plain hand points at the area the cursor is on.
        /// </summary>
        private Point GetAreaPosition()
        {
            switch (Area)
            {
                case MenuAreas.QuickSlots:
                    return new Point(64 * QuickSlotIndex + 0x3E, 0x68);

                case MenuAreas.Character:
                    return new Point(0xB2, 0xE2);

                case MenuAreas.Weapon:
                    return new Point(0x2D, 0xBF);

                case MenuAreas.Defense:
                    return new Point(0x59, 0xBF);

                case MenuAreas.Trash:
                    return new Point(0x216, 0x110);

                default:
                    return new Point(0x148 + PersonalBoard.CellSize * (BoardCell % PersonalBoard.ColumnCount),
                        0x7C + PersonalBoard.CellSize * (BoardCell / PersonalBoard.ColumnCount - TopRow));
            }
        }

        /// <summary>
        /// Whether the cursor is on something the hand can take.
        /// </summary>
        private bool IsOverContent()
        {
            if (Area == MenuAreas.QuickSlots)
            {
                return !Pack.ArrayQuickSlot[QuickSlotIndex].IsEmpty;
            }

            if (Area != MenuAreas.Board)
            {
                return false;
            }

            switch (Page)
            {
                case BoardPages.Items:
                    return Pack.ArrayItem[BoardCell] != null;

                case BoardPages.Weapons:
                    return GetCellWeapon(BoardCell) != null;

                default:
                    return Pack.ArrayAttachment[BoardCell] != null;
            }
        }

        private Vector2 GetCursorTarget()
        {
            if (AskedWeapon != null)
            {
                return new Vector2(YesNoX - 0x22, YesNoY - 6 + AnswerRow * YesNoStep);
            }

            Point AreaPosition = GetAreaPosition();
            if (IsHolding())
            {
                return new Vector2(AreaPosition.X + HoldingHandShiftX, AreaPosition.Y + HoldingHandShiftY);
            }

            if (IsOverContent())
            {
                return new Vector2(AreaPosition.X + OpenHandShift, AreaPosition.Y + OpenHandShift);
            }

            return new Vector2(AreaPosition.X, AreaPosition.Y);
        }

        /// <summary>
        /// ItemMenuModeDraw up to the character's figure, which the screen draws after it.
        /// </summary>
        public void DrawBack(CustomSpriteBatch g)
        {
            DrawActiveItemPanel(g);
            DrawBoard(g);
            Board.DrawTrash(g, Area == MenuAreas.Trash, BrightSkyInterface.FullIntensity);
            Interface.DrawMoneyBoard(g, 0x163, 0x120, Player.Money, BrightSkyInterface.FullIntensity);
            foreach (ItemFlight ActiveFlight in ListFlight)
            {
                Interface.DrawItemIcon(g, ActiveFlight.Definition, (int)ActiveFlight.Position.X, (int)ActiveFlight.Position.Y, BrightSkyInterface.IconSize,
                    BrightSkyInterface.FullIntensity);
            }

            Panel.DrawBack(g);
        }

        /// <summary>
        /// The rest of the page, over the figure.
        /// </summary>
        public void DrawFront(CustomSpriteBatch g)
        {
            Panel.DrawFront(g);
            if (Area == MenuAreas.Board || Area == MenuAreas.Trash)
            {
                Interface.DrawPageArrows(g, BoardArrowsX, BoardArrowsY, BoardArrowsWidth, MenuTicks, BrightSkyInterface.FullIntensity);
            }
            else if (Panel.MemberCount > 1)
            {
                Interface.DrawPageArrows(g, MemberArrowsX, MemberArrowsY, MemberArrowsWidth, MenuTicks, BrightSkyInterface.FullIntensity);
            }

            DrawButtonHelp(g);
            if (AskedWeapon != null)
            {
                DrawQuestion(g);
            }
            else if (!Effect.IsShown)
            {
                DrawCursor(g);
            }
        }

        /// <summary>
        /// The news of an item once its effect's motion is over, over the effect's model.
        /// </summary>
        public void DrawEffectFront(CustomSpriteBatch g)
        {
            if (Effect.IsFinished)
            {
                Interface.DrawCentredLines(g, Messages.GetLines(Effect.Message, Effect.Name, Effect.Value.ToString()));
            }
        }

        /// <summary>
        /// The question of a Powerup Powder, how many of the weapon's sockets are filled, the sockets over it and the answers under it.
        /// </summary>
        private void DrawQuestion(CustomSpriteBatch g)
        {
            List<string> ListLine = Messages.GetLines(PowerUpQuestionMessage, string.Empty, AskedWeapon.ListAttachment.Count.ToString(),
                WeaponStatusBoard.GetSocketCount(AskedWeapon.Definition).ToString());
            Interface.DrawFramedLines(g, ListLine, QuestionTextX, QuestionTextY);
            StatusBoard.DrawSockets(g, QuestionSocketsX, QuestionSocketsY, AskedWeapon, BrightSkyInterface.FullIntensity);
            Interface.DrawSprite(g, Interface.BattleStatusSheet, YesNoX, YesNoY, 0, 0, YesNoWidth, YesNoHeight);
            Interface.DrawSprite(g, Interface.BattleStatusSheet, YesNoX, YesNoY + 0x1A, 0, YesNoHeight, YesNoWidth, YesNoHeight);
            Interface.DrawMenuBrackets(g, YesNoX - 8, YesNoY - 8 + AnswerRow * YesNoStep, YesNoWidth, 0x18, MenuTicks % BrightSkyInterface.BracketCycle,
                BrightSkyInterface.FullIntensity);
            Interface.DrawHand(g, (int)CursorPosition.X, (int)CursorPosition.Y, MenuTicks, BrightSkyInterface.PointingHandU);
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
                int Count = ActiveSlot.Count;
                foreach (ItemFlight ActiveFlight in ListFlight)
                {
                    if (ActiveFlight.Slot == S)
                    {
                        --Count;
                    }
                }

                if (ActiveSlot.IsEmpty || Count <= 0)
                {
                    continue;
                }

                int PlateX = SlotPlateX + SlotPlateStep * S;
                Interface.DrawSprite(g, Interface.StatusSheet, PlateX, SlotPlateY, 0x128, 0, 0x2C, 0x2C);
                Interface.DrawItemIcon(g, ActiveSlot.Definition, PlateX + 6, SlotPlateY + 6, BrightSkyInterface.IconSize, BrightSkyInterface.FullIntensity);
                if (Count > 1)
                {
                    Interface.DrawNumber(g, Interface.PersonalBoardSheet, Count, PlateX + 0x26, SlotPlateY + 0x1E, 0x90, 0xDC, 12, 12, 0, Color.White);
                }
            }
        }

        /// <summary>
        /// DrawPersonalBoard: the tabs, the cells of the visible rows with their icons, the frame, the scroll bar and the count plate.
        /// </summary>
        private void DrawBoard(CustomSpriteBatch g)
        {
            Board.DrawTabs(g, (int)Page, BrightSkyInterface.FullIntensity, BrightSkyInterface.FullIntensity);
            Board.DrawCells(g, BrightSkyInterface.FullIntensity);
            int CellCount = GetBoardCellCount();
            for (int C = TopRow * PersonalBoard.ColumnCount; C < (TopRow + PersonalBoard.VisibleRowCount) * PersonalBoard.ColumnCount && C < CellCount; ++C)
            {
                Point CellPosition = PersonalBoard.GetCellPosition(C, TopRow);
                DrawBoardIcon(g, C, CellPosition.X, CellPosition.Y);
            }

            if (Page == BoardPages.Weapons)
            {
                for (int R = TopRow; R < TopRow + PersonalBoard.VisibleRowCount; ++R)
                {
                    if (R > 0 && R % WeaponRowCount == 0)
                    {
                        Board.DrawSeparator(g, R - TopRow, BrightSkyInterface.FullIntensity);
                    }
                }
            }

            Board.DrawFrame(g, BrightSkyInterface.FullIntensity);
            Board.DrawScrollBar(g, TopRow, GetBoardRowCount(), BrightSkyInterface.FullIntensity);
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
                    OwnedWeapon CellWeapon = GetCellWeapon(Cell);
                    if (CellWeapon != null)
                    {
                        Interface.DrawWeaponIcon(g, CellWeapon.Definition, IconX, IconY, BrightSkyInterface.IconSize, BrightSkyInterface.FullIntensity);
                    }

                    if (CellWeapon != null && CellWeapon == GetCellMember(Cell).Player.Weapon)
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

        private void DrawCountPlate(CustomSpriteBatch g)
        {
            int Count = 0;
            int Capacity = GetBoardCellCount();
            switch (Page)
            {
                case BoardPages.Items:
                    Count = Pack.HeldCount;
                    break;

                case BoardPages.Attachments:
                    Count = Pack.AttachmentCount;
                    break;

                default:
                    foreach (DungeonPartyMember ActiveMember in ArrayMember)
                    {
                        Count += ActiveMember.Stock.Count;
                    }
                    break;
            }

            Board.DrawCountPlate(g, Count, Capacity, BrightSkyInterface.FullIntensity);
        }

        /// <summary>
        /// What Square and Triangle do where the cursor is.
        /// </summary>
        private void DrawButtonHelp(CustomSpriteBatch g)
        {
            int Message = OrganizeButtonMessage;
            if (Area == MenuAreas.QuickSlots)
            {
                Message = SlotButtonsMessage;
            }
            else if (Area == MenuAreas.Board)
            {
                Message = BoardButtonsMessage;
            }

            Interface.DrawHelpWindow(g, ButtonHelpX, ButtonHelpY, ButtonHelpColumns, ButtonHelpRows, BrightSkyInterface.FullIntensity);
            List<string> ListLine = Messages.GetLines(Message);
            int CentreY = GaijiFont.MenuStyle.CharHeight * (ButtonHelpLineCount - ListLine.Count) / 2;
            Interface.DrawLines(g, ListLine, ButtonHelpTextX, ButtonHelpTextY + CentreY);
        }

        /// <summary>
        /// The lines of the menu's help window (CommonMenuMes2): what is under the cursor, none over an empty cell or slot.
        /// </summary>
        public List<string> GetHelpLines()
        {
            switch (Area)
            {
                case MenuAreas.QuickSlots:
                    QuickSlot ActiveSlot = Pack.ArrayQuickSlot[QuickSlotIndex];
                    if (ActiveSlot.IsEmpty)
                    {
                        return new List<string>();
                    }

                    return MenuMessages.GetDescriptionLines(Interface, ActiveSlot.Definition.Name, 0, ActiveSlot.Definition.Description);

                case MenuAreas.Character:
                    return Messages.GetLines(CharacterMessage, Panel.ShownMember.Name, string.Empty);

                case MenuAreas.Weapon:
                    OwnedWeapon ShownWeapon = Panel.ShownMember.Player.Weapon;
                    return Messages.GetLines(WeaponMessage, MenuMessages.GetValueName(ShownWeapon.Name, ShownWeapon.Level), string.Empty);

                case MenuAreas.Defense:
                    return Messages.GetLines(DefenseMessage);

                case MenuAreas.Trash:
                    if (IsHolding())
                    {
                        return new List<string>();
                    }

                    return Messages.GetLines(TrashMessage);

                default:
                    return GetBoardHelpLines();
            }
        }

        private List<string> GetBoardHelpLines()
        {
            if (Page == BoardPages.Items && Pack.ArrayItem[BoardCell] != null)
            {
                Item CellItem = Pack.ArrayItem[BoardCell].Definition;
                return MenuMessages.GetDescriptionLines(Interface, CellItem.Name, 0, CellItem.Description);
            }

            if (Page == BoardPages.Attachments && Pack.ArrayAttachment[BoardCell] != null)
            {
                Attachment CellAttachment = Pack.ArrayAttachment[BoardCell];
                return MenuMessages.GetDescriptionLines(Interface, CellAttachment.Name, CellAttachment.ValueMark, CellAttachment.Description);
            }

            if (Page == BoardPages.Weapons && GetCellWeapon(BoardCell) != null)
            {
                OwnedWeapon CellWeapon = GetCellWeapon(BoardCell);
                return MenuMessages.GetDescriptionLines(Interface, CellWeapon.Name, CellWeapon.Level, CellWeapon.Definition.Description);
            }

            return new List<string>();
        }

        /// <summary>
        /// ItemNaviCursor: arrows blink over the character for what a member can eat, over the quick-use slots for what goes there and over the weapon for the
        /// two powders.
        /// </summary>
        private void DrawGuides(CustomSpriteBatch g)
        {
            if (HeldItem == null || MenuTicks % GuideCycle >= GuideShownTicks)
            {
                return;
            }

            Item Definition = HeldItem.Definition;
            bool IsRevival = Definition.SpecialEffect == Item.SpecialEffects.Revive;
            bool IsAilmentFruit = Definition.HasKind(Item.ItemKinds.Thrown) && (Definition.Uses & AilmentUses) != Item.ItemUses.None && !Player.IsInTown;
            if (Definition.Category == Item.ItemCategories.Food || IsAilmentFruit || (IsRevival && Panel.ShownMember.Player.HP <= 0))
            {
                DrawGuide(g, 0x104, 0xAC);
            }

            if (Definition.QuickUse != Item.QuickUses.None || IsRevival)
            {
                DrawGuide(g, 0x10C, 0x46);
            }

            if (Definition.SpecialEffect == Item.SpecialEffects.RepairWeapon || Definition.SpecialEffect == Item.SpecialEffects.PowerUpWeapon)
            {
                DrawGuide(g, 0x64, 0xAA);
            }
        }

        private void DrawGuide(CustomSpriteBatch g, int X, int Y)
        {
            Interface.DrawSprite(g, Interface.BattleStatusSheet, X, Y, GuideTipU, 0, GuideWidth, GuideHeight);
            Interface.DrawSprite(g, Interface.BattleStatusSheet, X, Y - GuideHeight, GuideTipU - GuideWidth, 0, GuideWidth, GuideHeight);
        }

        /// <summary>
        /// DrawMenuWaku and DrawMenuObjectVibe: the brackets around the target, what the hand holds and the hand, pointing, open over something or holding.
        /// </summary>
        private void DrawCursor(CustomSpriteBatch g)
        {
            Point AreaPosition = GetAreaPosition();
            Rectangle Frame = new Rectangle(AreaPosition.X + 0x17, AreaPosition.Y - 2, 0x2A, 0x22);
            if (Area == MenuAreas.Character)
            {
                Frame = new Rectangle(AreaPosition.X + 0xE, AreaPosition.Y - 0x26, 0x68, 0x68);
            }

            DrawGuides(g);
            Point HandPosition = BrightSkyInterface.GetHandPosition((int)CursorPosition.X, (int)CursorPosition.Y, MenuTicks);
            int HeldX = HandPosition.X + HeldShiftX;
            int HeldY = HandPosition.Y + HeldShiftY;
            int HandU = BrightSkyInterface.PointingHandU;
            if (IsHolding())
            {
                HandU = HoldingHandU;
            }
            else if (IsOverContent())
            {
                HandU = OpenHandU;
            }

            if (HeldItem != null)
            {
                Interface.DrawItemIcon(g, HeldItem.Definition, HeldX, HeldY, BrightSkyInterface.IconSize, BrightSkyInterface.FullIntensity);
            }
            else if (HeldAttachment != null)
            {
                Interface.DrawAttachmentIcon(g, HeldAttachment, HeldX, HeldY, BrightSkyInterface.IconSize, BrightSkyInterface.FullIntensity);
            }
            else if (HeldWeapon != null)
            {
                Interface.DrawWeaponIcon(g, HeldWeapon.Definition, HeldX, HeldY, BrightSkyInterface.IconSize, BrightSkyInterface.FullIntensity);
            }

            Interface.DrawMenuBrackets(g, Frame.X, Frame.Y, Frame.Width, Frame.Height, MenuTicks % BrightSkyInterface.BracketCycle, BrightSkyInterface.FullIntensity);
            Interface.DrawHand(g, (int)CursorPosition.X, (int)CursorPosition.Y, MenuTicks, HandU);
        }
    }
}
