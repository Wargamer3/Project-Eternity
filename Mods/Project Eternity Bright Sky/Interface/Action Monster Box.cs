using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What the monster box needs from the floor: the forms (their models and stats), whether Monica may change and the sounds.
    /// </summary>
    public interface IMonsterBoxOwner
    {
        ActionPartyMember GetMonsterForm(int MonsterNumber);

        string GetFormName(int MonsterNumber);

        /// <summary>
        /// GetAttackVol and GetDefenceVol: what the form of that badge strikes and guards with.
        /// </summary>
        int GetFormAttack(MonsterBadge ActiveBadge, int MonsterNumber);

        int GetFormDefense(MonsterBadge ActiveBadge, int MonsterNumber);

        /// <summary>
        /// CheckEnableCharaChange, the badge's WHP and Monica's curse, stop and stone: whether Transform is offered bright.
        /// </summary>
        bool CanTransform(MonsterBadge ActiveBadge);

        /// <summary>
        /// The active character is the monster form and has that form.
        /// </summary>
        bool IsFormOnFloor(int MonsterNumber);

        void PlayMenuSound(string Bank, int SoundNumber);
    }

    /// <summary>
    /// CMenuMosSelect (MenuMonsterBoxInit, KeyStep and MenuMonsterBoxDraw) from the partner menu: mosbox.cfg's forms over the scrolling
    /// background, the twelve badges of the box (those Monica has drawn), the form of the badge under the hand turning in its window (camera at
    /// 0,0,100 on 0,9,0, projection 800), its command window, the list of its forms, its status page (L1 and R1 through its forms), and the
    /// class change on the build-up board with its question, its effect (menu/eff/mos_chn.chr, SP_045), its message and its rewards.
    /// </summary>
    public class ActionMonsterBox
    {
        public enum BoxResults { None, Closed, Transform }

        private enum Modes { Opening, Normal, Closing }

        private enum Pages { Badge, Command, Status }

        private enum Steps { Command, FormSelect, ClassSelect, ClassConfirm, ClassEffect, ClassDone, ClassReward, ClassLastReward }

        private enum LoadPhases { None, Wait, Shown }

        public const int BadgeCount = 12;
        public const int BadgeKindCount = 10;
        private const int GridColumns = 3;
        private const int GridRows = 4;
        private const int FadeFrames = 40;

        /// <summary>
        /// mosbox.cfg's forms, in the order they are drawn, and mosbox_com.cfg's moves.
        /// </summary>
        private const string BackgroundFormName = "モンスターBG";
        private const string BoxFormName = "モンスターバッジ箱";
        private const string PolyBackFormName = "モンスターポリ後ろ";
        private const string ClipFormName = "mosclip10";
        private const string PolyFormName = "モンスターポリ";
        private const string PolyFrameFormName = "モンスターポリ枠";
        private const string StatusFormName = "モンスターステータス";
        private const string TitleFormName = "モンスターへんげ";
        private const string CursorFormName = "cursor0";
        private const string CursorPartName = "cursor0";
        private const string OutAction = "外へ";
        private const string InAction = "中へ";
        private const string LeftAction = "左へ";
        private const string RightAction = "右へ";

        /// <summary>
        /// The sheets of mosbox.img, the hand of mnmain and the build-up board (itembrd), the gaiji for the button glyphs.
        /// </summary>
        private const string BackgroundSheetName = "mosbg";
        private const string BoxSheetName = "mosbox";
        private const string BadgeSheetName = "mosbag0";
        private const string CursorSheetName = "mnmain";
        private const string BoardSheetName = "itembrd";
        private static readonly Rectangle HandSource = new Rectangle(62, 1, 40, 24);
        private const int HandOffset = 3;
        private const float CursorMoveRate = 2f;

        /// <summary>
        /// The parts the status page fills (get_stringtbl, 攻数 and 防数, the gauges' stretched bars of 168) and its FUNCINFO places.
        /// </summary>
        private const string HPNowPart = "へんげ今";
        private const string HPMaximumPart = "へんげ最大";
        private const string ABSNowPart = "熟練今";
        private const string ABSMaximumPart = "熟練最大";
        private const string AttackPart = "攻数";
        private const string DefensePart = "防数";
        private const string LifeBarPart = "life";
        private const string ABSBarPart = "abs";
        private const float BarWidth = 168f;
        private const string NamePlaceName = "名前";
        private const string TitlePlaceName = "称号";
        private const string FirstButtonPlaceName = "○";
        private const string SecondButtonPlaceName = "■";
        private const string FirstAttackPlaceName = "技1";
        private const string SecondAttackPlaceName = "技2";
        private const string HelpPlaceName = "説明";

        /// <summary>
        /// The command window's lines (system.mes 5302 to 5304) and the menu's messages (allmenu.mes): the question, the class's message,
        /// the Monster Drop given or dropped and the last reward; the status text's parts in menumos.mes (titles by degree, 20 a badge,
        /// and each form's two attacks).
        /// </summary>
        public const int CommandTransform = 302;
        public const int CommandStatus = 303;
        public const int CommandClassChange = 304;
        private const int ClassAskMessage = 472;
        private const int ClassDoneMessage = 480;
        private const int DropGivenMessage = 1206;
        private const int DropLostMessage = 1207;
        private const int LastRewardMessage = 1208;
        private const int TitlesPerBadge = 20;
        private const int AttackMessageBase = 10000;
        private const int AttackMessageStep = 10;
        private const string HelpText = ":View same type of monster";

        /// <summary>
        /// The window places of CalcTex: the command window 0x4C under the badge (over it on the last row), the form list 0x6E right of it; the
        /// messages at bubble place 8, the question at 5.
        /// </summary>
        private const int CommandWindowDrop = 0x4C;
        private const int FormListShift = 0x6E;
        private const int CursorBadgeX = -0x1E;
        private const int CursorBadgeY = 0xE;
        private static readonly Vector2 MessageAnchor = new Vector2(0.5f, 0.83f);

        /// <summary>
        /// The model's window: MenuMonsterBoxInit's camera, the menu's projection of 800 over the menus' frame, the form 16 right (on the badges)
        /// or 15 left (on the status page), moved a quarter of the way a frame, scaled to 5.8 over its body height (MonsterScaleCheck), shown
        /// once its form counter reaches 15, its fade 0.05 a step; a new form waits 17 frames before it loads.
        /// </summary>
        private static readonly Vector3 ModelCamera = new Vector3(0f, 0f, 100f);
        private static readonly Vector3 ModelReference = new Vector3(0f, 9f, 0f);
        private const float MenuProjection = 800f;
        private const float MenuFrameWidth = 640f;
        private const float MenuFrameHeight = 448f;
        private const float BadgeSideX = 16f;
        private const float StatusSideX = -15f;
        private const float ModelY = 1f;
        private const float ModelMoveRate = 4f;
        private const float ModelHeight = 5.8f;
        private const int LoadWaitFrames = 17;
        private const int ModelShowCounter = 15;
        private const int ModelLoadCounter = -16;
        private const int ModelBuiltCounter = -14;
        private const float ModelFadeStep = 0.05f;
        private const string StandMotion = "立ち";

        /// <summary>
        /// The class change's effect: 1.5 times at the form's place moved -3.4, 10.2 and 18, its motion stepped from the 20th frame and drawn
        /// after it, the badge raised at the 10th, the form hidden for 120 frames, at most 1080 frames in all.
        /// </summary>
        private const string EffectMotionName = "クラスチェンジ";
        private const float EffectScale = 1.5f;
        private static readonly Vector3 EffectOffset = new Vector3(-3.4f, 10.2f, 18f);
        private const int EffectStepFrame = 20;
        private const int EffectChangeFrame = 10;
        private const int EffectHideFrames = 120;
        private const int EffectHiddenCounter = 10;
        private const int EffectLongestWait = 1080;

        /// <summary>
        /// KeyStep's rewards: the Monster Drop's ten values (class + 3, the badge's own one by convert_table 2 per class more), and five of the
        /// badge's family item (ghobitbl) once the last class is reached.
        /// </summary>
        private static readonly int[] ArrayConvert = { 8, 4, 9, 2, 3, 5, 0, 6, 7, 1 };
        private static readonly int[] ArrayLastRewardItem = { 186, 187, 188, 189, 190, 191, 192, 193, 194, 196 };
        private const int LastRewardCount = 5;

        /// <summary>
        /// The system bank's sounds (SY_000): cursor, decide, page, cancel, transform, window, parameter up; SP_045's first sound for the effect.
        /// </summary>
        private const string SystemBank = "SY_000";
        private const int SoundCursor = 0;
        private const int SoundDecide = 1;
        private const int SoundPage = 2;
        private const int SoundCancel = 5;
        private const int SoundTransform = 0x10;
        private const int SoundWindow = 0x13;
        private const int SoundParamUp = 0x1E;
        private const int EffectSound = 0;

        /// <summary>
        /// The gaiji of the status page's buttons (FD06 shown as FD08 outside Japan: the cross; FD09 the square) and of the help's L1 and R1.
        /// </summary>
        private static readonly Rectangle FirstButtonGlyph = new Rectangle(66, 22, 22, 22);
        private static readonly Rectangle SecondButtonGlyph = new Rectangle(44, 22, 22, 22);
        private static readonly Point ButtonGlyphOffset = new Point(-1, -3);
        private static readonly Rectangle L1Glyph = new Rectangle(32, 132, 32, 22);
        private static readonly Rectangle R1Glyph = new Rectangle(64, 132, 32, 22);
        private const int ShoulderGlyphDrop = -4;

        /// <summary>
        /// MenuWeaponBuildUpDraw for the monster mode: the board's tiles from 20, 80 (rows of 1, 5 and 1, columns repeated 1, 7, 1, 7, 1), its
        /// title, the current form's board and the choices' boards with the lines between them, outside Japan's places.
        /// </summary>
        private static readonly int[] ArrayBoardTileX = { 150, 176, 204, 238, 266 };
        private static readonly int[] ArrayBoardTileWidth = { 26, 28, 34, 28, 26 };
        private static readonly int[] ArrayBoardRepeatX = { 1, 7, 1, 7, 1 };
        private static readonly int[] ArrayBoardTileY = { 150, 178, 206 };
        private static readonly int[] ArrayBoardRepeatY = { 1, 5, 1 };
        private const int BoardTileHeight = 28;
        private const int BoardLeft = 20;
        private const int BoardTop = 80;
        private static readonly Rectangle BoardTitleSource = new Rectangle(0xC8, 0x40, 0x6C, 0x1A);
        private const int BoardTitleX = 48;
        private const int BoardTitleDrop = 38;
        private const int BoardNameX = 0x32;
        private const int BoardNameWidth = 0xBE;
        private const int BoardListX = 0x11A;
        private const int BoardTextX = 0x3A;
        private const int BoardListTextX = 0x122;
        private const int BoardTextDrop = 5;
        private const int BoardHandShift = -0x14;

        private readonly BrightSky2Interface Interface;
        private readonly MenuLayout Layout;
        private readonly MenuFormPainter Painter;
        private readonly MenuMessageBank Messages;
        private readonly MenuMessageBank MonsterMessages;
        private readonly MessageWindow Window;
        private readonly ActionCommandWindow CommandWindow;
        private readonly ActionCommandWindow InfoWindow;
        private readonly ActionCommandWindow AskWindow;
        private readonly Texture2D GaijiSheet;
        private readonly Dictionary<string, Vector2> DicFormPosition;
        private readonly Dictionary<string, string> DicFormAction;
        private readonly List<DarkCloud2ItemCommand> ListCommand;
        private readonly List<int> ListShownForm;
        private readonly List<int> ListClassChoice;
        private readonly CharacterModel EffectModel;
        private readonly ActionMotion EffectMotion;
        private readonly RasterizerState ScissorState;

        private IMonsterBoxOwner Owner;
        private PartyBag Bag;
        private DarkCloud2ItemTable ItemTable;
        private Modes Mode;
        private Pages Page;
        private Steps Step;
        private BoxResults Result;
        private int FadeFrame;
        private int Select;
        private MonsterBadge SelectedBadge;
        private int Counter;
        private Vector2 CursorPosition;
        private bool IsCursorShown;
        private bool IsCursorSet;
        private bool IsCommandShown;
        private bool IsInfoShown;
        private bool IsStatusShown;
        private int StatusAlpha;
        private int HelpAlpha;
        private string StatusName;
        private string StatusTitle;
        private string StatusFirstAttack;
        private string StatusSecondAttack;
        private int ViewMonster;
        private int PickMonster;
        private int LoadedMonster;
        private int LoadWait;
        private LoadPhases LoadPhase;
        private int ModelCounter;
        private float ModelAlpha;
        private Vector3 ModelPosition;
        private int ModelSide;
        private bool IsSkipFrame;
        private ActionPartyMember ModelForm;
        private ActionMotion ModelMotion;
        private int CommandCursor;
        private int ClassCursor;
        private int ClassForm;
        private bool IsBoardShown;
        private bool IsEffectShown;
        private int EffectFrame;
        private int ChangeWait;
        private bool IsLevelMax;
        private int BackgroundX;
        private int BackgroundY;

        public bool IsOpen;

        /// <summary>
        /// The form chosen by Transform.
        /// </summary>
        public int ChosenForm;

        public ActionMonsterBox(GraphicsDevice Device, BrightSky2Interface Interface, MessageWindow Window, CharacterModel EffectModel,
            List<string> ListLoadError)
        {
            this.Interface = Interface;
            this.Window = Window;
            this.EffectModel = EffectModel;
            Layout = new MenuLayout();
            Painter = new MenuFormPainter(Interface, Layout);
            DicFormPosition = new Dictionary<string, Vector2>();
            DicFormAction = new Dictionary<string, string>();
            ListCommand = new List<DarkCloud2ItemCommand>();
            ListShownForm = new List<int>();
            ListClassChoice = new List<int>();
            ScissorState = new RasterizerState();
            ScissorState.CullMode = CullMode.None;
            ScissorState.ScissorTestEnable = true;
            StatusName = string.Empty;
            StatusTitle = string.Empty;
            StatusFirstAttack = string.Empty;
            StatusSecondAttack = string.Empty;

            string[] ArrayScript = { BrightSky2Content.CommonMenuScriptName, BrightSky2Content.MonsterBoxScriptName };
            foreach (string ScriptName in ArrayScript)
            {
                string ScriptPath = BrightSky2Content.DataPath + BrightSky2Content.MenuDataFolder + ScriptName;
                if (File.Exists(ScriptPath))
                {
                    Layout.AddScript(System.Text.CodePagesEncodingProvider.Instance.GetEncoding(932).GetString(File.ReadAllBytes(ScriptPath)));
                }
                else
                {
                    ListLoadError.Add("Missing " + ScriptPath);
                }
            }

            string[] ArraySheet = { BackgroundSheetName, BoxSheetName, BadgeSheetName, CursorSheetName, BoardSheetName };
            foreach (string SheetName in ArraySheet)
            {
                Painter.AddSheet(SheetName, BrightSky2Interface.LoadSheet(Device, BrightSky2Content.GetTexturePath(BrightSky2Content.MenuTextureFolder, SheetName),
                    ListLoadError));
            }

            GaijiSheet = BrightSky2Interface.LoadSheet(Device, BrightSky2Content.GetTexturePath(BrightSky2Content.InterfaceTextureFolder,
                BrightSky2Content.WindowPicture), ListLoadError);
            Messages = new MenuMessageBank(BrightSky2Content.DataPath + BrightSky2Content.MenuDataFolder + BrightSky2Content.MenuMessageName, Interface.Font,
                ListLoadError);
            MonsterMessages = new MenuMessageBank(BrightSky2Content.DataPath + BrightSky2Content.MenuDataFolder + BrightSky2Content.MonsterBoxMessageName,
                Interface.Font, ListLoadError);
            CommandWindow = new ActionCommandWindow(Interface, Window, ListLoadError);
            InfoWindow = new ActionCommandWindow(Interface, Window, ListLoadError);
            AskWindow = new ActionCommandWindow(Interface, Window, ListLoadError);
            EffectMotion = ActionRandomCircles.ReadMotionKeys(BrightSky2Content.DataPath + BrightSky2Content.MenuDataFolder
                + BrightSky2Content.ClassChangeEffectScriptName, ListLoadError);
            IsOpen = false;
            ChosenForm = -1;
        }

        /// <summary>
        /// MenuMonsterBoxInit: the menu fades in over 40 frames, the forms where FORM_PUTXY puts them heading for their first moves, the hand on
        /// the badge of the form Monica has (the first one otherwise) and that badge's form in the window.
        /// </summary>
        public void Open(IMonsterBoxOwner Owner, PartyBag Bag, DarkCloud2ItemTable ItemTable, int CurrentForm)
        {
            this.Owner = Owner;
            this.Bag = Bag;
            this.ItemTable = ItemTable;
            IsOpen = true;
            ChosenForm = -1;
            Mode = Modes.Opening;
            Page = Pages.Badge;
            Step = Steps.Command;
            Result = BoxResults.None;
            FadeFrame = 0;
            Counter = 0;
            SelectedBadge = null;
            IsCursorShown = true;
            IsCursorSet = true;
            IsCommandShown = false;
            IsInfoShown = false;
            IsStatusShown = false;
            IsBoardShown = false;
            IsEffectShown = false;
            StatusAlpha = 0;
            HelpAlpha = 0;
            ModelSide = 0;
            ModelPosition = new Vector3(BadgeSideX, ModelY, 0f);
            ModelForm = null;
            ModelMotion = null;
            LoadedMonster = -1;
            PickMonster = -1;
            LoadWait = 0;
            LoadPhase = LoadPhases.Wait;
            ModelCounter = ModelLoadCounter;
            ModelAlpha = 0f;
            BackgroundX = 0;
            BackgroundY = 0;
            CommandWindow.Close();
            InfoWindow.Close();
            AskWindow.Close();

            DicFormPosition.Clear();
            DicFormAction.Clear();
            SetFormStart(BackgroundFormName, string.Empty);
            SetFormStart(BoxFormName, InAction);
            SetFormStart(PolyBackFormName, RightAction);
            SetFormStart(ClipFormName, RightAction);
            SetFormStart(PolyFrameFormName, RightAction);
            SetFormStart(StatusFormName, OutAction);
            SetFormStart(TitleFormName, string.Empty);

            Painter.ListHiddenPart.Clear();
            for (int B = 0; B < BadgeCount; ++B)
            {
                if (!GetBadge(B).IsEnabled)
                {
                    Painter.ListHiddenPart.Add("B" + B);
                }
            }

            Select = MonsterBadge.GetBadgeOfForm(CurrentForm) - 1;
            if (Select < 0 || Select > BadgeCount - 1)
            {
                Select = 0;
            }

            ViewMonster = -1;
            if (GetBadge(Select).IsEnabled)
            {
                ViewMonster = GetBadge(Select).MonsterNumber;
            }

            CursorPosition = GetCursorTarget();
        }

        private MonsterBadge GetBadge(int Index)
        {
            return Bag.ArrayBadge[Index];
        }

        private void SetFormStart(string FormName, string ActionName)
        {
            MenuForm ActiveForm = Layout.GetForm(FormName);
            Vector2 Start = Vector2.Zero;
            if (ActiveForm != null)
            {
                Start = ActiveForm.StartPosition;
            }

            DicFormPosition[FormName] = Start;
            DicFormAction[FormName] = ActionName;
        }

        private Vector2 GetFormPosition(string FormName)
        {
            Vector2 Position;
            if (DicFormPosition.TryGetValue(FormName, out Position))
            {
                return Position;
            }

            return Vector2.Zero;
        }

        /// <summary>
        /// FRM_SETACTION: the form heads for that FORM_ACTDEF place.
        /// </summary>
        private void SetAction(string FormName, string ActionName)
        {
            DicFormAction[FormName] = ActionName;
        }

        /// <summary>
        /// GetPutPosXY: a part's place on the screen, its form's place plus its own.
        /// </summary>
        private Vector2 GetPartPlace(string FormName, string PartName)
        {
            Vector2 Place = GetFormPosition(FormName);
            MenuForm ActiveForm = Layout.GetForm(FormName);
            if (ActiveForm != null)
            {
                MenuFormPart Part = ActiveForm.GetPart(PartName);
                if (Part != null)
                {
                    Place += new Vector2(Part.X, Part.Y);
                }
            }

            return Place;
        }

        private void PlaySystem(int SoundNumber)
        {
            Owner.PlayMenuSound(SystemBank, SoundNumber);
        }

        /// <summary>
        /// One frame of KeyStep: the fade, the page's keys, the form to show, the status page's values, the model, the forms' moves and the hand.
        /// </summary>
        public BoxResults Update(bool IsUpPressed, bool IsDownPressed, bool IsLeftPressed, bool IsRightPressed, bool IsConfirmPressed, bool IsCancelPressed,
            bool IsL1Pressed, bool IsR1Pressed)
        {
            if (!IsOpen)
            {
                return BoxResults.None;
            }

            ++Counter;
            bool IsShowInfo = false;
            switch (Mode)
            {
                case Modes.Opening:
                    ++FadeFrame;
                    if (FadeFrame >= FadeFrames)
                    {
                        Mode = Modes.Normal;
                        SelectedBadge = null;
                    }

                    break;

                case Modes.Closing:
                    ++FadeFrame;
                    if (FadeFrame >= FadeFrames)
                    {
                        IsOpen = false;
                        return Result;
                    }

                    break;

                case Modes.Normal:
                    IsShowInfo = UpdateKeys(IsUpPressed, IsDownPressed, IsLeftPressed, IsRightPressed, IsConfirmPressed, IsCancelPressed, IsL1Pressed,
                        IsR1Pressed);
                    break;
            }

            if (PickMonster != ViewMonster)
            {
                LoadWait = LoadWaitFrames;
                LoadPhase = LoadPhases.Wait;
                PickMonster = ViewMonster;
            }

            StepHelp();
            if (IsShowInfo && SelectedBadge != null)
            {
                SetStatus();
            }

            StepModel();
            StepForms();
            StepCursor();
            return BoxResults.None;
        }

        private bool UpdateKeys(bool IsUpPressed, bool IsDownPressed, bool IsLeftPressed, bool IsRightPressed, bool IsConfirmPressed, bool IsCancelPressed,
            bool IsL1Pressed, bool IsR1Pressed)
        {
            switch (Page)
            {
                case Pages.Badge:
                    UpdateBadgePage(IsUpPressed, IsDownPressed, IsLeftPressed, IsRightPressed, IsConfirmPressed, IsCancelPressed);
                    return false;

                case Pages.Command:
                    UpdateCommandPage(IsUpPressed, IsDownPressed, IsLeftPressed, IsRightPressed, IsConfirmPressed, IsCancelPressed);
                    return false;

                case Pages.Status:
                    return UpdateStatusPage(IsConfirmPressed, IsCancelPressed, IsL1Pressed, IsR1Pressed);
            }

            return false;
        }

        /// <summary>
        /// KeyNormalMode (MenuGlidKeyCheck on the 3 by 4 grid, the badge's form shown when Monica has it) and the badge page's buttons: a badge
        /// past the ten families or not drawn is refused, Cancel closes the box.
        /// </summary>
        private void UpdateBadgePage(bool IsUpPressed, bool IsDownPressed, bool IsLeftPressed, bool IsRightPressed, bool IsConfirmPressed, bool IsCancelPressed)
        {
            int OldSelect = Select;
            int Column = Select % GridColumns;
            int Row = Select / GridColumns;
            if (IsUpPressed && Row > 0)
            {
                --Row;
            }

            if (IsDownPressed && Row < GridRows - 1)
            {
                ++Row;
            }

            if (IsLeftPressed && Column > 0)
            {
                --Column;
            }

            if (IsRightPressed && Column < GridColumns - 1)
            {
                ++Column;
            }

            Select = Row * GridColumns + Column;
            if (OldSelect != Select)
            {
                ViewMonster = -1;
                if (Select < BadgeKindCount && GetBadge(Select).IsEnabled)
                {
                    ViewMonster = GetBadge(Select).MonsterNumber;
                }

                PlaySystem(SoundCursor);
            }

            if (IsConfirmPressed)
            {
                if (Select > BadgeKindCount - 1)
                {
                    PlaySystem(SoundCancel);
                }
                else if (!GetBadge(Select).IsEnabled)
                {
                    PlaySystem(SoundCancel);
                    SelectedBadge = null;
                }
                else
                {
                    SelectedBadge = GetBadge(Select);
                    OpenCommands(0);
                }
            }
            else if (IsCancelPressed)
            {
                SelectedBadge = null;
                Mode = Modes.Closing;
                FadeFrame = 0;
                Result = BoxResults.Closed;
                PlaySystem(SoundCancel);
            }
        }

        /// <summary>
        /// MOS_SELECT_ACTION_COMMANDS (バッジコマンド): Transform (faint when Monica may not change), View Status, and Change Class while
        /// CheckClassChange allows it, by the badge, the hand off.
        /// </summary>
        private void OpenCommands(int StartCursor)
        {
            ListCommand.Clear();
            DarkCloud2ItemCommand Transform = new DarkCloud2ItemCommand(CommandTransform);
            Transform.IsGrey = !Owner.CanTransform(SelectedBadge);
            ListCommand.Add(Transform);
            ListCommand.Add(new DarkCloud2ItemCommand(CommandStatus));
            if (SelectedBadge.CanChangeClass)
            {
                ListCommand.Add(new DarkCloud2ItemCommand(CommandClassChange));
            }

            Point Place = GetCommandPlace();
            CommandWindow.OpenCommandsAt(ListCommand, Place.X, Place.Y, StartCursor);
            IsCommandShown = true;
            IsInfoShown = false;
            IsCursorShown = false;
            Step = Steps.Command;
            Page = Pages.Command;
            PlaySystem(SoundWindow);
        }

        /// <summary>
        /// CalcTex's msg5: 0x4C under the badge, or over it on the last row.
        /// </summary>
        private Point GetCommandPlace()
        {
            Vector2 BadgePlace = GetPartPlace(BoxFormName, "B" + Select);
            if (Select / GridColumns == GridRows - 1)
            {
                return new Point((int)BadgePlace.X, (int)BadgePlace.Y - CommandWindowDrop);
            }

            return new Point((int)BadgePlace.X, (int)BadgePlace.Y + CommandWindowDrop);
        }

        /// <summary>
        /// バッジ選択に戻る: the box back in, the status page out, the form's window right, the windows gone, the hand back on the badges.
        /// </summary>
        private void BackToBadges()
        {
            SetAction(BoxFormName, InAction);
            SetAction(StatusFormName, OutAction);
            SetAction(PolyBackFormName, RightAction);
            SetAction(PolyFrameFormName, RightAction);
            SetAction(ClipFormName, RightAction);
            IsCommandShown = false;
            IsInfoShown = false;
            IsBoardShown = false;
            CommandWindow.Close();
            InfoWindow.Close();
            IsCursorShown = true;
            PlaySystem(SoundCancel);
            ModelSide = 0;
            Page = Pages.Badge;
        }

        private void UpdateCommandPage(bool IsUpPressed, bool IsDownPressed, bool IsLeftPressed, bool IsRightPressed, bool IsConfirmPressed, bool IsCancelPressed)
        {
            switch (Step)
            {
                case Steps.Command:
                    UpdateCommandStep(IsUpPressed, IsDownPressed, IsLeftPressed, IsRightPressed, IsConfirmPressed, IsCancelPressed);
                    break;

                case Steps.FormSelect:
                    UpdateFormSelect(IsUpPressed, IsDownPressed, IsLeftPressed, IsRightPressed, IsConfirmPressed, IsCancelPressed);
                    break;

                case Steps.ClassSelect:
                    UpdateClassSelect(IsUpPressed, IsDownPressed, IsConfirmPressed, IsCancelPressed);
                    break;

                case Steps.ClassConfirm:
                    UpdateClassConfirm(IsLeftPressed, IsRightPressed, IsConfirmPressed, IsCancelPressed);
                    break;

                case Steps.ClassEffect:
                    StepEffect();
                    break;

                case Steps.ClassDone:
                case Steps.ClassReward:
                case Steps.ClassLastReward:
                    if (IsConfirmPressed || IsCancelPressed)
                    {
                        StepReward();
                    }

                    break;
            }
        }

        private void UpdateCommandStep(bool IsUpPressed, bool IsDownPressed, bool IsLeftPressed, bool IsRightPressed, bool IsConfirmPressed, bool IsCancelPressed)
        {
            ActionCommandWindow.WindowResults WindowResult = CommandWindow.Update(IsUpPressed, IsDownPressed, IsLeftPressed, IsRightPressed, IsConfirmPressed,
                IsCancelPressed);
            switch (WindowResult)
            {
                case ActionCommandWindow.WindowResults.Cursor:
                    PlaySystem(SoundCursor);
                    break;

                case ActionCommandWindow.WindowResults.Refused:
                    PlaySystem(SoundCancel);
                    break;

                case ActionCommandWindow.WindowResults.Cancelled:
                    BackToBadges();
                    break;

                case ActionCommandWindow.WindowResults.Chosen:
                    CommandCursor = CommandWindow.Cursor;
                    int Chosen = ListCommand[CommandCursor].Number;
                    Point Place = GetCommandPlace();
                    CommandWindow.OpenCommandsAt(ListCommand, Place.X, Place.Y, CommandCursor);
                    if (Chosen == CommandTransform)
                    {
                        OpenFormList();
                    }
                    else if (Chosen == CommandStatus)
                    {
                        OpenStatus();
                    }
                    else if (Chosen == CommandClassChange)
                    {
                        OpenClassChange();
                    }

                    break;
            }
        }

        /// <summary>
        /// MOS_SELECT_ACTION_FORM_LIST: the badge's forms up to its class, 0x6E right of the badge, the one on the floor faint.
        /// </summary>
        private void OpenFormList()
        {
            Step = Steps.FormSelect;
            PlaySystem(SoundDecide);
            ListShownForm.Clear();
            ListShownForm.AddRange(SelectedBadge.GetForms());
            List<DarkCloud2ItemCommand> ListLine = new List<DarkCloud2ItemCommand>();
            foreach (int Form in ListShownForm)
            {
                DarkCloud2ItemCommand Line = new DarkCloud2ItemCommand(Form, Owner.GetFormName(Form));
                Line.IsGrey = Owner.IsFormOnFloor(Form);
                ListLine.Add(Line);
            }

            Point Place = GetCommandPlace();
            InfoWindow.OpenCommandsAt(ListLine, Place.X + FormListShift, Place.Y, 0);
            IsInfoShown = true;
        }

        /// <summary>
        /// MOS_SELECT_STEP_FORM_SELECT: the form under the hand shows in the window; the form on the floor is refused, another one is taken
        /// (MOS_SELECT_ACTION_TRANSFORM: the menu fades out with SYSTEM_SE_TRANSFORM); Cancel goes back to the commands.
        /// </summary>
        private void UpdateFormSelect(bool IsUpPressed, bool IsDownPressed, bool IsLeftPressed, bool IsRightPressed, bool IsConfirmPressed, bool IsCancelPressed)
        {
            int OldCursor = InfoWindow.Cursor;
            ActionCommandWindow.WindowResults WindowResult = InfoWindow.Update(IsUpPressed, IsDownPressed, IsLeftPressed, IsRightPressed, IsConfirmPressed,
                IsCancelPressed);
            if (InfoWindow.Cursor != OldCursor)
            {
                PlaySystem(SoundCursor);
            }

            if (InfoWindow.Cursor >= 0 && InfoWindow.Cursor < ListShownForm.Count)
            {
                ViewMonster = ListShownForm[InfoWindow.Cursor];
            }

            switch (WindowResult)
            {
                case ActionCommandWindow.WindowResults.Refused:
                    PlaySystem(SoundCancel);
                    break;

                case ActionCommandWindow.WindowResults.Cancelled:
                    OpenCommands(CommandCursor);
                    break;

                case ActionCommandWindow.WindowResults.Chosen:
                    ChosenForm = ListShownForm[InfoWindow.Cursor];
                    SelectedBadge.MonsterNumber = ChosenForm;
                    ViewMonster = ChosenForm;
                    Result = BoxResults.Transform;
                    Mode = Modes.Closing;
                    FadeFrame = 0;
                    PlaySystem(SoundTransform);
                    break;
            }
        }

        /// <summary>
        /// MOS_SELECT_ACTION_STATUS (ステータスを見る): the box out, the status page in, the form's window left, the badge's form shown.
        /// </summary>
        private void OpenStatus()
        {
            Page = Pages.Status;
            SetAction(BoxFormName, OutAction);
            SetAction(StatusFormName, InAction);
            SetAction(PolyBackFormName, LeftAction);
            SetAction(PolyFrameFormName, LeftAction);
            SetAction(ClipFormName, LeftAction);
            IsCommandShown = false;
            CommandWindow.Close();
            IsStatusShown = true;
            ViewMonster = SelectedBadge.MonsterNumber;
            SetStatus();
            ModelSide = 1;
            PlaySystem(SoundPage);
        }

        /// <summary>
        /// MOS_SELECT_PAGE_STATUS: L1 and R1 go round the badge's forms (loaded at once), Confirm is refused, Cancel goes back to the badges.
        /// </summary>
        private bool UpdateStatusPage(bool IsConfirmPressed, bool IsCancelPressed, bool IsL1Pressed, bool IsR1Pressed)
        {
            List<int> ListForm = SelectedBadge.GetForms();
            int Level = ListForm.IndexOf(ViewMonster);
            int Move = 0;
            if (IsR1Pressed)
            {
                Move = 1;
            }

            if (IsL1Pressed)
            {
                Move = -1;
            }

            int OldLevel = Level;
            Level += Move;
            if (Level < 0)
            {
                Level = SelectedBadge.ClassLevel;
            }

            if (SelectedBadge.ClassLevel < Level)
            {
                Level = 0;
            }

            bool IsShowInfo = false;
            if (Level != OldLevel && Level < ListForm.Count)
            {
                ViewMonster = ListForm[Level];
                IsShowInfo = true;
                PickMonster = ViewMonster;
                LoadWait = 0;
                LoadPhase = LoadPhases.Wait;
                PlaySystem(SoundCursor);
            }

            if (IsConfirmPressed)
            {
                PlaySystem(SoundCancel);
            }
            else if (IsCancelPressed)
            {
                BackToBadges();
            }

            return IsShowInfo;
        }

        /// <summary>
        /// MOS_SELECT_ACTION_CLASS_CHANGE (クラスチェンジ2): the build-up board with the form of the badge's class and the next class's forms of
        /// its rows, the hand on the first.
        /// </summary>
        private void OpenClassChange()
        {
            Step = Steps.ClassSelect;
            ClassForm = SelectedBadge.GetClassForm();
            ListClassChoice.Clear();
            ListClassChoice.AddRange(SelectedBadge.GetClassChoices());
            ClassCursor = 0;
            IsCommandShown = false;
            IsBoardShown = true;
            IsCursorShown = true;
            PlaySystem(SoundDecide);
        }

        private void UpdateClassSelect(bool IsUpPressed, bool IsDownPressed, bool IsConfirmPressed, bool IsCancelPressed)
        {
            int OldCursor = ClassCursor;
            if (IsUpPressed)
            {
                --ClassCursor;
            }

            if (IsDownPressed)
            {
                ++ClassCursor;
            }

            ClassCursor = Math.Max(0, Math.Min(ClassCursor, ListClassChoice.Count - 1));
            if (OldCursor != ClassCursor)
            {
                PlaySystem(SoundCursor);
            }

            if (IsConfirmPressed && ListClassChoice.Count > 0)
            {
                Step = Steps.ClassConfirm;
                IsCursorShown = false;
                PlaySystem(SoundDecide);
                AskWindow.OpenAsk(ActionCommandWindow.Fill(Messages.GetText(ClassAskMessage), Owner.GetFormName(ListClassChoice[ClassCursor]), 0), 1);
            }
            else if (IsCancelPressed)
            {
                IsBoardShown = false;
                IsCursorShown = false;
                PlaySystem(SoundCancel);
                Step = Steps.Command;
                Point Place = GetCommandPlace();
                CommandWindow.OpenCommandsAt(ListCommand, Place.X, Place.Y, CommandCursor);
                IsCommandShown = true;
            }
        }

        /// <summary>
        /// MOS_SELECT_STEP_CLASS_CONFIRM: Yes starts the effect (クラスチェンジ！), No goes back to the board (クラスチェンジ止め).
        /// </summary>
        private void UpdateClassConfirm(bool IsLeftPressed, bool IsRightPressed, bool IsConfirmPressed, bool IsCancelPressed)
        {
            ActionCommandWindow.WindowResults WindowResult = AskWindow.Update(false, false, IsLeftPressed, IsRightPressed, IsConfirmPressed, IsCancelPressed);
            if (WindowResult == ActionCommandWindow.WindowResults.Cursor)
            {
                PlaySystem(SoundCursor);
            }
            else if (WindowResult == ActionCommandWindow.WindowResults.Yes)
            {
                IsBoardShown = false;
                ChangeWait = 0;
                IsEffectShown = false;
                Step = Steps.ClassEffect;
                PlaySystem(SoundDecide);
            }
            else if (WindowResult == ActionCommandWindow.WindowResults.No)
            {
                Step = Steps.ClassSelect;
                IsCursorShown = true;
                PlaySystem(SoundCancel);
            }
        }

        /// <summary>
        /// MOS_SELECT_STEP_CLASS_EFFECT: SP_045 and the effect at the form; at its 10th frame the badge takes the next class and the new form;
        /// the form stays hidden 120 frames; at the motion's end (or 1080 frames) the class's message with SYSTEM_SE_PARAM_UP.
        /// </summary>
        private void StepEffect()
        {
            ++ChangeWait;
            if (!IsEffectShown)
            {
                Owner.PlayMenuSound(BrightSky2Content.ClassChangeSoundBank, EffectSound);
                if (EffectMotion != null)
                {
                    EffectMotion.SetMotion(EffectMotionName, ActionMotion.Restart | ActionMotion.Hold);
                    EffectMotion.NormalDrive();
                }

                IsEffectShown = true;
                EffectFrame = 0;
            }

            ++EffectFrame;
            if (EffectFrame >= EffectStepFrame && EffectMotion != null)
            {
                EffectMotion.NormalDrive();
            }

            if (EffectFrame == EffectChangeFrame)
            {
                int NewForm = ListClassChoice[ClassCursor];
                LoadPhase = LoadPhases.Wait;
                SelectedBadge.ChangeClass(NewForm);
                ViewMonster = NewForm;
            }

            if (ChangeWait < EffectHideFrames)
            {
                ModelCounter = EffectHiddenCounter;
            }

            bool IsEffectEnd = EffectMotion == null || EffectMotion.CheckMotionEnd();
            if (ChangeWait > EffectLongestWait || IsEffectEnd)
            {
                IsEffectShown = false;
                Step = Steps.ClassDone;
                PlaySystem(SoundParamUp);
                ShowMessage(ActionCommandWindow.Fill(Messages.GetText(ClassDoneMessage), Owner.GetFormName(ListClassChoice[ClassCursor]), 0));
            }
        }

        private void ShowMessage(string Text)
        {
            InfoWindow.OpenNotice(Text, MessageAnchor);
            IsInfoShown = true;
        }

        /// <summary>
        /// The class change's rewards: the Monster Drop into the first empty cell (its spectrum class + 1, its values class + 3, the badge's own
        /// one 2 a class more) or dropped for lack of room; at the last class five of the family's item; then back to the badges.
        /// </summary>
        private void StepReward()
        {
            if (Step == Steps.ClassDone)
            {
                IsLevelMax = false;
                Step = Steps.ClassReward;
                int Empty = Bag.GetEmptySlot();
                if (Empty >= 0)
                {
                    PartyBagSlot Drop = Bag.ArraySlot[Empty];
                    Drop.Clear();
                    Drop.ItemNumber = DarkCloud2ItemTable.ItemMonsterDrop;
                    Drop.Count = 1;
                    Drop.SpectrumValue = SelectedBadge.ClassLevel + 1;
                    if (SelectedBadge.ClassLevel == MonsterBadge.MaximumClass)
                    {
                        IsLevelMax = true;
                    }

                    for (int A = 0; A < PartyBagSlot.AttachStatusCount; ++A)
                    {
                        Drop.ArrayAttachStatus[A] = SelectedBadge.ClassLevel + 3;
                    }

                    Drop.ArrayAttachStatus[ArrayConvert[Select]] += SelectedBadge.ClassLevel * 2;
                    ShowMessage(Messages.GetText(DropGivenMessage));
                }
                else
                {
                    ShowMessage(Messages.GetText(DropLostMessage));
                }

                PlaySystem(SoundDecide);
                return;
            }

            if (Step == Steps.ClassReward && IsLevelMax)
            {
                int Got = Bag.GetItem(ArrayLastRewardItem[Select], LastRewardCount, ItemTable);
                if (Got > 0)
                {
                    ShowMessage(ActionCommandWindow.Fill(Messages.GetText(LastRewardMessage), ItemTable.GetName(ArrayLastRewardItem[Select]), Got));
                    PlaySystem(SoundDecide);
                    Step = Steps.ClassLastReward;
                    return;
                }
            }

            BackToBadges();
        }

        /// <summary>
        /// The help window's alpha: up 8 a frame to 0x80 on the status page of a badge past its first class, down 8 elsewhere; msg7 fades in.
        /// </summary>
        private void StepHelp()
        {
            if (SelectedBadge != null)
            {
                if (SelectedBadge.IsEnabled && SelectedBadge.ClassLevel > 0)
                {
                    if (Page == Pages.Status)
                    {
                        HelpAlpha = Math.Min(0x80, HelpAlpha + 8);
                    }
                    else
                    {
                        HelpAlpha = Math.Max(0, HelpAlpha - 8);
                    }
                }
                else
                {
                    HelpAlpha = 0;
                }
            }

            if (IsStatusShown)
            {
                StatusAlpha = Math.Min(0x80, StatusAlpha + 8);
            }
        }

        /// <summary>
        /// show_info: message 1200's parts for the form shown (its name and level, the badge's title, its two attacks) and the page's numbers
        /// and gauges for the badge.
        /// </summary>
        private void SetStatus()
        {
            StatusName = Owner.GetFormName(ViewMonster) + " Lv." + (SelectedBadge.Level + 1);
            StatusTitle = MonsterMessages.GetText(SelectedBadge.GetDegreeLevel() + 1 + Select * TitlesPerBadge);
            StatusFirstAttack = MonsterMessages.GetText(AttackMessageBase + ViewMonster * AttackMessageStep + AttackMessageStep);
            StatusSecondAttack = MonsterMessages.GetText(AttackMessageBase + ViewMonster * AttackMessageStep + AttackMessageStep + 1);
            MonsterBadge Shown = GetBadge(Select);
            Painter.DicNumberByPart[HPNowPart] = (int)Math.Ceiling(Shown.HP);
            Painter.DicNumberByPart[HPMaximumPart] = (int)Math.Ceiling(Shown.MaximumHP);
            float ABSRate = 0f;
            if (Shown.MaximumABS > 0f)
            {
                ABSRate = Shown.ABS / Shown.MaximumABS;
            }

            float HPRate = 0f;
            if (Shown.MaximumHP > 0f)
            {
                HPRate = Shown.HP / Shown.MaximumHP;
            }

            Painter.DicNumberByPart[ABSNowPart] = (int)Math.Ceiling(100f * ABSRate);
            Painter.DicNumberByPart[ABSMaximumPart] = 100;
            Painter.DicWidthByPart[LifeBarPart] = (int)(BarWidth * HPRate);
            Painter.DicWidthByPart[ABSBarPart] = (int)(BarWidth * ABSRate);
            Painter.DicNumberByPart[AttackPart] = Owner.GetFormAttack(Shown, ViewMonster);
            Painter.DicNumberByPart[DefensePart] = Owner.GetFormDefense(Shown, ViewMonster);
        }

        /// <summary>
        /// CheckLoadBGMonster: after its wait the form shown loads (scaled by MonsterScaleCheck, 16 right, its counter at -14), then moves
        /// toward its side, shows once its counter reaches 15 and fades in; it steps every other frame.
        /// </summary>
        private void StepModel()
        {
            if (LoadPhase == LoadPhases.Wait)
            {
                --LoadWait;
                if (LoadWait <= 0)
                {
                    if (ViewMonster < 0)
                    {
                        LoadedMonster = -1;
                        LoadPhase = LoadPhases.None;
                        ModelForm = null;
                    }
                    else if (LoadedMonster == ViewMonster && ModelForm != null)
                    {
                        LoadPhase = LoadPhases.Shown;
                    }
                    else
                    {
                        LoadedMonster = ViewMonster;
                        ModelForm = Owner.GetMonsterForm(ViewMonster);
                        ModelMotion = null;
                        if (ModelForm != null)
                        {
                            ModelMotion = new ActionMotion(ModelForm.Character.ListMotion, ModelForm.Character.ListMotionName);
                            ModelMotion.SetMotion(StandMotion, ActionMotion.Restart);
                        }

                        ModelPosition = new Vector3(BadgeSideX, ModelY, 0f);
                        ModelCounter = ModelBuiltCounter;
                        ModelAlpha = 0f;
                        LoadPhase = LoadPhases.Shown;
                    }
                }
            }

            float SideX = BadgeSideX;
            if (ModelSide == 1)
            {
                SideX = StatusSideX;
            }

            ModelPosition.X += (SideX - ModelPosition.X) / ModelMoveRate;
            ModelCounter = Math.Min(ModelShowCounter, ModelCounter + 1);
            if (IsSkipFrame)
            {
                if (ModelMotion != null)
                {
                    ModelMotion.NormalDrive();
                }

                if (ModelCounter >= ModelShowCounter)
                {
                    ModelAlpha = Math.Min(1f, ModelAlpha + ModelFadeStep);
                }
            }

            IsSkipFrame = !IsSkipFrame;
        }

        /// <summary>
        /// FormStep: each form a share of the way to its move's place (CalcMenu1), the background scrolling one texel each way every other frame.
        /// </summary>
        private void StepForms()
        {
            List<string> ListFormName = new List<string>(DicFormAction.Keys);
            foreach (string FormName in ListFormName)
            {
                string ActionName = DicFormAction[FormName];
                MenuForm ActiveForm = Layout.GetForm(FormName);
                Vector4 Action;
                if (ActiveForm == null || ActionName == string.Empty || !ActiveForm.DicActionByName.TryGetValue(ActionName, out Action))
                {
                    continue;
                }

                Vector2 Position = DicFormPosition[FormName];
                Position.X += (Action.X - Position.X) / Math.Max(1f, Action.Z);
                Position.Y += (Action.Y - Position.Y) / Math.Max(1f, Action.W);
                DicFormPosition[FormName] = Position;
            }

            if (Counter % 2 != 0)
            {
                ++BackgroundX;
                ++BackgroundY;
            }

            if (BackgroundX >= 0)
            {
                BackgroundX = -256;
            }

            if (BackgroundY >= 0)
            {
                BackgroundY = -256;
            }
        }

        /// <summary>
        /// CalcCursorPosition: the hand by the badge (30 left, 14 down) or on the board's choice, half the way a frame.
        /// </summary>
        private void StepCursor()
        {
            Vector2 Target = GetCursorTarget();
            if (IsCursorSet)
            {
                CursorPosition = Target;
                IsCursorSet = false;
                return;
            }

            CursorPosition = new Vector2((int)(CursorPosition.X + Target.X) / (int)CursorMoveRate, (int)(CursorPosition.Y + Target.Y) / (int)CursorMoveRate);
        }

        private Vector2 GetCursorTarget()
        {
            if (IsBoardShown)
            {
                int[] ArrayListY = GetBoardListY();
                return new Vector2(BoardListX - 20 + BoardHandShift, ArrayListY[Math.Min(ClassCursor, ArrayListY.Length - 1)] + BoardTextDrop);
            }

            Vector2 BadgePlace = GetPartPlace(BoxFormName, "B" + Select);
            return BadgePlace + new Vector2(CursorBadgeX, CursorBadgeY);
        }

        /// <summary>
        /// MenuWeaponBuildUpDraw's list_y: the choices spread over the board's height round its middle.
        /// </summary>
        private int[] GetBoardListY()
        {
            int Count = Math.Max(1, ListClassChoice.Count);
            int Height = 0;
            for (int R = 0; R < ArrayBoardRepeatY.Length; ++R)
            {
                Height += ArrayBoardRepeatY[R] * BoardTileHeight;
            }

            int CenterY = BoardTop + ((Height - BoardTileHeight) >> 1);
            int StepY = (Height - 40) / Count;
            float Center = 0.5f * (Count - 1f);
            int[] ArrayListY = new int[Count];
            for (int I = 0; I < Count; ++I)
            {
                ArrayListY[I] = (int)(CenterY - StepY * (Center - I));
            }

            return ArrayListY;
        }

        /// <summary>
        /// How dark the screen is from the menu's fades (FadeInMenu and FadeOutMenu of 40), 0 to 1.
        /// </summary>
        private float GetFade()
        {
            if (Mode == Modes.Opening)
            {
                return 1f - FadeFrame / (float)FadeFrames;
            }

            if (Mode == Modes.Closing)
            {
                return FadeFrame / (float)FadeFrames;
            }

            return 0f;
        }

        /// <summary>
        /// MenuMonsterBoxDraw: the forms in their order (the form's model in its clip between the window's back and its frame), the board, the
        /// windows, the status text and help, the effect, the hand, then the fade.
        /// </summary>
        public void Draw(CustomSpriteBatch g, GameTime gameTime, AlphaTestEffect ModelEffect)
        {
            if (!IsOpen)
            {
                return;
            }

            GraphicsDevice Device = g.GraphicsDevice;
            Interface.BeginMenu(g, false, Rectangle.Empty);
            Interface.FillBox(g, 0, 0, BrightSky2Interface.ScreenWidth, BrightSky2Interface.MenuHeight, Color.Black);
            DrawBackground(g);
            Painter.DrawForm(g, Layout.GetForm(BoxFormName), GetFormPosition(BoxFormName));
            Painter.DrawForm(g, Layout.GetForm(PolyBackFormName), GetFormPosition(PolyBackFormName));
            g.End();

            DrawModel(Device, gameTime, ModelEffect);

            Interface.BeginMenu(g, false, Rectangle.Empty);
            Painter.DrawForm(g, Layout.GetForm(PolyFrameFormName), GetFormPosition(PolyFrameFormName));
            Painter.DrawForm(g, Layout.GetForm(StatusFormName), GetFormPosition(StatusFormName));
            if (IsBoardShown)
            {
                DrawBoard(g);
            }

            Painter.DrawForm(g, Layout.GetForm(TitleFormName), GetFormPosition(TitleFormName));
            DrawStatusText(g);
            DrawHelp(g);
            g.End();

            if (IsCommandShown)
            {
                CommandWindow.Draw(g);
            }

            if (IsInfoShown)
            {
                InfoWindow.Draw(g);
            }

            AskWindow.Draw(g);
            DrawEffect(Device, gameTime, ModelEffect);

            Interface.BeginMenu(g, false, Rectangle.Empty);
            if (IsCursorShown && Mode == Modes.Normal)
            {
                DrawCursor(g);
            }

            float Fade = GetFade();
            if (Fade > 0f)
            {
                Interface.FillBox(g, 0, 0, BrightSky2Interface.ScreenWidth, BrightSky2Interface.MenuHeight, Color.Black * Fade);
            }

            g.End();
        }

        /// <summary>
        /// DrawMenuTilePattern: mosbg over the whole screen from the scroll's place.
        /// </summary>
        private void DrawBackground(CustomSpriteBatch g)
        {
            Rectangle Source;
            Texture2D Sheet = Painter.GetPicture(BackgroundSheetName, out Source);
            if (Sheet == null || Source.Width <= 0 || Source.Height <= 0)
            {
                return;
            }

            for (int X = BackgroundX; X <= BrightSky2Interface.ScreenWidth + 4; X += Source.Width)
            {
                for (int Y = BackgroundY - Source.Height; Y <= BrightSky2Interface.MenuHeight + 40; Y += Source.Height)
                {
                    g.Draw(Sheet, new Rectangle(X, Y, Source.Width, Source.Height), Source, BrightSkyInterface.GetAlpha(0x80));
                }
            }
        }

        /// <summary>
        /// The poly form: the form shown, posed, in mosclip10's clip, from the box's camera with the menu's projection of 800 over the 640 by
        /// 448 frame (as the item menu's lens).
        /// </summary>
        private void DrawModel(GraphicsDevice Device, GameTime gameTime, AlphaTestEffect ModelEffect)
        {
            if (ModelForm == null || ModelForm.Model == null || LoadPhase != LoadPhases.Shown || ModelCounter < ModelShowCounter || ModelAlpha <= 0f)
            {
                return;
            }

            Viewport View = Device.Viewport;
            float ScaleX = View.Width / (float)BrightSky2Interface.ScreenWidth;
            float ScaleY = View.Height / (float)BrightSky2Interface.MenuHeight;
            Vector2 ClipPlace = GetFormPosition(ClipFormName);
            Rectangle Clip = new Rectangle(View.X + (int)(ClipPlace.X * ScaleX), View.Y + (int)(ClipPlace.Y * ScaleY), (int)Math.Ceiling(GetClipWidth() * ScaleX),
                (int)Math.Ceiling(GetClipHeight() * ScaleY));
            Device.ScissorRectangle = Rectangle.Intersect(Clip, View.Bounds);
            Device.Clear(ClearOptions.DepthBuffer, Color.Black, 1f, 0);
            Device.BlendState = BlendState.AlphaBlend;
            Device.DepthStencilState = DepthStencilState.Default;
            Device.RasterizerState = ScissorState;
            if (ModelMotion != null)
            {
                ModelMotion.Pose(ModelForm.Model);
            }

            ModelForm.Model.SetColor(new Vector3(CharacterModel.FullIntensity));
            ModelForm.Model.SetUnlit();
            ModelForm.Model.Draw(Device, gameTime, ModelEffect, GetView(), GetProjection(), GetModelWorld(), ModelAlpha);
            Device.RasterizerState = RasterizerState.CullNone;
        }

        private int GetClipWidth()
        {
            Point Size;
            if (Layout.DicEtcByName.TryGetValue(ClipFormName, out Size))
            {
                return Size.X;
            }

            return 178;
        }

        private int GetClipHeight()
        {
            Point Size;
            if (Layout.DicEtcByName.TryGetValue(ClipFormName, out Size))
            {
                return Size.Y;
            }

            return 252;
        }

        private static Matrix GetView()
        {
            return Matrix.CreateLookAt(ModelCamera, ModelReference, Vector3.Up);
        }

        private static Matrix GetProjection()
        {
            return Matrix.CreatePerspective(MenuFrameWidth / MenuProjection, MenuFrameHeight / MenuProjection, 1f, 1000f);
        }

        /// <summary>
        /// MonsterScaleCheck: 5.8 over the body's height when it is more than 1 either way.
        /// </summary>
        private Matrix GetModelWorld()
        {
            float Scale = 1f;
            float Height = ModelForm.Character.Height;
            if (Math.Abs(Height) > 1f)
            {
                Scale = ModelHeight / Height;
            }

            return Matrix.CreateScale(Scale) * Matrix.CreateTranslation(ModelPosition);
        }

        /// <summary>
        /// The class change's effect, drawn once past its 20th frame, 1.5 times at the form's place moved -3.4, 10.2 and 18.
        /// </summary>
        private void DrawEffect(GraphicsDevice Device, GameTime gameTime, AlphaTestEffect ModelEffect)
        {
            if (!IsEffectShown || EffectFrame <= EffectStepFrame || EffectModel == null || EffectMotion == null)
            {
                return;
            }

            Device.Clear(ClearOptions.DepthBuffer, Color.Black, 1f, 0);
            Device.BlendState = BlendState.AlphaBlend;
            Device.DepthStencilState = DepthStencilState.Default;
            Device.RasterizerState = RasterizerState.CullNone;
            EffectMotion.Pose(EffectModel);
            EffectModel.SetColor(new Vector3(CharacterModel.FullIntensity));
            EffectModel.SetUnlit();
            Matrix EffectWorld = Matrix.CreateScale(EffectScale) * Matrix.CreateTranslation(ModelPosition + EffectOffset);
            EffectModel.Draw(Device, gameTime, ModelEffect, GetView(), GetProjection(), EffectWorld, 1f);
        }

        /// <summary>
        /// MenuWeaponBuildUpDraw in the monster mode: the board, its title, the class's form on the left and the choices on the right with the
        /// lines and the bar joining them, their names.
        /// </summary>
        private void DrawBoard(CustomSpriteBatch g)
        {
            Texture2D Sheet = Painter.GetSheet(BoardSheetName);
            if (Sheet == null)
            {
                return;
            }

            Color Neutral = BrightSkyInterface.GetAlpha(0x80);
            int Y = BoardTop;
            int Height = 0;
            for (int R = 0; R < ArrayBoardRepeatY.Length; ++R)
            {
                for (int N = 0; N < ArrayBoardRepeatY[R]; ++N)
                {
                    int X = BoardLeft;
                    for (int C = 0; C < ArrayBoardTileX.Length; ++C)
                    {
                        Rectangle Tile = new Rectangle(ArrayBoardTileX[C], ArrayBoardTileY[R], ArrayBoardTileWidth[C], BoardTileHeight);
                        for (int K = 0; K < ArrayBoardRepeatX[C]; ++K)
                        {
                            g.Draw(Sheet, new Rectangle(X, Y, Tile.Width, Tile.Height), Tile, Neutral);
                            X += Tile.Width;
                        }
                    }

                    Y += BoardTileHeight;
                    Height += BoardTileHeight;
                }
            }

            int[] ArrayListY = GetBoardListY();
            int Count = ArrayListY.Length;
            int NameY = ArrayListY[0] + (ArrayListY[Count - 1] - ArrayListY[0]) / 2;
            if (Count % 2 == 1)
            {
                NameY = ArrayListY[(Count - 1) / 2];
            }

            g.Draw(Sheet, new Rectangle(BoardTitleX, BoardTop + BoardTitleDrop, BoardTitleSource.Width, BoardTitleSource.Height), BoardTitleSource, Neutral);
            DrawNameBoard(g, Sheet, BoardNameX, NameY, BoardNameWidth, Neutral);
            for (int I = 0; I < ListClassChoice.Count; ++I)
            {
                DrawNameBoard(g, Sheet, BoardListX, ArrayListY[I], BoardNameWidth, Neutral);
            }

            Rectangle LineLeft = new Rectangle(0x9A, 0x7C, 4, 6);
            Rectangle LineMiddle = new Rectangle(0x9E, 0x7C, 4, 6);
            Rectangle LineRight = new Rectangle(0xA2, 0x7C, 4, 6);
            for (int I = 0; I < ListClassChoice.Count; ++I)
            {
                int LineY = ArrayListY[I] + 12;
                g.Draw(Sheet, new Rectangle(258, LineY, 4, 6), LineLeft, Neutral);
                g.Draw(Sheet, new Rectangle(0x106, LineY, BoardListX - 0x104, 6), LineMiddle, Neutral);
                g.Draw(Sheet, new Rectangle(BoardListX, LineY, 4, 6), LineRight, Neutral);
            }

            if (ListClassChoice.Count > 0)
            {
                int BarY = ArrayListY[0] + 14;
                int BarHeight = (Height - 40) / Count * (Count - 1);
                g.Draw(Sheet, new Rectangle(256, BarY, 6, 4), new Rectangle(0xA6, 0x76, 6, 4), Neutral);
                g.Draw(Sheet, new Rectangle(0x100, BarY + 4, 6, Math.Max(0, BarHeight - 4)), new Rectangle(0xA6, 0x7A, 6, 4), Neutral);
                g.Draw(Sheet, new Rectangle(256, BarY + BarHeight, 6, 4), new Rectangle(0xA6, 0x7E, 6, 4), Neutral);
            }

            int NameLineY = NameY + 12;
            int NameLineX = BoardNameX + BoardNameWidth;
            g.Draw(Sheet, new Rectangle(NameLineX, NameLineY, 4, 6), LineLeft, Neutral);
            g.Draw(Sheet, new Rectangle(NameLineX + 4, NameLineY, 0x100 - NameLineX, 6), LineMiddle, Neutral);
            g.Draw(Sheet, new Rectangle(256, NameLineY, 4, 6), LineRight, Neutral);

            Interface.Font.DrawText(g, Owner.GetFormName(ClassForm), BoardTextX, NameY + BoardTextDrop, 0x80, 0x80, 0x80, 0x80);
            for (int I = 0; I < ListClassChoice.Count; ++I)
            {
                Interface.Font.DrawText(g, Owner.GetFormName(ListClassChoice[I]), BoardListTextX, ArrayListY[I] + BoardTextDrop, 0x80, 0x80, 0x80, 0x80);
            }
        }

        /// <summary>
        /// BuildUpWeaponNameBoardDraw: a name's board, its ends 8 wide and its middle stretched.
        /// </summary>
        private static void DrawNameBoard(CustomSpriteBatch g, Texture2D Sheet, int X, int Y, int Width, Color Neutral)
        {
            g.Draw(Sheet, new Rectangle(X, Y, 8, 0x20), new Rectangle(0xAC, 0x76, 8, 0x20), Neutral);
            g.Draw(Sheet, new Rectangle(X + 8, Y, Width - 16, 0x20), new Rectangle(0xB4, 0x76, 4, 0x20), Neutral);
            g.Draw(Sheet, new Rectangle(X + Width - 8, Y, 8, 0x20), new Rectangle(0xB8, 0x76, 8, 0x20), Neutral);
        }

        /// <summary>
        /// msg7 (message 1200 at the status page's FUNCINFO places): the name and level centred, the title centred, the buttons' glyphs and the
        /// form's two attacks; it rides with the status page.
        /// </summary>
        private void DrawStatusText(CustomSpriteBatch g)
        {
            if (!IsStatusShown || StatusAlpha <= 0)
            {
                return;
            }

            Vector2 NamePlace = GetPartPlace(StatusFormName, NamePlaceName);
            Vector2 TitlePlace = GetPartPlace(StatusFormName, TitlePlaceName);
            Vector2 FirstButton = GetPartPlace(StatusFormName, FirstButtonPlaceName);
            Vector2 SecondButton = GetPartPlace(StatusFormName, SecondButtonPlaceName);
            Vector2 FirstAttack = GetPartPlace(StatusFormName, FirstAttackPlaceName);
            Vector2 SecondAttack = GetPartPlace(StatusFormName, SecondAttackPlaceName);
            Interface.Font.DrawText(g, StatusName, (int)NamePlace.X - Interface.Font.GetTextWidth(StatusName) / 2, (int)NamePlace.Y, 0x80, 0x80, 0x80, StatusAlpha);
            Interface.Font.DrawText(g, StatusTitle, (int)TitlePlace.X - Interface.Font.GetTextWidth(StatusTitle) / 2, (int)TitlePlace.Y, 0x80, 0x80, 0x80,
                StatusAlpha);
            DrawGlyph(g, FirstButtonGlyph, (int)FirstButton.X + ButtonGlyphOffset.X, (int)FirstButton.Y + ButtonGlyphOffset.Y + 1, StatusAlpha);
            DrawGlyph(g, SecondButtonGlyph, (int)SecondButton.X + ButtonGlyphOffset.X, (int)SecondButton.Y + ButtonGlyphOffset.Y + 1, StatusAlpha);
            Interface.Font.DrawText(g, StatusFirstAttack, (int)FirstAttack.X, (int)FirstAttack.Y, 0x80, 0x80, 0x80, StatusAlpha);
            Interface.Font.DrawText(g, StatusSecondAttack, (int)SecondAttack.X, (int)SecondAttack.Y, 0x80, 0x80, 0x80, StatusAlpha);
        }

        /// <summary>
        /// info_win: "[l1][r1]:View same type of monster" in a window of the fourth style at the status page's 説明 place, without outline.
        /// </summary>
        private void DrawHelp(CustomSpriteBatch g)
        {
            if (HelpAlpha <= 0)
            {
                return;
            }

            Vector2 HelpPlace = GetPartPlace(StatusFormName, HelpPlaceName);
            int TextWidth = L1Glyph.Width + R1Glyph.Width + Interface.Font.GetTextWidth(HelpText);
            Rectangle Place = new Rectangle((int)HelpPlace.X, (int)HelpPlace.Y, TextWidth + 26 + 22, MessageFont.LineHeight + 22 + 20);
            Window.DrawVersatile4(g, Place, 1f, HelpAlpha);
            int X = Place.X + 26;
            int Y = Place.Y + 22;
            int GlyphY = Y + ShoulderGlyphDrop + (MessageFont.LineHeight - L1Glyph.Height) / 2;
            DrawGlyph(g, L1Glyph, X, GlyphY, HelpAlpha);
            X += L1Glyph.Width;
            DrawGlyph(g, R1Glyph, X, GlyphY, HelpAlpha);
            X += R1Glyph.Width;
            Interface.Font.DrawPlainText(g, HelpText, X, Y, 0x6B, 0x6A, 0x68, HelpAlpha);
        }

        private void DrawGlyph(CustomSpriteBatch g, Rectangle Source, int X, int Y, int Alpha)
        {
            if (GaijiSheet == null)
            {
                return;
            }

            g.Draw(GaijiSheet, new Rectangle(X, Y, Source.Width, Source.Height), Source, BrightSkyInterface.GetAlpha(Alpha));
        }

        /// <summary>
        /// The menu's hand (mnmain), swaying as cursor0 of menu0.cfg says.
        /// </summary>
        private void DrawCursor(CustomSpriteBatch g)
        {
            Texture2D CursorSheet = Painter.GetSheet(CursorSheetName);
            if (CursorSheet == null)
            {
                return;
            }

            float X = CursorPosition.X;
            float Y = CursorPosition.Y;
            MenuForm CursorForm = Layout.GetForm(CursorFormName);
            MenuFormPart Hand = null;
            if (CursorForm != null)
            {
                Hand = CursorForm.GetPart(CursorPartName);
            }

            if (Hand != null)
            {
                X += Hand.X;
                Y += Hand.Y;
                if (Hand.SwayFramesX != 0)
                {
                    X = (int)(X + Hand.SwayX * (float)Math.Cos(MathHelper.Pi / Hand.SwayFramesX * Counter));
                }

                if (Hand.SwayFramesY != 0)
                {
                    Y = (int)(Y + Hand.SwayY * (float)Math.Sin(MathHelper.Pi / Hand.SwayFramesY * Counter));
                }
            }

            g.Draw(CursorSheet, new Rectangle((int)X + HandOffset, (int)Y + HandOffset, HandSource.Width, HandSource.Height), HandSource,
                BrightSkyInterface.GetAlpha(0x80));
        }
    }
}
