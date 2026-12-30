using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The town menu's world map (BTLMENU_PAGE_MOVE, MENU_MOVE_WORLD_MAP: InitMenuMove, MenuMoveKey, DrawMenuMove, LoadWorldMap,
    /// GetTownOrDngPos, GetNearWorldPos, DrawMapCheck of battlemenu.cpp). The region's map (w_map1N, the furthest region visited) unrolls
    /// over 80 ticks (KEY 2 to 50 at 0.6), its sixteen places projected once it is flat; visited places get a red mark (the start one purple),
    /// the hand eases toward the chosen place and its name shows over it. The directions pick the nearest visited place on their side; Cross
    /// zooms 16 steps toward it (mapo += (-x / 15, -y / 15, 2.4)) and asks "Move to ...?" in the help window, Cross again jumps there and
    /// Circle zooms back silently. Cross on the place Toan stands on, or on a place Bright Sky has no map for, is refused. The screen draws the
    /// 3D map (GetWorld, View, Projection) between the dimmed scene and this page's sprites.
    /// </summary>
    public class WorldMapPage
    {
        public enum PageStates { Closed, Open, Select, ZoomIn, Confirm, ZoomOut, Close }

        public enum PageResults { None, Jump }

        public const string ModelFolder = "commenu/a_usa/map";
        public const string SheetName = "menumove";
        public const int PlaceCount = 16;
        public const int RegionCount = 6;
        public const int NoPlace = -1;

        /// <summary>
        /// SE_WORLD_MAP_OPEN, as the map is loaded.
        /// </summary>
        public const int OpenSound = 155;

        private const float ModelScale = 2.2f;
        private const float EyeDistance = 60f;
        private const float Projection = 800f;
        private const int ScreenCentreX = 320;
        private const int ScreenCentreY = 240;
        private const float FirstFrame = 2f;
        private const float FrameStep = 0.6f;
        private const float HeldFrame = 49.4f;
        private const float FramesPerSecond = 36f;
        private const int UnrollTicks = 80;
        private const int PageTicks = 0x14;
        private const int ZoomSteps = 16;
        private const float ZoomDepthStep = 2.4f;
        private const float ZoomSideDivisor = 15f;
        private const int OpenAlphaStep = 6;
        private const int CloseAlphaStep = 8;
        private const int ZoomInTextStep = 10;
        private const int ZoomOutTextStep = 6;
        private const int FullAlpha = 0x80;
        private const float CursorEase = 3f;
        private const int CursorStartX = 328;
        private const int CursorStartY = 164;
        private const int PlaceShiftX = 4;
        private const int PlaceShiftY = 0x2A;
        private const int NamePlateRise = 0x22;
        private const int NearestLimit = 600000;
        private const int ArrivedSlack = 4;
        private const float VibeRateX = 0.0805537f;
        private const float VibeRateY = 0.1163553f;
        private const int MarkWidth = 16;
        private const int MarkHeight = 15;
        private const int ConfirmMessage = 0x139;

        /// <summary>
        /// PortDrawMenuMove's title, on the page a script opens.
        /// </summary>
        private const int TitleX = 0x3C;
        private const int TitleY = 0x28;
        private const int TitleWidth = 0xE0;
        private const int TitleHeight = 0x28;
        private const int QuestionShiftX = 12;
        private const float QuestionExtraColumns = 1.2f;
        private const short NameValueCode = -0x402;
        private const short ValueTextCode = -0x2ED;

        public static readonly string[] ArrayRegionPack = { "matatagi", "queen", "musuka", "moon", "dark", "lastdng" };

        /// <summary>
        /// TownOrDngPos and MenuGrobalMapNoTbl: each place's frame, its MapJump target (the game's map number, dungeons from 200) and its
        /// name in system_1.mes.
        /// </summary>
        public static readonly string[] ArrayPlaceFrame = { "e01", "d01", "e02", "d02", "s04", "e03", "d03", "e04", "s32", "d04", "s13", "e05", "d05", "s30",
            "d06", "xx" };
        public static readonly int[] ArrayPlaceMap = { 0, 200, 1, 201, 14, 2, 202, 3, 42, 203, 23, 4, 204, 40, 205, 60 };
        private static readonly int[] ArrayPlaceName = { 10, 11, 12, 13, 14, 15, 16, 17, 23, 18, 19, 20, 21, 24, 22, 25 };

        /// <summary>
        /// The place frames in the map's model space (under skin__s, which does not move: the same in every region and pose).
        /// </summary>
        private static readonly Vector3[] ArrayPlaceModel =
        {
            new Vector3(0.487885f, 0.97577f, 0.339411f), new Vector3(-0.676952f, 1.462853f, 0.339411f), new Vector3(-0.150612f, -1.340282f, 0.339411f),
            new Vector3(-1.934716f, 0.269178f, 0.339411f), new Vector3(-2.119776f, 1.547773f, 0.339411f), new Vector3(-4.071316f, 0.286002f, 0.339411f),
            new Vector3(-5.905091f, 0.336472f, 0.339411f), new Vector3(-2.439423f, -3.061898f, 0.339411f), new Vector3(-0.19945f, -3.735179f, 0.339411f),
            new Vector3(0.256016f, -3.310283f, 0.339411f), new Vector3(5.071553f, 1.089756f, 0.34562f), new Vector3(5.071473f, 1.8867f, 0.339411f),
            new Vector3(3.910294f, 2.854797f, 0.339411f), new Vector3(4.143275f, -2.534163f, 0.339411f), new Vector3(4.416599f, -1.805772f, 0.339411f),
            new Vector3(3.148935f, -0.794326f, 0.340426f),
        };

        /// <summary>
        /// map_region for the game's maps 0 to 61 that are not region 0, by region.
        /// </summary>
        private static readonly int[][] ArrayRegionMaps =
        {
            new int[] { },
            new int[] { 2, 19, 20, 35, 39, 43, 44, 45 },
            new int[] { 3, 22, 27, 34, 36, 42 },
            new int[] { 4, 21, 23, 29, 30, 31, 32, 37, 41 },
            new int[] { 40 },
            new int[] { 60, 61 },
        };

        /// <summary>
        /// GetNowMapTransAtraMap's map_to_village for the maps 11 to 45: the town a sub-map belongs to, which gives the start place there.
        /// </summary>
        private static readonly int[] ArrayMapToVillage = { 1, 1, 1, 1, 1, 1, 1, 1, 2, 2, 4, 3, 4, 5, 5, 5, 3, 1, 4, 4, 4, 4, 1, 3, 2, 3, 4, 5, 2, 5, 4, 3, 2, 2, 2 };
        private static readonly int[] ArrayTownPlace = { 0, 2, 5, 7, 11 };
        private static readonly int[] ArrayDungeonPlace = { 1, 3, 6, 9, 12, 14, 15 };

        /// <summary>
        /// MapNoTransFunc's last fields: the Demon Shaft's outside and entrance (the game's maps 60 and 61) are its place, "xx".
        /// </summary>
        private const int DemonShaftPlace = 15;
        private const int FirstDemonShaftMap = 60;
        private const int LastDemonShaftMap = 61;

        private readonly BrightSkyInterface Interface;
        private readonly bool[] ArrayVisited;
        private readonly bool[] ArrayReachable;
        private readonly Point[] ArrayPlace;
        private readonly string[] ArrayName;
        private Texture2D Sheet;
        private byte[] ArrayMenuMessage;
        private int CurrentMap;
        private int StartPlace;
        private int Counter;
        private int UnrollStep;
        private bool IsReady;

        /// <summary>
        /// MENU_MOVE_WORLD_MAP_DIRECT: a town's way out opened the page (_WORLD_MAP), which only closes on a place, the one Toan leaves included.
        /// </summary>
        private bool IsDirect;
        private Vector3 MapOffset;
        private Vector3 ZoomStep;
        private Vector2 Cursor;
        private int VibeTicks;

        public CharacterModel Model;
        public PageStates State;
        public PageResults Result;
        public int ResultMap;
        public int SelectedPlace;
        public int SoundToPlay;

        public WorldMapPage(BrightSkyInterface Interface)
        {
            this.Interface = Interface;
            ArrayVisited = new bool[PlaceCount];
            ArrayReachable = new bool[PlaceCount];
            ArrayPlace = new Point[PlaceCount];
            ArrayName = new string[PlaceCount];
            for (int P = 0; P < PlaceCount; ++P)
            {
                ArrayName[P] = string.Empty;
            }

            State = PageStates.Closed;
            Result = PageResults.None;
            SoundToPlay = SaveBoardMenu.NoSound;
            SelectedPlace = NoPlace;
            IsDirect = false;
        }

        public bool IsOpen
        {
            get
            {
                return State != PageStates.Closed;
            }
        }

        public bool IsClosing
        {
            get
            {
                return State == PageStates.Close || State == PageStates.Closed;
            }
        }

        /// <summary>
        /// Whether the screen draws the 3D map: once loaded, until the page has faded out.
        /// </summary>
        public bool IsMapShown
        {
            get
            {
                return State != PageStates.Closed && Model != null;
            }
        }

        public void LoadSheet(GraphicsDevice Device, List<string> ListLoadError)
        {
            if (Device != null && Sheet == null)
            {
                Sheet = Interface.GetCharacterSheet(Device, SheetName, ListLoadError);
            }
        }

        /// <summary>
        /// InitMenuMove(MENU_MOVE_WORLD_MAP) and LoadWorldMap: the region's map at rest, the places' visits (GetVisitInfo) and whether Bright
        /// Sky can go there, their names (system_1.mes), the hand's place (MapNoTransFunc of the map Toan stands on), the open sound.
        /// </summary>
        public void Open(CharacterModel Model, int CurrentMap, bool[] ArrayVisitedPlace, bool[] ArrayReachablePlace, byte[] ArraySystemMessage,
            byte[] ArrayMenuMessage, bool IsDirect)
        {
            this.Model = Model;
            this.IsDirect = IsDirect;
            this.CurrentMap = CurrentMap;
            this.ArrayMenuMessage = ArrayMenuMessage;
            Array.Copy(ArrayVisitedPlace, ArrayVisited, PlaceCount);
            Array.Copy(ArrayReachablePlace, ArrayReachable, PlaceCount);
            for (int P = 0; P < PlaceCount; ++P)
            {
                ArrayName[P] = GetMessageText(ArraySystemMessage, ArrayPlaceName[P]);
                ArrayPlace[P] = ProjectPlace(P, Vector3.Zero);
            }

            StartPlace = GetStartPlace(CurrentMap);
            SelectedPlace = StartPlace;
            Counter = 0;
            UnrollStep = 0;
            IsReady = false;
            MapOffset = Vector3.Zero;
            ZoomStep = Vector3.Zero;
            Cursor = new Vector2(CursorStartX, CursorStartY);
            Result = PageResults.None;
            ResultMap = 0;
            State = PageStates.Open;
            SoundToPlay = OpenSound;
            PoseModel();
        }

        public void Close()
        {
            State = PageStates.Closed;
        }

        /// <summary>
        /// MapNoTransFunc: the place of the map Toan stands on: a town's own, a dungeon's, a place's own map, else the town a sub-map belongs to.
        /// </summary>
        public static int GetStartPlace(int MapNumber)
        {
            if (MapNumber >= 0 && MapNumber < ArrayTownPlace.Length)
            {
                return ArrayTownPlace[MapNumber];
            }

            if (MapNumber >= 200 && MapNumber - 200 < ArrayDungeonPlace.Length)
            {
                return ArrayDungeonPlace[MapNumber - 200];
            }

            int Place = Array.IndexOf(ArrayPlaceMap, MapNumber);
            if (Place >= 0)
            {
                return Place;
            }

            if (MapNumber >= FirstDemonShaftMap && MapNumber <= LastDemonShaftMap)
            {
                return DemonShaftPlace;
            }

            if (MapNumber >= 11 && MapNumber - 11 < ArrayMapToVillage.Length)
            {
                int Village = ArrayMapToVillage[MapNumber - 11];
                if (Village < ArrayTownPlace.Length)
                {
                    return ArrayTownPlace[Village];
                }
            }

            return 0;
        }

        /// <summary>
        /// IsLoadMapNo: the furthest region among the maps visited and the dungeons 1 to 5 entered (dungeon d is region d - 1).
        /// </summary>
        public static int GetRegion(ICollection<int> SetVisitedMap, bool[] ArrayDungeonEntered)
        {
            int Region = 0;
            foreach (int Map in SetVisitedMap)
            {
                for (int R = 1; R < ArrayRegionMaps.Length; ++R)
                {
                    if (Array.IndexOf(ArrayRegionMaps[R], Map) >= 0)
                    {
                        Region = Math.Max(Region, R);
                    }
                }
            }

            for (int D = 1; D < ArrayDungeonEntered.Length && D <= RegionCount - 1; ++D)
            {
                if (ArrayDungeonEntered[D])
                {
                    Region = Math.Max(Region, D - 1);
                }
            }

            return Region;
        }

        public static string GetModelMember(int Region)
        {
            return "w_map1" + (Region + 1) + ".mds";
        }

        public static string GetPackPath(int Region)
        {
            return ModelFolder + "/" + ArrayRegionPack[Region] + ".pac";
        }

        /// <summary>
        /// The menu camera (MenuWorldTrans, MenuPolygonDraw): eye (0, 0, 60) toward (0, 0, -45), projection 800 over the 640 by 480 screen.
        /// </summary>
        public static Matrix View
        {
            get
            {
                return Matrix.CreateLookAt(new Vector3(0f, 0f, EyeDistance), new Vector3(0f, 0f, -45f), Vector3.Up);
            }
        }

        public static Matrix ProjectionMatrix
        {
            get
            {
                return Matrix.CreatePerspective(BrightSkyInterface.ScreenWidth / Projection, BrightSkyInterface.ScreenHeight / Projection, 1f, 1000f);
            }
        }

        /// <summary>
        /// LocalDrawWorldMap: scale 2.2, then mapo.
        /// </summary>
        public Matrix GetWorld()
        {
            return Matrix.CreateScale(ModelScale) * Matrix.CreateTranslation(MapOffset);
        }

        /// <summary>
        /// The map's alpha: opaque but while the page closes (0x80 - counter * 8).
        /// </summary>
        public int MapAlpha
        {
            get
            {
                if (State == PageStates.Close)
                {
                    return Math.Max(0, FullAlpha - Counter * CloseAlphaStep);
                }

                return FullAlpha;
            }
        }

        /// <summary>
        /// Get3DPosTo2DPos (PAL): a place frame's screen point with the map moved by Offset.
        /// </summary>
        public static Point ProjectPlace(int Place, Vector3 Offset)
        {
            Vector3 World = ArrayPlaceModel[Place] * ModelScale + Offset;
            float Depth = Math.Max(EyeDistance - World.Z, 1f);
            return new Point((int)Math.Floor(ScreenCentreX + Projection * World.X / Depth), (int)Math.Floor(ScreenCentreY - Projection * World.Y / Depth));
        }

        /// <summary>
        /// One frame with the pads pressed this frame (ShopBoardMenu's bits).
        /// </summary>
        public void Update(int PadBits, bool AreIconsArrived)
        {
            ++VibeTicks;
            if (State == PageStates.Closed)
            {
                return;
            }

            if (UnrollStep < UnrollTicks)
            {
                ++UnrollStep;
                PoseModel();
            }
            else
            {
                IsReady = true;
            }

            Point Target = ArrayPlace[Math.Max(0, SelectedPlace)];
            Cursor += (new Vector2(Target.X - PlaceShiftX, Target.Y - PlaceShiftY) - Cursor) / CursorEase;
            switch (State)
            {
                case PageStates.Open:
                    if (AreIconsArrived && Counter > PageTicks && IsReady)
                    {
                        State = PageStates.Select;
                        Cursor = new Vector2(CursorStartX, CursorStartY);
                        Counter = 0;
                        return;
                    }

                    ++Counter;
                    break;

                case PageStates.Select:
                    UpdateSelect(PadBits);
                    break;

                case PageStates.ZoomIn:
                case PageStates.ZoomOut:
                    MapOffset += ZoomStep;
                    ++Counter;
                    if (Counter >= ZoomSteps)
                    {
                        Counter = 0;
                        if (State == PageStates.ZoomIn)
                        {
                            State = PageStates.Confirm;
                        }
                        else
                        {
                            MapOffset = Vector3.Zero;
                            State = PageStates.Select;
                        }
                    }
                    break;

                case PageStates.Confirm:
                    if ((PadBits & ShopBoardMenu.PadCross) != 0)
                    {
                        Result = PageResults.Jump;
                        ResultMap = ArrayPlaceMap[SelectedPlace];
                        if (ResultMap != CurrentMap)
                        {
                            SoundToPlay = DungeonSoundNumbers.MenuConfirm;
                        }
                        State = PageStates.Closed;
                    }
                    else if ((PadBits & ShopBoardMenu.PadCircle) != 0)
                    {
                        ZoomStep = -ZoomStep;
                        Counter = 0;
                        State = PageStates.ZoomOut;
                    }
                    break;

                case PageStates.Close:
                    ++Counter;
                    if (AreIconsArrived && Counter > PageTicks)
                    {
                        State = PageStates.Closed;
                    }
                    break;
            }
        }

        /// <summary>
        /// The select step: a direction picks the nearest place on its side; Cross zooms toward the chosen place unless it is where Toan stands or
        /// a place Bright Sky has no map for; Circle closes. On a town's way out, the town is a place as the others and Circle is refused.
        /// </summary>
        private void UpdateSelect(int PadBits)
        {
            int DirectionBits = PadBits & (ShopBoardMenu.PadUp | ShopBoardMenu.PadDown | ShopBoardMenu.PadLeft | ShopBoardMenu.PadRight);
            if (DirectionBits != 0)
            {
                int Nearest = GetNearestPlace(SelectedPlace, DirectionBits);
                if (Nearest != NoPlace)
                {
                    SelectedPlace = Nearest;
                    SoundToPlay = DungeonSoundNumbers.MenuCursor;
                }
            }

            if ((PadBits & ShopBoardMenu.PadCross) != 0)
            {
                if ((ArrayPlaceMap[SelectedPlace] == CurrentMap && !IsDirect) || !ArrayReachable[SelectedPlace])
                {
                    SoundToPlay = DungeonSoundNumbers.MenuRefuse;
                    return;
                }

                SoundToPlay = DungeonSoundNumbers.MenuConfirm;
                Vector3 World = ArrayPlaceModel[SelectedPlace] * ModelScale;
                ZoomStep = new Vector3(-World.X / ZoomSideDivisor, -World.Y / ZoomSideDivisor, ZoomDepthStep);
                Counter = 0;
                State = PageStates.ZoomIn;
            }
            else if ((PadBits & ShopBoardMenu.PadCircle) != 0)
            {
                SoundToPlay = DungeonSoundNumbers.MenuRefuse;
                if (!IsDirect)
                {
                    Counter = 0;
                    State = PageStates.Close;
                }
            }
        }

        /// <summary>
        /// GetNearWorldPos: among the visited places other than the chosen one that lie on the pushed side of every pushed direction, the nearest
        /// on screen within 600000 squared pixels; none when there is none.
        /// </summary>
        public int GetNearestPlace(int From, int DirectionBits)
        {
            Point Origin = ArrayPlace[From];
            int Best = NoPlace;
            int BestDistance = NearestLimit;
            for (int P = 0; P < PlaceCount; ++P)
            {
                if (P == From || !ArrayVisited[P])
                {
                    continue;
                }

                int DeltaX = ArrayPlace[P].X - Origin.X;
                int DeltaY = ArrayPlace[P].Y - Origin.Y;
                if (((DirectionBits & ShopBoardMenu.PadRight) != 0 && DeltaX <= 0) || ((DirectionBits & ShopBoardMenu.PadLeft) != 0 && DeltaX >= 0)
                    || ((DirectionBits & ShopBoardMenu.PadUp) != 0 && DeltaY >= 0) || ((DirectionBits & ShopBoardMenu.PadDown) != 0 && DeltaY <= 0))
                {
                    continue;
                }

                int Distance = DeltaX * DeltaX + DeltaY * DeltaY;
                if (Distance < BestDistance)
                {
                    BestDistance = Distance;
                    Best = P;
                }
            }

            return Best;
        }

        /// <summary>
        /// The unroll: frame 2 then 0.6 a tick, held at 49.4 (motion_flags 2), as the glTF's seconds at 36 frames a second.
        /// </summary>
        private void PoseModel()
        {
            if (Model == null)
            {
                return;
            }

            float Frame = Math.Min(FirstFrame + FrameStep * Math.Max(UnrollStep - 1, 0), HeldFrame);
            Model.Pose(0, (Frame - FirstFrame) / FramesPerSecond, false);
        }

        /// <summary>
        /// DrawMenuMove's sprites over the 3D map: in the select step the visited marks, the hand's shadow and the hand; the name plate and the
        /// chosen place's name; while confirming, the help window's question (allmenu 0x139).
        /// </summary>
        public void Draw(CustomSpriteBatch g, int HelpX, int HelpY, float HelpColumns, float HelpRows, int HelpTextX, int HelpTextY)
        {
            if (State == PageStates.Closed || Sheet == null)
            {
                return;
            }

            Point Place = ArrayPlace[Math.Max(0, SelectedPlace)];
            if (State == PageStates.Select)
            {
                for (int P = 0; P < PlaceCount; ++P)
                {
                    if (!ArrayVisited[P])
                    {
                        continue;
                    }

                    int U = 0;
                    if (P == StartPlace)
                    {
                        U = 0x14;
                    }

                    Point Mark = ProjectPlace(P, Vector3.Zero);
                    Interface.DrawStretchedSprite(g, Sheet, new Rectangle(Mark.X, Mark.Y, MarkWidth, MarkHeight), U, 0x68, 0x15, 0x15, BrightSkyInterface.GetAlpha(FullAlpha));
                }

                int HandX = (int)(Cursor.X + 7 * Math.Cos(VibeRateX * VibeTicks));
                int HandY = (int)(Cursor.Y + 5 * Math.Sin(VibeRateY * VibeTicks));
                Interface.DrawSprite(g, Sheet, HandX + 2, HandY + 2, 0xE2, 0, 0x1E, 0x20, BrightSkyInterface.GetColor(0x0A, 0x0A, 0x0A, 0x50));
                Interface.DrawSprite(g, Sheet, HandX, HandY, 0xE2, 0, 0x1E, 0x20, BrightSkyInterface.GetAlpha(FullAlpha));
            }

            int TextAlpha = FullAlpha;
            if (State == PageStates.ZoomIn)
            {
                TextAlpha = Math.Max(0, FullAlpha - Counter * ZoomInTextStep);
            }
            else if (State == PageStates.ZoomOut)
            {
                TextAlpha = Math.Min(FullAlpha, Counter * ZoomOutTextStep);
            }
            else if (State == PageStates.Open || State == PageStates.Close)
            {
                TextAlpha = 0;
            }

            Point PlateTarget = new Point(Place.X - PlaceShiftX, Place.Y - PlaceShiftY);
            bool IsArrived = !(Math.Abs(PlateTarget.X - Cursor.X) > ArrivedSlack && Math.Abs(PlateTarget.Y - Cursor.Y) > ArrivedSlack);
            string Name = ArrayName[Math.Max(0, SelectedPlace)];
            if (TextAlpha > 0 && IsArrived && Name.Length > 0)
            {
                GaijiTextStyle Style = GaijiFont.MenuStyle;
                int Width = Interface.Font.MeasureWidth(Name, Style);
                int TextX = PlateTarget.X - Width / 2;
                int TextY = PlateTarget.Y - NamePlateRise;
                if (State == PageStates.Select || State == PageStates.Confirm)
                {
                    Interface.DrawHelpWindow(g, TextX - 0x18, TextY - 0xE, (1 + Width) / 16f, 0f, FullAlpha);
                }

                Interface.DrawText(g, Name, TextX, TextY, Style, GaijiFont.Gold, TextAlpha);
            }

            if (State == PageStates.Confirm)
            {
                DrawQuestion(g, HelpX, HelpY, HelpColumns, HelpRows, HelpTextX, HelpTextY, Name);
            }

            if (IsDirect)
            {
                Interface.DrawSprite(g, Sheet, TitleX, TitleY, 0, 0, TitleWidth, TitleHeight, BrightSkyInterface.GetAlpha(FullAlpha));
            }
        }

        /// <summary>
        /// allmenu 0x139 in the help window, 12 further left and 1.2 columns wider for the languages other than Japanese: "Move to" the place's
        /// name, then Yes and No by their buttons.
        /// </summary>
        private void DrawQuestion(CustomSpriteBatch g, int HelpX, int HelpY, float HelpColumns, float HelpRows, int HelpTextX, int HelpTextY, string Name)
        {
            HelpX -= QuestionShiftX;
            HelpTextX -= QuestionShiftX;
            Interface.DrawHelpWindow(g, HelpX, HelpY, HelpColumns + QuestionExtraColumns, HelpRows, FullAlpha);
            if (ArrayMenuMessage == null)
            {
                return;
            }

            short[] ArrayCode = MonsterScript.ReadMessageCodes(ArrayMenuMessage, 0, ConfirmMessage);
            if (ArrayCode == null)
            {
                return;
            }

            for (int C = 0; C < ArrayCode.Length; ++C)
            {
                if (ArrayCode[C] == NameValueCode)
                {
                    ArrayCode[C] = ValueTextCode;
                }
            }

            DungeonEventMessage Question = new DungeonEventMessage(ArrayCode, Name, new string[0]);
            if (Question.ListPage.Count == 0)
            {
                return;
            }

            List<DungeonEventLine> ListLine = Question.ListPage[0];
            for (int L = 0; L < ListLine.Count; ++L)
            {
                Interface.DrawText(g, ListLine[L].MarkedText, HelpTextX, HelpTextY + L * GaijiFont.MenuStyle.CharHeight, GaijiFont.MenuStyle, FullAlpha);
            }
        }

        /// <summary>
        /// The first line of a message of a .mes file, empty when it is missing.
        /// </summary>
        private static string GetMessageText(byte[] ArrayMessage, int Number)
        {
            if (ArrayMessage == null)
            {
                return string.Empty;
            }

            short[] ArrayCode = MonsterScript.ReadMessageCodes(ArrayMessage, 0, Number);
            if (ArrayCode == null)
            {
                return string.Empty;
            }

            DungeonEventMessage Message = new DungeonEventMessage(ArrayCode);
            if (Message.ListPage.Count == 0 || Message.ListPage[0].Count == 0)
            {
                return string.Empty;
            }

            return Message.ListPage[0][0].Text;
        }
    }
}
