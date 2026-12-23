using System;
using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The buttons a weapon opens on the weapon page (WeaponSelectKey and DrawWeaponSelectDialog): equip it, change what is set in it, choose its element, repair it,
    /// raise its level, break it into a SynthSphere or build it up into another weapon, with their questions, warnings and boards. Right on Equip
    /// throws the weapon away.
    /// </summary>
    public class WeaponCommandMenu
    {
        public enum Commands { Equip, Customize, Attribute, Repair, Upgrade, StatusBreak, BuildUp }

        /// <summary>
        /// What the weapon page has to do after a frame: Equip and Customize are its own, Changed means the weapon was changed or is gone.
        /// </summary>
        public enum MenuResults { None, Equip, Customize, Changed }

        private enum MenuModes { Commands, Elements, UpgradeQuestion, StatusBreakQuestion, BuildUps, BuildUpNeeds, BuildUpQuestion, Effect, Discard, DiscardQuestion }

        private const int YesRow = 0;
        private const int NoRow = 1;
        private const int RowCountOfQuestion = 2;

        private const int FirstCommandHelpMessage = 104;
        private const int UpgradeQuestionMessage = 116;
        private const int BuildUpsMessage = 117;
        private const int StatusBreakQuestionMessage = 118;
        private const int BuildUpQuestionMessage = 119;
        private const int FirstElementHelpMessage = 130;
        private const int FirstActiveElementHelpMessage = 151;
        private const int EmptyElementMessage = 161;
        private const int FullAttachmentsMessage = 162;
        private const int SetAttachmentsMessage = 168;
        private const int DiscardHelpMessage = 164;
        private const int DiscardQuestionMessage = 165;
        private const int KeptFirstWeaponMessage = 166;
        private const int KeptSerpentSwordMessage = 167;
        private const int MaximumLevelMessage = 169;
        private const int BrokenWeaponMessage = 170;
        private const int NeededElementMessage = 171;
        private const int NeedsHelpMessage = 172;
        private const int ClosedBuildUpHelpMessage = 173;
        private const int OpenBuildUpHelpMessage = 174;
        private const int HeldBackSerpentSwordMessage = 413;
        private const int UpgradedMessage = 400;
        private const int BrokenDownMessage = 401;
        private const int BuiltUpMessage = 402;
        private const int RepairedMessage = 403;
        private const string HiddenName = "???";

        private const int DialogX = 0x72;
        private const int DialogY = 0x72;
        private const int ButtonU = 0x120;
        private const int ButtonWidth = 0x60;
        private const int ButtonHeight = 0x1F;
        private const int ButtonStep = 0x1A;
        private const int DialogCursorX = 0x50;
        private const int DialogCursorY = 0x70;
        private const int ButtonBracketHeight = 0x18;
        private const int DimmedButton = 0x40;

        private const int QuestionWindowX = 0x46;
        private const int QuestionWindowY = 0x8C;
        private const float QuestionWindowColumns = 10f;
        private const float QuestionWindowRows = 1.4f;
        private const int QuestionX = 0x58;
        private const int QuestionY = 0x92;
        private const int StatusBreakQuestionX = 0x50;
        private const int StatusBreakQuestionY = 0x98;
        private const int QuestionFrameX = 0x10;
        private const int QuestionFrameY = 0xE;
        private const int YesNoX = 0x88;
        private const int YesNoY = 0xDD;
        private const int StatusBreakYesNoY = 0xF3;
        private const int YesNoWidth = 0x60;
        private const int YesNoHeight = 0x20;
        private const int YesNoCursorX = 0x68;

        private const int BuildUpsX = 0x58;
        private const int BuildUpsY = 0x9C;
        private const float BuildUpsWindowColumns = 13.4f;
        private const int PlateStep = 0x26;
        private const int PlateBrightness = 0x6E;
        private const int BuildUpsCursorX = 0x4E;
        private const int ElementButtonShift = 0x28;
        private const int ElementBoardX = 0x18A;
        private const int ElementBoardY = 0x64;
        private const int ElementCursorX = 0x16E;
        private const int ElementCursorY = 0x86;
        private const int ElementRowStep = 0x18;
        private const int ElementBracketWidth = 0xC4;
        private const int BoardX = 0x16C;
        private const int BoardY = 0x78;
        private const int NeedsFadeAlpha = 0x40;
        private const int EffectNewsX = 0x164;
        private const int EffectNewsY = 0x96;
        private const int OrbitIconShift = 12;
        private const int ScreenWidth = 640;
        private const int ScreenHeight = 448;
        private const int FadeHeight = 480;
        private const int DiscardButtonX = DialogX - 2 + 0x64;
        private const int DiscardButtonY = DialogY - 2 + 0x33;
        private const int DiscardCursorX = 0xB4;
        private const int DiscardCursorY = 0x9E;
        private const int DiscardYesNoX = 0x190;
        private const int DiscardYesNoY = 0xBE;
        private const int DiscardYesNoCursorX = 0x171;
        private const int DiscardQuestionX = DiscardYesNoX - 24;
        private const int DiscardQuestionY = DiscardYesNoY - 68;
        private const float CursorEase = 0.25f;
        private const float PulseTicks = 12f;
        private const int RepairWarningBrightness = 0x78;
        private const int PlateGap = 0x1E;
        private const int PlateBracketWidth = 0xC0;
        private const int PlateBracketHeight = 0x20;
        private const int BracketShiftX = 0x18;
        private const int ArrowsX = 0x158;
        private const int ArrowsY = 0x6E;
        private const int ArrowsWidth = 0xD4;
        private const float RepairWarningShare = 0.1f;

        private readonly BrightSkyInterface Interface;
        private readonly ItemPack Pack;
        private readonly Random MenuRandom;
        private readonly MenuMessages Messages;
        private readonly WeaponValueBoard ValueBoard;
        private readonly WeaponStatusBoard StatusBoard;
        private readonly List<Commands> ListCommand;
        private readonly List<WeaponBuildUp> ListBuildUp;

        /// <summary>
        /// The effect of an upgrade, a repair, a status break or a build up, which the screen loads and draws over the page.
        /// </summary>
        public readonly WeaponChangeEffect Effect;

        private WeaponStock Stock;
        private Weapon StartingWeapon;
        private DungeonPlayer Player;
        private OwnedWeapon SelectedWeapon;
        private MenuModes Mode;
        private int Row;
        private int BuildUpRow;
        private int BoardPage;
        private int ShownMessage;
        private string ShownName;
        private string ShownLevel;
        private int MenuTicks;
        private int BracketPhase;
        private SynthesisSphere NewSphere;

        /// <summary>
        /// GetMenuHebikiriFlag: the story freed the Serpent Sword, which can be upgraded and thrown away from then on.
        /// </summary>
        public bool IsSerpentSwordFree;

        /// <summary>
        /// The Mardan Garayan caught, which the Mardan swords' build ups count.
        /// </summary>
        public FishingRecords Records;

        public bool IsOpen;

        /// <summary>
        /// Where the hand is; the page hands its own over, for it to go on from there.
        /// </summary>
        public Vector2 CursorPosition;

        public WeaponCommandMenu(BrightSkyInterface Interface, ItemPack Pack, MenuMessages Messages, Random MenuRandom)
        {
            this.Messages = Messages;
            this.Interface = Interface;
            this.Pack = Pack;
            this.MenuRandom = MenuRandom;
            ValueBoard = new WeaponValueBoard(Interface);
            StatusBoard = new WeaponStatusBoard(Interface, Messages);
            ListCommand = new List<Commands>();
            ListBuildUp = new List<WeaponBuildUp>();
            Effect = new WeaponChangeEffect();
            ShownName = string.Empty;
            ShownLevel = string.Empty;
        }

        /// <summary>
        /// Opens the buttons on a weapon of the stock, the hand on FirstCommand. StartingWeapon is the character's first weapon, which a status break
        /// only empties.
        /// </summary>
        public void Open(DungeonPlayer Player, WeaponStock Stock, Weapon StartingWeapon, OwnedWeapon SelectedWeapon, Commands FirstCommand)
        {
            this.Player = Player;
            this.Stock = Stock;
            this.StartingWeapon = StartingWeapon;
            this.SelectedWeapon = SelectedWeapon;
            IsOpen = true;
            ShownMessage = MenuMessages.NoMessage;
            Effect.Stop();
            ReadBuildUps();
            ReturnToCommands(FirstCommand);
            CursorPosition = GetCursorTarget();
        }

        /// <summary>
        /// Upgrade shows once the ABS is full or with a Powerup Powder, Status break from level 5, Build-up for the weapons that have one.
        /// </summary>
        private void ReadCommands()
        {
            ListCommand.Clear();
            ListCommand.Add(Commands.Equip);
            ListCommand.Add(Commands.Customize);
            ListCommand.Add(Commands.Attribute);
            ListCommand.Add(Commands.Repair);
            if (SelectedWeapon.CanLevelUp || FindPackItem(Item.SpecialEffects.PowerUpWeapon) != null)
            {
                ListCommand.Add(Commands.Upgrade);
            }

            if (SelectedWeapon.CanBreakStatus)
            {
                ListCommand.Add(Commands.StatusBreak);
            }

            if (ListBuildUp.Count > 0)
            {
                ListCommand.Add(Commands.BuildUp);
            }
        }

        private void ReadBuildUps()
        {
            int GarayanCount = 0;
            if (Records != null)
            {
                GarayanCount = Records.GarayanCount;
            }

            ListBuildUp.Clear();
            ListBuildUp.AddRange(WeaponBuildUp.GetBuildUps(SelectedWeapon, GarayanCount));
        }

        private void ReturnToCommands(Commands ActiveCommand)
        {
            Mode = MenuModes.Commands;
            ReadCommands();
            Row = Math.Max(0, ListCommand.IndexOf(ActiveCommand));
        }

        /// <summary>
        /// The first item of the pack or the quick-use slots with this special effect, or null.
        /// </summary>
        private Item FindPackItem(Item.SpecialEffects SpecialEffect)
        {
            for (int C = 0; C < Pack.Size; ++C)
            {
                if (Pack.ArrayItem[C] != null && Pack.ArrayItem[C].Definition.SpecialEffect == SpecialEffect)
                {
                    return Pack.ArrayItem[C].Definition;
                }
            }

            int Slot = Pack.FindQuickSlot(SpecialEffect);
            if (Slot >= 0)
            {
                return Pack.ArrayQuickSlot[Slot].Definition;
            }

            return null;
        }

        /// <summary>
        /// A warning or the news of a change stays until a button is pressed. Everything else follows the shown mode.
        /// </summary>
        public MenuResults Update()
        {
            ++MenuTicks;
            CursorPosition += (GetCursorTarget() - CursorPosition) * CursorEase;

            if (ShownMessage != MenuMessages.NoMessage)
            {
                return UpdateMessage();
            }

            switch (Mode)
            {
                case MenuModes.Commands:
                    return UpdateCommands();

                case MenuModes.Elements:
                    UpdateElements();
                    return MenuResults.None;

                case MenuModes.BuildUps:
                    UpdateBuildUps();
                    return MenuResults.None;

                case MenuModes.BuildUpNeeds:
                    UpdateBuildUpNeeds();
                    return MenuResults.None;

                case MenuModes.Effect:
                    UpdateEffect();
                    return MenuResults.None;

                case MenuModes.Discard:
                    UpdateDiscard();
                    return MenuResults.None;

                case MenuModes.DiscardQuestion:
                    return UpdateDiscardQuestion();

                default:
                    UpdateQuestion();
                    return MenuResults.None;
            }
        }

        /// <summary>
        /// The news of a change also ends the buttons, as the game goes back to its weapons. A repair's comes back to them.
        /// </summary>
        private MenuResults UpdateMessage()
        {
            if (!InputHelper.InputConfirmPressed() && !InputHelper.InputCancelPressed())
            {
                return MenuResults.None;
            }

            bool IsChangeNews = ShownMessage >= UpgradedMessage;
            ShownMessage = MenuMessages.NoMessage;
            if (Effect.Kind == WeaponChangeEffect.EffectKinds.Repair)
            {
                Effect.Stop();
                ReturnToCommands(Commands.Repair);
                return MenuResults.None;
            }

            if (IsChangeNews)
            {
                Effect.Stop();
                IsOpen = false;
                return MenuResults.Changed;
            }

            return MenuResults.None;
        }

        private void MoveRow(int RowCount)
        {
            int PreviousRow = Row;
            if (InputHelper.InputUpPressed())
            {
                Row = (Row + RowCount - 1) % RowCount;
            }
            else if (InputHelper.InputDownPressed())
            {
                Row = (Row + 1) % RowCount;
            }

            if (Row != PreviousRow)
            {
                Player.Sounds.Play(DungeonSoundNumbers.MenuCursor);
            }
        }

        private MenuResults UpdateCommands()
        {
            if (InputHelper.InputCancelPressed())
            {
                Player.Sounds.Play(DungeonSoundNumbers.MenuRefuse);
                IsOpen = false;
                return MenuResults.None;
            }

            if (ListCommand[Row] == Commands.Equip && InputHelper.InputRightPressed())
            {
                Player.Sounds.Play(DungeonSoundNumbers.MenuCursor);
                Mode = MenuModes.Discard;
                return MenuResults.None;
            }

            MoveRow(ListCommand.Count);
            if (!InputHelper.InputConfirmPressed())
            {
                return MenuResults.None;
            }

            switch (ListCommand[Row])
            {
                case Commands.Equip:
                    IsOpen = false;
                    return MenuResults.Equip;

                case Commands.Customize:
                    if (SelectedWeapon.IsBroken)
                    {
                        Player.Sounds.Play(DungeonSoundNumbers.MenuRefuse);
                        return MenuResults.None;
                    }

                    Player.Sounds.Play(DungeonSoundNumbers.MenuConfirm);
                    IsOpen = false;
                    return MenuResults.Customize;

                case Commands.Attribute:
                    Player.Sounds.Play(DungeonSoundNumbers.MenuConfirm);
                    Mode = MenuModes.Elements;
                    Row = Math.Max(0, SelectedWeapon.Element);
                    break;

                case Commands.Repair:
                    Repair();
                    break;

                case Commands.Upgrade:
                    AskUpgrade();
                    break;

                case Commands.StatusBreak:
                    if (!Pack.CanTakeAttachment())
                    {
                        ShowWarning(FullAttachmentsMessage);
                    }
                    else
                    {
                        Ask(MenuModes.StatusBreakQuestion);
                    }
                    break;

                case Commands.BuildUp:
                    Player.Sounds.Play(DungeonSoundNumbers.MenuConfirm);
                    Mode = MenuModes.BuildUps;
                    Row = 0;
                    BuildUpRow = 0;
                    break;
            }

            return MenuResults.None;
        }

        /// <summary>
        /// WEP_STATE_SCRAP_PROMPT: the hand on the Discard button. The character's first weapon and the held back Serpent Sword are refused.
        /// </summary>
        private void UpdateDiscard()
        {
            if (InputHelper.InputCancelPressed() || InputHelper.InputLeftPressed())
            {
                Player.Sounds.Play(DungeonSoundNumbers.MenuRefuse);
                ReturnToCommands(Commands.Equip);
                return;
            }

            if (!InputHelper.InputConfirmPressed())
            {
                return;
            }

            if (SelectedWeapon.Definition.RelativePath == StartingWeapon.RelativePath || SelectedWeapon.IsBroken)
            {
                ShowWarning(KeptFirstWeaponMessage);
            }
            else if (WeaponRules.IsHeldBack(SelectedWeapon.Definition, IsSerpentSwordFree))
            {
                ShowWarning(KeptSerpentSwordMessage);
            }
            else
            {
                Ask(MenuModes.DiscardQuestion);
            }
        }

        /// <summary>
        /// WEP_STATE_SCRAP_CONFIRM: on Yes the weapon is gone, and the first weapon is equipped if it was the one held (EquipDefaultWeapon).
        /// </summary>
        private MenuResults UpdateDiscardQuestion()
        {
            MoveRow(RowCountOfQuestion);
            if (InputHelper.InputCancelPressed() || (InputHelper.InputConfirmPressed() && Row == NoRow))
            {
                Player.Sounds.Play(DungeonSoundNumbers.MenuRefuse);
                Mode = MenuModes.Discard;
                return MenuResults.None;
            }

            if (!InputHelper.InputConfirmPressed())
            {
                return MenuResults.None;
            }

            Player.Sounds.Play(DungeonSoundNumbers.MenuConfirm);
            RemoveSelectedWeapon();
            IsOpen = false;
            return MenuResults.Changed;
        }

        private void RemoveSelectedWeapon()
        {
            Stock.Remove(SelectedWeapon);
            if (Player.Weapon == SelectedWeapon)
            {
                Player.Weapon = Stock.GetDefaultWeapon(StartingWeapon);
            }
        }

        /// <summary>
        /// WEP_MENU_ELEMENT and WeaponMenuCheckEnableSetElem: Confirm gives the weapon the element under the hand if it has any of it, or
        /// takes it away when the weapon already strikes with it, unless its shots need one.
        /// </summary>
        private void UpdateElements()
        {
            MoveRow(WeaponAttributes.ElementCount);
            if (InputHelper.InputCancelPressed())
            {
                Player.Sounds.Play(DungeonSoundNumbers.MenuRefuse);
                ReturnToCommands(Commands.Attribute);
                return;
            }

            if (!InputHelper.InputConfirmPressed())
            {
                return;
            }

            if (SelectedWeapon.Element == Row)
            {
                if (Player.Character.NeedsWeaponElement(SelectedWeapon.Definition))
                {
                    ShowWarning(NeededElementMessage);
                    return;
                }

                SelectedWeapon.Element = OwnedWeapon.NoElement;
            }
            else if (SelectedWeapon.GetTotalAttribute(Row) > 0)
            {
                SelectedWeapon.Element = Row;
            }
            else
            {
                ShowWarning(EmptyElementMessage);
                return;
            }

            Player.Sounds.Play(DungeonSoundNumbers.MenuConfirm);
        }

        private void ShowWarning(int Message)
        {
            Player.Sounds.Play(DungeonSoundNumbers.MenuRefuse);
            ShownMessage = Message;
        }

        /// <summary>
        /// The questions start on No.
        /// </summary>
        private void Ask(MenuModes Question)
        {
            Player.Sounds.Play(DungeonSoundNumbers.MenuConfirm);
            Mode = Question;
            Row = NoRow;
        }

        /// <summary>
        /// WEP_ACTION_REPAIR: a Repair Powder of the pack fills the WHP, or turns a broken weapon back into the character's first one.
        /// </summary>
        private void Repair()
        {
            Item RepairPowder = FindPackItem(Item.SpecialEffects.RepairWeapon);
            if (RepairPowder == null)
            {
                Player.Sounds.Play(DungeonSoundNumbers.MenuRefuse);
                return;
            }

            if (SelectedWeapon.IsBroken)
            {
                ReplaceSelectedWeapon(new OwnedWeapon(StartingWeapon, false));
                ReadBuildUps();
            }
            else if (!ItemUse.UseOnWeapon(RepairPowder, SelectedWeapon, MenuRandom))
            {
                Player.Sounds.Play(DungeonSoundNumbers.MenuRefuse);
                return;
            }

            Pack.RemoveItem(RepairPowder);
            Player.Sounds.Play(DungeonSoundNumbers.WeaponRepair);
            Mode = MenuModes.Effect;
            Effect.Start(WeaponChangeEffect.EffectKinds.Repair);
        }

        private void ReplaceSelectedWeapon(OwnedWeapon NewWeapon)
        {
            Stock.Replace(SelectedWeapon, NewWeapon);
            if (Player.Weapon == SelectedWeapon)
            {
                Player.Weapon = NewWeapon;
            }

            SelectedWeapon = NewWeapon;
        }

        private void AskUpgrade()
        {
            if (SelectedWeapon.IsBroken)
            {
                ShowWarning(BrokenWeaponMessage);
            }
            else if (WeaponRules.IsHeldBack(SelectedWeapon.Definition, IsSerpentSwordFree))
            {
                ShowWarning(HeldBackSerpentSwordMessage);
            }
            else if (SelectedWeapon.Level >= OwnedWeapon.MaximumLevel)
            {
                ShowWarning(MaximumLevelMessage);
            }
            else
            {
                Ask(MenuModes.UpgradeQuestion);
            }
        }

        private void UpdateQuestion()
        {
            Commands AskedCommand = GetAskedCommand();
            MoveRow(RowCountOfQuestion);
            if (InputHelper.InputCancelPressed() || (InputHelper.InputConfirmPressed() && Row == NoRow))
            {
                Player.Sounds.Play(DungeonSoundNumbers.MenuRefuse);
                ReturnToCommands(AskedCommand);
                return;
            }

            if (!InputHelper.InputConfirmPressed())
            {
                return;
            }

            switch (AskedCommand)
            {
                case Commands.Upgrade:
                    StartUpgrade();
                    break;

                case Commands.StatusBreak:
                    StartStatusBreak();
                    break;

                case Commands.BuildUp:
                    Mode = MenuModes.Effect;
                    Effect.Start(WeaponChangeEffect.EffectKinds.BuildUp);
                    Player.Sounds.PlaySpecial(WeaponBuildUp.GetSpecialSound(ListBuildUp[BuildUpRow].Target));
                    break;
            }
        }

        private Commands GetAskedCommand()
        {
            switch (Mode)
            {
                case MenuModes.UpgradeQuestion:
                    return Commands.Upgrade;

                case MenuModes.StatusBreakQuestion:
                    return Commands.StatusBreak;

                default:
                    return Commands.BuildUp;
            }
        }

        private void ShowNews(int Message, string Name, int Level)
        {
            ShownMessage = Message;
            ShownName = Name;
            ShownLevel = string.Empty;
            if (Level > 0)
            {
                ShownLevel = "+" + Level;
            }
        }

        /// <summary>
        /// A full ABS raises the level; a weapon without it takes a Powerup Powder of the pack. Either way the weapon takes in its attachments
        /// (SetLevelUpValue), at the end of the effect.
        /// </summary>
        private void StartUpgrade()
        {
            if (!SelectedWeapon.CanLevelUp)
            {
                Item PowerUpPowder = FindPackItem(Item.SpecialEffects.PowerUpWeapon);
                if (PowerUpPowder == null)
                {
                    Player.Sounds.Play(DungeonSoundNumbers.MenuRefuse);
                    ReturnToCommands(Commands.Upgrade);
                    return;
                }

                Pack.RemoveItem(PowerUpPowder);
            }

            Mode = MenuModes.Effect;
            Effect.Start(WeaponChangeEffect.EffectKinds.Upgrade);
            Player.Sounds.PlaySpecial(DungeonSoundNumbers.WeaponLevelUpSpecial);
        }

        /// <summary>
        /// CWeaponLevelUp::Step: the weapon changes at the end of the effect's first motion, and the news shows once it ends. Nothing cuts it
        /// short.
        /// </summary>
        private void UpdateEffect()
        {
            if (Effect.IsWaiting)
            {
                return;
            }

            if (Effect.Step())
            {
                switch (Effect.Kind)
                {
                    case WeaponChangeEffect.EffectKinds.Upgrade:
                        SelectedWeapon.LevelUp(MenuRandom);
                        break;

                    case WeaponChangeEffect.EffectKinds.StatusBreak:
                        BreakStatus();
                        break;

                    case WeaponChangeEffect.EffectKinds.BuildUp:
                        BuildUp();
                        break;
                }
            }

            if (!Effect.IsFinished)
            {
                return;
            }

            switch (Effect.Kind)
            {
                case WeaponChangeEffect.EffectKinds.Upgrade:
                    ShowNews(UpgradedMessage, SelectedWeapon.Name, SelectedWeapon.Level);
                    break;

                case WeaponChangeEffect.EffectKinds.Repair:
                    ShowNews(RepairedMessage, SelectedWeapon.Name, SelectedWeapon.Level);
                    break;

                case WeaponChangeEffect.EffectKinds.StatusBreak:
                    ShowNews(BrokenDownMessage, NewSphere.SourceWeapon.Name, NewSphere.SourceLevel);
                    break;

                case WeaponChangeEffect.EffectKinds.BuildUp:
                    ShowNews(BuiltUpMessage, SelectedWeapon.Name, 0);
                    break;
            }
        }

        private void StartStatusBreak()
        {
            string SphereFile = Attachment.ContentPath + SynthesisSphere.SpherePath + Attachment.FileExtension;
            if (!File.Exists(SphereFile))
            {
                Player.Sounds.Play(DungeonSoundNumbers.MenuRefuse);
                ReturnToCommands(Commands.StatusBreak);
                return;
            }

            NewSphere = new SynthesisSphere(new Attachment(SynthesisSphere.SpherePath), SelectedWeapon);
            Mode = MenuModes.Effect;
            Effect.Start(WeaponChangeEffect.EffectKinds.StatusBreak);
            Player.Sounds.PlaySpecial(DungeonSoundNumbers.StatusBreakSpecial);
        }

        /// <summary>
        /// SetStatusBreak: the sphere goes in the first free attachment cell. The character's first weapon goes back to its base; any other is
        /// gone, and the first weapon is equipped if it was the one held (EquipDefaultWeapon).
        /// </summary>
        private void BreakStatus()
        {
            Pack.AddAttachment(NewSphere);
            if (SelectedWeapon.Definition.RelativePath == StartingWeapon.RelativePath)
            {
                SelectedWeapon.ReturnToBase();
            }
            else
            {
                RemoveSelectedWeapon();
            }
        }

        /// <summary>
        /// SetBuildUp: the weapon changes in its place. The Mardan swords' build up starts the count of Mardan Garayan over.
        /// </summary>
        private void BuildUp()
        {
            Weapon Target = ListBuildUp[BuildUpRow].Target;
            if (WeaponBuildUp.GetNeededGarayanCount(SelectedWeapon.Definition) > 0 && Records != null)
            {
                Records.GarayanCount = 0;
            }

            SelectedWeapon.BuildUp(Target);
        }

        private void UpdateBuildUps()
        {
            MoveRow(ListBuildUp.Count);
            BuildUpRow = Row;
            if (InputHelper.InputCancelPressed())
            {
                Player.Sounds.Play(DungeonSoundNumbers.MenuRefuse);
                ReturnToCommands(Commands.BuildUp);
                return;
            }

            if (!InputHelper.InputConfirmPressed())
            {
                return;
            }

            if (!ListBuildUp[Row].IsOpen)
            {
                Player.Sounds.Play(DungeonSoundNumbers.MenuConfirm);
                Mode = MenuModes.BuildUpNeeds;
                BoardPage = WeaponValueBoard.StatusPage;
            }
            else if (SelectedWeapon.ListAttachment.Count > 0)
            {
                ShowWarning(SetAttachmentsMessage);
            }
            else
            {
                Ask(MenuModes.BuildUpQuestion);
            }
        }

        private void UpdateBuildUpNeeds()
        {
            int PageStep = 0;
            if (MenuKeys.IsPreviousPressed())
            {
                PageStep = WeaponValueBoard.PageCount - 1;
            }
            else if (MenuKeys.IsNextPressed())
            {
                PageStep = 1;
            }

            if (PageStep > 0)
            {
                BoardPage = (BoardPage + PageStep) % WeaponValueBoard.PageCount;
                Player.Sounds.Play(DungeonSoundNumbers.MenuCursor);
            }

            if (InputHelper.InputCancelPressed())
            {
                Player.Sounds.Play(DungeonSoundNumbers.MenuRefuse);
                Mode = MenuModes.BuildUps;
            }
        }

        /// <summary>
        /// The page's help window while the buttons are open: the button's message, or the build up's. Empty for the weapon's own help.
        /// </summary>
        public List<string> GetHelpLines()
        {
            switch (Mode)
            {
                case MenuModes.Commands:
                    return Messages.GetLines(FirstCommandHelpMessage + (int)ListCommand[Row]);

                case MenuModes.Discard:
                case MenuModes.DiscardQuestion:
                    return Messages.GetLines(DiscardHelpMessage);

                case MenuModes.Elements:
                    if (SelectedWeapon.Element == Row)
                    {
                        return Messages.GetLines(FirstActiveElementHelpMessage + Row);
                    }

                    return Messages.GetLines(FirstElementHelpMessage + Row);

                case MenuModes.BuildUps:
                    if (ListBuildUp[Row].IsOpen)
                    {
                        return Messages.GetLines(OpenBuildUpHelpMessage, ListBuildUp[Row].Target.Name, string.Empty);
                    }

                    return Messages.GetLines(ClosedBuildUpHelpMessage);

                case MenuModes.BuildUpNeeds:
                    return Messages.GetLines(NeedsHelpMessage);

                default:
                    return new List<string>();
            }
        }

        /// <summary>
        /// The weapon's name hides while it breaks or becomes another.
        /// </summary>
        public bool IsNameHidden
        {
            get
            {
                return Effect.Kind == WeaponChangeEffect.EffectKinds.StatusBreak || Effect.Kind == WeaponChangeEffect.EffectKinds.BuildUp;
            }
        }

        private Vector2 GetCursorTarget()
        {
            switch (Mode)
            {
                case MenuModes.Commands:
                    return new Vector2(DialogCursorX, DialogCursorY + Row * ButtonStep);

                case MenuModes.Elements:
                    return new Vector2(ElementCursorX, ElementCursorY + Row * ElementRowStep);

                case MenuModes.BuildUps:
                case MenuModes.BuildUpNeeds:
                    return new Vector2(BuildUpsCursorX, GetPlateY(BuildUpRow));

                case MenuModes.Discard:
                    return new Vector2(DiscardCursorX, DiscardCursorY);

                case MenuModes.DiscardQuestion:
                    return new Vector2(DiscardYesNoCursorX, DiscardYesNoY + Row * ButtonStep);

                default:
                    return new Vector2(YesNoCursorX, GetYesNoY() - 1 + Row * ButtonStep);
            }
        }

        private int GetYesNoY()
        {
            if (Mode == MenuModes.StatusBreakQuestion)
            {
                return StatusBreakYesNoY;
            }

            return YesNoY;
        }

        private int GetPlateY(int PlateRow)
        {
            return BuildUpsY + GaijiFont.MenuStyle.CharHeight + PlateGap + PlateRow * PlateStep;
        }

        /// <summary>
        /// Drawn over the weapon page: the buttons, a question, the build ups or their board, then the brackets and the hand; or a message alone.
        /// </summary>
        public void Draw(CustomSpriteBatch g)
        {
            if (Effect.IsShown)
            {
                return;
            }

            if (ShownMessage >= UpgradedMessage)
            {
                DrawMessageWindow(g);
                return;
            }

            int BracketWidth = ButtonWidth;
            int BracketHeight = ButtonBracketHeight;
            Vector2 Target = GetCursorTarget();
            switch (Mode)
            {
                case MenuModes.Commands:
                    DrawCommands(g);
                    break;

                case MenuModes.Elements:
                    ValueBoard.DrawElementChoice(g, ElementBoardX, ElementBoardY, SelectedWeapon);
                    DrawCommands(g);
                    BracketWidth = ElementBracketWidth;
                    break;

                case MenuModes.BuildUps:
                case MenuModes.BuildUpNeeds:
                    if (Mode == MenuModes.BuildUpNeeds)
                    {
                        DrawNeeds(g);
                    }

                    DrawBuildUps(g);
                    BracketWidth = PlateBracketWidth;
                    BracketHeight = PlateBracketHeight;
                    break;

                case MenuModes.Discard:
                case MenuModes.DiscardQuestion:
                    DrawCommands(g);
                    DrawDiscard(g);
                    break;

                default:
                    DrawQuestion(g);
                    break;
            }

            if (ShownMessage != MenuMessages.NoMessage)
            {
                DrawMessageWindow(g);
                return;
            }

            Interface.DrawMenuBrackets(g, Target.X + BracketShiftX, Target.Y - (BracketHeight / 4), BracketWidth, BracketHeight, BracketPhase, BrightSkyInterface.FullIntensity);
            BracketPhase = (BracketPhase + 1) % BrightSkyInterface.BracketCycle;
            Interface.DrawHand(g, (int)CursorPosition.X, (int)CursorPosition.Y, MenuTicks, BrightSkyInterface.PointingHandU);
        }

        /// <summary>
        /// DrawWeaponSelectDialog: Repair is dim without powder or need, and pulses when the weapon is worn or broken; Build-up pulses once a
        /// build up is open and nothing is set in the weapon. Attribute stands out of the row while an element is chosen.
        /// </summary>
        private void DrawCommands(CustomSpriteBatch g)
        {
            int[] ArrayButtonV = new int[] { 0x68, 0x88, 0x148, 0xA8, 0xC8, 0xE8, 0x128 };
            for (int C = 0; C < ListCommand.Count; ++C)
            {
                int Brightness = BrightSkyInterface.FullIntensity;
                if (Mode == MenuModes.DiscardQuestion || (Mode == MenuModes.Discard && ListCommand[C] != Commands.Equip))
                {
                    Brightness = BrightSkyInterface.FullIntensity;
                }
                else if (ListCommand[C] == Commands.Repair)
                {
                    Brightness = GetRepairBrightness();
                }
                else if (ListCommand[C] == Commands.BuildUp && HasOpenBuildUp() && SelectedWeapon.ListAttachment.Count == 0)
                {
                    Brightness += GetPulse(40f);
                }

                //The game's brighter than full buttons can't be drawn brighter here: they flash through a light added over them.
                int ButtonX = DialogX;
                if (Mode == MenuModes.Elements && ListCommand[C] == Commands.Attribute)
                {
                    ButtonX += ElementButtonShift;
                }

                int ButtonY = DialogY + 1 + C * ButtonStep;
                Interface.DrawStretchedSprite(g, Interface.WeaponStatusSheet, new Rectangle(ButtonX, ButtonY, ButtonWidth, ButtonHeight), ButtonU, ArrayButtonV[(int)ListCommand[C]],
                    ButtonWidth, ButtonHeight + 1, BrightSkyInterface.GetColor(Brightness, Brightness, Brightness, BrightSkyInterface.FullIntensity));
                if (Brightness > BrightSkyInterface.FullIntensity)
                {
                    Interface.DrawAdditiveSprite(g, Interface.WeaponStatusSheet, new Rectangle(ButtonX, ButtonY, ButtonWidth, ButtonHeight), ButtonU,
                        ArrayButtonV[(int)ListCommand[C]], ButtonWidth, ButtonHeight + 1, Brightness - BrightSkyInterface.FullIntensity);
                }
            }
        }

        /// <summary>
        /// The Discard button beside Equip, then its question with btstatus2's Yes and No plates under it.
        /// </summary>
        private void DrawDiscard(CustomSpriteBatch g)
        {
            Interface.DrawStretchedSprite(g, Interface.BattleStatusSheet, new Rectangle(DiscardButtonX, DiscardButtonY + 1, YesNoWidth, YesNoHeight - 1), 0, 0x80, YesNoWidth,
                YesNoHeight, Color.White);
            if (Mode != MenuModes.DiscardQuestion)
            {
                return;
            }

            DrawYesNo(g, DiscardYesNoX, DiscardYesNoY);
            Interface.DrawFramedLines(g, Messages.GetLines(DiscardQuestionMessage), DiscardQuestionX, DiscardQuestionY);
        }

        private void DrawYesNo(CustomSpriteBatch g, int X, int Y)
        {
            Interface.DrawSprite(g, Interface.BattleStatusSheet, X, Y, 0, 0, YesNoWidth, YesNoHeight);
            Interface.DrawSprite(g, Interface.BattleStatusSheet, X, Y + ButtonStep, 0, YesNoHeight, YesNoWidth, YesNoHeight);
        }

        /// <summary>
        /// CWeaponLevelUp::Draw's icon of the sphere a status break leaves, under the effect's model.
        /// </summary>
        public void DrawEffectSphere(CustomSpriteBatch g)
        {
            if (Effect.IsSphereShown)
            {
                Interface.DrawAttachmentIcon(g, NewSphere, ScreenWidth / 2 - BrightSkyInterface.IconSize / 2, ScreenHeight / 2 - BrightSkyInterface.IconSize / 2,
                    BrightSkyInterface.IconSize, BrightSkyInterface.FullIntensity);
            }
        }

        /// <summary>
        /// Over the effect's model: the attachments an upgraded weapon takes in, then the news of the change.
        /// </summary>
        public void DrawEffectFront(CustomSpriteBatch g)
        {
            if (Effect.IsOrbitShown)
            {
                for (int A = 0; A < SelectedWeapon.ListAttachment.Count; ++A)
                {
                    Vector2 Offset = Effect.GetOrbitOffset(A, SelectedWeapon.ListAttachment.Count);
                    Interface.DrawAttachmentIcon(g, SelectedWeapon.ListAttachment[A], (int)(ScreenWidth / 2 + Offset.X) - OrbitIconShift,
                        (int)(ScreenHeight / 2 + Offset.Y) - OrbitIconShift, BrightSkyInterface.IconSize, Effect.GetOrbitAlpha());
                }
            }

            if (ShownMessage != MenuMessages.NoMessage)
            {
                DrawMessageWindow(g);
            }
        }

        private int GetPulse(float Strength)
        {
            return Math.Abs((int)(Strength * Math.Sin(MenuTicks / PulseTicks)));
        }

        private int GetRepairBrightness()
        {
            if (FindPackItem(Item.SpecialEffects.RepairWeapon) == null || (!SelectedWeapon.IsBroken && SelectedWeapon.WHP >= SelectedWeapon.MaximumWHP))
            {
                return DimmedButton;
            }

            if (SelectedWeapon.IsBroken || SelectedWeapon.WHP <= RepairWarningShare * SelectedWeapon.MaximumWHP)
            {
                return RepairWarningBrightness + GetPulse(50f);
            }

            return BrightSkyInterface.FullIntensity;
        }

        private bool HasOpenBuildUp()
        {
            foreach (WeaponBuildUp ActiveBuildUp in ListBuildUp)
            {
                if (ActiveBuildUp.IsOpen)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// The question in its window, with btstatus2's Yes and No plates under it.
        /// </summary>
        private void DrawQuestion(CustomSpriteBatch g)
        {
            int PlateY = GetYesNoY();
            if (Mode == MenuModes.StatusBreakQuestion)
            {
                List<string> ListLine = Messages.GetLines(StatusBreakQuestionMessage);
                Interface.DrawFramedLines(g, ListLine, StatusBreakQuestionX, StatusBreakQuestionY);
            }
            else
            {
                int Message = BuildUpQuestionMessage;
                if (Mode == MenuModes.UpgradeQuestion)
                {
                    Message = UpgradeQuestionMessage;
                }

                Interface.DrawHelpWindow(g, QuestionWindowX, QuestionWindowY, QuestionWindowColumns, QuestionWindowRows, BrightSkyInterface.FullIntensity);
                Interface.DrawLines(g, Messages.GetLines(Message), QuestionX, QuestionY + QuestionFrameY);
            }

            DrawYesNo(g, YesNoX, PlateY);
        }

        /// <summary>
        /// A warning or the news of a change, in a window in the middle of the screen, or beside the weapon after an effect other than a
        /// repair's.
        /// </summary>
        private void DrawMessageWindow(CustomSpriteBatch g)
        {
            List<string> ListLine = Messages.GetLines(ShownMessage, ShownName, ShownLevel);
            if (Effect.IsShown && Effect.Kind != WeaponChangeEffect.EffectKinds.Repair)
            {
                Interface.DrawFramedLines(g, ListLine, EffectNewsX + QuestionFrameX, EffectNewsY + QuestionFrameY);
                return;
            }

            Interface.DrawCentredLines(g, ListLine);
        }

        /// <summary>
        /// DrawBuildUpWeaponSelect: the question's window, then a plate for each weapon, a closed one keeping its name hidden.
        /// </summary>
        private void DrawBuildUps(CustomSpriteBatch g)
        {
            Interface.DrawHelpWindow(g, BuildUpsX - 0x14, BuildUpsY - 0x12, BuildUpsWindowColumns, 1f, BrightSkyInterface.FullIntensity);
            List<string> ListLine = Messages.GetLines(BuildUpsMessage);
            if (ListLine.Count > 2)
            {
                ListLine.RemoveRange(2, ListLine.Count - 2);
            }

            Interface.DrawLines(g, ListLine, BuildUpsX, BuildUpsY);

            for (int B = 0; B < ListBuildUp.Count; ++B)
            {
                int PlateX = BuildUpsX + 0x10;
                int PlateY = GetPlateY(B);
                StatusBoard.DrawNameBoard(g, PlateX, PlateY, PlateBrightness, BrightSkyInterface.FullIntensity);
                string PlateName = HiddenName;
                if (ListBuildUp[B].IsOpen)
                {
                    PlateName = ListBuildUp[B].Target.Name;
                }

                int NameWidth = Interface.Font.MeasureWidth(PlateName, GaijiFont.MenuStyle);
                Interface.DrawText(g, PlateName, BuildUpsX + 0x76 - NameWidth / 2, PlateY + 8, GaijiFont.MenuStyle, BrightSkyInterface.FullIntensity);
            }
        }

        /// <summary>
        /// The board of the weapon's values against the chosen build up's, over the darkened page, with the L and R arrows.
        /// </summary>
        private void DrawNeeds(CustomSpriteBatch g)
        {
            Interface.FillBox(g, 0, 0, ScreenWidth, FadeHeight, BrightSkyInterface.GetColor(0, 0, 0, NeedsFadeAlpha));
            Interface.DrawPageArrows(g, ArrowsX, ArrowsY, ArrowsWidth, MenuTicks, BrightSkyInterface.FullIntensity);
            ValueBoard.Draw(g, BoardX, BoardY, SelectedWeapon, ListBuildUp[BuildUpRow].Target, BoardPage);
        }
    }
}
