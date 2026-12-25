using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The item menu's ways to improve a weapon: how many of a pile are Spectrumized and into what (SetPreCmdSpectolBreak, IsSpectolTrans), a
    /// Synth Sphere fused with a weapon (CheckSpectolFusion, IsSpectolFusion), and what a weapon is built up into (NextModeBuildUpInfo,
    /// IsAskExtend). The item menu and its command window stay under it.
    /// </summary>
    public class WeaponSynthesisMenu
    {
        public enum Modes { Closed, Amount, SpectrumizeAsk, Breaking, FusionAsk, Fusing, Notice, BuildUpSelect, BuildUpAsk, BuildingUp, BuildUpRefused }

        /// <summary>
        /// allmenu.mes: the questions and what is told after.
        /// </summary>
        private const int UnknownMessage = 30;
        private const int FusionAskMessage = 172;
        private const int FusionDoneMessage = 173;
        private const int SpectrumizeAskMessage = 174;
        private const int BuildUpAskMessage = 178;
        private const int BuildUpDoneMessage = 179;
        private const int PointsLackingMessage = 186;
        private const int CannotFuseMessage = 187;
        private const int UnstableAskMessage = 191;
        private const int NothingRaisedAskMessage = 192;
        private const int MonstersLeftMessage = 196;
        private const int NothingChangedMessage = 202;
        private const int SpecialChangedMessage = 203;
        private const int AmountMessage = 205;
        private const int SpecialAskMessage = 206;
        private static readonly Vector2 AskAnchor = new Vector2(0.5f, 0.42f);
        private static readonly Vector2 MiddleAnchor = new Vector2(0.5f, 0.5f);

        private const int SoundCursor = 0;
        private const int SoundDecide = 1;
        private const int SoundCancel = 5;
        private const int SoundNumber = 0x1D;

        /// <summary>
        /// howmachbrd: the board of the amount, from the hand; its arrows, L1 and R1 count by 5.
        /// </summary>
        private const string AmountFormName = "howmachbrd";
        private const int AmountShiftX = 10;
        private const int AmountShiftY = 40;
        private const int AmountPageStep = 5;

        /// <summary>
        /// SPECHECK: what the sphere will hold or the weapon will have, over SPEFADE's darker menu.
        /// </summary>
        private const string CheckFormName = "SPECHECK";
        private const string InAction = "中へ";
        private const string OutAction = "外へ";
        private const string UnknownPart = "？";
        private const string IconPart = "item";
        private const string NamePart = "index";
        private const int CheckFadeAlpha = 168;
        private static readonly string[] ArrayStatusPart = { "st0", "st1", "el0", "el1", "el2", "el3", "el4", "el5", "el6", "el7" };

        /// <summary>
        /// MENU_FUSION_COLOR_RAISED, and the red of what a weapon still lacks; they blink 30 frames of 60.
        /// </summary>
        private static readonly Color NeutralColor = new Color(0x80, 0x80, 0x80, 0x80);
        private static readonly Color RaisedColor = new Color(0x54, 0x54, 0xA4, 0x80);
        private static readonly Color LackingColor = new Color(0xC0, 0x40, 0x40, 0x80);
        private const int BlinkFrames = 30;
        private const int BlinkPeriod = 60;

        /// <summary>
        /// The build-up effect: from its 28th frame the old weapon is gone, after the 40th the new one is there.
        /// </summary>
        private const string EffectMotionName = "発動";
        private const float HideFrame = 28f;
        private const float ChangeFrame = 40f;
        private const int BoardTop = 30;
        private static readonly Rectangle BoardTitleSource = new Rectangle(0xC8, 0x24, 0x6C, 0x1A);

        private const float BreakingAngle = 0.05235988f;
        private const float BreakingReach = 96f;
        private const float FullAlpha = 128f;
        private const int CellMiddleX = 22;
        private const int CellMiddleY = 25;
        private const int CellIconShift = 4;
        private const string SparkSheetName = "menueff0";
        private const string SwirlSheetName = "spectre";
        private const string BoardSheetName = "item0";
        private const string CommonSheetName = "mt0";

        private readonly BrightSky2Interface Interface;
        private readonly ActionItemMenu ItemMenu;
        private readonly ActionCommandWindow Window;
        private readonly MenuMessageBank Messages;
        private readonly IMonsterBoxOwner Owner;
        private readonly DarkCloud2ItemTable ItemTable;
        private readonly MonsterKillCounts KillCounts;
        private readonly WeaponEffects Effects;
        private readonly MenuFormPainter Painter;
        private readonly BuildUpBoard Board;
        private readonly SynthesisEffect Effect;
        private readonly CharacterModel BuildUpModel;
        private readonly ActionMotion BuildUpMotion;
        private readonly Random SynthesisRandom;
        private readonly List<string> ListTargetName;

        private PartyBag Bag;
        private readonly DarkCloud2PartyGoods Goods;
        private OwnedWeapon ActiveWeapon;
        private DarkCloud2ItemInfo ActiveInfo;
        private PartyBagSlot ActiveSlot;
        private int Amount;
        private int AmountLimit;
        private int BreakingFrames;
        private int SphereSlot;
        private DarkCloud2Attachment Preview;
        private WeaponFusion Fusion;
        private bool IsTargetInBag;
        private List<Weapon> ListTarget;
        private int Choice;
        private bool IsTransformed;
        private Vector2 CheckPosition;
        private bool IsCheckShown;
        private int CheckFrames;

        public Modes Mode
        {
            get;
            private set;
        }

        /// <summary>
        /// The system sounds to play.
        /// </summary>
        public readonly List<int> ListSound;

        /// <summary>
        /// A weapon or an item changed: the marks and what the characters hold are read again.
        /// </summary>
        public bool IsBagChanged;

        /// <summary>
        /// A weapon was built up, which the story knows.
        /// </summary>
        public bool IsWeaponBuilt;

        /// <summary>
        /// Where the weapon in the lens or in the member's hand is on the screen.
        /// </summary>
        public Vector2 LensPlace;

        public bool IsFusing
        {
            get
            {
                return Mode == Modes.Fusing;
            }
        }

        public Vector3 FusionTint
        {
            get
            {
                return Effect.GetTint();
            }
        }

        /// <summary>
        /// The old weapon went into the light of the build-up effect.
        /// </summary>
        public bool IsWeaponHidden
        {
            get
            {
                return Mode == Modes.BuildingUp && !IsTransformed && BuildUpMotion != null && BuildUpMotion.Frame > HideFrame;
            }
        }

        /// <summary>
        /// The menu's hand is on the amount or on the build-up's choices.
        /// </summary>
        public bool IsHandShown
        {
            get
            {
                return Mode == Modes.Amount || Mode == Modes.BuildUpSelect;
            }
        }

        public WeaponSynthesisMenu(GraphicsDevice Device, BrightSky2Interface Interface, ActionItemMenu ItemMenu, ActionCommandWindow Window, MenuMessageBank Messages,
            IMonsterBoxOwner Owner, DarkCloud2ItemTable ItemTable, DarkCloud2PartyGoods Goods, MonsterKillCounts KillCounts, WeaponEffects Effects,
            CharacterModel BuildUpModel, List<string> ListLoadError)
        {
            this.Interface = Interface;
            this.ItemMenu = ItemMenu;
            this.Window = Window;
            this.Messages = Messages;
            this.Owner = Owner;
            this.ItemTable = ItemTable;
            this.Goods = Goods;
            this.KillCounts = KillCounts;
            this.Effects = Effects;
            this.BuildUpModel = BuildUpModel;
            Painter = new MenuFormPainter(Interface, ItemMenu.Layout);
            Painter.AddSheet(BoardSheetName, ItemMenu.GetSheet(BoardSheetName));
            Painter.AddSheet(CommonSheetName, ItemMenu.GetSheet(CommonSheetName));
            Painter.AddSheet(SparkSheetName, ItemMenu.GetSheet(SparkSheetName));
            Board = new BuildUpBoard(Interface, ItemMenu.GetSheet(BoardSheetName), BoardTitleSource, BoardTop);
            Effect = new SynthesisEffect(Device, Interface, ItemMenu.GetSheet(SparkSheetName),
                BrightSky2Interface.LoadSheet(Device, BrightSky2Content.GetTexturePath(BrightSky2Content.MenuTextureFolder, SwirlSheetName), ListLoadError));
            BuildUpMotion = ActionRandomCircles.ReadMotionKeys(BrightSky2Content.DataPath + BrightSky2Content.MenuDataFolder + BrightSky2Content.BuildUpEffectScriptName,
                ListLoadError);
            SynthesisRandom = new Random();
            ListTargetName = new List<string>();
            ListSound = new List<int>();
            Fusion = null;
            Preview = null;
            Mode = Modes.Closed;
            CheckPosition = GetCheckGoal(OutAction);
            IsCheckShown = false;
        }

        private Vector2 GetCheckGoal(string ActionName)
        {
            Vector4 Action = Painter.Layout.GetForm(CheckFormName).DicActionByName[ActionName];
            return new Vector2(Action.X, Action.Y);
        }

        /// <summary>
        /// Leaves whatever was asked, with the menu.
        /// </summary>
        public void Close()
        {
            Mode = Modes.Closed;
            IsCheckShown = false;
            CheckPosition = GetCheckGoal(OutAction);
            ItemMenu.ClearTint();
            ItemMenu.IsHandElsewhere = false;
        }

        private void Leave(int Sound)
        {
            Mode = Modes.Closed;
            IsCheckShown = false;
            ItemMenu.IsHandElsewhere = false;
            ItemMenu.ClearTint();
            Window.Close();
            ListSound.Add(Sound);
        }

        /// <summary>
        /// ITEM_MENU_COMMAND_SPECTRUMIZE on a weapon of the bag or on an item pile (the other null): a pile asks how many first.
        /// </summary>
        public void OpenSpectrumize(PartyBag NewBag, OwnedWeapon NewWeapon, DarkCloud2ItemInfo NewInfo, PartyBagSlot NewSlot)
        {
            Bag = NewBag;
            ActiveWeapon = NewWeapon;
            ActiveInfo = NewInfo;
            ActiveSlot = NewSlot;
            Amount = 1;
            AmountLimit = 1;
            if (ActiveWeapon == null && ActiveInfo.Type != DarkCloud2ItemInfo.TypeFish)
            {
                AmountLimit = Math.Min(ActiveSlot.Count, WeaponSynthesis.SpectrumizeLimit);
            }

            ListSound.Add(SoundDecide);
            Fusion = null;
            CheckFrames = 0;
            RefreshPreview();
            if (AmountLimit > 1)
            {
                Mode = Modes.Amount;
                ShowAmount();
                return;
            }

            AskSpectrumize();
        }

        private string GetSourceName()
        {
            if (ActiveWeapon != null)
            {
                return ActiveWeapon.GetNameWithLevel();
            }

            return ActionItemMenu.GetSlotName(ActiveSlot, ItemTable);
        }

        private void RefreshPreview()
        {
            if (ActiveWeapon != null)
            {
                Preview = WeaponSynthesis.SpectrumizeWeapon(ActiveWeapon, ActiveInfo, SynthesisRandom);
            }
            else
            {
                Preview = WeaponSynthesis.SpectrumizeItem(ActiveSlot, Amount, ItemTable);
            }
        }

        private void ShowAmount()
        {
            IsCheckShown = true;
            Window.OpenNotice(ActionCommandWindow.Fill(Messages.GetText(AmountMessage), GetSourceName(), string.Empty, Amount, Amount), AskAnchor);
        }

        private void AskSpectrumize()
        {
            Mode = Modes.SpectrumizeAsk;
            if (Preview.SpectrumType == DarkCloud2Attachment.SpectrumTypes.LowWeapon)
            {
                Window.OpenAsk(Messages.GetText(UnstableAskMessage), 1, MiddleAnchor);
                return;
            }

            IsCheckShown = true;
            Window.OpenAsk(ActionCommandWindow.Fill(Messages.GetText(SpectrumizeAskMessage), GetSourceName(), Amount), 1, AskAnchor);
        }

        /// <summary>
        /// CheckSpectolFusion: the Synth Sphere of the pile put on a weapon, of the bag or in the lens.
        /// </summary>
        public void OpenFusion(PartyBag NewBag, PartyBagSlot SphereSlot, OwnedWeapon Target, bool IsTargetInBag)
        {
            Bag = NewBag;
            ActiveWeapon = Target;
            ActiveSlot = SphereSlot;
            this.IsTargetInBag = IsTargetInBag;
            ListSound.Add(SoundDecide);
            string TargetName = Target.GetNameWithLevel();
            if (DarkCloud2FishingRod.IsRod(Target) || Target.Definition.RidepodPart != Weapon.RidepodParts.None)
            {
                Mode = Modes.Notice;
                Window.OpenNotice(ActionCommandWindow.Fill(Messages.GetText(CannotFuseMessage), TargetName, 0));
                return;
            }

            if (Target.SynthPoints < SphereSlot.Attach.SpectrumValue)
            {
                Mode = Modes.Notice;
                Window.OpenNotice(Messages.GetText(PointsLackingMessage));
                return;
            }

            Fusion = new WeaponFusion(Target, SphereSlot.Attach, Effects);
            int AskMessage = NothingRaisedAskMessage;
            if (Fusion.IsRaised)
            {
                AskMessage = FusionAskMessage;
            }
            else if (Fusion.AreEffectsChanged)
            {
                AskMessage = SpecialAskMessage;
            }

            Mode = Modes.FusionAsk;
            IsCheckShown = true;
            CheckFrames = 0;
            Window.OpenAsk(ActionCommandWindow.Fill(Messages.GetText(AskMessage), TargetName, 0), 1, AskAnchor);
        }

        /// <summary>
        /// NextModeBuildUpInfo: what the weapon can become, named only once it is strong enough.
        /// </summary>
        public void OpenBuildUp(OwnedWeapon Source, List<Weapon> ListNewTarget)
        {
            ActiveWeapon = Source;
            ListTarget = ListNewTarget;
            Fusion = null;
            Choice = 0;
            ListTargetName.Clear();
            foreach (Weapon ActiveTarget in ListTarget)
            {
                if (WeaponSynthesis.IsBuildUpReached(Source, ActiveTarget))
                {
                    ListTargetName.Add(ActiveTarget.Name);
                }
                else
                {
                    ListTargetName.Add(Messages.GetText(UnknownMessage).Replace("\"", string.Empty));
                }
            }

            ListSound.Add(SoundDecide);
            CheckFrames = 0;
            SelectBuildUp();
        }

        private void SelectBuildUp()
        {
            Mode = Modes.BuildUpSelect;
            ItemMenu.IsHandElsewhere = true;
            ItemMenu.HandGoal = Board.GetHandPlace(Choice, ListTarget.Count);
        }

        /// <summary>
        /// A frame of the menu while it is open.
        /// </summary>
        public void Update(bool IsLeftPressed, bool IsRightPressed, bool IsUpPressed, bool IsDownPressed, bool IsConfirmPressed, bool IsCancelPressed, int PageStep)
        {
            ++CheckFrames;
            switch (Mode)
            {
                case Modes.Amount:
                    UpdateAmount(IsUpPressed, IsDownPressed, IsConfirmPressed, IsCancelPressed, PageStep);
                    break;

                case Modes.Breaking:
                    StepBreaking();
                    break;

                case Modes.Fusing:
                    StepFusion();
                    break;

                case Modes.BuildUpSelect:
                    UpdateBuildUp(IsUpPressed, IsDownPressed, IsConfirmPressed, IsCancelPressed);
                    break;

                case Modes.BuildingUp:
                    StepBuildUp();
                    break;

                default:
                    UpdateWindow(Window.Update(IsUpPressed, IsDownPressed, IsLeftPressed, IsRightPressed, IsConfirmPressed, IsCancelPressed));
                    break;
            }
        }

        /// <summary>
        /// The preview comes and goes, and what a weapon gains or lacks blinks on its panel.
        /// </summary>
        public void StepForms()
        {
            string ActionName = OutAction;
            if (IsCheckShown)
            {
                ActionName = InAction;
            }

            Vector4 Action = Painter.Layout.GetForm(CheckFormName).DicActionByName[ActionName];
            CheckPosition.X += (Action.X - CheckPosition.X) / Math.Max(1f, Action.Z);
            CheckPosition.Y += (Action.Y - CheckPosition.Y) / Math.Max(1f, Action.W);
            ItemMenu.ClearStatusColors();
            bool IsLit = CheckFrames % BlinkPeriod < BlinkFrames;
            if (!IsLit)
            {
                return;
            }

            if (Mode == Modes.BuildUpSelect || Mode == Modes.BuildUpAsk || Mode == Modes.BuildUpRefused)
            {
                if (WeaponSynthesis.IsStatusLacking(ActiveWeapon, ListTarget[Choice], 0))
                {
                    ItemMenu.SetStatusColor(DarkCloud2Attachment.StatusAttack, LackingColor, false);
                }

                for (int E = 0; E < ActionHit.ElementCount; ++E)
                {
                    if (WeaponSynthesis.IsStatusLacking(ActiveWeapon, ListTarget[Choice], E + 1))
                    {
                        ItemMenu.SetStatusColor(DarkCloud2Attachment.StatusFirstElement + E, LackingColor, false);
                    }
                }
            }
            else if (Mode == Modes.Notice && Fusion != null)
            {
                for (int S = 0; S < DarkCloud2Attachment.StatusCount; ++S)
                {
                    if (Fusion.ArrayGain[S] > 0)
                    {
                        ItemMenu.SetStatusColor(S, RaisedColor, true);
                    }
                }
            }
        }

        private void UpdateAmount(bool IsUpPressed, bool IsDownPressed, bool IsConfirmPressed, bool IsCancelPressed, int PageStep)
        {
            if (IsCancelPressed)
            {
                Leave(SoundCancel);
                return;
            }

            if (IsConfirmPressed)
            {
                if (Bag.GetEmptySlot() < 0 && ActiveSlot.Count > Amount)
                {
                    ListSound.Add(SoundCancel);
                    return;
                }

                ListSound.Add(SoundDecide);
                AskSpectrumize();
                return;
            }

            int NewAmount = Amount + PageStep * AmountPageStep;
            if (IsUpPressed)
            {
                ++NewAmount;
            }
            else if (IsDownPressed)
            {
                --NewAmount;
            }

            NewAmount = Math.Max(1, Math.Min(NewAmount, AmountLimit));
            if (NewAmount != Amount)
            {
                Amount = NewAmount;
                ListSound.Add(SoundNumber);
                RefreshPreview();
                ShowAmount();
            }
        }

        /// <summary>
        /// The answers to the questions, and the notices closed.
        /// </summary>
        private void UpdateWindow(ActionCommandWindow.WindowResults Result)
        {
            switch (Result)
            {
                case ActionCommandWindow.WindowResults.Cursor:
                    ListSound.Add(SoundCursor);
                    break;

                case ActionCommandWindow.WindowResults.Yes:
                    ListSound.Add(SoundDecide);
                    IsCheckShown = false;
                    if (Mode == Modes.SpectrumizeAsk)
                    {
                        StartBreaking();
                    }
                    else if (Mode == Modes.FusionAsk)
                    {
                        StartFusion();
                    }
                    else
                    {
                        StartBuildUp();
                    }
                    break;

                case ActionCommandWindow.WindowResults.No:
                    if (Mode == Modes.BuildUpAsk)
                    {
                        ListSound.Add(SoundCancel);
                        SelectBuildUp();
                        break;
                    }

                    Leave(SoundCancel);
                    break;

                case ActionCommandWindow.WindowResults.Closed:
                    if (Mode == Modes.BuildUpRefused)
                    {
                        ListSound.Add(SoundCancel);
                        SelectBuildUp();
                        break;
                    }

                    Leave(SoundDecide);
                    break;
            }
        }

        private void StartBreaking()
        {
            Mode = Modes.Breaking;
            BreakingFrames = 0;
            Effect.Place = GetCellMiddle(GetSourceEntry());
            Effect.Goal = Effect.Place;
            Effect.StartBreak(GetIconSheet(ActiveInfo), BrightSky2Interface.GetIconCell(ActiveInfo.IconNumber));
            Owner.PlayMenuSound(BrightSky2Content.SpectrumizeSoundBank, 0);
        }

        private Texture2D GetIconSheet(DarkCloud2ItemInfo Info)
        {
            if (Info.IconTexture == 0)
            {
                return Interface.WeaponIconSheet;
            }

            return Interface.ItemIconSheet;
        }

        /// <summary>
        /// The place on the board of what is Spectrumized.
        /// </summary>
        private int GetSourceEntry()
        {
            if (ActiveWeapon != null)
            {
                return Goods.GetBagWeapons().IndexOf(ActiveWeapon);
            }

            return GetSlotEntry(Array.IndexOf(Bag.ArraySlot, ActiveSlot));
        }

        private int GetSlotEntry(int SlotIndex)
        {
            return Goods.GetBagWeapons().Count + ActionItemMenu.GetBoardItems(Bag).IndexOf(SlotIndex);
        }

        private Vector2 GetCellMiddle(int Entry)
        {
            return ItemMenu.GetCell(Entry) + new Vector2(CellMiddleX, CellMiddleY);
        }

        private void StepBreaking()
        {
            SynthesisEffect.Phases OldPhase = Effect.Phase;
            if (OldPhase == SynthesisEffect.Phases.Flash)
            {
                ++BreakingFrames;
                int Alpha = (int)(FullAlpha + BreakingReach * Math.Sin(BreakingAngle * BreakingFrames));
                ItemMenu.SetTint(ActiveWeapon, Array.IndexOf(Bag.ArraySlot, ActiveSlot), BrightSkyInterface.GetAlpha(Alpha));
            }

            Effect.Step();
            if (OldPhase == SynthesisEffect.Phases.Flash && Effect.Phase == SynthesisEffect.Phases.Break)
            {
                PutSphere();
            }

            if (OldPhase == SynthesisEffect.Phases.Break && Effect.Phase == SynthesisEffect.Phases.Gather)
            {
                ItemMenu.ShowEntry(GetSlotEntry(SphereSlot));
            }

            if (OldPhase != SynthesisEffect.Phases.Flash)
            {
                Effect.Goal = GetCellMiddle(GetSlotEntry(SphereSlot));
            }

            if (Effect.IsSphereShown)
            {
                ItemMenu.ClearTint();
            }

            if (Effect.Phase == SynthesisEffect.Phases.None)
            {
                Mode = Modes.Closed;
            }
        }

        /// <summary>
        /// TransSpectolDataSave: what is Spectrumized leaves the bag and its sphere comes, in the same cell when nothing is left there. It is not shown
        /// before the sparks bring it.
        /// </summary>
        private void PutSphere()
        {
            if (ActiveWeapon != null)
            {
                Goods.RemoveWeapon(ActiveWeapon);
                SphereSlot = Bag.GetEmptySlot();
                if (ItemMenu.StatusWeapon == ActiveWeapon)
                {
                    ItemMenu.ShowWeapon(null);
                }
            }
            else if (Amount >= ActiveSlot.Count)
            {
                ActiveSlot.Clear();
                SphereSlot = Array.IndexOf(Bag.ArraySlot, ActiveSlot);
            }
            else
            {
                SphereSlot = Bag.GetEmptySlot();
                ActiveSlot.Remove(Amount);
            }

            PartyBagSlot NewSlot = Bag.ArraySlot[SphereSlot];
            NewSlot.ItemNumber = DarkCloud2ItemTable.ItemSpectol;
            NewSlot.Count = 1;
            NewSlot.Attach.Copy(Preview);
            ItemMenu.SetTint(null, SphereSlot, Color.Transparent);
            IsBagChanged = true;
        }

        private void StartFusion()
        {
            Mode = Modes.Fusing;
            ActiveSlot.Clear();
            ItemMenu.DropCarried();
            Texture2D IconSheet = null;
            Rectangle IconSource = Rectangle.Empty;
            if (IsTargetInBag || ItemMenu.StatusWeapon != ActiveWeapon)
            {
                IconSheet = Interface.WeaponIconSheet;
                IconSource = BrightSky2Interface.GetIconCell(ActiveWeapon.Definition.IconIndex);
            }

            PlaceFusion();
            Effect.StartSwirl(IconSheet, IconSource);
            Owner.PlayMenuSound(BrightSky2Content.FusionSoundBank, 0);
            IsBagChanged = true;
        }

        private void PlaceFusion()
        {
            Effect.Place = LensPlace;
            if (IsTargetInBag)
            {
                Effect.Place = ItemMenu.GetCell(Goods.GetBagWeapons().IndexOf(ActiveWeapon)) + new Vector2(CellIconShift, CellIconShift);
            }
        }

        private void StepFusion()
        {
            PlaceFusion();
            Effect.Step();
            Vector3 Tint = Effect.GetTint() * FullAlpha;
            ItemMenu.SetTint(ActiveWeapon, -1, BrightSkyInterface.GetColor((int)Tint.X, (int)Tint.Y, (int)Tint.Z, (int)FullAlpha));
            if (Effect.Phase != SynthesisEffect.Phases.None)
            {
                return;
            }

            Fusion.Apply();
            IsBagChanged = true;
            ItemMenu.ClearTint();
            ItemMenu.ReadWeapon(ActiveWeapon);
            Mode = Modes.Notice;
            CheckFrames = 0;
            int DoneMessage = NothingChangedMessage;
            if (Fusion.IsRaised)
            {
                DoneMessage = FusionDoneMessage;
            }
            else if (Fusion.AreEffectsChanged)
            {
                DoneMessage = SpecialChangedMessage;
            }

            Window.OpenNotice(ActionCommandWindow.Fill(Messages.GetText(DoneMessage), ActiveWeapon.GetNameWithLevel(), 0), AskAnchor);
        }

        private void UpdateBuildUp(bool IsUpPressed, bool IsDownPressed, bool IsConfirmPressed, bool IsCancelPressed)
        {
            int NewChoice = Choice;
            if (IsUpPressed)
            {
                --NewChoice;
            }
            else if (IsDownPressed)
            {
                ++NewChoice;
            }

            NewChoice = Math.Max(0, Math.Min(NewChoice, ListTarget.Count - 1));
            if (NewChoice != Choice)
            {
                Choice = NewChoice;
                ItemMenu.HandGoal = Board.GetHandPlace(Choice, ListTarget.Count);
                ListSound.Add(SoundCursor);
            }

            if (IsCancelPressed)
            {
                Leave(SoundCancel);
                return;
            }

            if (!IsConfirmPressed)
            {
                return;
            }

            if (!WeaponSynthesis.IsBuildUpReached(ActiveWeapon, ListTarget[Choice]))
            {
                ListSound.Add(SoundCancel);
                return;
            }

            ListSound.Add(SoundDecide);
            if (WeaponSynthesis.AreMonstersBeaten(ListTarget[Choice], KillCounts))
            {
                Mode = Modes.BuildUpAsk;
                Window.OpenAsk(ActionCommandWindow.Fill(Messages.GetText(BuildUpAskMessage), ListTargetName[Choice], 0), 1);
                return;
            }

            Mode = Modes.BuildUpRefused;
            Window.OpenNotice(Messages.GetText(MonstersLeftMessage));
        }

        private void StartBuildUp()
        {
            Mode = Modes.BuildingUp;
            ItemMenu.IsHandElsewhere = false;
            IsTransformed = false;
            Owner.PlayMenuSound(BrightSky2Content.ClassChangeSoundBank, 0);
            if (BuildUpMotion != null)
            {
                BuildUpMotion.SetMotion(EffectMotionName, ActionMotion.Restart | ActionMotion.Hold);
                BuildUpMotion.NormalDrive();
            }
        }

        private void StepBuildUp()
        {
            bool IsEffectEnd = BuildUpMotion == null;
            if (!IsEffectEnd)
            {
                BuildUpMotion.NormalDrive();
                IsEffectEnd = BuildUpMotion.CheckMotionEnd();
            }

            if (!IsTransformed && (IsEffectEnd || BuildUpMotion.Frame > ChangeFrame))
            {
                IsTransformed = true;
                WeaponSynthesis.BuildUp(ActiveWeapon, ListTarget[Choice], Effects);
                IsBagChanged = true;
                IsWeaponBuilt = true;
            }

            if (IsEffectEnd)
            {
                Mode = Modes.Notice;
                Window.OpenNotice(ActionCommandWindow.Fill(Messages.GetText(BuildUpDoneMessage), ListTargetName[Choice], 0));
            }
        }

        /// <summary>
        /// The light of the build-up on the weapon, over the lens.
        /// </summary>
        public void DrawBuildUpEffect(GraphicsDevice Device, GameTime gameTime, AlphaTestEffect ModelEffect, ItemMenuStage Stage)
        {
            if (Mode == Modes.BuildingUp && BuildUpModel != null && BuildUpMotion != null)
            {
                BuildUpMotion.Pose(BuildUpModel);
                Stage.DrawEffect(Device, gameTime, ModelEffect, BuildUpModel, ItemMenuStage.BuildUpScale);
            }
        }

        /// <summary>
        /// Over the item menu, under its hand and its windows.
        /// </summary>
        public void Draw(CustomSpriteBatch g)
        {
            bool IsSpectrumizing = Mode == Modes.Amount || Mode == Modes.SpectrumizeAsk;
            bool IsBoardShown = Mode == Modes.BuildUpSelect || Mode == Modes.BuildUpAsk || Mode == Modes.BuildUpRefused;
            Interface.BeginMenu(g, false, Rectangle.Empty);
            if (IsSpectrumizing && IsCheckShown)
            {
                Interface.FillBox(g, 0, 0, BrightSky2Interface.ScreenWidth, BrightSky2Interface.MenuHeight, new Color(0, 0, 0, CheckFadeAlpha));
            }

            if (IsBoardShown)
            {
                Board.Draw(g, ActiveWeapon.Definition.Name, ListTargetName);
                DrawBuildUpMonsters(g);
            }

            if (CheckPosition.X > GetCheckGoal(OutAction).X + 1f)
            {
                DrawCheck(g);
            }

            if (Mode == Modes.Amount)
            {
                ClearForm();
                Painter.DicNumberByPart["num"] = Amount;
                Vector2 AmountPlace = new Vector2(ItemMenu.CursorPlace.X + AmountShiftX, ItemMenu.CursorPlace.Y + AmountShiftY);
                Painter.DrawForm(g, Painter.Layout.GetForm(AmountFormName), AmountPlace);
            }

            g.End();
            if (Mode == Modes.Breaking || Mode == Modes.Fusing)
            {
                Effect.Draw(g);
            }
        }

        private void DrawBuildUpMonsters(CustomSpriteBatch g)
        {
            List<string> ListMonsterName = new List<string>();
            List<bool> ListBeaten = new List<bool>();
            foreach (int ActiveMonster in ListTarget[Choice].ArrayBuildUpMonster)
            {
                if (ActiveMonster != Weapon.NoBuildUpMonster)
                {
                    ListMonsterName.Add(Owner.GetFormName(ActiveMonster));
                    ListBeaten.Add(KillCounts.GetCount(ActiveMonster) > 0);
                }
            }

            Board.DrawMonsters(g, ListMonsterName, ListBeaten);
        }

        private void ClearForm()
        {
            Painter.DicNumberByPart.Clear();
            Painter.DicColorByPart.Clear();
            Painter.ListHiddenPart.Clear();
        }

        /// <summary>
        /// MenuFormUpdataAttachInfo: the ten values of the sphere, or the weapon's after the fusion, those raised going back and forth between
        /// before and after.
        /// </summary>
        private void DrawCheck(CustomSpriteBatch g)
        {
            ClearForm();
            bool IsLit = CheckFrames % BlinkPeriod < BlinkFrames;
            bool IsAttackUnknown = Fusion == null && Preview.SpectrumType == DarkCloud2Attachment.SpectrumTypes.Weapon;
            if (IsAttackUnknown)
            {
                Painter.ListHiddenPart.Add(ArrayStatusPart[DarkCloud2Attachment.StatusAttack]);
            }
            else
            {
                Painter.ListHiddenPart.Add(UnknownPart);
            }

            for (int S = 0; S < DarkCloud2Attachment.StatusCount; ++S)
            {
                int Value;
                bool IsRaised;
                if (Fusion == null)
                {
                    Value = Preview.ArrayStatus[S];
                    IsRaised = Value > 0;
                }
                else
                {
                    Value = Fusion.ArrayStatus[S];
                    IsRaised = Fusion.ArrayGain[S] > 0 && IsLit;
                    if (!IsRaised)
                    {
                        Value -= Fusion.ArrayGain[S];
                    }
                }

                Color StatusColor = NeutralColor;
                if (IsRaised)
                {
                    StatusColor = RaisedColor;
                }

                Painter.DicNumberByPart[ArrayStatusPart[S]] = Value;
                Painter.DicColorByPart[ArrayStatusPart[S]] = StatusColor;
                Painter.DicColorByPart[NamePart + S] = StatusColor;
            }

            MenuForm CheckForm = Painter.Layout.GetForm(CheckFormName);
            Painter.DrawForm(g, CheckForm, CheckPosition);
            if (Fusion == null)
            {
                MenuFormPart Icon = CheckForm.GetPart(IconPart);
                Interface.DrawItemIcon(g, ActiveInfo, (int)CheckPosition.X + Icon.X, (int)CheckPosition.Y + Icon.Y, BrightSkyInterface.GetAlpha(0x80));
            }
        }
    }
}
