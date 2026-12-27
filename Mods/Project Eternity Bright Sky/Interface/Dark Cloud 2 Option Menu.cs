using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The main menu's Options (CMenuOption of menu/menuop.cpp): the lines with their buttons, on a board that comes up as the main frame leaves.
    /// </summary>
    public class DarkCloud2OptionMenu
    {
        private enum Steps { Closed, Arriving, List, Leaving }

        private const string BackSheetName = "op_bg";
        private const string WindowSheetName = "mn";
        private const string ButtonSheetName = "option";
        private const string BoardFormName = "op_bg";
        private const string ButtonFormName = "Op_Switch";
        private const string ButtonPartStart = "INDEX";
        private const string ListPlaceName = "base_msg";
        private const string HelpPlaceName = "info_msg";
        private const string ClipPlaceName = "msg_clip";
        private const string BarPlaceName = "scrlbase";
        private const string BarReachName = "manualbarwh";
        private const string CursorLimitName = "op_cursorlimmit";
        private static readonly string[] ArrayBarPicture = { "scrlbar_op0", "scrlbar_op1", "scrlbar_op2" };
        private static readonly string[] ArrayBarPart = { "bar0", "bar1", "bar2" };
        private const int BarLeft = 446;
        private const int BarEndHeight = 10;
        private const int ClipWidth = 360;
        private const int ClipHeight = 218;

        private const int MessageHelp = 2000;
        private const int MessageFirstNames = 2050;
        private const int MessageLastNames = 2051;
        private const string ButtonWord = " button";
        private static readonly string[] ArrayKeyName = { "X", "Z", "S" };
        private const int HelpTextLeft = 26;
        private const int HelpTextTop = 22;
        private const int HelpWidthOver = 48;
        private const int HelpHeightOver = 42;
        private const int HelpShade = 0x6B;

        private const int ShownRowCount = 9;
        private const int RowHeight = 24;
        private const int ButtonShiftX = 2;
        private const int ButtonShiftY = 3;
        private const int HandShift = 48;
        private const float ListRate = 3.5f;
        private const float HandRate = 2.6f;
        private const float BarRate = 4f;
        private const float SlideSnap = 3f;
        private const int FullAlpha = 128;
        private const int IdleShade = 0x40;

        private const int SoundCursor = 0;
        private const int SoundDecide = 1;
        private const int SoundCancel = 5;

        /// <summary>
        /// MENU_MAIN_FRAME_LEAVE_UP of the American game.
        /// </summary>
        private const float FrameRestY = 208f;
        private const float FrameAwayY = -228f;
        private const float FrameSwingStart = MathHelper.Pi / 12f;
        private const float FrameSwingStep = 0.08726647f;
        private const float FrameSwingRate = 24f;
        private static readonly Rectangle ScreenPlace = new Rectangle(0, 0, BrightSky2Interface.ScreenWidth, BrightSky2Interface.MenuHeight);

        private readonly BrightSky2Interface Interface;
        private readonly MessageWindow Window;
        private readonly MenuMessageBank Messages;
        private readonly MenuLayout Layout;
        private readonly MenuFormPainter Painter;
        private readonly DarkCloud2Options Options;
        private readonly List<string> ListLineName;
        public readonly List<int> ListSound;

        private Steps Step;
        private int Selected;
        private int FirstShown;
        private int Choice;
        private float ListShift;
        private float BarShift;
        private Vector2 HandPlace;
        private int HandTime;
        private float FrameY;
        private float FrameSwing;
        private int BoardTop;

        public DarkCloud2OptionMenu(GraphicsDevice Device, BrightSky2Interface Interface, MessageWindow Window, MenuMessageBank Messages, DarkCloud2Options Options,
            List<string> ListLoadError)
        {
            this.Interface = Interface;
            this.Window = Window;
            this.Messages = Messages;
            this.Options = Options;
            Layout = new MenuLayout();
            string ScriptPath = BrightSky2Content.DataPath + BrightSky2Content.MenuDataFolder + BrightSky2Content.OptionMenuScriptName;
            if (File.Exists(ScriptPath))
            {
                Layout.AddScript(System.Text.CodePagesEncodingProvider.Instance.GetEncoding(932).GetString(File.ReadAllBytes(ScriptPath)));
            }
            else
            {
                ListLoadError.Add("Missing " + ScriptPath);
            }

            Painter = new MenuFormPainter(Interface, Layout);
            Painter.ListHiddenPart.AddRange(ArrayBarPart);
            string[] ArraySheetName = { BackSheetName, WindowSheetName, ButtonSheetName };
            foreach (string SheetName in ArraySheetName)
            {
                Painter.AddSheet(SheetName, BrightSky2Interface.LoadSheet(Device,
                    BrightSky2Content.GetTexturePath(BrightSky2Content.MenuTextureFolder, SheetName), ListLoadError));
            }

            ListLineName = new List<string>();
            ListLineName.AddRange(Messages.GetText(MessageFirstNames).Split('\n'));
            ListLineName.AddRange(Messages.GetText(MessageLastNames).Split('\n'));
            ListSound = new List<int>();
            Step = Steps.Closed;
            Selected = 0;
            FirstShown = 0;
            Choice = 0;
            ListShift = 0f;
            BarShift = 0f;
            HandPlace = Vector2.Zero;
            HandTime = 0;
            FrameY = FrameRestY;
            FrameSwing = 0f;
            BoardTop = BrightSky2Interface.MenuHeight;
        }

        public bool IsOpen
        {
            get
            {
                return Step != Steps.Closed;
            }
        }

        /// <summary>
        /// The player is taken elsewhere: the menu is gone at once.
        /// </summary>
        public void CloseAtOnce()
        {
            Step = Steps.Closed;
        }

        public bool IsReady
        {
            get
            {
                return Layout.DicFormByName.ContainsKey(BoardFormName) && Layout.DicFormByName.ContainsKey(ButtonFormName);
            }
        }

        /// <summary>
        /// How far over its place the main frame is.
        /// </summary>
        public float FrameDrop
        {
            get
            {
                return FrameY - FrameRestY;
            }
        }

        public void Open()
        {
            Step = Steps.Arriving;
            Selected = 0;
            FirstShown = 0;
            Choice = 0;
            ListShift = 0f;
            BarShift = 0f;
            HandTime = 0;
            FrameY = FrameRestY;
            FrameSwing = FrameSwingStart;
            BoardTop = BrightSky2Interface.MenuHeight;
            HandPlace = GetHandGoal();
        }

        private void StepFrame(float Way)
        {
            FrameSwing += FrameSwingStep;
            FrameY += Way * Math.Abs(FrameSwingRate * (float)Math.Sin(FrameSwing));
            if (FrameY > FrameAwayY && FrameY < FrameRestY)
            {
                BoardTop = BrightSky2Interface.MenuHeight + (int)(FrameY - FrameRestY);
            }
        }

        private static float Slide(float Place, float Goal, float Rate)
        {
            if (Math.Abs(Goal - Place) <= SlideSnap)
            {
                return Goal;
            }

            return Place + (Goal - Place) / Rate;
        }

        public void Update(VillageMenuPad Pad)
        {
            ListSound.Clear();
            ++HandTime;
            switch (Step)
            {
                case Steps.Arriving:
                    StepFrame(-1f);
                    if (FrameY <= FrameAwayY)
                    {
                        Step = Steps.List;
                        HandPlace = GetHandGoal();
                    }
                    break;

                case Steps.List:
                    UpdateList(Pad);
                    break;

                case Steps.Leaving:
                    StepFrame(1f);
                    if (FrameY >= FrameRestY)
                    {
                        Step = Steps.Closed;
                    }
                    break;
            }

            ListShift = Slide(ListShift, FirstShown * RowHeight, ListRate);
            BarShift = Slide(BarShift, FirstShown * GetBarStep(), BarRate);
            Vector2 HandGoal = GetHandGoal();
            HandPlace = new Vector2(Slide(HandPlace.X, HandGoal.X, HandRate), Slide(HandPlace.Y, HandGoal.Y, HandRate));
        }

        private void UpdateList(VillageMenuPad Pad)
        {
            int LastSelected = Selected;
            int LastChoice = Choice;
            Selected = MathHelper.Clamp(Selected + Pad.GetLineStep(ShownRowCount), 0, DarkCloud2Options.LineCount - 1);
            FirstShown = MathHelper.Clamp(FirstShown, Selected - ShownRowCount + 1, Selected);
            if (Pad.IsLeftPressed)
            {
                --Choice;
            }

            if (Pad.IsRightPressed)
            {
                ++Choice;
            }

            DarkCloud2Options.Lines SelectedLine = (DarkCloud2Options.Lines)Selected;
            Choice = MathHelper.Clamp(Choice, 0, DarkCloud2Options.GetChoiceCount(SelectedLine) - 1);
            if (Selected != LastSelected || Choice != LastChoice)
            {
                ListSound.Add(SoundCursor);
            }

            if (Pad.IsConfirmPressed)
            {
                ListSound.Add(SoundDecide);
                Options.SetChoice(SelectedLine, Choice);
            }
            else if (Pad.IsSquarePressed)
            {
                ListSound.Add(SoundDecide);
                Options.Reset();
            }
            else if (Pad.IsCancelPressed)
            {
                ListSound.Add(SoundCancel);
                Step = Steps.Leaving;
                FrameY = FrameAwayY;
                FrameSwing = FrameSwingStart;
            }
        }

        private Point GetBoardPlace(string PartName)
        {
            foreach (MenuFormPart ActivePart in Layout.DicFormByName[BoardFormName].ListPart)
            {
                if (ActivePart.Name == PartName)
                {
                    return new Point(ActivePart.X, ActivePart.Y + BoardTop);
                }
            }

            return Point.Zero;
        }

        private static string GetButtonName(int Line, int ButtonChoice)
        {
            return ButtonPartStart + Line.ToString("00") + ButtonChoice;
        }

        private Vector2 GetHandGoal()
        {
            Point ListPlace = GetBoardPlace(ListPlaceName);
            MenuFormPart Button = Layout.DicFormByName[ButtonFormName].GetPart(GetButtonName(Selected, Choice));
            Point Limit = Layout.DicEtcByName[CursorLimitName];
            int Y = MathHelper.Clamp(ListPlace.Y + (Selected - FirstShown) * RowHeight - ButtonShiftY * 2, Limit.X, Limit.Y + RowHeight);
            return new Vector2(ListPlace.X + Button.X - ButtonShiftX, Y);
        }

        private float GetBarHeight()
        {
            return Layout.DicEtcByName[BarReachName].Y / (float)DarkCloud2Options.LineCount * ShownRowCount;
        }

        private float GetBarStep()
        {
            return (Layout.DicEtcByName[BarReachName].Y - GetBarHeight()) / (DarkCloud2Options.LineCount - ShownRowCount);
        }

        public void Draw(CustomSpriteBatch g)
        {
            Interface.BeginMenu(g, false, Rectangle.Empty);
            Painter.DrawForm(g, Layout.DicFormByName[BoardFormName], new Vector2(0f, BoardTop));
            DrawBar(g);
            g.End();

            Point ListPlace = GetBoardPlace(ListPlaceName);
            Point ClipPlace = GetBoardPlace(ClipPlaceName);
            Rectangle Clip = Rectangle.Intersect(new Rectangle(ClipPlace.X, ClipPlace.Y, ClipWidth, ClipHeight), ScreenPlace);
            if (Clip.Height > 0)
            {
                Interface.BeginMenu(g, false, Clip);
                for (int L = 0; L < DarkCloud2Options.LineCount; ++L)
                {
                    int Top = ListPlace.Y + L * RowHeight - (int)ListShift;
                    if (Top > Clip.Top - RowHeight && Top < Clip.Bottom && L < ListLineName.Count)
                    {
                        Interface.Font.DrawText(g, ListLineName[L], ListPlace.X, Top, FullAlpha, FullAlpha, FullAlpha, FullAlpha);
                        DrawButtons(g, L, ListPlace.X, Top - ButtonShiftY);
                    }
                }

                g.End();
            }

            Interface.BeginMenu(g, false, Rectangle.Empty);
            DrawHelp(g);
            if (Step == Steps.List)
            {
                Window.DrawSelectCursor(g, (int)HandPlace.X - HandShift, (int)HandPlace.Y, HandTime, FullAlpha);
            }

            g.End();
        }

        private void DrawButtons(CustomSpriteBatch g, int Line, int X, int Y)
        {
            DarkCloud2Options.Lines ButtonLine = (DarkCloud2Options.Lines)Line;
            for (int C = 0; C < DarkCloud2Options.GetChoiceCount(ButtonLine); ++C)
            {
                MenuFormPart Button = Layout.DicFormByName[ButtonFormName].GetPart(GetButtonName(Line, C));
                Rectangle Source;
                Texture2D Sheet = Painter.GetPicture(Button.TextureName, out Source);
                if (Sheet == null)
                {
                    continue;
                }

                Color ButtonColor = BrightSkyInterface.GetColor(IdleShade, IdleShade, IdleShade, FullAlpha);
                if (Options.GetChoice(ButtonLine) == C)
                {
                    ButtonColor = Color.White;
                }

                g.Draw(Sheet, new Rectangle(X + Button.X, Y, Source.Width, Source.Height), Source, ButtonColor);
            }
        }

        private void DrawBar(CustomSpriteBatch g)
        {
            int Top = GetBoardPlace(BarPlaceName).Y + (int)BarShift;
            int MiddleHeight = (int)GetBarHeight() - BarEndHeight * 2;
            int[] ArrayHeight = { BarEndHeight, MiddleHeight, BarEndHeight };
            for (int B = 0; B < ArrayBarPicture.Length; ++B)
            {
                Rectangle Source;
                Texture2D Sheet = Painter.GetPicture(ArrayBarPicture[B], out Source);
                if (Sheet != null)
                {
                    g.Draw(Sheet, new Rectangle(BarLeft, Top, Source.Width, ArrayHeight[B]), Source, Color.White);
                }

                Top += ArrayHeight[B];
            }
        }

        /// <summary>
        /// The help window; its text leaves the pictures of the buttons out, whose keys go there.
        /// </summary>
        private void DrawHelp(CustomSpriteBatch g)
        {
            string[] ArrayWord = Messages.GetText(MessageHelp).Split(new string[] { ButtonWord }, StringSplitOptions.None);
            string HelpText = ArrayWord[0];
            for (int W = 1; W < ArrayWord.Length; ++W)
            {
                HelpText += ArrayKeyName[Math.Min(W - 1, ArrayKeyName.Length - 1)] + ButtonWord + ArrayWord[W];
            }

            string[] ArrayLine = HelpText.Split('\n');
            int TextWidth = 0;
            foreach (string ActiveLine in ArrayLine)
            {
                TextWidth = Math.Max(TextWidth, Interface.Font.GetTextWidth(ActiveLine));
            }

            Point Place = GetBoardPlace(HelpPlaceName);
            Window.DrawVersatile4(g, new Rectangle(Place.X, Place.Y, TextWidth + HelpWidthOver, ArrayLine.Length * MessageFont.LineHeight + HelpHeightOver), 1f, FullAlpha);
            for (int L = 0; L < ArrayLine.Length; ++L)
            {
                Interface.Font.DrawPlainText(g, ArrayLine[L], Place.X + HelpTextLeft, Place.Y + HelpTextTop + L * MessageFont.LineHeight, HelpShade, HelpShade,
                    HelpShade, FullAlpha);
            }
        }
    }
}
