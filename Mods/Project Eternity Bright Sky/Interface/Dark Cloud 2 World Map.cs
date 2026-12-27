using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The world map (CWorldMapMenu of menu/menumap.cpp), where the party in a town chooses where to go.
    /// </summary>
    public class DarkCloud2WorldMap
    {
        public enum MapResults { None, Closed, Chosen }

        private enum Steps { Closed, Areas, Places, Ask, Closing }

        /// <summary>
        /// The world of each part of the story: the sea and land of the past, then the holes in time, the end of the palace and the flying castle.
        /// </summary>
        private const int HolesFlag = 0x258;
        private const int CastleFlag = 0x268;
        private const int LastWorldFlag = 0x280;
        private const int ChapterEightFlag = 0x2E0;
        private const int ChapterEightStartFlag = 0x320;
        private const int StonehengeArea = 6;
        private const int PalaceArea = 7;
        private const int CastleArea = 8;
        private const int WorldCount = 3;

        private static readonly string[] ArrayWorldSheetName = { "wmap01", "wmap02", "wmap03" };
        private const string MarkSheetName = "wname";
        private const string HoleSheetName = "wmap021";
        private const string HoleLightSheetName = "wmap022";
        private const string CastleSheetName = "wmap04";
        private const string HandSheetName = "mnmain";
        private static readonly Rectangle HandSource = new Rectangle(62, 1, 40, 24);

        private static readonly Rectangle WorldSource = new Rectangle(0, 0, 0x200, 0x16E);
        private static readonly Rectangle ScreenPlace = new Rectangle(0, 0, BrightSky2Interface.ScreenWidth, BrightSky2Interface.MenuHeight);
        private static readonly Rectangle TitlePlace = new Rectangle(-0x1C, -0xE, 0x100, 0x60);
        private static readonly Rectangle TitleSource = new Rectangle(0, 0, 0x100, 0x60);
        private const int ShadowOffset = 4;
        private const int ShadowAlpha = 0x2E;

        private static readonly Rectangle MarkSource = new Rectangle(0xD0, 0xB4, 0x14, 0x1E);
        private const int BlinkTicks = 90;
        private const int BlinkHalf = 45;

        /// <summary>
        /// The name's plate: its two ends and its middle.
        /// </summary>
        private const int PlateWidth = 0x1E;
        private const int PlateHeight = 0x2E;
        private const int PlateTop = 0x60;
        private const int PlateSourceHeight = 0x32;
        private const int PlateLeftRoom = 0x10;
        private const int PlateTopRoom = 0xC;
        private const int NameRightShift = 0x1E;
        private const int NameLeftShift = 0x30;
        private const int NameShiftX = 10;
        private const int NameShiftY = 15;

        private const int IconWidth = 0x14;
        private const int IconHeight = 0x18;
        private const int IconLeft = 0xB0;
        private const int IconTop = 0x60;
        private const int IconPlaceX = 24;
        private const int IconPlaceY = 25;
        private const int PlaceNameX = 48;
        private const int PlaceRowHeight = 24;
        private const int PlaceWindowShift = 60;
        private const int PlaceWindowMargin = 0x50;
        private const int IdleShade = 0x40;

        private const int HoleLines = 255;
        private const int HoleLeft = 256;
        private const int HoleEdgeX = 250;
        private const int HoleEdgeY = 220;
        private const int HoleSize = 256;
        private const int HoleWaveReach = 8;
        private const int HoleShadowAlpha = 0x5E;
        private const float HoleWaveStartX = 0.1308997f;
        private const float HoleWaveStartY = 0.10471976f;
        private const float HoleWaveStepX = 0.034906585f;
        private const float HoleWaveStepY = 0.05235988f;
        private const int HoleLightShift = 3;
        private const float FirstLightStep = 0.07853982f;
        private const float SecondLightStep = 0.06283185307f;

        private const float CastleStep = 0.02617994f;
        private const float CastleTop = 78f;
        private const float CastleReach = 6f;
        private const float CastleShadowTop = 148f;
        private const float CastleShadowReach = 1.5f;

        private const int MessageAsk = 2502;
        private const float HandShiftX = 0x32;
        private const float HandShiftY = 0xF;
        private const float HandRate = 4f;
        private const int CursorShadow = 3;
        private const float FadeInStep = 1f / 40f;
        private const float FadeOutStep = 1f / 30f;
        private const float DirectionStart = 0.72f;
        private const float DirectionStep = 0.05f;
        private const int FullAlpha = 128;

        private const int SoundCursor = 0;
        private const int SoundDecide = 1;
        private const int SoundCancel = 5;

        private readonly BrightSky2Interface Interface;
        private readonly MessageWindow Window;
        private readonly MenuMessageBank Messages;
        private readonly GridMapTitles MapTitles;
        private readonly ActionCommandWindow Dialog;
        private readonly Texture2D[] ArrayWorldSheet;
        private readonly Texture2D MarkSheet;
        private readonly Texture2D HoleSheet;
        private readonly Texture2D HoleLightSheet;
        private readonly Texture2D CastleSheet;
        private readonly Texture2D HandSheet;
        private readonly List<WorldMapPlace> ListPlace;
        private readonly List<WorldMapArea> ListArea;
        private readonly List<WorldMapArea> ListOpenArea;
        private readonly List<WorldMapPlace> ListOpenPlace;
        public readonly List<int> ListSound;

        private Steps Step;
        private int World;
        private bool IsCastleShown;
        private int PartyMapNumber;
        private WorldMapArea SelectedArea;
        private int SelectedPlace;
        private Vector2 HandPlace;
        private int Counter;
        private float Shade;
        private float HoleWave;
        private float HoleLight;
        private float CastleWave;
        private MapResults ClosingResult;

        /// <summary>
        /// The place chosen, once the map closed with it.
        /// </summary>
        public WorldMapPlace ChosenPlace;

        public DarkCloud2WorldMap(GraphicsDevice Device, BrightSky2Interface Interface, MessageWindow Window, MenuMessageBank Messages, GridMapTitles MapTitles,
            List<string> ListLoadError)
        {
            this.Interface = Interface;
            this.Window = Window;
            this.Messages = Messages;
            this.MapTitles = MapTitles;
            Dialog = new ActionCommandWindow(Interface, Window, ListLoadError);
            ArrayWorldSheet = new Texture2D[WorldCount];
            for (int W = 0; W < WorldCount; ++W)
            {
                ArrayWorldSheet[W] = LoadPicture(Device, ArrayWorldSheetName[W], ListLoadError);
            }

            MarkSheet = LoadPicture(Device, MarkSheetName, ListLoadError);
            HoleSheet = LoadPicture(Device, HoleSheetName, ListLoadError);
            HoleLightSheet = LoadPicture(Device, HoleLightSheetName, ListLoadError);
            CastleSheet = LoadPicture(Device, CastleSheetName, ListLoadError);
            HandSheet = LoadPicture(Device, HandSheetName, ListLoadError);
            ListPlace = new List<WorldMapPlace>();
            ListArea = new List<WorldMapArea>();
            ListOpenArea = new List<WorldMapArea>();
            ListOpenPlace = new List<WorldMapPlace>();
            ListSound = new List<int>();
            ReadPlaces(ListLoadError);
            Step = Steps.Closed;
            World = 0;
            IsCastleShown = false;
            PartyMapNumber = 0;
            SelectedArea = null;
            SelectedPlace = 0;
            HandPlace = Vector2.Zero;
            Counter = 0;
            Shade = 0f;
            HoleWave = 0f;
            HoleLight = 0f;
            CastleWave = 0f;
            ClosingResult = MapResults.None;
            ChosenPlace = null;
        }

        private static Texture2D LoadPicture(GraphicsDevice Device, string PictureName, List<string> ListLoadError)
        {
            return BrightSky2Interface.LoadSheet(Device, BrightSky2Content.GetTexturePath(BrightSky2Content.MenuTextureFolder, PictureName), ListLoadError);
        }

        private void ReadPlaces(List<string> ListLoadError)
        {
            string ScriptPath = BrightSky2Content.DataPath + BrightSky2Content.MenuDataFolder + BrightSky2Content.WorldMapScriptName;
            if (!File.Exists(ScriptPath))
            {
                ListLoadError.Add("Missing " + ScriptPath);
                return;
            }

            foreach (GridMapStatement ActiveStatement in GridMapStatement.Split(LatinText.Encoding.GetString(File.ReadAllBytes(ScriptPath))))
            {
                if (WorldMapPlace.IsPlace(ActiveStatement))
                {
                    ListPlace.Add(new WorldMapPlace(ActiveStatement));
                }
                else if (WorldMapArea.IsArea(ActiveStatement))
                {
                    WorldMapArea NewArea = new WorldMapArea(ActiveStatement);
                    ListArea.Add(NewArea);
                    foreach (WorldMapPlace ActivePlace in ListPlace)
                    {
                        if (ActivePlace.AreaNumber == NewArea.Number)
                        {
                            NewArea.ListPlace.Add(ActivePlace);
                        }
                    }
                }
            }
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

        private static bool IsPlaceOpen(WorldMapPlace Place, StoryEventPlayer StoryEvents)
        {
            return StoryEvents.GetFlag(Place.OpenFlag) != 0 && (!Place.IsGeorama || StoryEvents.GetFlag(ChapterEightFlag) == 0);
        }

        private static bool IsAreaOpen(WorldMapArea Area, StoryEventPlayer StoryEvents)
        {
            if (Area.Number == CastleArea && StoryEvents.GetFlag(CastleFlag) != 0)
            {
                return false;
            }

            if ((Area.Number == StonehengeArea || Area.Number == PalaceArea) && StoryEvents.GetFlag(ChapterEightStartFlag) != 0)
            {
                return false;
            }

            foreach (WorldMapPlace ActivePlace in Area.ListPlace)
            {
                if (IsPlaceOpen(ActivePlace, StoryEvents))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// WorldMoveInit: the world as the story made it, the hand on the area the party is in.
        /// </summary>
        public void Open(StoryEventPlayer StoryEvents, int PartyMapNumber)
        {
            this.PartyMapNumber = PartyMapNumber;
            World = 0;
            IsCastleShown = false;
            if (StoryEvents.GetFlag(LastWorldFlag) != 0)
            {
                World = 2;
            }
            else if (StoryEvents.GetFlag(CastleFlag) != 0)
            {
                IsCastleShown = true;
            }
            else if (StoryEvents.GetFlag(HolesFlag) != 0)
            {
                World = 1;
            }

            ListOpenArea.Clear();
            ListOpenPlace.Clear();
            SelectedArea = null;
            foreach (WorldMapArea ActiveArea in ListArea)
            {
                if (ActiveArea.Number == 0 || !IsAreaOpen(ActiveArea, StoryEvents))
                {
                    continue;
                }

                ListOpenArea.Add(ActiveArea);
                foreach (WorldMapPlace ActivePlace in ActiveArea.ListPlace)
                {
                    if (IsPlaceOpen(ActivePlace, StoryEvents))
                    {
                        ListOpenPlace.Add(ActivePlace);
                    }

                    if (ActivePlace.MapNumber == PartyMapNumber)
                    {
                        SelectedArea = ActiveArea;
                    }
                }
            }

            if (SelectedArea == null && ListOpenArea.Count > 0)
            {
                SelectedArea = ListOpenArea[0];
            }

            Step = Steps.Areas;
            SelectedPlace = 0;
            HandPlace = GetHandGoal();
            Counter = 0;
            Shade = 1f;
            ClosingResult = MapResults.None;
            ChosenPlace = null;
            Dialog.Close();
        }

        private Vector2 GetHandGoal()
        {
            if (SelectedArea == null)
            {
                return Vector2.Zero;
            }

            return new Vector2(SelectedArea.X - HandShiftX, SelectedArea.Y - HandShiftY);
        }

        private List<WorldMapPlace> GetShownPlaces()
        {
            List<WorldMapPlace> ListShown = new List<WorldMapPlace>();
            foreach (WorldMapPlace ActivePlace in SelectedArea.ListPlace)
            {
                if (ListOpenPlace.Contains(ActivePlace))
                {
                    ListShown.Add(ActivePlace);
                }
            }

            return ListShown;
        }

        public MapResults Update(VillageMenuPad Pad)
        {
            ListSound.Clear();
            ++Counter;
            HoleWave += 1f;
            HoleLight += 1f;
            CastleWave = MathHelper.WrapAngle(CastleWave + CastleStep);
            HandPlace += (GetHandGoal() - HandPlace) / HandRate;
            if (Step == Steps.Closing)
            {
                Shade = Math.Min(1f, Shade + FadeOutStep);
                if (Shade < 1f)
                {
                    return MapResults.None;
                }

                Step = Steps.Closed;
                return ClosingResult;
            }

            Shade = Math.Max(0f, Shade - FadeInStep);
            switch (Step)
            {
                case Steps.Areas:
                    UpdateAreas(Pad);
                    break;

                case Steps.Places:
                    UpdatePlaces(Pad);
                    break;

                case Steps.Ask:
                    UpdateAsk(Pad);
                    break;
            }

            return MapResults.None;
        }

        private void Leave(MapResults Result)
        {
            ClosingResult = Result;
            Step = Steps.Closing;
        }

        private void UpdateAreas(VillageMenuPad Pad)
        {
            Vector2 Direction = Vector2.Zero;
            if (Pad.IsUpPressed)
            {
                Direction.Y -= 1f;
            }

            if (Pad.IsDownPressed)
            {
                Direction.Y += 1f;
            }

            if (Pad.IsLeftPressed)
            {
                Direction.X -= 1f;
            }

            if (Pad.IsRightPressed)
            {
                Direction.X += 1f;
            }

            if (Direction != Vector2.Zero && SelectedArea != null)
            {
                Direction.Normalize();
                WorldMapArea NextArea = GetNextArea(Direction);
                if (NextArea != null)
                {
                    SelectedArea = NextArea;
                    ListSound.Add(SoundCursor);
                }
            }

            if (Pad.IsCancelPressed || (Pad.IsConfirmPressed && SelectedArea == null))
            {
                ListSound.Add(SoundCancel);
                Leave(MapResults.Closed);
            }
            else if (Pad.IsConfirmPressed)
            {
                ListSound.Add(SoundDecide);
                SelectedPlace = 0;
                Step = Steps.Places;
            }
        }

        /// <summary>
        /// The nearest area the arrows point at, then ever farther from the way they point.
        /// </summary>
        private WorldMapArea GetNextArea(Vector2 Direction)
        {
            Vector2 Place = new Vector2(SelectedArea.X, SelectedArea.Y);
            for (float Limit = DirectionStart; Limit > 0f; Limit -= DirectionStep)
            {
                WorldMapArea NearestArea = null;
                float NearestDistance = float.MaxValue;
                foreach (WorldMapArea ActiveArea in ListOpenArea)
                {
                    if (ActiveArea == SelectedArea)
                    {
                        continue;
                    }

                    Vector2 Way = new Vector2(ActiveArea.X, ActiveArea.Y) - Place;
                    float Distance = Way.Length();
                    if (Distance < NearestDistance && Vector2.Dot(Way / Distance, Direction) > Limit)
                    {
                        NearestDistance = Distance;
                        NearestArea = ActiveArea;
                    }
                }

                if (NearestArea != null)
                {
                    return NearestArea;
                }
            }

            return null;
        }

        private void UpdatePlaces(VillageMenuPad Pad)
        {
            List<WorldMapPlace> ListShown = GetShownPlaces();
            int LastPlace = SelectedPlace;
            if (Pad.IsUpPressed)
            {
                --SelectedPlace;
            }
            else if (Pad.IsDownPressed)
            {
                ++SelectedPlace;
            }

            SelectedPlace = (SelectedPlace + ListShown.Count) % ListShown.Count;
            if (SelectedPlace != LastPlace)
            {
                ListSound.Add(SoundCursor);
            }

            if (Pad.IsConfirmPressed)
            {
                if (ListShown[SelectedPlace].MapNumber == PartyMapNumber)
                {
                    ListSound.Add(SoundCancel);
                    return;
                }

                ListSound.Add(SoundDecide);
                ChosenPlace = ListShown[SelectedPlace];
                Dialog.OpenAsk(ActionCommandWindow.Fill(Messages.GetText(MessageAsk), MapTitles.GetTitle(ChosenPlace.MapNumber), 0), 0);
                Step = Steps.Ask;
            }
            else if (Pad.IsCancelPressed)
            {
                ListSound.Add(SoundCancel);
                Step = Steps.Areas;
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
                    ListSound.Add(SoundDecide);
                    Dialog.Close();
                    Leave(MapResults.Chosen);
                    break;

                case ActionCommandWindow.WindowResults.No:
                    ListSound.Add(SoundCancel);
                    Dialog.Close();
                    Step = Steps.Places;
                    break;
            }
        }

        public void Draw(CustomSpriteBatch g)
        {
            Interface.BeginMenu(g, false, Rectangle.Empty);
            Interface.FillBox(g, 0, 0, BrightSky2Interface.ScreenWidth, BrightSky2Interface.MenuHeight, Color.Black);
            DrawPicture(g, ArrayWorldSheet[World], ScreenPlace, WorldSource, Color.White);
            if (World == 1)
            {
                DrawHoles(g);
            }

            if (IsCastleShown)
            {
                DrawCastle(g);
            }

            Rectangle TitleShadow = TitlePlace;
            TitleShadow.Offset(ShadowOffset, ShadowOffset);
            DrawPicture(g, MarkSheet, TitleShadow, TitleSource, BrightSkyInterface.GetColor(0, 0, 0, ShadowAlpha));
            DrawPicture(g, MarkSheet, TitlePlace, TitleSource, Color.White);
            Rectangle BlinkSource = MarkSource;
            if (Counter % BlinkTicks > BlinkHalf)
            {
                BlinkSource.Y -= BlinkSource.Height;
            }

            foreach (WorldMapArea ActiveArea in ListOpenArea)
            {
                DrawPicture(g, MarkSheet, new Rectangle(ActiveArea.X - MarkSource.Width / 2, ActiveArea.Y - MarkSource.Height / 2, MarkSource.Width, MarkSource.Height), BlinkSource,
                    Color.White);
            }

            if (SelectedArea != null)
            {
                DrawAreaName(g);
                if (Step == Steps.Places || Step == Steps.Ask)
                {
                    DrawPlaces(g);
                }
                else if (Step == Steps.Areas)
                {
                    DrawHand(g);
                }
            }

            g.End();
            Dialog.Draw(g);
            if (Shade > 0f)
            {
                Interface.BeginMenu(g, false, Rectangle.Empty);
                Interface.FillBox(g, 0, 0, BrightSky2Interface.ScreenWidth, BrightSky2Interface.MenuHeight, Color.Black * Shade);
                g.End();
            }
        }

        private static void DrawPicture(CustomSpriteBatch g, Texture2D Sheet, Rectangle Place, Rectangle Source, Color PictureColor)
        {
            if (Sheet != null)
            {
                g.Draw(Sheet, Place, Source, PictureColor);
            }
        }

        /// <summary>
        /// The corner of the world time ate: its waving shadow, its picture and two lights breathing over it.
        /// </summary>
        private void DrawHoles(CustomSpriteBatch g)
        {
            Color HoleShadow = BrightSkyInterface.GetColor(0, 0, 0, HoleShadowAlpha);
            for (int L = 0; L < HoleLines; ++L)
            {
                int X = (int)(HoleEdgeX + HoleWaveReach * (float)Math.Sin(HoleWaveStartX * L + HoleWaveStepX * HoleWave));
                DrawPicture(g, HoleSheet, new Rectangle(X, L, BrightSky2Interface.ScreenWidth - 1 - X, 1), new Rectangle(0, L, HoleSize - 2, 1), HoleShadow);
                int Y = (int)(HoleEdgeY + HoleWaveReach * (float)Math.Sin(HoleWaveStartY * L - HoleWaveStepY * HoleWave));
                DrawPicture(g, HoleSheet, new Rectangle(HoleLeft - 1 + L, 0, 1, Y), new Rectangle(L, 0, 1, HoleEdgeY), HoleShadow);
            }

            Rectangle HoleSource = new Rectangle(0, 0, HoleSize, HoleSize);
            DrawPicture(g, HoleSheet, new Rectangle(HoleLeft, 0, HoleSize, HoleSize), HoleSource, Color.White);
            int FirstAlpha = (int)(196f + 48f * (float)Math.Sin(HoleLight * FirstLightStep));
            int SecondAlpha = (int)(196f + 48f * (float)Math.Sin(HoleLight * SecondLightStep));
            DrawPicture(g, HoleLightSheet, new Rectangle(HoleLeft, 0, HoleSize, HoleSize), HoleSource, BrightSkyInterface.GetColor(230, 0, 0, FirstAlpha));
            DrawPicture(g, HoleLightSheet, new Rectangle(HoleLeft + HoleLightShift, 0, HoleSize, HoleSize), HoleSource, BrightSkyInterface.GetColor(0, 0, 230, SecondAlpha));
        }

        /// <summary>
        /// Griffon's castle over the sea, with its shadow.
        /// </summary>
        private void DrawCastle(CustomSpriteBatch g)
        {
            float Wave = (float)Math.Sin(CastleWave);
            int ShadowY = (int)(CastleShadowTop + CastleShadowReach * Wave);
            int CastleY = (int)(CastleTop + CastleReach * Wave);
            DrawPicture(g, CastleSheet, new Rectangle(373, ShadowY, 96, 68), new Rectangle(0xA, 0xA, 0x6C, 0x6C), BrightSkyInterface.GetColor(0, 0, 0, 0x60));
            DrawPicture(g, CastleSheet, new Rectangle(360, CastleY, 226, 230), new Rectangle(0xA, 0xA, 0xEC, 0xEC), Color.White);
        }

        private void DrawAreaName(CustomSpriteBatch g)
        {
            int TextWidth = Interface.Font.GetTextWidth(SelectedArea.Name);
            int X = SelectedArea.NameX + NameRightShift;
            if (SelectedArea.IsNameAtLeft)
            {
                X = SelectedArea.NameX - TextWidth - NameLeftShift;
            }

            X -= NameShiftX;
            int Y = SelectedArea.NameY - NameShiftY;
            Rectangle Plate = new Rectangle(X - PlateLeftRoom, Y - PlateTopRoom, PlateWidth, PlateHeight);
            int[] ArrayWidth = { PlateWidth, TextWidth - PlateWidth, PlateWidth };
            for (int P = 0; P < ArrayWidth.Length; ++P)
            {
                Plate.Width = Math.Max(0, ArrayWidth[P]);
                Rectangle PlateSource = new Rectangle(PlateWidth * P, PlateTop, PlateWidth, PlateSourceHeight);
                Rectangle PlateShadow = Plate;
                PlateShadow.Offset(ShadowOffset, ShadowOffset);
                DrawPicture(g, MarkSheet, PlateShadow, PlateSource, BrightSkyInterface.GetColor(0, 0, 0, ShadowAlpha));
                DrawPicture(g, MarkSheet, Plate, PlateSource, Color.White);
                Plate.X += Plate.Width;
            }

            Interface.Font.DrawText(g, SelectedArea.Name, X, Y, FullAlpha, FullAlpha, FullAlpha, FullAlpha);
        }

        private void DrawPlaces(CustomSpriteBatch g)
        {
            List<WorldMapPlace> ListShown = GetShownPlaces();
            int TextWidth = 0;
            foreach (WorldMapPlace ActivePlace in ListShown)
            {
                TextWidth = Math.Max(TextWidth, PlaceNameX - IconPlaceX + Interface.Font.GetTextWidth(MapTitles.GetTitle(ActivePlace.MapNumber)));
            }

            int Height = ListShown.Count * PlaceRowHeight;
            int X = Math.Min(BrightSky2Interface.ScreenWidth - PlaceWindowMargin - TextWidth, SelectedArea.NameX + PlaceWindowShift);
            int Y = Math.Min(BrightSky2Interface.MenuHeight - PlaceWindowMargin - Height, SelectedArea.NameY);
            Window.DrawVersatile1(g, new Rectangle(X, Y, TextWidth + IconPlaceX * 2, Height + IconPlaceY * 2), 1f, FullAlpha);
            for (int P = 0; P < ListShown.Count; ++P)
            {
                int RowY = Y + IconPlaceY + P * PlaceRowHeight;
                Color IconColor = BrightSkyInterface.GetColor(IdleShade, IdleShade, IdleShade, FullAlpha);
                if (P == SelectedPlace)
                {
                    IconColor = Color.White;
                }

                DrawPicture(g, MarkSheet, new Rectangle(X + IconPlaceX, RowY, IconWidth, IconHeight),
                    new Rectangle(IconLeft + ListShown[P].IconNumber * IconWidth, IconTop, IconWidth, IconHeight), IconColor);
                Interface.Font.DrawText(g, MapTitles.GetTitle(ListShown[P].MapNumber), X + PlaceNameX, RowY, FullAlpha, FullAlpha, FullAlpha, FullAlpha);
            }

            if (Step == Steps.Places)
            {
                Window.DrawSelectCursor(g, X - IconPlaceX, Y + IconPlaceY + SelectedPlace * PlaceRowHeight, Counter, FullAlpha);
            }
        }

        private void DrawHand(CustomSpriteBatch g)
        {
            Rectangle Place = new Rectangle((int)HandPlace.X, (int)HandPlace.Y, HandSource.Width, HandSource.Height);
            Rectangle HandShadow = Place;
            HandShadow.Offset(CursorShadow, CursorShadow);
            DrawPicture(g, HandSheet, HandShadow, HandSource, Color.Black * 0.33f);
            DrawPicture(g, HandSheet, Place, HandSource, Color.White);
        }
    }
}
