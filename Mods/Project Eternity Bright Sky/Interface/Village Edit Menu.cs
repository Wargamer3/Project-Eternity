using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The menu of the village's building (CMenuGeorama): the parts the party can make, those it can place, the paints, the arm that takes parts away, the
    /// houses and the analysis of the future.
    /// </summary>
    public class VillageEditMenu
    {
        public enum Pages { Make, Place, Paint, CleanUp, Culture, Analysis }

        public enum MenuResults { None, Closed, Place, Paint, CleanUp }

        private enum Steps { Tabs, List, Make, Command, Notice, MakeAsk, BreakAsk }

        private enum SortModes { Number, Name, NameDown }

        private const int PageCount = 6;
        private const int SortCount = 3;
        private const float SlideRate = 4f;

        private const int SoundCursor = 0;
        private const int SoundDecide = 1;
        private const int SoundCancel = 5;
        private const int SoundWindow = 0x13;
        private const int SoundPaint = 0x16;
        private const int SoundBreak = 0x17;
        private const int SoundCount = 0x1D;

        /// <summary>
        /// The menu's messages.
        /// </summary>
        private const int MessageMaterialShort = 610;
        private const int MessageListHints = 1520;
        private const int MessagePages = 1610;
        private const int MessageMakeTitle = 1620;
        private const int MessageCommands = 1650;
        private const int MessageBreakAsk = 1652;
        private const int MessageOneLimit = 1654;
        private const int MessageLimit = 1655;
        private const int MessageMade = 1656;
        private const int MessageMakeAsk = 1657;
        private const int MessagePlaceLimit = 1658;
        private const int MessagePolygonShort = 1659;
        private const int MessageBroken = 1663;
        private const int MessagePaints = 5210;
        private const string UnknownText = "???";

        private const string TitleFormName = "field_title";
        private const string AnalysisFormName = "analyze0";
        private const string PercentFormName = "analyze1";
        private const string HouseFormName = "家情報";
        private const string CultureFormName = "CPVIEW";
        private const string PreviewFormName = "poly_view";
        private const string OutAction = "0";
        private const string InAction = "1";
        private const string HouseOutAction = "外へ";
        private const string HouseInAction = "中へ";
        private const int TitleCount = 5;
        private const string PolygonPart = "ポリン数";
        private const string PercentPart = "完成度";
        private const string CulturePart = "CP";
        private const string GaugeTopPart = "bar0";
        private const string GaugePart = "bar1";
        private const float GaugeBottom = 215f;
        private const float GaugeLeft = 45f;
        private const float GaugeHeight = 161f;

        private const string BackPictureName = "geobg";
        private const int BackTileSize = 128;
        private const int BackMoveUpdates = 2;
        private const int BackShade = 32;

        /// <summary>
        /// The message under the part's view, and how wide its text can be.
        /// </summary>
        private const int MessageLeft = 262;
        private const int MessageBottom = 414;
        private const int MessageWidth = 200;
        private const int MessageMarginX = 24;
        private const int MessageMarginY = 20;
        private const int TextRed = 0x6B;
        private const int TextGreen = 0x6A;
        private const int TextBlue = 0x68;

        private const int MakeBoardTop = 40;
        private const int CommandLeft = 40;
        private const int CommandRise = 80;
        private const int HouseLineLimit = 21;
        private const int HouseShownCount = 7;
        private const int LineHeight = 24;

        /// <summary>
        /// The part's view inside its frame, how much of it the part fills, and its turn.
        /// </summary>
        private static readonly Rectangle PreviewPlace = new Rectangle(12, 12, 192, 192);
        private const float PreviewFieldOfView = 0.6f;
        private const float PreviewRoom = 1.15f;
        private const float PreviewPitch = 0.35f;
        private const float PreviewTurnSpeed = 0.012f;

        private readonly BrightSky2Interface Interface;
        private readonly MenuLayout Layout;

        /// <summary>
        /// What the menu at a house's door draws with too.
        /// </summary>
        public readonly MenuFormPainter Painter;
        public readonly VillageMenuBoards Boards;
        public readonly MessageWindow Window;
        public readonly ActionCommandWindow Commands;
        public readonly MenuMessageBank Messages;

        private readonly VillageMap Map;
        private readonly int VillageNumber;
        private readonly VillageStock Stock;
        private readonly VillageAnalysis Analysis;
        private readonly DarkCloud2ItemTable ItemTable;
        private readonly DarkCloud2Townspeople Townspeople;

        /// <summary>
        /// The lists of the pages that have one, and what their lines stand for.
        /// </summary>
        private readonly VillageMenuList[] ArrayList;
        private readonly List<VillagePart> ListMakePart;
        private readonly List<VillagePart> ListPlacePart;
        private readonly List<VillagePlacedPart> ListHouse;
        private readonly SortModes[] ArraySortMode;

        /// <summary>
        /// The menu's other boards on their way in and out.
        /// </summary>
        private readonly Dictionary<string, Vector2> DicFormPosition;

        private Steps Step;
        private Steps StepAfterNotice;
        private int UpdateCount;
        private float PreviewTurn;
        private int RequestCursor;
        private float RequestScroll;
        private bool IsHouseRead;
        private int HouseCursor;
        private int HouseTop;
        private float ShownHouseTop;
        private int MakeCursor;
        private int MakeCount;
        private int MakeLimit;
        private int BreakCount;

        public Pages Page;
        public bool IsOpen;

        /// <summary>
        /// What the party goes back to the village with.
        /// </summary>
        public VillagePart ChosenPart;
        public int ChosenCount;
        public int ChosenPaint;

        /// <summary>
        /// The system's sounds the update asks for.
        /// </summary>
        public readonly List<int> ListSound;

        public VillageEditMenu(GraphicsDevice Device, BrightSky2Interface Interface, VillagePlace Village, VillageStock Stock, DarkCloud2ItemTable ItemTable, DarkCloud2Townspeople Townspeople, List<string> ListLoadError)
        {
            this.Interface = Interface;
            Map = Village.Map;
            VillageNumber = Village.Number;
            Analysis = Village.Analysis;
            this.Stock = Stock;
            this.ItemTable = ItemTable;
            this.Townspeople = Townspeople;
            Layout = new MenuLayout();
            string ScriptPath = BrightSky2Content.DataPath + BrightSky2Content.MenuDataFolder + BrightSky2Content.VillageMenuScriptName;
            if (File.Exists(ScriptPath))
            {
                Layout.AddScript(System.Text.CodePagesEncodingProvider.Instance.GetEncoding(932).GetString(File.ReadAllBytes(ScriptPath)));
            }
            else
            {
                ListLoadError.Add("Missing " + ScriptPath);
            }

            Painter = new MenuFormPainter(Interface, Layout);
            string[] ArraySheetName = { BrightSky2Content.VillageMenuPictureName, BrightSky2Content.VillageMenuBackPictureName,
                BrightSky2Content.VillageMenuTitlePictureName, VillageMenuBoards.MaterialSheetName };
            foreach (string SheetName in ArraySheetName)
            {
                Painter.AddSheet(SheetName, BrightSky2Interface.LoadSheet(Device, BrightSky2Content.GetTexturePath(BrightSky2Content.MenuTextureFolder, SheetName),
                    ListLoadError));
            }

            Boards = new VillageMenuBoards(Interface, Painter);
            Texture2D WindowSheet = BrightSky2Interface.LoadSheet(Device, BrightSky2Content.GetTexturePath(BrightSky2Content.InterfaceTextureFolder,
                BrightSky2Content.WindowPicture), ListLoadError);
            Window = new MessageWindow(Interface, WindowSheet);
            Commands = new ActionCommandWindow(Interface, Window, ListLoadError);
            Messages = new MenuMessageBank(BrightSky2Content.DataPath + BrightSky2Content.MenuDataFolder + BrightSky2Content.MenuMessageName, Interface.Font,
                false, ListLoadError);

            ArrayList = new VillageMenuList[PageCount];
            ArrayList[(int)Pages.Make] = CreateList(0, new Rectangle(96, 692, 76, 18), 86, 22, false);
            ArrayList[(int)Pages.Place] = CreateList(1, new Rectangle(0, 674, 78, 18), 82, 40, false);
            ArrayList[(int)Pages.Paint] = CreateList(2, new Rectangle(232, 692, 94, 18), 78, 54, true);
            ArrayList[(int)Pages.Culture] = CreateList(4, new Rectangle(382, 632, 130, 18), 58, 54, false);
            ListMakePart = new List<VillagePart>();
            ListPlacePart = new List<VillagePart>();
            ListHouse = new List<VillagePlacedPart>();
            ArraySortMode = new SortModes[PageCount];
            DicFormPosition = new Dictionary<string, Vector2>();
            ListSound = new List<int>();
            Page = Pages.Place;
            Step = Steps.Tabs;
            IsOpen = false;
        }

        /// <summary>
        /// A list with the form of its board, and the last lines of its message, which tell what the buttons do.
        /// </summary>
        private VillageMenuList CreateList(int ListNumber, Rectangle TitleSource, int TitleLeft, int HintLeft, bool IsPaint)
        {
            VillageMenuList NewList = new VillageMenuList("list_data" + ListNumber, TitleSource, TitleLeft, HintLeft, IsPaint);
            NewList.InPlace = GetActionPlace(NewList.FormName, InAction);
            NewList.OutPlace = GetActionPlace(NewList.FormName, OutAction);
            NewList.Position = NewList.OutPlace;
            string KeyName = "X";
            foreach (string Line in Messages.GetText(MessageListHints + ListNumber).Split('\n'))
            {
                if (!Line.StartsWith(':'))
                {
                    continue;
                }

                if (Line.StartsWith(":Clean"))
                {
                    KeyName = "S";
                }

                NewList.ListHint.Add(KeyName + Line);
            }

            return NewList;
        }

        private Vector2 GetActionPlace(string FormName, string ActionName)
        {
            MenuForm ActiveForm = Layout.GetForm(FormName);
            Vector4 Action;
            if (ActiveForm == null || !ActiveForm.DicActionByName.TryGetValue(ActionName, out Action))
            {
                return Vector2.Zero;
            }

            return new Vector2(Action.X, Action.Y);
        }

        /// <summary>
        /// The menu opens on the list the party just used, or on the pages.
        /// </summary>
        public void Open(VillageEditor Editor)
        {
            IsOpen = true;
            Step = Steps.Tabs;
            Page = Pages.Place;
            UpdateCount = 0;
            RequestCursor = 0;
            RequestScroll = 0f;
            IsHouseRead = false;
            HouseCursor = 0;
            HouseTop = 0;
            ShownHouseTop = 0f;
            ListSound.Clear();
            Commands.Close();
            UpdateLists();
            if (Editor.EditMode == VillageEditor.EditModes.Paint)
            {
                Page = Pages.Paint;
                Step = Steps.List;
            }
            else if (Editor.EditMode == VillageEditor.EditModes.Place && Editor.IsUndoAllowed && ListPlacePart.Count > 0)
            {
                Step = Steps.List;
            }

            string[] ArrayFormName = { AnalysisFormName, PercentFormName, PreviewFormName, HouseFormName, CultureFormName };
            foreach (string FormName in ArrayFormName)
            {
                DicFormPosition[FormName] = GetFormTarget(FormName);
            }

            for (int P = 0; P < PageCount; ++P)
            {
                if (ArrayList[P] != null)
                {
                    ArrayList[P].Position = ArrayList[P].OutPlace;
                    ArrayList[P].ShownTop = ArrayList[P].Top;
                }
            }
        }

        /// <summary>
        /// UpdateGeoramaPartsList: the parts known, those made and the village's houses, each in its page's order.
        /// </summary>
        private void UpdateLists()
        {
            ListMakePart.Clear();
            ListPlacePart.Clear();
            ListHouse.Clear();
            foreach (VillagePart ActivePart in Map.ListPart)
            {
                if (Stock.IsKnown(ActivePart) && ActivePart.Name != string.Empty)
                {
                    AddSorted(ListMakePart, ActivePart, ArraySortMode[(int)Pages.Make]);
                }

                if (Stock.GetMadeCount(ActivePart) > 0)
                {
                    AddSorted(ListPlacePart, ActivePart, ArraySortMode[(int)Pages.Place]);
                }
            }

            foreach (VillagePlacedPart ActivePart in Map.ListPlacedPart)
            {
                if (ActivePart.Part.IsHouse && !ActivePart.Part.IsLost)
                {
                    int Place = 0;
                    while (Place < ListHouse.Count && IsBefore(ListHouse[Place].Part, ActivePart.Part, ArraySortMode[(int)Pages.Culture]))
                    {
                        ++Place;
                    }

                    ListHouse.Insert(Place, ActivePart);
                }
            }

            for (int P = 0; P < PageCount; ++P)
            {
                if (ArrayList[P] != null)
                {
                    ArrayList[P].Clear();
                }
            }

            foreach (VillagePart ActivePart in ListMakePart)
            {
                ArrayList[(int)Pages.Make].Add(ActivePart.Name, VillageMenuList.NoCount);
            }

            foreach (VillagePart ActivePart in ListPlacePart)
            {
                ArrayList[(int)Pages.Place].Add(ActivePart.Name, Stock.GetMadeCount(ActivePart));
            }

            foreach (VillagePlacedPart ActivePart in ListHouse)
            {
                ArrayList[(int)Pages.Culture].Add(ActivePart.Part.Name, VillageMenuList.NoCount);
            }

            for (int P = 0; P < VillagePaint.ArrayPaint.Length; ++P)
            {
                ArrayList[(int)Pages.Paint].Add(Commands.GetSystemText(MessagePaints + P), Stock.GetPaintCount(P));
            }

            ArrayList[(int)Pages.Paint].Add(Commands.GetSystemText(MessagePaints + VillagePaint.ArrayPaint.Length), VillageMenuList.NoCount);
            for (int P = 0; P < PageCount; ++P)
            {
                if (ArrayList[P] != null)
                {
                    ArrayList[P].Move(0);
                }
            }
        }

        private static void AddSorted(List<VillagePart> ListPart, VillagePart NewPart, SortModes SortMode)
        {
            int Place = 0;
            while (Place < ListPart.Count && IsBefore(ListPart[Place], NewPart, SortMode))
            {
                ++Place;
            }

            ListPart.Insert(Place, NewPart);
        }

        /// <summary>
        /// Whether A stays before B in the order.
        /// </summary>
        private static bool IsBefore(VillagePart A, VillagePart B, SortModes SortMode)
        {
            switch (SortMode)
            {
                case SortModes.Name:
                    return string.CompareOrdinal(A.Name, B.Name) <= 0;

                case SortModes.NameDown:
                    return string.CompareOrdinal(A.Name, B.Name) >= 0;
            }

            return A.Number <= B.Number;
        }

        /// <summary>
        /// One update of the menu, and what the party chose with it.
        /// </summary>
        public MenuResults Update(VillageMenuPad Pad)
        {
            ++UpdateCount;
            PreviewTurn = MathHelper.WrapAngle(PreviewTurn + PreviewTurnSpeed);
            MenuResults Result = MenuResults.None;
            switch (Step)
            {
                case Steps.Tabs:
                    Result = UpdateTabs(Pad);
                    break;

                case Steps.List:
                    Result = UpdateList(Pad);
                    break;

                case Steps.Make:
                    UpdateMake(Pad);
                    break;

                case Steps.Command:
                    Result = UpdateCommand(Pad);
                    break;

                case Steps.Notice:
                    if (UpdateWindow(Pad) == ActionCommandWindow.WindowResults.Closed)
                    {
                        Step = StepAfterNotice;
                        ListSound.Add(SoundDecide);
                    }
                    break;

                case Steps.MakeAsk:
                    UpdateMakeAsk(Pad);
                    break;

                case Steps.BreakAsk:
                    UpdateBreakAsk(Pad);
                    break;
            }

            StepBoards();
            if (Result != MenuResults.None)
            {
                IsOpen = false;
            }

            return Result;
        }

        private ActionCommandWindow.WindowResults UpdateWindow(VillageMenuPad Pad)
        {
            ActionCommandWindow.WindowResults WindowResult = Commands.Update(Pad.IsUpPressed, Pad.IsDownPressed, Pad.IsLeftPressed, Pad.IsRightPressed,
                Pad.IsConfirmPressed, Pad.IsCancelPressed);
            if (WindowResult == ActionCommandWindow.WindowResults.Cursor)
            {
                ListSound.Add(SoundCursor);
            }

            return WindowResult;
        }

        /// <summary>
        /// MenuGeoramaBasePush: left and right go through the pages, Confirm enters one.
        /// </summary>
        private MenuResults UpdateTabs(VillageMenuPad Pad)
        {
            int NewPage = Math.Max(0, Math.Min((int)Page + Math.Sign(Pad.GetCountStep()), PageCount - 1));
            if (NewPage != (int)Page)
            {
                Page = (Pages)NewPage;
                ListSound.Add(SoundCursor);
            }

            if (Pad.IsCancelPressed)
            {
                ListSound.Add(SoundCancel);
                return MenuResults.Closed;
            }

            if (!Pad.IsConfirmPressed)
            {
                return MenuResults.None;
            }

            if (Page == Pages.CleanUp)
            {
                ListSound.Add(SoundDecide);
                return MenuResults.CleanUp;
            }

            if (Page != Pages.Analysis && ArrayList[(int)Page].ListName.Count == 0)
            {
                ListSound.Add(SoundCancel);
                return MenuResults.None;
            }

            ListSound.Add(SoundDecide);
            Step = Steps.List;
            IsHouseRead = false;
            return MenuResults.None;
        }

        private MenuResults UpdateList(VillageMenuPad Pad)
        {
            if (Page == Pages.Analysis)
            {
                UpdateAnalysis(Pad);
                return MenuResults.None;
            }

            if (IsHouseRead)
            {
                UpdateHouse(Pad);
                return MenuResults.None;
            }

            VillageMenuList ActiveList = ArrayList[(int)Page];
            if (ActiveList.Move(Pad.GetLineStep(VillageMenuList.ShownLineCount)))
            {
                HouseCursor = 0;
                HouseTop = 0;
                ListSound.Add(SoundCursor);
            }

            if (Pad.IsCancelPressed)
            {
                Step = Steps.Tabs;
                ListSound.Add(SoundCancel);
                return MenuResults.None;
            }

            if (Pad.IsSquarePressed && Page != Pages.Paint)
            {
                ArraySortMode[(int)Page] = (SortModes)(((int)ArraySortMode[(int)Page] + 1) % SortCount);
                UpdateLists();
                ListSound.Add(SoundDecide);
                return MenuResults.None;
            }

            if (!Pad.IsConfirmPressed)
            {
                return MenuResults.None;
            }

            switch (Page)
            {
                case Pages.Make:
                    OpenMake(ListMakePart[ActiveList.Cursor]);
                    break;

                case Pages.Place:
                    BreakCount = 1;
                    Step = Steps.Command;
                    ListSound.Add(SoundWindow);
                    OpenPartCommands(0);
                    break;

                case Pages.Paint:
                    ChosenPaint = ActiveList.Cursor;
                    if (ChosenPaint >= VillagePaint.ArrayPaint.Length)
                    {
                        ChosenPaint = VillagePlacedPart.NoPaint;
                    }

                    ListSound.Add(SoundPaint);
                    return MenuResults.Paint;

                case Pages.Culture:
                    IsHouseRead = true;
                    ListSound.Add(SoundDecide);
                    break;
            }

            return MenuResults.None;
        }

        private void OpenNotice(string NoticeText, Steps NextStep)
        {
            Commands.OpenNotice(NoticeText);
            Step = Steps.Notice;
            StepAfterNotice = NextStep;
        }

        /// <summary>
        /// MenuGeoramaMakePush: the materials of the part, unless there are already as many as there can be.
        /// </summary>
        private void OpenMake(VillagePart Part)
        {
            MakeLimit = Stock.GetMakeLimit(Part);
            if (MakeLimit <= 0)
            {
                int MaximumCount = Stock.GetMaximumCount(Part);
                int MessageNumber = MessageLimit;
                if (MaximumCount == 1)
                {
                    MessageNumber = MessageOneLimit;
                }

                ListSound.Add(SoundCancel);
                OpenNotice(ActionCommandWindow.Fill(Messages.GetText(MessageNumber), Part.Name, MaximumCount), Steps.List);
                return;
            }

            MakeCursor = 0;
            MakeCount = 1;
            Step = Steps.Make;
            ListSound.Add(SoundDecide);
        }

        /// <summary>
        /// SelectMakeObject: up and down between Yes and No, left and right for the count.
        /// </summary>
        private void UpdateMake(VillageMenuPad Pad)
        {
            VillagePart MadePart = ListMakePart[ArrayList[(int)Pages.Make].Cursor];
            int NewCursor = MakeCursor;
            if (Pad.IsUpPressed)
            {
                NewCursor = 0;
            }

            if (Pad.IsDownPressed)
            {
                NewCursor = 1;
            }

            if (NewCursor != MakeCursor)
            {
                MakeCursor = NewCursor;
                ListSound.Add(SoundCursor);
            }

            if (MakeCursor == 0)
            {
                int NewCount = Math.Max(1, Math.Min(MakeCount + Pad.GetCountStep(), MakeLimit));
                if (NewCount != MakeCount)
                {
                    MakeCount = NewCount;
                    ListSound.Add(SoundCount);
                }
            }

            if (Pad.IsCancelPressed || (Pad.IsConfirmPressed && MakeCursor == 1))
            {
                Step = Steps.List;
                ListSound.Add(SoundCancel);
                return;
            }

            if (!Pad.IsConfirmPressed)
            {
                return;
            }

            if (!Stock.HasMaterials(MadePart, MakeCount))
            {
                ListSound.Add(SoundCancel);
                OpenNotice(Messages.GetText(MessageMaterialShort), Steps.Make);
                return;
            }

            ListSound.Add(SoundDecide);
            Commands.OpenAsk(ActionCommandWindow.Fill(Messages.GetText(MessageMakeAsk), MadePart.Name, MakeCount));
            Step = Steps.MakeAsk;
        }

        private void UpdateMakeAsk(VillageMenuPad Pad)
        {
            ActionCommandWindow.WindowResults WindowResult = UpdateWindow(Pad);
            if (WindowResult == ActionCommandWindow.WindowResults.No)
            {
                Step = Steps.Make;
                ListSound.Add(SoundCancel);
            }
            else if (WindowResult == ActionCommandWindow.WindowResults.Yes)
            {
                VillagePart MadePart = ListMakePart[ArrayList[(int)Pages.Make].Cursor];
                Stock.Make(MadePart, MakeCount);
                UpdateLists();
                ListSound.Add(SoundDecide);
                OpenNotice(ActionCommandWindow.Fill(Messages.GetText(MessageMade), MadePart.Name, MakeCount), Steps.List);
            }
        }

        private VillagePart GetStockPart()
        {
            return ListPlacePart[ArrayList[(int)Pages.Place].Cursor];
        }

        /// <summary>
        /// The small window of a made part: Place, or Break as many as the count says.
        /// </summary>
        private void OpenPartCommands(int Cursor)
        {
            VillageMenuList ActiveList = ArrayList[(int)Pages.Place];
            string[] ArrayLine = ActionCommandWindow.Fill(Messages.GetText(MessageCommands), string.Empty, BreakCount).Split('\n');
            List<DarkCloud2ItemCommand> ListCommand = new List<DarkCloud2ItemCommand>();
            for (int L = 0; L < ArrayLine.Length; ++L)
            {
                ListCommand.Add(new DarkCloud2ItemCommand(L, ArrayLine[L]));
            }

            ListCommand[1].IsGrey = GetStockPart().IsUnbreakable;
            Point HandPlace = GetListHandPlace(ActiveList);
            Commands.OpenCommandsAt(ListCommand, HandPlace.X + CommandLeft, HandPlace.Y - CommandRise, Cursor);
        }

        public static Point GetListHandPlace(VillageMenuList List)
        {
            return new Point((int)List.Position.X - 6, (int)List.Position.Y + 43 + (List.Cursor - List.Top) * LineHeight);
        }

        /// <summary>
        /// MenuGeoramaPlacePush once a part is chosen.
        /// </summary>
        private MenuResults UpdateCommand(VillageMenuPad Pad)
        {
            VillagePart StockPart = GetStockPart();
            ActionCommandWindow.WindowResults WindowResult = UpdateWindow(Pad);
            switch (WindowResult)
            {
                case ActionCommandWindow.WindowResults.Cancelled:
                    Step = Steps.List;
                    ListSound.Add(SoundCancel);
                    return MenuResults.None;

                case ActionCommandWindow.WindowResults.Refused:
                    ListSound.Add(SoundCancel);
                    return MenuResults.None;

                case ActionCommandWindow.WindowResults.Chosen:
                    if (Commands.Cursor == 1)
                    {
                        Commands.OpenAsk(ActionCommandWindow.Fill(Messages.GetText(MessageBreakAsk), StockPart.Name, BreakCount), 1);
                        Step = Steps.BreakAsk;
                        ListSound.Add(SoundDecide);
                        return MenuResults.None;
                    }

                    return ChoosePart(StockPart);
            }

            if (Commands.Cursor == 1 && !StockPart.IsUnbreakable)
            {
                int NewCount = Math.Max(1, Math.Min(BreakCount + Pad.GetCountStep(), Stock.GetMadeCount(StockPart)));
                if (NewCount != BreakCount)
                {
                    BreakCount = NewCount;
                    ListSound.Add(SoundCount);
                    OpenPartCommands(1);
                }
            }

            return MenuResults.None;
        }

        private MenuResults ChoosePart(VillagePart StockPart)
        {
            if (Stock.GetPolygonLeft() < StockPart.PolygonCount)
            {
                ListSound.Add(SoundCancel);
                OpenNotice(Messages.GetText(MessagePolygonShort), Steps.List);
                return MenuResults.None;
            }

            ChosenCount = Stock.GetPlaceLimit(StockPart);
            if (ChosenCount <= 0)
            {
                ListSound.Add(SoundCancel);
                OpenNotice(Messages.GetText(MessagePlaceLimit), Steps.List);
                return MenuResults.None;
            }

            ChosenPart = StockPart;
            ListSound.Add(SoundDecide);
            return MenuResults.Place;
        }

        private void UpdateBreakAsk(VillageMenuPad Pad)
        {
            ActionCommandWindow.WindowResults WindowResult = UpdateWindow(Pad);
            if (WindowResult == ActionCommandWindow.WindowResults.No)
            {
                Step = Steps.List;
                ListSound.Add(SoundCancel);
            }
            else if (WindowResult == ActionCommandWindow.WindowResults.Yes)
            {
                Stock.Break(GetStockPart(), BreakCount);
                UpdateLists();
                ListSound.Add(SoundBreak);
                Steps NextStep = Steps.List;
                if (ListPlacePart.Count == 0)
                {
                    NextStep = Steps.Tabs;
                }

                OpenNotice(Messages.GetText(MessageBroken), NextStep);
            }
        }

        /// <summary>
        /// MenuGeoramaAnalyzeSelect: from one request to the next.
        /// </summary>
        private void UpdateAnalysis(VillageMenuPad Pad)
        {
            List<int> ListTop = Boards.GetRequestTops(Analysis, Stock, UnknownText);
            int LastTop = GetLastScroll(ListTop);
            int NewCursor = Math.Max(0, RequestCursor + Math.Sign(Pad.GetLineStep(1)));
            if (NewCursor < RequestCursor || (NewCursor > RequestCursor && ListTop[RequestCursor] < LastTop))
            {
                RequestCursor = NewCursor;
                ListSound.Add(SoundCursor);
            }

            if (Pad.IsCancelPressed)
            {
                Step = Steps.Tabs;
                ListSound.Add(SoundCancel);
            }
        }

        private static int GetLastScroll(List<int> ListTop)
        {
            return Math.Max(0, ListTop[ListTop.Count - 1] - VillageMenuBoards.AnalysisViewHeight);
        }

        /// <summary>
        /// MenuGeoramaCheckPointPush: down the lines of a house.
        /// </summary>
        private void UpdateHouse(VillageMenuPad Pad)
        {
            int NewCursor = Math.Max(0, Math.Min(HouseCursor + Pad.GetLineStep(HouseShownCount - 1), HouseLineLimit));
            if (NewCursor != HouseCursor)
            {
                HouseCursor = NewCursor;
                HouseTop = Math.Max(Math.Min(HouseTop, HouseCursor), HouseCursor - HouseShownCount + 1);
                ListSound.Add(SoundCursor);
            }

            if (Pad.IsCancelPressed)
            {
                IsHouseRead = false;
                ListSound.Add(SoundCancel);
            }
        }

        private void StepBoards()
        {
            for (int P = 0; P < PageCount; ++P)
            {
                if (ArrayList[P] != null)
                {
                    ArrayList[P].Step(P == (int)Page || (P == (int)Pages.Paint && Page == Pages.CleanUp));
                }
            }

            string[] ArrayFormName = { AnalysisFormName, PercentFormName, PreviewFormName, HouseFormName, CultureFormName };
            foreach (string FormName in ArrayFormName)
            {
                DicFormPosition[FormName] += (GetFormTarget(FormName) - DicFormPosition[FormName]) / SlideRate;
            }

            List<int> ListTop = Boards.GetRequestTops(Analysis, Stock, UnknownText);
            RequestScroll += (Math.Min(ListTop[RequestCursor], GetLastScroll(ListTop)) - RequestScroll) / SlideRate;
            ShownHouseTop += (HouseTop - ShownHouseTop) / SlideRate;
        }

        private Vector2 GetFormTarget(string FormName)
        {
            string ActionName = OutAction;
            switch (FormName)
            {
                case AnalysisFormName:
                case PercentFormName:
                    if (Page == Pages.Analysis)
                    {
                        ActionName = InAction;
                    }
                    break;

                case PreviewFormName:
                    if (Page < Pages.Culture)
                    {
                        ActionName = InAction;
                    }
                    break;

                default:
                    ActionName = HouseOutAction;
                    if (Page == Pages.Culture)
                    {
                        ActionName = HouseInAction;
                    }
                    break;
            }

            return GetActionPlace(FormName, ActionName);
        }

        /// <summary>
        /// The part the menu shows turning, or null.
        /// </summary>
        private VillagePart GetShownPart()
        {
            if (Page == Pages.Make && ListMakePart.Count > 0)
            {
                return ListMakePart[ArrayList[(int)Pages.Make].Cursor];
            }

            if (Page == Pages.Place && ListPlacePart.Count > 0)
            {
                return ListPlacePart[ArrayList[(int)Pages.Place].Cursor];
            }

            return null;
        }

        public void Draw(CustomSpriteBatch g, GameTime gameTime, AlphaTestEffect ModelEffect, GridFloor Floor)
        {
            Interface.BeginMenu(g, false, Rectangle.Empty);
            DrawBack(g, UpdateCount);
            g.End();
            for (int P = 0; P < PageCount; ++P)
            {
                if (ArrayList[P] != null)
                {
                    Boards.DrawList(g, ArrayList[P], P == (int)Page && Step != Steps.Tabs);
                }
            }

            DrawAnalysis(g);
            VillagePlacedPart ShownHouse = null;
            if (ListHouse.Count > 0)
            {
                ShownHouse = ListHouse[ArrayList[(int)Pages.Culture].Cursor];
            }

            DrawHouse(g, ShownHouse, DicFormPosition[HouseFormName], DicFormPosition[CultureFormName], Analysis.CulturePoint, ShownHouseTop);
            Interface.BeginMenu(g, false, Rectangle.Empty);
            Painter.DrawForm(g, Layout.GetForm(PreviewFormName), DicFormPosition[PreviewFormName]);
            g.End();
            if (GetShownPart() != null)
            {
                DrawPreview(g.GraphicsDevice, gameTime, ModelEffect, Floor, GetShownPart());
            }

            Interface.BeginMenu(g, false, Rectangle.Empty);
            DrawTitle(g);
            DrawMessage(g);
            DrawHand(g);
            g.End();
            if (Step == Steps.Make || Step == Steps.MakeAsk || (Step == Steps.Notice && StepAfterNotice == Steps.Make))
            {
                DrawMake(g);
            }

            Commands.Draw(g);
        }

        public void DrawBack(CustomSpriteBatch g, int BackUpdateCount)
        {
            Interface.FillBox(g, 0, 0, BrightSky2Interface.ScreenWidth, BrightSky2Interface.MenuHeight, Color.Black);
            Rectangle Source;
            Texture2D Sheet = Painter.GetPicture(BackPictureName, out Source);
            if (Sheet == null)
            {
                return;
            }

            int Offset = BackUpdateCount / BackMoveUpdates % BackTileSize - BackTileSize;
            for (int Y = Offset; Y < BrightSky2Interface.MenuHeight; Y += BackTileSize)
            {
                for (int X = Offset; X < BrightSky2Interface.ScreenWidth; X += BackTileSize)
                {
                    g.Draw(Sheet, new Rectangle(X, Y, BackTileSize, BackTileSize), Source, Color.White);
                }
            }
        }

        private void DrawAnalysis(CustomSpriteBatch g)
        {
            float BarShare = 0f;
            int LastTop = GetLastScroll(Boards.GetRequestTops(Analysis, Stock, UnknownText));
            if (LastTop > 0)
            {
                BarShare = RequestScroll / LastTop;
            }

            Boards.DrawAnalysis(g, DicFormPosition[AnalysisFormName], RequestScroll, BarShare, Page == Pages.Analysis && Step == Steps.List, Analysis, Stock, UnknownText);
            Vector2 Position = DicFormPosition[PercentFormName];
            if (Position.X >= BrightSky2Interface.ScreenWidth)
            {
                return;
            }

            int Percent = Analysis.GetPercent();
            float Height = GaugeHeight * Percent / 100f;
            Painter.DicNumberByPart[PercentPart] = Percent;
            Painter.ListHiddenPart.Clear();
            Painter.ListHiddenPart.Add(GaugePart);
            Painter.ListHiddenPart.Add(GaugeTopPart);
            Interface.BeginMenu(g, false, Rectangle.Empty);
            DrawFormPart(g, PercentFormName, "bg", Position);
            Rectangle Source;
            Texture2D Sheet = Painter.GetPicture(Layout.GetForm(PercentFormName).GetPart(GaugePart).TextureName, out Source);
            g.Draw(Sheet, new Rectangle((int)(Position.X + GaugeLeft), (int)(Position.Y + GaugeBottom - Height), Source.Width, (int)Height), Source, Color.White);
            Painter.ListHiddenPart.Add("bg");
            Painter.DrawForm(g, Layout.GetForm(PercentFormName), Position);
            Painter.ListHiddenPart.Clear();
            g.End();
        }

        /// <summary>
        /// One picture of a form on its own, under what the menu puts in it.
        /// </summary>
        private void DrawFormPart(CustomSpriteBatch g, string FormName, string PartName, Vector2 Position)
        {
            MenuFormPart ActivePart = Layout.GetForm(FormName).GetPart(PartName);
            Rectangle Source;
            Texture2D Sheet = Painter.GetPicture(ActivePart.TextureName, out Source);
            g.Draw(Sheet, new Rectangle((int)Position.X + ActivePart.X, (int)Position.Y + ActivePart.Y, ActivePart.Width, ActivePart.Height), Source, Color.White);
        }

        /// <summary>
        /// What a house is made of and who lives there, null for none, and the culture points under it.
        /// </summary>
        public void DrawHouse(CustomSpriteBatch g, VillagePlacedPart House, Vector2 Position, Vector2 CulturePosition, int CulturePoint, float ShownTop)
        {
            if (Position.X >= BrightSky2Interface.ScreenWidth)
            {
                return;
            }

            // The window's own marks and lines are drawn again with its text, which scrolls.
            Painter.ListHiddenPart.Clear();
            foreach (MenuFormPart ActivePart in Layout.GetForm(HouseFormName).ListPart)
            {
                if (ActivePart.Name.StartsWith("ULine") || ActivePart.Name == "住人" || "@ABCD".Contains(ActivePart.Name))
                {
                    Painter.ListHiddenPart.Add(ActivePart.Name);
                }
            }

            Painter.DicNumberByPart[CulturePart] = CulturePoint;
            Interface.BeginMenu(g, false, Rectangle.Empty);
            Painter.DrawForm(g, Layout.GetForm(HouseFormName), Position);
            Painter.ListHiddenPart.Clear();
            Painter.DrawForm(g, Layout.GetForm(CultureFormName), CulturePosition);
            g.End();

            List<string> ListLine = new List<string>();
            if (House != null)
            {
                ListLine.Add(House.Part.Name);
                DarkCloud2Townsperson Resident = Townspeople.GetTownsperson(House.Resident);
                if (Resident == null)
                {
                    ListLine.Add(string.Empty);
                }
                else
                {
                    ListLine.Add(Resident.Name);
                }

                foreach (VillagePlacedPart ActivePart in Map.GetChildParts(House))
                {
                    if (!ActivePart.Part.IsLost)
                    {
                        ListLine.Add(ActivePart.Part.Name);
                    }
                }
            }

            Boards.DrawHouse(g, Position, ListLine, ShownTop);
        }

        private void DrawTitle(CustomSpriteBatch g)
        {
            Painter.DicNumberByPart[PolygonPart] = Stock.GetPolygonLeft();
            Painter.ListHiddenPart.Clear();
            for (int T = 0; T < TitleCount; ++T)
            {
                if (T != VillageNumber)
                {
                    Painter.ListHiddenPart.Add("Title" + T);
                }
            }

            Painter.ListHiddenPart.Add("index14");
            for (int P = 0; P < PageCount; ++P)
            {
                if (P != (int)Page)
                {
                    Painter.ListHiddenPart.Add("b" + P);
                }
            }

            MenuForm TitleForm = Layout.GetForm(TitleFormName);
            Painter.DrawForm(g, TitleForm, TitleForm.StartPosition);
            Painter.ListHiddenPart.Clear();
        }

        /// <summary>
        /// What the page is for, or what the part under the list's cursor is.
        /// </summary>
        private void DrawMessage(CustomSpriteBatch g)
        {
            if (Page >= Pages.Culture)
            {
                return;
            }

            string Text = Messages.GetText(MessagePages + (int)Page);
            VillagePart ShownPart = GetShownPart();
            if (Step != Steps.Tabs && ShownPart != null)
            {
                Text = Boards.Wrap(ShownPart.Comment.Replace('\n', ' '), MessageWidth);
            }
            else if (Step != Steps.Tabs)
            {
                return;
            }

            string[] ArrayLine = Text.Split('\n');
            int Height = ArrayLine.Length * LineHeight + MessageMarginY * 2;
            Rectangle Place = new Rectangle(MessageLeft, MessageBottom - Height, MessageWidth + MessageMarginX * 2, Height);
            Window.DrawVersatile4(g, Place, 1f, 128);
            for (int L = 0; L < ArrayLine.Length; ++L)
            {
                Interface.Font.DrawPlainText(g, ArrayLine[L], Place.X + MessageMarginX, Place.Y + MessageMarginY + L * LineHeight, TextRed, TextGreen, TextBlue, 128);
            }
        }

        private void DrawHand(CustomSpriteBatch g)
        {
            if (Step == Steps.Tabs)
            {
                MenuForm TitleForm = Layout.GetForm(TitleFormName);
                MenuFormPart TabPart = TitleForm.GetPart("b" + (int)Page);
                Window.DrawSelectCursor(g, (int)TitleForm.StartPosition.X + TabPart.X - 24, (int)TitleForm.StartPosition.Y + TabPart.Y + 18, UpdateCount, 128);
            }
            else if (Step == Steps.List && IsHouseRead)
            {
                Vector2 Position = DicFormPosition[HouseFormName];
                Window.DrawSelectCursor(g, (int)Position.X - 18, (int)Position.Y + 44 + (int)((HouseCursor - ShownHouseTop) * LineHeight), UpdateCount, 128);
            }
            else if (Step == Steps.List && Page != Pages.Analysis)
            {
                Point HandPlace = GetListHandPlace(ArrayList[(int)Page]);
                Window.DrawSelectCursor(g, HandPlace.X, HandPlace.Y, UpdateCount, 128);
            }
        }

        private void DrawMake(CustomSpriteBatch g)
        {
            VillagePart MadePart = ListMakePart[ArrayList[(int)Pages.Make].Cursor];
            Interface.BeginMenu(g, false, Rectangle.Empty);
            Interface.FillBox(g, 0, 0, BrightSky2Interface.ScreenWidth, BrightSky2Interface.MenuHeight, BrightSkyInterface.GetColor(0, 0, 0, BackShade));
            g.End();
            if (Step == Steps.MakeAsk)
            {
                return;
            }

            string TitleText = ActionCommandWindow.Fill(Messages.GetText(MessageMakeTitle), MadePart.Name, MakeCount);
            Boards.DrawMaterials(g, MakeBoardTop, MadePart.ListMaterial, TitleText, MakeCount, MakeCursor, Stock.Bag, ItemTable);
            if (Step == Steps.Make)
            {
                Interface.BeginMenu(g, false, Rectangle.Empty);
                Point AnswerPlace = Boards.ArrayAnswerPlace[MakeCursor];
                Window.DrawSelectCursor(g, AnswerPlace.X - 40, AnswerPlace.Y, UpdateCount, 128);
                g.End();
            }
        }

        /// <summary>
        /// MenuMapPartsDraw: the part turns in its window, as large as it goes.
        /// </summary>
        private void DrawPreview(GraphicsDevice g, GameTime gameTime, AlphaTestEffect ModelEffect, GridFloor Floor, VillagePart ShownPart)
        {
            Viewport ScreenView = g.Viewport;
            float ScaleX = ScreenView.Width / (float)BrightSky2Interface.ScreenWidth;
            float ScaleY = ScreenView.Height / (float)BrightSky2Interface.MenuHeight;
            Vector2 Position = DicFormPosition[PreviewFormName];
            Rectangle Place = new Rectangle(ScreenView.X + (int)((Position.X + PreviewPlace.X) * ScaleX), ScreenView.Y + (int)((Position.Y + PreviewPlace.Y) * ScaleY),
                (int)(PreviewPlace.Width * ScaleX), (int)(PreviewPlace.Height * ScaleY));
            if (Place.Right > ScreenView.X + ScreenView.Width)
            {
                return;
            }

            Vector3 Center = (ShownPart.Minimum + ShownPart.Maximum) / 2f;
            float Radius = (ShownPart.Maximum - ShownPart.Minimum).Length() / 2f;
            if (Radius == 0f)
            {
                // The river has no model of its own.
                return;
            }

            float Distance = Radius * PreviewRoom / (float)Math.Sin(PreviewFieldOfView / 2f);
            Vector3 Eye = new Vector3(0f, (float)Math.Sin(PreviewPitch), (float)Math.Cos(PreviewPitch)) * Distance;
            Matrix View = Matrix.CreateLookAt(Eye, Vector3.Zero, Vector3.Up);
            Matrix Projection = Matrix.CreatePerspectiveFieldOfView(PreviewFieldOfView, 1f, Distance / 10f, Distance + Radius * 4f);
            Matrix World = Matrix.CreateTranslation(-Center) * Matrix.CreateRotationY(PreviewTurn);

            g.Viewport = new Viewport(Place);
            g.Clear(ClearOptions.DepthBuffer, Color.Black, 1f, 0);
            g.BlendState = BlendState.AlphaBlend;
            g.DepthStencilState = DepthStencilState.Default;
            g.RasterizerState = RasterizerState.CullNone;
            g.SamplerStates[0] = SamplerState.LinearWrap;
            foreach (PlacedPartModel ActiveModel in Floor.GetTemplateModels(ShownPart.TemplateName, Vector3.One))
            {
                ActiveModel.World *= World;
                ActiveModel.Draw(g, gameTime, ModelEffect, View, Projection);
            }

            g.Viewport = ScreenView;
        }
    }
}
