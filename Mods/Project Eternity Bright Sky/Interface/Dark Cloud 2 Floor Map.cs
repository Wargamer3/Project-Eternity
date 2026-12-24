using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The map of a dungeon (CMenuDngTree, CDngFreeMap): its floors and the passages between them, where the party chooses its next floor. Between two
    /// floors it is also the place to save and to leave the dungeon.
    /// </summary>
    public class DarkCloud2FloorMap
    {
        public enum MapResults { None, Chosen, Closed, Save }

        private enum Steps { Closed, Opening, Map, Board, Materials, Ask, Closing }

        private const string MapPictureName = "dt";
        private const string LightPictureName = "dtbg";
        private const string PiecePictureName = "dngop";
        private const string NamePictureName = "dtname";
        private const string BoardPictureName = "dngfibrd";
        private const string LeaveKeyName = "S";
        private const string SaveKeyName = "F5";
        private const string ConfirmKeyName = "X";
        private const string CancelKeyName = "Z";
        private const char KeyEnd = ':';
        private const int NoFloor = -1;
        private const int EntranceFloor = 0;

        private const int SoundCursor = 0;
        private const int SoundDecide = 1;
        private const int SoundCancel = 5;
        private const int SoundWindow = 0x13;

        private const int NamedMoveMessage = 61;
        private const int PaidMoveMessage = 63;
        private const int BoardHelpMessage = 64;
        private const int MaterialHelpMessage = 65;
        private const int HelpMessage = 81;
        private const int MedalMessage = 200;
        private const int BackMessage = 300;

        private const int CellWidth = 52;
        private const int CellHeight = 20;
        private const int RowShift = 16;
        private const int MiddleX = 256;
        private const int MiddleY = 208;
        private const int ViewLeft = 120;
        private const int ViewRight = 410;
        private const int ViewTop = 138;
        private const int ViewBottom = 286;
        private const int ViewMargin = 10;
        private const float MoveRate = 5f;
        private const float CursorRate = 4f;
        private const float FadeStep = 1f / 40f;
        private const float TileStep = 0.5f;
        private const float LightStep = 0.05f;
        private const float PulseStep = 0.0628318563f;
        private const int PieceTicks = 50;
        private const int ShadeStep = 3;
        private const int ShadeLimit = 64;
        private const int FullAlpha = 128;

        private const int PictureLeft = -30;
        private const int PictureTop = -42;
        private const int PictureWidth = 96;
        private const int PictureHeight = 66;
        private const int WidePictureWidth = 100;
        private const int WidePictureHeight = 68;
        private const int PicturesPerRow = 5;
        private const int BigPictureLeft = 192;
        private const int BigPictureTop = 198;
        private const int BigPictureSize = 96;
        private const int BigPicturesPerRow = 3;
        private const int LowBigPictureHeight = 90;
        private const int BigPictureRise = 26;
        private const int ShadowOffset = 8;
        private const int MarkedLevel = 192;
        private const int LineWidth = 3;
        private static readonly Color LineColor = new Color(212, 192, 144);
        private static readonly Rectangle StartSource = new Rectangle(96, 0, 96, 66);
        private static readonly Rectangle ExitSource = new Rectangle(192, 0, 96, 66);
        private static readonly Rectangle UnknownSource = new Rectangle(492, 66, 20, 30);
        private static readonly Vector2 UnknownOffset = new Vector2(40f, 25f);
        private static readonly Rectangle TileSource = new Rectangle(0, 256, 128, 128);
        private static readonly Rectangle LightSource = new Rectangle(388, 304, 124, 80);
        private static readonly Vector2 LightOffset = new Vector2(-38f, -31f);
        private static readonly Vector2 LightReach = new Vector2(62f, 40f);
        private static readonly Rectangle PieceSource = new Rectangle(0, 0, 30, 48);
        private static readonly Vector2 PieceOffset = new Vector2(4f, -30f);
        private static readonly Rectangle MarkSource = new Rectangle(192, 210, 64, 46);
        private static readonly Rectangle NameSource = new Rectangle(0, 0, 256, 96);
        private static readonly Rectangle MedalSource = new Rectangle(0, 182, 164, 56);
        private static readonly Rectangle MedalPlace = new Rectangle(286, 22, 164, 56);
        private const int MedalShadow = 3;
        private const int MedalNumberRight = 410;
        private const int MedalNumberTop = 39;
        private const int MedalTextLeft = 330;
        private const int MedalTextTop = 10;
        private const int DigitWidth = 16;
        private const int HandLeft = -58;
        private const int HandTop = -8;
        private const int HelpTop = 366;
        private const int LeaveHelpMiddle = 128;
        private const int SaveHelpMiddle = 384;
        private const int SaveHelpHop = 10;
        private const int BoardHelpLeft = 0x46;
        private const int BoardHelpRight = 0x14A;

        /// <summary>
        /// The labels of the way in, the way out and a boss, and where they go on the floor's picture.
        /// </summary>
        private static readonly Rectangle StartLabelSource = new Rectangle(0, 172, 62, 22);
        private static readonly Rectangle ExitLabelSource = new Rectangle(0, 194, 62, 20);
        private static readonly Rectangle BossLabelSource = new Rectangle(0, 216, 62, 20);
        private static readonly Vector2 LabelOffset = new Vector2(20f, -7f);
        private static readonly Vector2 BossLabelOffset = new Vector2(20f, 0f);

        /// <summary>
        /// The marks of the other ways on: the sun, the moon and the star.
        /// </summary>
        private const int RouteMarkLeft = 490;
        private const int RouteMarkSize = 22;
        private static readonly Vector2 RouteMarkOffset = new Vector2(4f, -2f);
        private static readonly Vector2 SlopeMarkOffset = new Vector2(6f, -2f);
        private static readonly Vector2 MineSlopeMarkOffset = new Vector2(13f, -11f);
        private const int ShortenedLength = 14;

        /// <summary>
        /// The two lines of each shape of passage in its cell, as the place of one end and the one of the other.
        /// </summary>
        private static readonly Vector4[][] ArrayShapeLine =
        {
            new Vector4[] { new Vector4(26f, 0f, 10f, 20f) },
            new Vector4[] { new Vector4(-6f, 11f, 46f, 11f) },
            new Vector4[] { new Vector4(19f, 11f, 46f, 11f), new Vector4(20f, 10f, 10f, 20f) },
            new Vector4[] { new Vector4(-6f, 11f, 19f, 11f), new Vector4(20f, 10f, 10f, 20f) },
            new Vector4[] { new Vector4(26f, 0f, 16f, 12f), new Vector4(18f, 11f, 46f, 11f) },
            new Vector4[] { new Vector4(-6f, 11f, 19f, 11f), new Vector4(26f, 0f, 17f, 10f) },
            new Vector4[] { new Vector4(11.5f, 20f, 46f, 11f) },
            new Vector4[] { new Vector4(-6.5f, 11f, 10f, 20f) },
            new Vector4[] { new Vector4(26.5f, 0f, 46f, 11f) },
            new Vector4[] { new Vector4(-7f, 11f, 27f, 0f) },
        };

        private readonly GraphicsDevice Device;
        private readonly BrightSky2Interface Interface;
        private readonly MessageWindow Window;
        private readonly MenuMessageBank Messages;
        private readonly List<string> ListLoadError;
        private readonly ActionCommandWindow Dialog;
        private readonly DarkCloud2FloorBoard Board;
        private readonly List<DarkCloud2FloorMapCell> ListCell;
        private Texture2D MapSheet;
        private Texture2D LightSheet;
        private Texture2D PieceSheet;
        private Texture2D NameSheet;
        private Texture2D BoardSheet;
        private GridDungeonMap Map;
        private List<int> ListGeostone;
        private int FirstGeostone;
        private int Medals;
        private DarkCloud2FloorMapCell PartyCell;
        private DarkCloud2FloorMapCell SelectedCell;
        private DarkCloud2FloorMapCell AskedCell;
        private Steps ActiveStep;
        private MapResults ClosingResult;

        /// <summary>
        /// Between two floors the party saves here and leaves the dungeon; from a town it only chooses a floor or stays.
        /// </summary>
        public bool IsSavePoint;

        /// <summary>
        /// Opened from the main menu in the dungeon: the floors are only looked at and the party can go to the entrance alone (DNG_TREE_MAP_FUNC_DUNGEON), for half
        /// its money while the floor still has its monsters.
        /// </summary>
        public bool IsFromMenu;
        public bool IsPaid;
        private bool IsSaved;
        private Vector2 Position;
        private Vector2 NextPosition;
        private Vector2 CursorPosition;
        private float Opacity;
        private float TileShift;
        private float LightRate;
        private float PulsePhase;
        private float HopPhase;
        private int PieceCount;
        private int UpdateCount;
        private int Shade;

        public int DungeonNumber;

        /// <summary>
        /// The floor chosen, the entrance (0) for the way out of the dungeon.
        /// </summary>
        public int ChosenFloor;
        public readonly List<int> ListSound;

        public DarkCloud2FloorMap(GraphicsDevice Device, BrightSky2Interface Interface, MessageWindow Window, DarkCloud2ItemTable ItemTable,
            List<string> ListLoadError)
        {
            this.Device = Device;
            this.Interface = Interface;
            this.Window = Window;
            this.ListLoadError = ListLoadError;
            Messages = new MenuMessageBank(BrightSky2Content.DataPath + BrightSky2Content.MenuDataFolder + BrightSky2Content.FloorMapMessageName,
                Interface.Font, false, ListLoadError);
            Dialog = new ActionCommandWindow(Interface, Window, ListLoadError);
            Board = new DarkCloud2FloorBoard(Device, Interface, Messages, ItemTable, ListLoadError);
            ListCell = new List<DarkCloud2FloorMapCell>();
            ListSound = new List<int>();
            ListGeostone = new List<int>();
            Map = null;
            ActiveStep = Steps.Closed;
            ClosingResult = MapResults.None;
            DungeonNumber = 0;
            ChosenFloor = EntranceFloor;
        }

        public bool IsOpen
        {
            get
            {
                return ActiveStep != Steps.Closed;
            }
        }

        /// <summary>
        /// The map of a dungeon with the party's piece on a floor (CMenuDngTree's open): the cursor starts on the first floor that is still to be gone
        /// through, on the party's one without any and on a floor of its own.
        /// </summary>
        public void Open(GridDungeon Dungeon, GridDungeonDefinition Definition, ActionFloorTask FloorTask, int PartyFloor, bool IsSavePoint)
        {
            this.IsSavePoint = IsSavePoint;
            IsFromMenu = false;
            IsPaid = false;
            IsSaved = false;
            Map = Dungeon.Map;
            if (DungeonNumber != Dungeon.Number)
            {
                DungeonNumber = Dungeon.Number;
                LoadPictures();
            }

            FloorTask.DescribeFloors(DungeonNumber, Definition);
            BuildCells(FloorTask);
            PartyCell = GetFloorCell(PartyFloor);
            SelectedCell = PartyCell;
            if (!PartyCell.Cell.HasBigPicture())
            {
                SelectMarkedFloor();
            }

            Position = new Vector2(MiddleX, MiddleY) - GetBoardPlace(SelectedCell.Cell);
            NextPosition = Position;
            CursorPosition = GetHandPlace();
            Dialog.Close();
            ActiveStep = Steps.Opening;
            Opacity = 0f;
            LightRate = 0f;
            Shade = 0;
        }

        /// <summary>
        /// What the party has, for the board of a floor: its medals, its geostones and the games it knows.
        /// </summary>
        public void SetParty(GridDungeonDefinition Definition, int Medals, List<int> ListGeostone, int FirstGeostone, bool IsFishingOpen, bool IsSphedaOpen)
        {
            this.Medals = Medals;
            this.ListGeostone = ListGeostone;
            this.FirstGeostone = FirstGeostone;
            Board.SetDungeon(DungeonNumber, Definition, IsFishingOpen, IsSphedaOpen);
        }

        /// <summary>
        /// The game was saved: the line that asks to does not move any more.
        /// </summary>
        public void SetSaved()
        {
            IsSaved = true;
        }

        public void Close()
        {
            ActiveStep = Steps.Closed;
        }

        private Texture2D LoadPicture(string PictureName)
        {
            return BrightSky2Interface.LoadSheet(Device, BrightSky2Content.GetTexturePath(
                BrightSky2Content.GetFloorMapTextureFolder(DungeonNumber - GridDungeon.FirstDungeon), PictureName), ListLoadError);
        }

        private void LoadPictures()
        {
            MapSheet = LoadPicture(MapPictureName);
            LightSheet = LoadPicture(LightPictureName);
            PieceSheet = LoadPicture(PiecePictureName);
            NameSheet = LoadPicture(NamePictureName);
            BoardSheet = LoadPicture(BoardPictureName);
        }

        /// <summary>
        /// CheckDrawGlidInfo: a passage is known once the party may go to the floors at its two ends.
        /// </summary>
        private void BuildCells(ActionFloorTask FloorTask)
        {
            ListCell.Clear();
            foreach (GridDungeonMapCell ActiveCell in Map.ListCell)
            {
                ActionFloorRecord Record = null;
                if (ActiveCell.IsFloor)
                {
                    Record = FloorTask.GetRecord(DungeonNumber, ActiveCell.FloorNumber);
                }

                ListCell.Add(new DarkCloud2FloorMapCell(ActiveCell, Record));
            }

            foreach (DarkCloud2FloorMapCell ActiveCell in ListCell)
            {
                if (!ActiveCell.Cell.IsFloor)
                {
                    continue;
                }

                for (int S = 0; S < GridDungeonMapCell.SideCount; ++S)
                {
                    DarkCloud2FloorMapCell LinkedCell = GetFloorCell(ActiveCell.Cell.ArrayLinkedFloor[S]);
                    if (LinkedCell != null && LinkedCell.Record.IsOpen && ActiveCell.Record.IsOpen)
                    {
                        OpenPassages(ActiveCell.Cell, S);
                    }
                }

                if (ActiveCell.Cell.HasBigPicture() && ActiveCell.IsVisited())
                {
                    ShortenPassage(ActiveCell.Cell);
                }
            }
        }

        private void OpenPassages(GridDungeonMapCell FloorCell, int Side)
        {
            List<GridDungeonMapCell> ListPassage = Map.GetPassages(FloorCell, Side);
            foreach (DarkCloud2FloorMapCell ActiveCell in ListCell)
            {
                if (ListPassage.Contains(ActiveCell.Cell))
                {
                    ActiveCell.IsOpened = true;
                }
            }
        }

        private void ShortenPassage(GridDungeonMapCell FloorCell)
        {
            foreach (DarkCloud2FloorMapCell ActiveCell in ListCell)
            {
                if (!ActiveCell.Cell.IsFloor && ActiveCell.Cell.Row == FloorCell.Row && ActiveCell.Cell.Column == FloorCell.Column + 1)
                {
                    ActiveCell.IsShortened = true;
                }
            }
        }

        /// <summary>
        /// Null for a floor the map does not have.
        /// </summary>
        private DarkCloud2FloorMapCell GetFloorCell(int FloorNumber)
        {
            if (FloorNumber == NoFloor)
            {
                return null;
            }

            foreach (DarkCloud2FloorMapCell ActiveCell in ListCell)
            {
                if (ActiveCell.Cell.IsFloor && ActiveCell.Cell.FloorNumber == FloorNumber)
                {
                    return ActiveCell;
                }
            }

            return null;
        }

        private void SelectMarkedFloor()
        {
            DarkCloud2FloorMapCell MarkedCell = null;
            foreach (DarkCloud2FloorMapCell ActiveCell in ListCell)
            {
                if (ActiveCell.Cell.IsFloor && ActiveCell.IsMarked()
                    && (MarkedCell == null || ActiveCell.Cell.FloorNumber < MarkedCell.Cell.FloorNumber))
                {
                    MarkedCell = ActiveCell;
                }
            }

            if (MarkedCell != null)
            {
                SelectedCell = MarkedCell;
            }
        }

        private static Vector2 GetBoardPlace(GridDungeonMapCell PlacedCell)
        {
            return new Vector2(PlacedCell.Column * CellWidth - PlacedCell.Row * RowShift, PlacedCell.Row * CellHeight);
        }

        private Vector2 GetHandPlace()
        {
            return GetBoardPlace(SelectedCell.Cell) + Position + new Vector2(HandLeft, HandTop);
        }

        public MapResults Update(VillageMenuPad Pad)
        {
            StepMotion();
            switch (ActiveStep)
            {
                case Steps.Opening:
                    Opacity = Math.Min(1f, Opacity + FadeStep);
                    if (Opacity >= 1f)
                    {
                        ActiveStep = Steps.Map;
                    }

                    break;

                case Steps.Closing:
                    Opacity = Math.Max(0f, Opacity - FadeStep);
                    if (Opacity <= 0f)
                    {
                        ActiveStep = Steps.Closed;
                        return ClosingResult;
                    }

                    break;

                case Steps.Map:
                    return UpdateMap(Pad);

                case Steps.Board:
                    UpdateBoard(Pad);
                    break;

                case Steps.Materials:
                    if (Pad.IsTrianglePressed || Pad.IsCancelPressed)
                    {
                        ListSound.Add(SoundDecide);
                        Board.TurnPage();
                        if (!Board.IsListShown)
                        {
                            ActiveStep = Steps.Board;
                        }
                    }

                    break;

                case Steps.Ask:
                    UpdateAsk(Pad);
                    break;
            }

            return MapResults.None;
        }

        private void StepMotion()
        {
            ++UpdateCount;
            TileShift = (TileShift + TileStep) % TileSource.Width;
            LightRate = Math.Min(1f, LightRate + LightStep);
            PulsePhase = MathHelper.WrapAngle(PulsePhase + PulseStep);
            HopPhase = (HopPhase + PulseStep) % MathHelper.Pi;
            PieceCount = (PieceCount + 1) % PieceTicks;
            Position = new Vector2(GetNextPlace(Position.X, NextPosition.X), GetNextPlace(Position.Y, NextPosition.Y));
            CursorPosition += (GetHandPlace() - CursorPosition) / CursorRate;
            if (ActiveStep == Steps.Board || ActiveStep == Steps.Materials)
            {
                Shade = Math.Min(ShadeLimit, Shade + ShadeStep);
            }
            else if (ActiveStep != Steps.Closing)
            {
                Shade = Math.Max(0, Shade - ShadeStep);
            }

            Board.Step();
        }

        private static float GetNextPlace(float Place, float NextPlace)
        {
            float MovedPlace = Place + (NextPlace - Place) / MoveRate;
            if (Math.Abs(MovedPlace - NextPlace) < 1f)
            {
                return NextPlace;
            }

            return MovedPlace;
        }

        private MapResults UpdateMap(VillageMenuPad Pad)
        {
            int Side = NoFloor;
            if (Pad.IsUpPressed)
            {
                Side = GridDungeonMap.Up;
            }
            else if (Pad.IsDownPressed)
            {
                Side = GridDungeonMap.Down;
            }
            else if (Pad.IsLeftPressed)
            {
                Side = GridDungeonMap.Left;
            }
            else if (Pad.IsRightPressed)
            {
                Side = GridDungeonMap.Right;
            }

            if (Side != NoFloor)
            {
                MoveCursor(GetFloorCell(SelectedCell.Cell.ArrayKeyFloor[Side]));
            }

            if (Pad.IsConfirmPressed)
            {
                ChooseFloor(SelectedCell);
            }
            else if (IsFromMenu && Pad.IsCancelPressed)
            {
                ListSound.Add(SoundCancel);
                Leave(MapResults.Closed);
            }
            else if (Pad.IsCancelPressed || Pad.IsSquarePressed)
            {
                ChooseFloor(GetFloorCell(EntranceFloor));
            }
            else if (Pad.IsTrianglePressed && IsSavePoint)
            {
                ListSound.Add(SoundDecide);
                return MapResults.Save;
            }

            return MapResults.None;
        }

        /// <summary>
        /// SetNextRoomPos: the map slides only as far as the floor needs to be in view.
        /// </summary>
        private void MoveCursor(DarkCloud2FloorMapCell NextCell)
        {
            if (NextCell == null || NextCell == SelectedCell)
            {
                return;
            }

            ListSound.Add(SoundCursor);
            SelectedCell = NextCell;
            LightRate = 0f;
            Vector2 Place = GetBoardPlace(NextCell.Cell) + Position;
            Vector2 ViewedPlace = new Vector2(MathHelper.Clamp(Place.X, ViewLeft, ViewRight), Math.Max(ViewTop, Place.Y));
            if (ViewedPlace.Y - ViewMargin > ViewBottom)
            {
                ViewedPlace.Y = ViewBottom - ViewMargin;
            }

            NextPosition = Position + ViewedPlace - Place;
        }

        private void ChooseFloor(DarkCloud2FloorMapCell FloorCell)
        {
            bool IsEntrance = FloorCell.Cell.FloorNumber == EntranceFloor;
            if (!FloorCell.Record.IsOpen || (IsFromMenu && !IsEntrance && FloorCell.Cell.IsNamed()))
            {
                ListSound.Add(SoundCancel);
                return;
            }

            if (!IsSavePoint && !IsFromMenu && FloorCell.Cell.FloorNumber == EntranceFloor)
            {
                ListSound.Add(SoundCancel);
                Leave(MapResults.Closed);
                return;
            }

            ListSound.Add(SoundWindow);
            AskedCell = FloorCell;
            if (FloorCell.Cell.IsNamed())
            {
                ActiveStep = Steps.Ask;
                int MoveMessage = NamedMoveMessage;
                if (IsPaid)
                {
                    MoveMessage = PaidMoveMessage;
                }

                Dialog.OpenAsk(ActionCommandWindow.Fill(Messages.GetText(MoveMessage), Board.GetTitle(FloorCell.Cell.FloorNumber), 0), 1);
                return;
            }

            ActiveStep = Steps.Board;
            Board.SetFloor(FloorCell.Record, ListGeostone.Contains(FirstGeostone + FloorCell.Cell.FloorNumber));
            Board.IsShown = true;
        }

        private void Leave(MapResults Result)
        {
            ClosingResult = Result;
            ActiveStep = Steps.Closing;
        }

        private void AcceptFloor()
        {
            ListSound.Add(SoundDecide);
            ChosenFloor = AskedCell.Cell.FloorNumber;
            Board.IsShown = false;
            Leave(MapResults.Chosen);
        }

        private void UpdateBoard(VillageMenuPad Pad)
        {
            if (Pad.IsConfirmPressed && !IsFromMenu)
            {
                AcceptFloor();
            }
            else if (Pad.IsCancelPressed)
            {
                ListSound.Add(SoundCancel);
                Board.IsShown = false;
                ActiveStep = Steps.Map;
            }
            else if (Pad.IsTrianglePressed && Board.ListMaterial.Count > 0)
            {
                ListSound.Add(SoundDecide);
                Board.OpenList();
                ActiveStep = Steps.Materials;
            }
        }

        private void UpdateAsk(VillageMenuPad Pad)
        {
            ActionCommandWindow.WindowResults Answer = Dialog.Update(Pad.IsUpPressed, Pad.IsDownPressed, Pad.IsLeftPressed, Pad.IsRightPressed, Pad.IsConfirmPressed,
                Pad.IsCancelPressed);
            switch (Answer)
            {
                case ActionCommandWindow.WindowResults.Cursor:
                    ListSound.Add(SoundCursor);
                    break;

                case ActionCommandWindow.WindowResults.Yes:
                    AcceptFloor();
                    break;

                case ActionCommandWindow.WindowResults.No:
                    ListSound.Add(SoundCancel);
                    ActiveStep = Steps.Map;
                    break;
            }
        }

        public void Draw(CustomSpriteBatch g)
        {
            Interface.BeginMenu(g, false, Rectangle.Empty);
            for (int X = 0; X <= BrightSky2Interface.ScreenWidth / TileSource.Width; ++X)
            {
                for (int Y = 0; Y <= BrightSky2Interface.MenuHeight / TileSource.Height + 1; ++Y)
                {
                    g.Draw(MapSheet, new Vector2(TileShift + (X - 1) * TileSource.Width, TileShift + (Y - 1) * TileSource.Height), TileSource, Color.White);
                }
            }

            g.End();
            Interface.BeginMenu(g, true, Rectangle.Empty);
            g.Draw(LightSheet, new Rectangle(0, 0, BrightSky2Interface.ScreenWidth, BrightSky2Interface.MenuHeight), Color.White);
            Vector2 Reach = LightReach * (1f - LightRate);
            Vector2 LightPlace = GetBoardPlace(SelectedCell.Cell) + Position + LightOffset + Reach;
            Vector2 LightScale = new Vector2(1f - 2f * Reach.X / LightSource.Width, 1f - 2f * Reach.Y / LightSource.Height);
            g.Draw(MapSheet, LightPlace, LightSource, Color.White * 0.5f, 0f, Vector2.Zero, LightScale, SpriteEffects.None, 0f);
            g.End();

            Interface.BeginMenu(g, false, Rectangle.Empty);
            foreach (DarkCloud2FloorMapCell ActiveCell in ListCell)
            {
                Vector2 Place = GetBoardPlace(ActiveCell.Cell) + Position;
                if (ActiveCell.Cell.IsFloor)
                {
                    DrawFloor(g, ActiveCell, Place);
                }
                else
                {
                    DrawPassage(g, ActiveCell, Place + new Vector2(ShadowOffset), Color.Black * 0.05f, Color.Black * 0.05f);
                    DrawPassage(g, ActiveCell, Place, LineColor, Color.White);
                }
            }

            DrawPartyPiece(g);
            foreach (DarkCloud2FloorMapCell ActiveCell in ListCell)
            {
                if (ActiveCell.Cell.IsFloor && ActiveCell.IsMarked())
                {
                    DrawMark(g, GetPicturePlace(ActiveCell, GetBoardPlace(ActiveCell.Cell) + Position));
                }
            }

            DrawFront(g);
            g.End();
            Dialog.Draw(g);
            Interface.BeginMenu(g, false, Rectangle.Empty);
            Interface.FillBox(g, 0, 0, BrightSky2Interface.ScreenWidth, BrightSky2Interface.MenuHeight, Color.Black * (1f - Opacity));
            g.End();
        }

        private static Vector2 GetPicturePlace(DarkCloud2FloorMapCell FloorCell, Vector2 Place)
        {
            Vector2 PicturePlace = Place + new Vector2(PictureLeft, PictureTop);
            if (FloorCell.IsVisited() && FloorCell.Cell.HasBigPicture())
            {
                PicturePlace.Y -= BigPictureRise;
            }

            return PicturePlace;
        }

        private static Rectangle GetPictureSource(DarkCloud2FloorMapCell FloorCell)
        {
            int PictureNumber = FloorCell.Cell.PictureNumber;
            if (!FloorCell.IsVisited())
            {
                return new Rectangle(0, 0, PictureWidth, PictureHeight);
            }

            if (FloorCell.Cell.FloorKind == GridDungeonMapCell.FloorKinds.Start)
            {
                return StartSource;
            }

            if (FloorCell.Cell.FloorKind == GridDungeonMapCell.FloorKinds.Exit)
            {
                return ExitSource;
            }

            if (FloorCell.Cell.HasBigPicture())
            {
                int BigPictureHeight = BigPictureSize;
                if (PictureNumber >= BigPicturesPerRow)
                {
                    BigPictureHeight = LowBigPictureHeight;
                }

                return new Rectangle(BigPictureLeft + PictureNumber % BigPicturesPerRow * BigPictureSize,
                    BigPictureTop + PictureNumber / BigPicturesPerRow * BigPictureSize, BigPictureSize, BigPictureHeight);
            }

            return new Rectangle(PictureNumber % PicturesPerRow * PictureWidth, (1 + PictureNumber / PicturesPerRow) * PictureHeight, PictureWidth, PictureHeight);
        }

        /// <summary>
        /// DrawRoomOne: the floor's picture over its shadow, brighter and darker while it is still to be gone through.
        /// </summary>
        private void DrawFloor(CustomSpriteBatch g, DarkCloud2FloorMapCell FloorCell, Vector2 Place)
        {
            Vector2 PicturePlace = GetPicturePlace(FloorCell, Place);
            Rectangle Source = GetPictureSource(FloorCell);
            g.Draw(MapSheet, PicturePlace + new Vector2(ShadowOffset), Source, Color.Black * 0.25f);
            Vector2 PictureSize = new Vector2(PictureWidth, PictureHeight);
            if (DungeonNumber >= GridDungeon.MountGundor)
            {
                PictureSize = new Vector2(WidePictureWidth, WidePictureHeight);
            }

            if (FloorCell.IsVisited() && FloorCell.Cell.HasBigPicture())
            {
                PictureSize = new Vector2(BigPictureSize);
            }

            int Level = FullAlpha;
            if (FloorCell.IsMarked())
            {
                Level = MarkedLevel;
                if (PulsePhase > 0f)
                {
                    Level = FullAlpha * 7 / 8;
                }
            }

            Color PictureColor = BrightSkyInterface.GetColor(Level, Level, Level, FullAlpha);
            Vector2 PictureScale = new Vector2(PictureSize.X / Source.Width, PictureSize.Y / Source.Height);
            g.Draw(MapSheet, PicturePlace, Source, PictureColor, 0f, Vector2.Zero, PictureScale, SpriteEffects.None, 0f);
            if (!FloorCell.IsVisited())
            {
                if (FloorCell != PartyCell)
                {
                    g.Draw(MapSheet, PicturePlace + UnknownOffset, UnknownSource, PictureColor);
                }

                return;
            }

            switch (FloorCell.Cell.FloorKind)
            {
                case GridDungeonMapCell.FloorKinds.Start:
                    g.Draw(NameSheet, PicturePlace + LabelOffset, StartLabelSource, Color.White);
                    break;

                case GridDungeonMapCell.FloorKinds.Exit:
                    g.Draw(NameSheet, PicturePlace + LabelOffset, ExitLabelSource, Color.White);
                    break;

                case GridDungeonMapCell.FloorKinds.Boss:
                    g.Draw(NameSheet, PicturePlace + BossLabelOffset, BossLabelSource, Color.White);
                    break;
            }
        }

        /// <summary>
        /// DrawRoot: the passage's lines, and the mark of the way on it is once it is known.
        /// </summary>
        private void DrawPassage(CustomSpriteBatch g, DarkCloud2FloorMapCell PassageCell, Vector2 Place, Color PassageColor, Color MarkColor)
        {
            GridDungeonMapCell ShownCell = PassageCell.Cell;
            foreach (Vector4 ActiveLine in ArrayShapeLine[ShownCell.Shape])
            {
                Vector2 Start = Place + new Vector2(ActiveLine.X, ActiveLine.Y);
                Vector2 End = Place + new Vector2(ActiveLine.Z, ActiveLine.W);
                if (ShownCell.Shape == 1 && PassageCell.IsShortened)
                {
                    Start.X += ShortenedLength;
                }

                Vector2 Line = End - Start;
                g.Draw(Interface.PixelTexture, Start, null, PassageColor, (float)Math.Atan2(Line.Y, Line.X), new Vector2(0f, 0.5f),
                    new Vector2(Line.Length(), LineWidth), SpriteEffects.None, 0f);
            }

            if (ShownCell.Route == 0 || !PassageCell.IsOpened || !ShownCell.IsMarkShown)
            {
                return;
            }

            Vector2 MarkOffset = RouteMarkOffset;
            if (ShownCell.Shape == 0)
            {
                MarkOffset = SlopeMarkOffset;
                if (DungeonNumber == GridDungeon.ZelmiteMine)
                {
                    MarkOffset = MineSlopeMarkOffset;
                }
            }

            Rectangle Source = new Rectangle(RouteMarkLeft, (ShownCell.Route - 1) * RouteMarkSize, RouteMarkSize, RouteMarkSize);
            g.Draw(MapSheet, Place + MarkOffset, Source, MarkColor);
        }

        private void DrawPartyPiece(CustomSpriteBatch g)
        {
            float Wave = (float)Math.Sin(PulseStep * PieceCount);
            Vector2 Place = GetBoardPlace(PartyCell.Cell) + Position + PieceOffset;
            Place.Y -= 6f * Wave;
            int Level = (int)(FullAlpha + 16f + 16f * Wave);
            g.Draw(PieceSheet, Place, PieceSource, BrightSkyInterface.GetColor(Level, Level, Level, FullAlpha));
        }

        private void DrawMark(CustomSpriteBatch g, Vector2 PicturePlace)
        {
            float Bob = 0.71875f * 6f * (float)Math.Sin(-PulsePhase);
            Vector2 Place = PicturePlace + new Vector2(64f, 4f - Bob);
            Vector2 MarkScale = new Vector2((MarkSource.Width + Bob) / MarkSource.Width, (MarkSource.Height + Bob) / MarkSource.Height);
            g.Draw(NameSheet, Place, MarkSource, Color.White, 0f, Vector2.Zero, MarkScale, SpriteEffects.None, 0f);
        }

        /// <summary>
        /// What is written over the map: the board of a floor on a darker map with the party's medals, the dungeon's name, the keys and the hand.
        /// </summary>
        private void DrawFront(CustomSpriteBatch g)
        {
            Interface.FillBox(g, 0, 0, BrightSky2Interface.ScreenWidth, BrightSky2Interface.MenuHeight, BrightSkyInterface.GetPlainColor(0, 0, 0, Shade));
            if (Shade > 0)
            {
                int MedalAlpha = Shade * 2;
                Rectangle ShadowPlace = MedalPlace;
                ShadowPlace.Offset(MedalShadow, MedalShadow);
                g.Draw(BoardSheet, ShadowPlace, MedalSource, BrightSkyInterface.GetColor(0, 0, 0, MedalAlpha / 3));
                g.Draw(BoardSheet, MedalPlace, MedalSource, BrightSkyInterface.GetAlpha(MedalAlpha));
                string MedalText = Messages.GetText(MedalMessage).Split('\n')[0];
                Interface.Font.DrawText(g, MedalText, MedalTextLeft, MedalTextTop, FullAlpha, FullAlpha, FullAlpha, MedalAlpha);
                string MedalCount = Medals.ToString();
                Interface.Font.DrawText(g, MedalCount, MedalNumberRight - MedalCount.Length * DigitWidth, MedalNumberTop, FullAlpha, FullAlpha, FullAlpha, MedalAlpha);
            }

            Board.Draw(g);
            g.Draw(NameSheet, new Vector2(4f, 4f), NameSource, Color.Black * 0.25f);
            g.Draw(NameSheet, Vector2.Zero, NameSource, Color.White);
            if (ActiveStep == Steps.Board)
            {
                DrawBoardHelp(g);
            }
            else if (ActiveStep == Steps.Map || ActiveStep == Steps.Opening)
            {
                DrawMapHelp(g);
                Window.DrawSelectCursor(g, (int)CursorPosition.X, (int)CursorPosition.Y, UpdateCount, FullAlpha);
            }
        }

        /// <summary>
        /// A help line of the game with our key in place of its button.
        /// </summary>
        private static string GetKeyText(string KeyName, string Line)
        {
            return KeyName + KeyEnd + " " + Line.Substring(Line.IndexOf(KeyEnd) + 1).Trim();
        }

        private void DrawMapHelp(CustomSpriteBatch g)
        {
            if (IsFromMenu)
            {
                DrawHelpLine(g, GetKeyText(CancelKeyName, Messages.GetText(BackMessage)), LeaveHelpMiddle, HelpTop, FullAlpha);
                return;
            }

            if (!IsSavePoint)
            {
                DrawHelpLine(g, GetKeyText(LeaveKeyName, Messages.GetText(BackMessage)), LeaveHelpMiddle, HelpTop, FullAlpha);
                return;
            }

            string[] ArrayLine = Messages.GetText(HelpMessage).Split('\n');
            DrawHelpLine(g, GetKeyText(LeaveKeyName, ArrayLine[0]), LeaveHelpMiddle, HelpTop, FullAlpha);
            string SaveText = GetKeyText(SaveKeyName, ArrayLine[1]);
            if (IsSaved)
            {
                DrawHelpLine(g, SaveText, SaveHelpMiddle, HelpTop, FullAlpha);
                return;
            }

            DrawHelpLine(g, SaveText, SaveHelpMiddle, HelpTop - (int)(SaveHelpHop * (float)Math.Sin(HopPhase)), 0);
        }

        private void DrawHelpLine(CustomSpriteBatch g, string Text, int Middle, int Y, int Blue)
        {
            Interface.Font.DrawText(g, Text, Middle - Interface.Font.GetTextWidth(Text) / 2, Y, FullAlpha, FullAlpha, Blue, FullAlpha);
        }

        private void DrawBoardHelp(CustomSpriteBatch g)
        {
            int Y = BrightSky2Interface.MenuHeight - 0x32;
            int HelpNumber = BoardHelpMessage;
            if (Board.ListMaterial.Count > 0)
            {
                HelpNumber = MaterialHelpMessage;
                Y = BrightSky2Interface.MenuHeight - 0x46;
            }

            string[] ArrayLine = Messages.GetText(HelpNumber).Split('\n');
            if (!IsFromMenu)
            {
                DrawKeyLine(g, GetKeyText(ConfirmKeyName, ArrayLine[0]), BoardHelpLeft, Y);
            }

            DrawKeyLine(g, GetKeyText(CancelKeyName, ArrayLine[1]), BoardHelpRight, BrightSky2Interface.MenuHeight - 0x32);
            if (ArrayLine.Length > 2)
            {
                DrawKeyLine(g, GetKeyText(SaveKeyName, ArrayLine[2]), BoardHelpLeft, BrightSky2Interface.MenuHeight - 0x2C);
            }
        }

        private void DrawKeyLine(CustomSpriteBatch g, string Text, int X, int Y)
        {
            Interface.Font.DrawText(g, Text, X, Y, FullAlpha, FullAlpha, FullAlpha, FullAlpha);
        }
    }
}
