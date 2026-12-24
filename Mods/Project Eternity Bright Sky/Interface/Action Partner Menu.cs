using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The partner menu of the dungeon (CMenuChrCngMenu opened as MENU_OPEN_CHARA_CHANGE_DUNGEON), drawn from its own script (chrchg.cfg) and
    /// pictures (chr_bg, chr0): the board with a face for each character (Max, Monica, the Ridepod, the monster and a townsperson), the names of
    /// the party bobbing under the cursor, their life gauges, the ring of stars round the character on the floor (MenuCharaChangeStarDraw), the
    /// selected character's description in the window of msg0 (allmenu.mes 400 to 404) and the hand pointing at the selection. Confirm on a
    /// partner asks "Switch to ...?" with Yes and No; Yes switches to that partner once the menu closes. The Ridepod (number 2) takes the
    /// floor as a partner; the monster and the townspeople are not in the party here, so choosing them is refused, as it is in the game
    /// without them.
    /// </summary>
    public class ActionPartnerMenu
    {
        public enum MenuResults { None, Cursor, Refused, Decide, Closed, NextAlly, MonsterBox }

        private enum MenuSteps { Opening, Select, Confirm, Changing, Closing }

        public const int CharacterCount = 4;
        public const int SelectMonster = 3;
        public const int SelectTownsperson = 4;
        private const int SelectCount = 5;
        private const int DirectionCount = 8;
        private const int GaugeCount = 3;
        private const float GaugeWidth = 66f;

        private const string FormName = "chr_bg";
        private const string MessageFormName = "msg0";
        private const string CursorFormName = "cursor0";
        private const string CursorPartName = "cursor0";
        private const string MessageInAction = "中へ";
        private const string FaceSheetName = "chr0";
        private const string BackgroundSheetName = "chr_bg";
        private const string StarSheetName = "menueff0";
        private const string CursorSheetName = "mnmain";

        /// <summary>
        /// CalcTex: the board 512 left of the main frame, which MenuMainFrameModeSet(MENU_MAIN_FRAME_LEAVE_RIGHT) has stepped to its end (its
        /// lens at 860, its left 350 before it).
        /// </summary>
        private const float FormX = 860f - LensShift;
        private const float LensShift = 350f + 512f;

        /// <summary>
        /// MenuCharaChangeInit: FadeOutMenu(0x1E) before INI0 lets the keys in; the cancel's FadeOutMenu(40) before the menu closes, and the
        /// FadeIn(40) of the dungeon once it has.
        /// </summary>
        private const int OpenFrames = 0x1E;
        private const int CloseFrames = 40;
        private const int FadeInFrames = 40;

        /// <summary>
        /// CheckChrChange: the load of the partner (CHR_CNG_PHASE_LOAD, then ENTER) before the menu ends.
        /// </summary>
        private const int ChangeFrames = 2;

        /// <summary>
        /// MenuDCMsg[0]: the description of the selection (0x190 + select), "???" for one not in the party (0x194), and the question of
        /// CHR_CNG_ACTION_ASK_CHANGE (msgtbl1).
        /// </summary>
        private const int DescriptionMessage = 0x190;
        private const int OutOfPartyMessage = 0x194;
        private static readonly int[] ArrayAskMessage = { 410, 411, 412, 413 };

        /// <summary>
        /// MsgPreset(MENU_SCRIPT_MES_SYSTEM): the window of the fourth style, 272 by 102, its text 16 in and down.
        /// </summary>
        private const int DescriptionWidth = 272;
        private const int DescriptionHeight = 102;
        private const int DescriptionTextOffset = 16;

        /// <summary>
        /// ClsMes's default text colour (0x80686A6B) and line height.
        /// </summary>
        private const int TextRed = 0x6B;
        private const int TextGreen = 0x6A;
        private const int TextBlue = 0x68;

        /// <summary>
        /// The question's window (MES_SCRIPT_MES_YESNO at bubble place 5): it opens by 0.1 a frame and its form's alpha rises by 18
        /// (FRM_CALCRGBA "msg4",3,18,128).
        /// </summary>
        private const float AskFadeStep = 0.1f;
        private const int AskAlphaStep = 18;
        private const int AskCursorOffset = 20;

        /// <summary>
        /// nextIDtbl: the selection the cursor moves to from each selection, for the eight directions from up, clockwise.
        /// </summary>
        private static readonly int[] ArrayNextSelect =
        {
            0, 0, 2, 2, 2, 1, 1, 0,
            3, 0, 0, 1, 4, 4, 3, 3,
            0, 0, 2, 2, 2, 2, 0, 0,
            3, 3, 1, 1, 1, 3, 3, 3,
            1, 1, 1, 1, 4, 4, 4, 4,
        };

        /// <summary>
        /// cursor_revtbl: the hand points from the right at Max's face.
        /// </summary>
        private static readonly bool[] ArrayIsCursorReversed = { true, false, false, false, false };

        /// <summary>
        /// menu_long_hand: the hand of mnmain MenuCursorDraw puts at the cursor, 3 lower and to the right.
        /// </summary>
        private static readonly Rectangle HandSource = new Rectangle(62, 1, 40, 24);
        private const int HandOffset = 3;
        private const float CursorMoveRate = 2f;

        /// <summary>
        /// CalcTex: the selected name bobs 8 over a wave of this step, its shadow 3 lower and to the right.
        /// </summary>
        private const float NameWaveStep = 0.0581776425f;
        private const float NameBob = 8f;
        private const float NameShadowOffset = 3f;

        /// <summary>
        /// The ring (MenuCharaChangeStarDraw and CalcTex): its alpha rises or falls by 14, it turns by star_angle's step (and faster while it
        /// fades), its circles sway by star_wave and pulse by star_pulse; it is drawn 480 / 416 taller than wide. Half the sparkles are used,
        /// each pass of the two halves of the ring going over the same ones.
        /// </summary>
        private const int StarCount = 128;
        private const int StarSpawnPerHalf = 2;
        private const float StarAlphaStep = 14f;
        private const float StarAlphaMaximum = 128f;
        private const float StarAngleStep = 0.06283186f;
        private const float StarFadeAngleStep = 0.06829549f;
        private const float StarWaveStep = 0.07853982f;
        private const float StarPulseStep = 0.02617994f;
        private const float StarSpawnAngleBack = 0.06981317f;
        private const float StarDecay = 1.7f;
        private const float RingStretch = 1.1538461f;
        private const float WakuSizeRate = 0.546875f;
        private const float WakuAngleBack = 0.15707964f;
        private static readonly Rectangle RingSource = new Rectangle(0x13F, 0xC0, 0x40, 0x40);
        private static readonly Rectangle WakuSource = new Rectangle(0x121, 0xE1, 0x1E, 0x1E);
        private static readonly Rectangle StarSource = new Rectangle(0, 0x20, 8, 8);

        private readonly BrightSky2Interface Interface;
        private readonly MenuLayout Layout;
        private readonly MenuFormPainter Painter;
        private readonly MenuMessageBank Messages;
        private readonly MessageWindow Window;
        private readonly Random StarRandom;
        private readonly bool[] ArrayIsMember;
        private readonly bool[] ArrayIsSealed;
        private readonly int[] ArrayLife;
        private readonly int[] ArrayMaximumLife;
        private readonly float[] ArrayStarX;
        private readonly float[] ArrayStarY;
        private readonly float[] ArrayStarAlpha;

        private MenuSteps Step;
        private int StepFrames;
        private int Select;
        private int RingSelect;
        private int ActiveNumber;
        private int Counter;
        private Vector2 FormPosition;
        private Vector2 MessagePosition;
        private bool IsMessageIn;
        private Vector2 CursorPosition;
        private float NameWave;
        private float StarX;
        private float StarY;
        private float StarSize;
        private float StarAlpha;
        private float StarAngle;
        private float StarWave;
        private float StarPulse;
        private int StarFade;
        private bool IsStarSpawning;
        private float AskFade;
        private int AskAlpha;
        private int AskCursor;
        private Vector2 AskCursorPosition;
        private int AskCursorTime;
        private int FadeInLeft;

        public bool IsOpen;

        /// <summary>
        /// The number of the character the menu switched to once it closed, or -1.
        /// </summary>
        public int ChosenNumber;

        /// <summary>
        /// Opened from the main menu, which it goes back to at once when nothing was chosen.
        /// </summary>
        public bool IsFromMenu;

        /// <summary>
        /// The townsperson with the party, shown on the townsperson's face in place of the game's "???": its name and ability points, empty
        /// for none.
        /// </summary>
        public string AllyText;

        public ActionPartnerMenu(GraphicsDevice Device, BrightSky2Interface Interface, List<string> ListLoadError)
        {
            this.Interface = Interface;
            Layout = new MenuLayout();
            Painter = new MenuFormPainter(Interface, Layout);
            StarRandom = new Random();
            ArrayIsMember = new bool[CharacterCount];
            ArrayIsSealed = new bool[CharacterCount];
            AllyText = string.Empty;
            ArrayLife = new int[CharacterCount];
            ArrayMaximumLife = new int[CharacterCount];
            ArrayStarX = new float[StarCount];
            ArrayStarY = new float[StarCount];
            ArrayStarAlpha = new float[StarCount];

            string[] ArrayScript = { BrightSky2Content.CommonMenuScriptName, BrightSky2Content.PartnerMenuScriptName };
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

            string[] ArraySheet = { BackgroundSheetName, FaceSheetName, StarSheetName, CursorSheetName };
            foreach (string SheetName in ArraySheet)
            {
                Painter.AddSheet(SheetName, BrightSky2Interface.LoadSheet(Device, BrightSky2Content.GetTexturePath(BrightSky2Content.MenuTextureFolder, SheetName),
                    ListLoadError));
            }

            string FacePath = BrightSky2Content.GetTexturePath(BrightSky2Content.MenuTextureFolder, FaceSheetName);
            if (File.Exists(FacePath))
            {
                Painter.AddDarkenedSheet(FaceSheetName, LoadDarkenedSheet(Device, FacePath));
            }

            Texture2D WindowSheet = BrightSky2Interface.LoadSheet(Device, BrightSky2Content.GetTexturePath(BrightSky2Content.InterfaceTextureFolder,
                BrightSky2Content.WindowPicture), ListLoadError);
            Window = new MessageWindow(Interface, WindowSheet);
            Messages = new MenuMessageBank(BrightSky2Content.DataPath + BrightSky2Content.MenuDataFolder + BrightSky2Content.MenuMessageName, Interface.Font,
                false, ListLoadError);
            IsOpen = false;
            ChosenNumber = -1;
            FadeInLeft = 0;
        }

        /// <summary>
        /// EnterDataMenu's copy of chr0's palette, each colour by its brightness band of 8 (1 to 32) turned to 7.75, 5.625 and 4.6875 times the
        /// band, its alpha kept: the faces of the party who cannot be switched to.
        /// </summary>
        private static Texture2D LoadDarkenedSheet(GraphicsDevice Device, string SheetPath)
        {
            FileStream SheetStream = new FileStream(SheetPath, FileMode.Open, FileAccess.Read);
            Texture2D Sheet = Texture2D.FromStream(Device, SheetStream);
            SheetStream.Close();

            Color[] ArrayTexel = new Color[Sheet.Width * Sheet.Height];
            Sheet.GetData(ArrayTexel);
            for (int T = 0; T < ArrayTexel.Length; ++T)
            {
                int Luminance = (ArrayTexel[T].R + ArrayTexel[T].G + ArrayTexel[T].B) / 3;
                int Band = Math.Min(32, Luminance / 8 + 1);
                ArrayTexel[T] = Color.FromNonPremultiplied((int)(7.75f * Band), (int)(5.625f * Band), (int)(4.6875f * Band), ArrayTexel[T].A);
            }

            Sheet.SetData(ArrayTexel);
            return Sheet;
        }

        /// <summary>
        /// A character the party has (by its number: 0 Max, 1 Monica, 2 the Ridepod), with its life, before the menu opens.
        /// </summary>
        public void SetMember(int Number, int Life, int MaximumLife)
        {
            if (Number < 0 || Number >= CharacterCount)
            {
                return;
            }

            ArrayIsMember[Number] = true;
            ArrayLife[Number] = Life;
            ArrayMaximumLife[Number] = MaximumLife;
        }

        /// <summary>
        /// Whether the seal of the floor keeps the character out.
        /// </summary>
        public void SetSealed(int Number, bool IsSealed)
        {
            ArrayIsSealed[Number] = IsSealed;
        }

        public void ClearMembers()
        {
            for (int C = 0; C < CharacterCount; ++C)
            {
                ArrayIsMember[C] = false;
                ArrayLife[C] = 0;
                ArrayMaximumLife[C] = 0;
            }
        }

        /// <summary>
        /// MenuCharaChangeInit and EnterDataMenu for the dungeon: the cursor and the ring on the character on the floor, the faces of those not in
        /// the party hidden behind their backs, their gauges taken off (the OFFLIFE scripts) and the description window out of sight until the
        /// screen behind has faded (INI0).
        /// </summary>
        /// <summary>
        /// The page follows the main frame's lens, while it leaves to the right and while it comes back.
        /// </summary>
        public void SetLens(float LensX)
        {
            FormPosition.X = LensX - LensShift;
        }

        public void Open(int ActiveNumber)
        {
            this.ActiveNumber = ActiveNumber;
            IsOpen = true;
            ChosenNumber = -1;
            FadeInLeft = 0;
            Step = MenuSteps.Opening;
            StepFrames = 0;
            Select = ActiveNumber;
            RingSelect = ActiveNumber;
            Counter = 0;
            NameWave = 0f;
            AskFade = 0f;
            AskAlpha = 0;
            AskCursor = 0;
            AskCursorTime = 0;
            IsMessageIn = false;
            MessagePosition = GetFormStart(MessageFormName);
            FormPosition = new Vector2(FormX, GetFormStart(FormName).Y);
            InitStars();
            SetParts();
            CursorPosition = GetCursorTarget();
        }

        private Vector2 GetFormStart(string Name)
        {
            MenuForm ActiveForm = Layout.GetForm(Name);
            if (ActiveForm == null)
            {
                return Vector2.Zero;
            }

            return ActiveForm.StartPosition;
        }

        /// <summary>
        /// InitStarInfo: no sparkle, the ring unseen.
        /// </summary>
        private void InitStars()
        {
            StarFade = -1;
            IsStarSpawning = false;
            StarX = 0f;
            StarY = 0f;
            StarSize = 0f;
            StarAngle = 0f;
            StarAlpha = 0f;
            StarWave = 0f;
            StarPulse = 0f;
            for (int S = 0; S < StarCount; ++S)
            {
                ArrayStarAlpha[S] = 0f;
            }
        }

        /// <summary>
        /// EnterDataMenu's face flags, INIT_FORM and UpdataLife: the board's numbers and gauges and the parts the menu hides.
        /// </summary>
        private void SetParts()
        {
            Painter.ListHiddenPart.Clear();
            Painter.DicNumberByPart.Clear();
            Painter.DicWidthByPart.Clear();
            Painter.DicPlaceByPart.Clear();
            Painter.ListHiddenPart.Add("fc4namesh2");
            Painter.ListHiddenPart.Add("fc4name2");

            for (int C = 0; C < CharacterCount; ++C)
            {
                if (ArrayIsMember[C])
                {
                    Painter.ListHiddenPart.Add("clut" + C);
                    Painter.ListHiddenPart.Add("clut0" + C);
                }
                else
                {
                    Painter.ListHiddenPart.Add("fc" + C);
                }
            }

            for (int G = 0; G < GaugeCount; ++G)
            {
                if (!ArrayIsMember[G])
                {
                    string[] ArrayOffLife = { "hpbg", "hpfill", "hpbar", "slu", "hp_now", "hp_max" };
                    foreach (string PartName in ArrayOffLife)
                    {
                        Painter.ListHiddenPart.Add(PartName + G);
                    }

                    continue;
                }

                Painter.DicNumberByPart["hp_now" + G] = ArrayLife[G];
                Painter.DicNumberByPart["hp_max" + G] = ArrayMaximumLife[G];
                float Rate = 0f;
                if (ArrayMaximumLife[G] > 0)
                {
                    Rate = MathHelper.Clamp(ArrayLife[G] / (float)ArrayMaximumLife[G], 0f, 1f);
                }

                Painter.DicWidthByPart["hpfill" + G] = (int)Math.Ceiling(GaugeWidth * Rate);
            }
        }

        /// <summary>
        /// The eight directions of CheckSelectKey from the arrows held (up, then clockwise), or -1.
        /// </summary>
        public static int GetDirection(bool IsUpHeld, bool IsDownHeld, bool IsLeftHeld, bool IsRightHeld)
        {
            int Direction = -1;
            if (IsUpHeld)
            {
                Direction = 0;
            }

            if (IsUpHeld && IsRightHeld)
            {
                Direction = 1;
            }

            if (IsRightHeld)
            {
                Direction = 2;
            }

            if (IsDownHeld && IsRightHeld)
            {
                Direction = 3;
            }

            if (IsDownHeld)
            {
                Direction = 4;
            }

            if (IsDownHeld && IsLeftHeld)
            {
                Direction = 5;
            }

            if (IsLeftHeld)
            {
                Direction = 6;
            }

            if (IsUpHeld && IsLeftHeld)
            {
                Direction = 7;
            }

            return Direction;
        }

        /// <summary>
        /// One frame of the menu (MenuLocalLoop): the keys (KeyChangeMain), the cursor toward its face, the names and the ring (CalcTex), the
        /// windows. Direction is a GetDirection pressed this frame or -1; Left and Right move the Yes and No cursor.
        /// </summary>
        public MenuResults Update(int Direction, bool IsLeftPressed, bool IsRightPressed, bool IsConfirmPressed, bool IsCancelPressed)
        {
            ++Counter;
            ++StepFrames;
            MenuResults Result = MenuResults.None;

            switch (Step)
            {
                case MenuSteps.Opening:
                    if (StepFrames >= OpenFrames)
                    {
                        Step = MenuSteps.Select;
                        StarFade = 0;
                        IsStarSpawning = true;
                        IsMessageIn = true;
                        CursorPosition = GetCursorTarget();
                    }
                    break;

                case MenuSteps.Select:
                    Result = UpdateSelect(Direction, IsConfirmPressed, IsCancelPressed);
                    break;

                case MenuSteps.Confirm:
                    Result = UpdateConfirm(IsLeftPressed, IsRightPressed, IsConfirmPressed, IsCancelPressed);
                    break;

                case MenuSteps.Changing:
                    if (StepFrames >= ChangeFrames)
                    {
                        ChosenNumber = Select;
                        return CloseMenu();
                    }
                    break;

                case MenuSteps.Closing:
                    if (StepFrames >= CloseFrames)
                    {
                        return CloseMenu();
                    }
                    break;
            }

            CursorPosition += (GetCursorTarget() - CursorPosition) / CursorMoveRate;
            if (IsMessageIn)
            {
                MessagePosition = Slide(MessageFormName, MessagePosition, MessageInAction);
            }

            StepNames();
            StepStars();
            StepAsk();
            return Result;
        }

        /// <summary>
        /// MOS_SELECT_ACTION_TRANSFORM: the monster box closes the menu with Monica's form chosen, as a change of character does.
        /// </summary>
        public void ChooseMonster()
        {
            Select = SelectMonster;
            RingSelect = SelectMonster;
            Step = MenuSteps.Changing;
            StepFrames = 0;
        }

        private MenuResults CloseMenu()
        {
            IsOpen = false;
            FadeInLeft = FadeInFrames;
            return MenuResults.Closed;
        }

        /// <summary>
        /// CHR_CNG_STEP_SELECT for the dungeon: the arrows move the cursor by nextIDtbl; Confirm on the monster opens the monster box
        /// (CHR_CNG_ACTION_MONSTER_BOX, refused when the party has no form), on the townsperson it gives NextAlly (the mod's stand-in for the town, where the game's townspeople join: the next one joins the party), on
        /// Max or Monica it asks (CHR_CNG_ACTION_ASK_CHANGE); Cancel closes once the character on the floor has life (FadeOutMenu(40)).
        /// </summary>
        private MenuResults UpdateSelect(int Direction, bool IsConfirmPressed, bool IsCancelPressed)
        {
            MenuResults Result = MenuResults.None;
            if (Direction >= 0)
            {
                int Next = ArrayNextSelect[Select * DirectionCount + Direction];
                if (Next != Select)
                {
                    Select = Next;
                    Result = MenuResults.Cursor;
                }
            }

            if (IsConfirmPressed)
            {
                if (Select == SelectTownsperson)
                {
                    return MenuResults.NextAlly;
                }

                if (Select == SelectMonster)
                {
                    if (!ArrayIsMember[SelectMonster])
                    {
                        return MenuResults.Refused;
                    }

                    return MenuResults.MonsterBox;
                }

                return Ask();
            }

            if (IsCancelPressed)
            {
                if (IsFromMenu)
                {
                    IsOpen = false;
                    return MenuResults.Closed;
                }

                if (ArrayLife[ActiveNumber] >= 1)
                {
                    Step = MenuSteps.Closing;
                    StepFrames = 0;
                }

                return MenuResults.Refused;
            }

            return Result;
        }

        /// <summary>
        /// CHR_CNG_ACTION_ASK_CHANGE: refused for the character on the floor, one not in the party, one without life or one the floor's seal keeps out; otherwise the question
        /// (キャラチェンジ確認) with the cursor on Yes.
        /// </summary>
        private MenuResults Ask()
        {
            if (Select == ActiveNumber || !ArrayIsMember[Select] || ArrayLife[Select] <= 0 || ArrayIsSealed[Select])
            {
                return MenuResults.Refused;
            }

            Step = MenuSteps.Confirm;
            StepFrames = 0;
            AskFade = 0f;
            AskAlpha = 0;
            AskCursor = 0;
            AskCursorTime = 0;
            return MenuResults.Decide;
        }

        /// <summary>
        /// CHR_CNG_PAGE_CONFIRM: Left and Right between Yes and No; Confirm on Yes switches (CHR_CNG_ACTION_CHANGE: the ring moves to the
        /// partner, SE 1), on No or Cancel goes back (CHANGE_CANCEL).
        /// </summary>
        private MenuResults UpdateConfirm(bool IsLeftPressed, bool IsRightPressed, bool IsConfirmPressed, bool IsCancelPressed)
        {
            MenuResults Result = MenuResults.None;
            int OldCursor = AskCursor;
            if (IsLeftPressed)
            {
                AskCursor = Math.Max(0, AskCursor - 1);
            }

            if (IsRightPressed)
            {
                AskCursor = Math.Min(1, AskCursor + 1);
            }

            if (OldCursor != AskCursor)
            {
                Result = MenuResults.Cursor;
            }

            if (IsConfirmPressed && AskCursor == 0)
            {
                Step = MenuSteps.Changing;
                StepFrames = 0;
                RingSelect = Select;
                return MenuResults.Decide;
            }

            if (IsConfirmPressed || IsCancelPressed)
            {
                Step = MenuSteps.Select;
                StepFrames = 0;
                return MenuResults.Refused;
            }

            return Result;
        }

        /// <summary>
        /// CalcMenu1 toward the form's FORM_ACTDEF place: a share 1 / rate of what is left each frame.
        /// </summary>
        private Vector2 Slide(string Name, Vector2 Position, string ActionName)
        {
            MenuForm ActiveForm = Layout.GetForm(Name);
            Vector4 Action;
            if (ActiveForm == null || !ActiveForm.DicActionByName.TryGetValue(ActionName, out Action))
            {
                return Position;
            }

            Vector2 Next = Position;
            Next.X += (Action.X - Position.X) / Math.Max(1f, Action.Z);
            Next.Y += (Action.Y - Position.Y) / Math.Max(1f, Action.W);
            return Next;
        }

        /// <summary>
        /// MenuLocalLoop: the selection's cur FUNCINFO of the board.
        /// </summary>
        private Vector2 GetCursorTarget()
        {
            MenuForm Board = Layout.GetForm(FormName);
            if (Board == null)
            {
                return FormPosition;
            }

            MenuFormPart Place = Board.GetPart("cur" + Select);
            if (Place == null)
            {
                return FormPosition;
            }

            return FormPosition + new Vector2(Place.X, Place.Y);
        }

        /// <summary>
        /// CalcTex: the names of the party at their namep places, the selected one bobbing with its shadow under it.
        /// </summary>
        private void StepNames()
        {
            for (int C = 0; C < CharacterCount; ++C)
            {
                string NamePart = "fc" + C + "name";
                string ShadowPart = NamePart + "sh";
                Painter.ListHiddenPart.Remove(NamePart);
                Painter.ListHiddenPart.Remove(ShadowPart);
                if (!ArrayIsMember[C])
                {
                    Painter.ListHiddenPart.Add(NamePart);
                    Painter.ListHiddenPart.Add(ShadowPart);
                    continue;
                }

                Point Place;
                if (!Layout.DicEtcByName.TryGetValue("namep" + C, out Place))
                {
                    continue;
                }

                Vector2 NamePlace = new Vector2(Place.X, Place.Y);
                if (C == Select)
                {
                    NamePlace.Y += NameBob * (float)Math.Sin(NameWave);
                    Painter.DicPlaceByPart[ShadowPart] = NamePlace + new Vector2(NameShadowOffset, NameShadowOffset);
                }
                else
                {
                    Painter.ListHiddenPart.Add(ShadowPart);
                }

                Painter.DicPlaceByPart[NamePart] = NamePlace;
            }

            NameWave += NameWaveStep;
            if (!(NameWave < MathHelper.Pi))
            {
                NameWave -= MathHelper.TwoPi;
            }
        }

        /// <summary>
        /// CalcTex's ring: on the face of the character it marks (last_select), its alpha toward 128 while shown and toward 0 once the menu
        /// closes, the sparkles of its two halves fading by 1.7 for each pass and two new ones a pass at the ring's edge (all that are out while
        /// star_spawn holds).
        /// </summary>
        private void StepStars()
        {
            bool IsClosing = Step == MenuSteps.Closing;
            MenuForm Board = Layout.GetForm(FormName);
            MenuFormPart Ring = null;
            if (Board != null)
            {
                Ring = Board.GetPart("fc" + RingSelect);
            }

            if (Ring != null && (IsStarSpawning || StarFade == 0 || IsClosing))
            {
                StarX = FormPosition.X + Ring.X;
                StarY = FormPosition.Y + Ring.Y;
                if (StarFade == 0)
                {
                    StarSize = Painter.GetPartWidth(Ring);
                }
            }

            if (StarFade == 0)
            {
                StarAlpha = Math.Min(StarAlphaMaximum, StarAlpha + StarAlphaStep);
            }
            else if (StarFade == 1)
            {
                StarAngle += StarFadeAngleStep;
                StarAlpha = Math.Max(0f, StarAlpha - StarAlphaStep);
                if (StarAlpha <= 0f)
                {
                    StarFade = 0;
                }
            }

            StarWave += StarWaveStep;
            if (!(StarWave < MathHelper.TwoPi))
            {
                StarWave -= MathHelper.TwoPi;
            }

            StarPulse += StarPulseStep;
            if (!(StarPulse < MathHelper.TwoPi))
            {
                StarPulse -= MathHelper.TwoPi;
            }

            StarAngle += StarAngleStep;
            if (!(StarAngle < MathHelper.Pi))
            {
                StarAngle -= MathHelper.TwoPi;
            }

            if (IsClosing)
            {
                StarFade = 1;
            }

            float Center = 0.5f * StarSize - 2f;
            float Radius = 0.5625f * StarSize;
            float Angle = StarAngle - StarSpawnAngleBack;
            for (int H = 0; H < 2; ++H)
            {
                int SpawnLeft = StarSpawnPerHalf;
                for (int S = 0; S < StarCount; ++S)
                {
                    if (ArrayStarAlpha[S] > 0f)
                    {
                        ArrayStarAlpha[S] -= StarDecay;
                    }
                    else if ((SpawnLeft > 0 && !IsClosing) || IsStarSpawning)
                    {
                        float Spread = Radius * (0.95f + 0.1f * (float)Math.Sin(StarRandom.NextDouble() * MathHelper.TwoPi));
                        ArrayStarX[S] = Center + Spread * (float)Math.Cos(Angle);
                        ArrayStarY[S] = Center + Spread * (float)Math.Sin(Angle);
                        ArrayStarAlpha[S] = StarAlpha * (1.05f + 0.2f * (float)Math.Cos(StarRandom.NextDouble() * MathHelper.Pi));
                        --SpawnLeft;
                    }

                    if (IsClosing)
                    {
                        ArrayStarAlpha[S] -= StarAlphaStep;
                    }
                }

                Angle += MathHelper.Pi;
            }
        }

        /// <summary>
        /// The question's window opening by 0.1 a frame with its alpha, and its hand (StepSelectCursor) halving the way to its choice, 20 left
        /// of it.
        /// </summary>
        private void StepAsk()
        {
            if (Step != MenuSteps.Confirm)
            {
                return;
            }

            AskFade = Math.Min(1f, AskFade + AskFadeStep);
            AskAlpha = Math.Min(128, AskAlpha + AskAlphaStep);

            Point Choice = MessageWindow.GetChoicePlace(MessageWindow.GetScaled(GetAskWindow(), AskFade), AskCursor);
            Vector2 Goal = new Vector2(Choice.X - AskCursorOffset, Choice.Y);
            if (AskCursorTime <= 0)
            {
                AskCursorPosition = Goal;
                AskCursorTime = 1;
                return;
            }

            AskCursorPosition = new Vector2((int)(AskCursorPosition.X + Goal.X) / 2, (int)(AskCursorPosition.Y + Goal.Y) / 2);
            ++AskCursorTime;
        }

        /// <summary>
        /// The dungeon's FadeIn(40) once the menu has closed: how dark the screen still is, 0 to 1. Each call is one frame.
        /// </summary>
        public float StepFadeIn()
        {
            if (FadeInLeft <= 0)
            {
                return 0f;
            }

            float Shade = FadeInLeft / (float)FadeInFrames;
            --FadeInLeft;
            return Shade;
        }

        /// <summary>
        /// The menu over the dungeon: the board with the faces, names and gauges, the ring, the description, the question and the hand.
        /// </summary>
        public void Draw(CustomSpriteBatch g)
        {
            Interface.BeginMenu(g, false, Rectangle.Empty);
            Interface.FillBox(g, 0, 0, BrightSky2Interface.ScreenWidth, BrightSky2Interface.MenuHeight, Color.Black);
            g.End();
            DrawPage(g);
            DrawFront(g);
        }

        /// <summary>
        /// The faces on their back alone.
        /// </summary>
        public void DrawPage(CustomSpriteBatch g)
        {
            Interface.BeginMenu(g, false, Rectangle.Empty);
            Painter.DrawForm(g, Layout.GetForm(FormName), FormPosition);
            g.End();
        }

        /// <summary>
        /// The ring, the description and the questions over the faces.
        /// </summary>
        public void DrawFront(CustomSpriteBatch g)
        {
            DrawRing(g);

            Interface.BeginMenu(g, false, Rectangle.Empty);
            DrawDescription(g);
            if (Step == MenuSteps.Select || Step == MenuSteps.Closing)
            {
                DrawCursor(g);
            }

            if (Step == MenuSteps.Confirm)
            {
                DrawAsk(g);
            }

            g.End();
        }

        /// <summary>
        /// MenuCharaChangeStarDraw, added to what is under it: the ring of chr0 turned by star_angle round the face's middle, the two pairs of
        /// circles opposite each other (the outer one of each pulsing), then the sparkles of menueff0.
        /// </summary>
        private void DrawRing(CustomSpriteBatch g)
        {
            Texture2D FaceSheet = Painter.GetSheet(FaceSheetName);
            if (FaceSheet == null || (StarAlpha <= 0f && !HasStars()))
            {
                return;
            }

            float Offset = StarSize / 2f - 2f;
            Vector2 Center = new Vector2(StarX + Offset, StarY + RingStretch * Offset);
            Viewport View = g.GraphicsDevice.Viewport;
            Matrix Stretch = Matrix.CreateTranslation(-Center.X, -Center.Y, 0f) * Matrix.CreateScale(1f, RingStretch, 1f)
                * Matrix.CreateTranslation(Center.X, Center.Y, 0f) * BrightSky2Interface.GetMenuMatrix(View);
            g.Begin(SpriteSortMode.Deferred, BlendState.Additive, SamplerState.LinearClamp, null, null, null, Stretch);
            DrawTurnedSquare(g, FaceSheet, new Vector2(Center.X + 1f, Center.Y), StarSize, RingSource, StarAngle, (int)StarAlpha);
            g.End();

            g.Begin(SpriteSortMode.Deferred, BlendState.Additive, SamplerState.LinearClamp, null, null, null, BrightSky2Interface.GetMenuMatrix(View));
            float WakuSize = WakuSizeRate * StarSize;
            float Wave = StarWave;
            float Angle = StarAngle + MathHelper.TwoPi - WakuAngleBack;
            float PulseAlpha = 0.5f * StarAlpha * Math.Abs((float)Math.Sin(StarPulse));
            for (int W = 0; W < 2; ++W)
            {
                float Circle = 60f + 3f * (float)Math.Sin(Wave);
                float X = WakuSize * (float)Math.Cos(Angle);
                float Y = WakuSize * (float)Math.Sin(Angle);
                DrawTurnedSquare(g, FaceSheet, GetWakuCenter(Center, X, Y, Circle), WakuSize / 2f, WakuSource, Wave, (int)StarAlpha);
                DrawTurnedSquare(g, FaceSheet, GetWakuCenter(Center, X, Y, Circle * 1.4f), WakuSize / 2f, WakuSource, Wave, (int)PulseAlpha);
                Angle += MathHelper.Pi;
                Wave += MathHelper.Pi;
            }

            Texture2D StarSheet = Painter.GetSheet(StarSheetName);
            if (StarSheet != null)
            {
                for (int S = 0; S < StarCount; ++S)
                {
                    if (ArrayStarAlpha[S] > 0f)
                    {
                        Rectangle Place = new Rectangle((int)(ArrayStarX[S] + StarX), (int)(ArrayStarY[S] + StarY), StarSource.Width, StarSource.Height);
                        g.Draw(StarSheet, Place, StarSource, BrightSkyInterface.GetAlpha((int)ArrayStarAlpha[S]));
                    }
                }
            }

            g.End();
        }

        private bool HasStars()
        {
            for (int S = 0; S < StarCount; ++S)
            {
                if (ArrayStarAlpha[S] > 0f)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// DrawWakuCircle's middle: the circle's box of Circle across, Y stretched like the ring and 6 lower.
        /// </summary>
        private static Vector2 GetWakuCenter(Vector2 RingCenter, float X, float Y, float Circle)
        {
            float Left = RingCenter.X + X - 0.5f * Circle;
            float Top = 6f + RingCenter.Y + RingStretch * (Y - 0.5f * Circle);
            return new Vector2(Left + Circle / 2f, Top + Circle / 2f);
        }

        /// <summary>
        /// A triangle fan of four corners Reach from Center, the first (the picture's top left) at Angle and each next a quarter turn on: a
        /// square Reach times the square root of 2 wide, turned three eighths of a turn more than Angle.
        /// </summary>
        private static void DrawTurnedSquare(CustomSpriteBatch g, Texture2D Sheet, Vector2 Center, float Reach, Rectangle Source, float Angle, int Alpha)
        {
            if (Reach <= 0f || Alpha <= 0)
            {
                return;
            }

            float Side = Reach * (float)Math.Sqrt(2.0);
            Vector2 Scale = new Vector2(Side / Source.Width, Side / Source.Height);
            Vector2 Origin = new Vector2(Source.Width * 0.5f, Source.Height * 0.5f);
            g.Draw(Sheet, Center, Source, BrightSkyInterface.GetAlpha(Alpha), Angle + 0.75f * MathHelper.Pi, Origin, Scale, SpriteEffects.None, 0f);
        }

        /// <summary>
        /// MenuDCMsg[0] in msg0: the selection's description (or "???" for one not in the party, nothing for the townsperson) in the window of
        /// the fourth style.
        /// </summary>
        private void DrawDescription(CustomSpriteBatch g)
        {
            Rectangle Place = new Rectangle((int)MessagePosition.X, (int)MessagePosition.Y, DescriptionWidth, DescriptionHeight);
            Window.DrawVersatile4(g, Place, 1f, 128);

            string Text = string.Empty;
            if (Select < CharacterCount)
            {
                int MessageNumber = DescriptionMessage + Select;
                if (!ArrayIsMember[Select])
                {
                    MessageNumber = OutOfPartyMessage;
                }

                Text = Messages.GetText(MessageNumber);
            }
            else if (Select == SelectTownsperson && AllyText != string.Empty)
            {
                Text = AllyText;
            }
            else if (Select == SelectTownsperson)
            {
                Text = Messages.GetText(OutOfPartyMessage);
            }

            DrawLines(g, Text, Place.X + DescriptionTextOffset, Place.Y + DescriptionTextOffset, true, 128);
        }

        private void DrawLines(CustomSpriteBatch g, string Text, int X, int Y, bool IsOutlined, int Alpha)
        {
            string[] ArrayLine = Text.Split('\n');
            for (int L = 0; L < ArrayLine.Length; ++L)
            {
                if (IsOutlined)
                {
                    Interface.Font.DrawText(g, ArrayLine[L], X, Y + L * MessageFont.LineHeight, TextRed, TextGreen, TextBlue, Alpha);
                }
                else
                {
                    Interface.Font.DrawPlainText(g, ArrayLine[L], X, Y + L * MessageFont.LineHeight, TextRed, TextGreen, TextBlue, Alpha);
                }
            }
        }

        /// <summary>
        /// The cursor0 form's hand (MenuCursorDraw) at the cursor, swaying by its PARTVIBER over PARTVIBECNT, turned to point left at Max.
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

            Rectangle Place = new Rectangle((int)X + HandOffset, (int)Y + HandOffset, HandSource.Width, HandSource.Height);
            SpriteEffects Flip = SpriteEffects.None;
            if (ArrayIsCursorReversed[Select])
            {
                Place.X -= HandSource.Width;
                Flip = SpriteEffects.FlipHorizontally;
            }

            g.Draw(CursorSheet, Place, HandSource, BrightSkyInterface.GetAlpha(0x80), 0f, Vector2.Zero, Flip, 0f);
        }

        /// <summary>
        /// The question's window: its text's size with the frame of MES_WIN_YESNO round it (166 wide at least), at the screen's middle
        /// (bubble place 5).
        /// </summary>
        private Rectangle GetAskWindow()
        {
            string Text = Messages.GetText(ArrayAskMessage[Select]);
            int TextWidth = Interface.Font.GetTextWidth(Text);
            int Width = Math.Max(MessageWindow.YesNoMinimumWidth, TextWidth + MessageWindow.YesNoTextLeft + MessageWindow.YesNoTextRight);
            int Height = MessageFont.LineHeight + MessageWindow.YesNoTextTop + MessageWindow.YesNoTextBottom;
            Point Corner = MessageWindow.GetBubblePlace(Width, Height, 0.5f, 0.5f);
            return new Rectangle(Corner.X, Corner.Y, Width, Height);
        }

        /// <summary>
        /// The question in msg4 (MES_WIN_YESNO at the screen's middle, no outline on its text) with the hand on Yes or No once it is open.
        /// </summary>
        private void DrawAsk(CustomSpriteBatch g)
        {
            Rectangle Place = GetAskWindow();
            Window.DrawYesNo(g, Place, AskFade, AskAlpha);
            if (AskFade < 1f)
            {
                return;
            }

            DrawLines(g, Messages.GetText(ArrayAskMessage[Select]), Place.X + MessageWindow.YesNoTextLeft, Place.Y + MessageWindow.YesNoTextTop, false,
                AskAlpha);
            Window.DrawSelectCursor(g, (int)AskCursorPosition.X, (int)AskCursorPosition.Y, AskCursorTime, AskAlpha);
        }
    }
}
