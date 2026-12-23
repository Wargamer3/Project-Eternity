using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The boards the building menu draws on its own (MenuGeoramaListDraw, MenuGeoramaAnalyzeDraw, MenuPlacedHouseDraw, CommonBoardDraw): the lists, the
    /// village's conditions, a house and what is around it, and the materials of a part.
    /// </summary>
    public class VillageMenuBoards
    {
        private const string GeoramaSheetName = "geo";
        public const string MaterialSheetName = "makebrd";
        private const int TextRed = 0x6B;
        private const int TextGreen = 0x6A;
        private const int TextBlue = 0x68;
        private const int TextAlpha = 128;

        private const int ListBodyHeight = 0x88;
        private const int AnalysisBodyHeight = 0xB0;
        private const int LineHeight = 24;
        private const int HouseLineCount = 22;
        private const int HouseNumberCount = 20;

        /// <summary>
        /// A request's line and its conditions', one or two rows high.
        /// </summary>
        public const int RequestHeight = 30;
        private const int ConditionHeight = 30;
        private const int WideConditionHeight = 54;
        private const int ConditionTextWidth = 252;

        /// <summary>
        /// How much of the analysis is seen at once.
        /// </summary>
        public const int AnalysisViewHeight = 228;

        /// <summary>
        /// The materials' board: its rows, and a part's most materials.
        /// </summary>
        private const int MaterialCount = 4;
        private const int TitleLineCount = 2;
        private const int MaterialRowHeight = 34;
        private const int MinimumBoardWidth = 208;
        private const int BlinkTicks = 60;

        private static readonly Rectangle ListHead = new Rectangle(0, 0x132, 0xF2, 0x5E);
        private static readonly Rectangle ListBody = new Rectangle(0, 0x190, 0xF2, 0x40);
        private static readonly Rectangle ListFoot = new Rectangle(0, 0x1D0, 0xF2, 0x59);
        private static readonly Rectangle AnalysisHead = new Rectangle(0, 0x72, 0x164, 0x5E);
        private static readonly Rectangle AnalysisBody = new Rectangle(0, 0xD0, 0x164, 0x40);
        private static readonly Rectangle AnalysisFoot = new Rectangle(0, 0x110, 0x164, 0x22);
        private static readonly Rectangle AnalysisTitle = new Rectangle(0, 692, 96, 18);
        private static readonly Rectangle AnalysisBar = new Rectangle(0x165, 0xEB, 6, 0x1C);
        private static readonly Rectangle RequestLine = new Rectangle(0x160, 0x132, 0x26, 0x1A);
        private static readonly Rectangle UnmetButton = new Rectangle(356, 114, 0x1C, 0x26);
        private static readonly Rectangle MetButton = new Rectangle(356, 152, 0x1C, 0x26);
        private static readonly Rectangle UnmetMark = new Rectangle(0x164, 0xBE, 0x10, 0x10);
        private static readonly Rectangle MetMark = new Rectangle(0x174, 0xBE, 0x10, 0x10);
        private static readonly Rectangle LineSource = new Rectangle(0, 0x229, 0xC0, 6);
        private static readonly Rectangle TimesSource = new Rectangle(0x8C, 0x294, 0xA, 0xE);
        private static readonly Rectangle DigitSource = new Rectangle(0, 0x294, 0xA, 0xE);
        private static readonly Rectangle ResidentSource = new Rectangle(400, 606, 32, 20);
        private static readonly Rectangle HouseNumberSource = new Rectangle(0, 0x25E, 0x14, 0x14);

        /// <summary>
        /// The 3 pieces of the titles' strips (lit and not), of the scroll bar and of a condition's box.
        /// </summary>
        private static readonly Rectangle[] ArrayActiveStrip = { new Rectangle(350, 460, 12, 22), new Rectangle(362, 460, 12, 22), new Rectangle(374, 460, 12, 22) };
        private static readonly Rectangle[] ArrayStrip = { new Rectangle(350, 438, 12, 22), new Rectangle(362, 438, 12, 22), new Rectangle(374, 438, 12, 22) };
        private static readonly Rectangle[] ArrayBar = { new Rectangle(356, 234, 8, 10), new Rectangle(356, 242, 8, 10), new Rectangle(356, 250, 8, 10) };
        private static readonly Rectangle[] ArrayConditionBox = { new Rectangle(356, 264, 8, 32), new Rectangle(364, 264, 2, 32), new Rectangle(366, 264, 8, 32) };

        /// <summary>
        /// The materials' board: its frame's 5 rows by 3, and its other pieces.
        /// </summary>
        private static readonly Rectangle[] ArrayFrameRow =
        {
            new Rectangle(0, 0, 22, 25), new Rectangle(0, 25, 22, 2), new Rectangle(0, 27, 22, 14), new Rectangle(0, 41, 22, 2), new Rectangle(0, 43, 22, 24)
        };
        private static readonly int[] ArrayFrameRowHeight = { 25, 200, 14, 54, 24 };
        private static readonly Rectangle[] ArrayEmptyRow = { new Rectangle(66, 72, 6, 30), new Rectangle(72, 72, 2, 30), new Rectangle(74, 72, 6, 30) };
        private static readonly Rectangle[] ArrayMaterialRow = { new Rectangle(54, 20, 6, 30), new Rectangle(60, 20, 2, 30), new Rectangle(62, 20, 6, 30) };
        private static readonly Rectangle[] ArrayCountBox = { new Rectangle(0x36, 0x32, 6, 0x16), new Rectangle(0x3C, 0x32, 2, 0x16), new Rectangle(0x3E, 0x32, 6, 0x16) };
        private static readonly Rectangle MaterialTitle = new Rectangle(0x30, 0, 0x50, 0x14);
        private static readonly Rectangle MissingButton = new Rectangle(80, 88, 16, 16);
        private static readonly Rectangle OwnedButton = new Rectangle(80, 72, 16, 16);
        private static readonly Rectangle YesSource = new Rectangle(0x44, 0x14, 0x3C, 0x1A);
        private static readonly Rectangle NoSource = new Rectangle(0x44, 0x2E, 0x3C, 0x1A);
        private static readonly Rectangle LeftArrow = new Rectangle(0x60, 0x48, 0x10, 0x16);
        private static readonly Rectangle RightArrow = new Rectangle(0x70, 0x48, 0x10, 0x16);
        private static readonly Rectangle MaterialTimes = new Rectangle(0x14, 0x5C, 10, 12);
        private static readonly Rectangle MaterialMinus = new Rectangle(0x1E, 0x5C, 10, 12);
        private static readonly Rectangle MaterialDigit = new Rectangle(0, 116, 10, 12);
        private static readonly Rectangle MissingDigit = new Rectangle(0, 104, 10, 12);

        private readonly BrightSky2Interface Interface;
        private readonly Texture2D GeoramaSheet;
        private readonly Texture2D MaterialSheet;
        private readonly Color FullColor;

        /// <summary>
        /// Where the materials' board put its Yes and No, for the menu's cursor.
        /// </summary>
        public readonly Point[] ArrayAnswerPlace;
        private int BlinkTick;

        public VillageMenuBoards(BrightSky2Interface Interface, MenuFormPainter Painter)
        {
            this.Interface = Interface;
            GeoramaSheet = Painter.GetSheet(GeoramaSheetName);
            MaterialSheet = Painter.GetSheet(MaterialSheetName);
            FullColor = BrightSkyInterface.GetColor(128, 128, 128, 128);
            ArrayAnswerPlace = new Point[2];
        }

        private void DrawPiece(CustomSpriteBatch g, Rectangle Source, float X, float Y)
        {
            g.Draw(GeoramaSheet, new Rectangle((int)X, (int)Y, Source.Width, Source.Height), Source, FullColor);
        }

        private void DrawText(CustomSpriteBatch g, string Text, float X, float Y)
        {
            Interface.Font.DrawText(g, Text, (int)X, (int)Y, TextRed, TextGreen, TextBlue, TextAlpha);
        }

        /// <summary>
        /// Menu3DivideTextureDraw: the first and last pieces as they are, the middle one stretched between them.
        /// </summary>
        private static void DrawDivided(CustomSpriteBatch g, Texture2D Sheet, Rectangle Place, Rectangle[] ArraySource, bool IsAcross, Color PieceColor)
        {
            Rectangle First = new Rectangle(Place.X, Place.Y, ArraySource[0].Width, Place.Height);
            Rectangle Last = new Rectangle(Place.Right - ArraySource[2].Width, Place.Y, ArraySource[2].Width, Place.Height);
            Rectangle Middle = new Rectangle(First.Right, Place.Y, Last.X - First.Right, Place.Height);
            if (!IsAcross)
            {
                First = new Rectangle(Place.X, Place.Y, Place.Width, ArraySource[0].Height);
                Last = new Rectangle(Place.X, Place.Bottom - ArraySource[2].Height, Place.Width, ArraySource[2].Height);
                Middle = new Rectangle(Place.X, First.Bottom, Place.Width, Last.Y - First.Bottom);
            }

            g.Draw(Sheet, First, ArraySource[0], PieceColor);
            g.Draw(Sheet, Middle, ArraySource[1], PieceColor);
            g.Draw(Sheet, Last, ArraySource[2], PieceColor);
        }

        /// <summary>
        /// PrimDrawNumber: the digits around X, or before it.
        /// </summary>
        private static void DrawDigits(CustomSpriteBatch g, Texture2D Sheet, int Value, Rectangle Source, float X, float Y, int Spacing, bool IsCentered, Color DigitColor)
        {
            string Digits = Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
            int Step = Source.Width + Spacing;
            float Left = X - Step * Digits.Length;
            if (IsCentered)
            {
                Left = X - Step * (Digits.Length + 1) / 2f;
            }

            for (int D = 0; D < Digits.Length; ++D)
            {
                Rectangle DigitRectangle = new Rectangle(Source.X + Source.Width * (Digits[D] - '0'), Source.Y, Source.Width, Source.Height);
                g.Draw(Sheet, new Rectangle((int)Left + Step * D, (int)Y, Source.Width, Source.Height), DigitRectangle, DigitColor);
            }
        }

        private void DrawBoard(CustomSpriteBatch g, Vector2 Position, Rectangle Head, Rectangle Body, int BodyHeight, Rectangle Foot, Color BoardColor)
        {
            int X = (int)Position.X;
            int Y = (int)Position.Y;
            g.Draw(GeoramaSheet, new Rectangle(X, Y, Head.Width, Head.Height), Head, BoardColor);
            g.Draw(GeoramaSheet, new Rectangle(X, Y + Head.Height, Body.Width, BodyHeight), Body, BoardColor);
            g.Draw(GeoramaSheet, new Rectangle(X, Y + Head.Height + BodyHeight, Foot.Width, Foot.Height), Foot, BoardColor);
        }

        /// <summary>
        /// A list's board, its title lit while the cursor is on the list.
        /// </summary>
        public void DrawList(CustomSpriteBatch g, VillageMenuList List, bool IsActive)
        {
            Vector2 Position = List.Position;
            if (GeoramaSheet == null || Position.X < -260f)
            {
                return;
            }

            Rectangle[] ArrayTitleStrip = ArrayStrip;
            if (IsActive)
            {
                ArrayTitleStrip = ArrayActiveStrip;
            }

            Interface.BeginMenu(g, false, Rectangle.Empty);
            DrawBoard(g, Position + new Vector2(3f), ListHead, ListBody, ListBodyHeight, ListFoot, BrightSkyInterface.GetColor(0, 0, 0, 32));
            DrawBoard(g, Position, ListHead, ListBody, ListBodyHeight, ListFoot, FullColor);
            DrawDivided(g, GeoramaSheet, new Rectangle((int)Position.X + 54, (int)Position.Y + 11, 0x89, 0x15), ArrayTitleStrip, true, FullColor);
            DrawPiece(g, List.TitleSource, Position.X + List.TitleLeft, Position.Y + 12f);
            Rectangle BarPlace = new Rectangle((int)Position.X + 228, (int)(Position.Y + 46f + List.GetBarTop()), 8, (int)List.GetBarHeight());
            DrawDivided(g, GeoramaSheet, BarPlace, ArrayBar, false, FullColor);
            for (int H = 0; H < List.ListHint.Count; ++H)
            {
                DrawText(g, List.ListHint[H], Position.X + List.HintLeft, Position.Y + 258f + H * LineHeight);
            }

            g.End();
            int ClipLeft = Math.Max(0, (int)Position.X + 19);
            int ClipRight = (int)Position.X + 222;
            if (ClipRight <= ClipLeft)
            {
                return;
            }

            Interface.BeginMenu(g, false, new Rectangle(ClipLeft, (int)Position.Y + 45, ClipRight - ClipLeft, 194));
            float X = Position.X + 40f;
            for (int L = 0; L < Math.Max(VillageMenuList.ShownLineCount, List.ListName.Count); ++L)
            {
                float Y = Position.Y + 45f + (L - List.ShownTop) * LineHeight;
                if (Y < Position.Y || Y > Position.Y + 238f)
                {
                    continue;
                }

                DrawPiece(g, LineSource, X - 14f, Y + 19f);
                if (L < List.ListName.Count)
                {
                    DrawListLine(g, List, L, X, Y);
                }
            }

            g.End();
        }

        private void DrawListLine(CustomSpriteBatch g, VillageMenuList List, int Line, float X, float Y)
        {
            float TextLeft = X;
            if (List.IsPaint && Line < VillagePaint.ArrayPaint.Length)
            {
                int SwatchLeft = (int)X + 4;
                int SwatchTop = (int)Y + 2;
                TextLeft += 40f;
                Interface.FillBox(g, SwatchLeft, SwatchTop, SwatchLeft + 22, SwatchTop + 19, new Color(200, 200, 200));
                Interface.FillBox(g, SwatchLeft + 1, SwatchTop + 2, SwatchLeft + 21, SwatchTop + 17, VillagePaint.ArrayPaint[Line].GetSwatchColor());
            }

            DrawText(g, List.ListName[Line], TextLeft, Y - 3f);
            if (List.ListCount[Line] != VillageMenuList.NoCount)
            {
                DrawPiece(g, TimesSource, X + 136f, Y + 3f);
                DrawDigits(g, GeoramaSheet, List.ListCount[Line], DigitSource, X + 166f, Y + 3f, -2, true, FullColor);
            }
        }

        /// <summary>
        /// The text on as many lines as it needs to be no wider than Width.
        /// </summary>
        public string Wrap(string Text, int Width)
        {
            string Wrapped = string.Empty;
            string Line = string.Empty;
            foreach (string Word in Text.Split(' '))
            {
                string LongerLine = Word;
                if (Line != string.Empty)
                {
                    LongerLine = Line + " " + Word;
                }

                if (Line != string.Empty && Interface.Font.GetTextWidth(LongerLine) > Width)
                {
                    Wrapped += Line + "\n";
                    Line = Word;
                }
                else
                {
                    Line = LongerLine;
                }
            }

            return Wrapped + Line;
        }

        private static int GetConditionHeight(string Text)
        {
            if (Text.Contains('\n'))
            {
                return WideConditionHeight;
            }

            return ConditionHeight;
        }

        private string GetConditionText(VillageCondition Condition, VillageStock Stock, string UnknownText)
        {
            if (Stock.HasGeostone(Condition.Geostone))
            {
                return Wrap(Condition.Name, ConditionTextWidth);
            }

            return UnknownText;
        }

        /// <summary>
        /// Where each request starts on the analysis, then where the last one ends.
        /// </summary>
        public List<int> GetRequestTops(VillageAnalysis Analysis, VillageStock Stock, string UnknownText)
        {
            List<int> ListTop = new List<int>();
            int Y = 0;
            foreach (VillageRequest ActiveRequest in Analysis.ListRequest)
            {
                ListTop.Add(Y);
                Y += RequestHeight;
                foreach (int ConditionIndex in ActiveRequest.ListCondition)
                {
                    Y += GetConditionHeight(GetConditionText(Analysis.ListCondition[ConditionIndex], Stock, UnknownText));
                }
            }

            ListTop.Add(Y);
            return ListTop;
        }

        /// <summary>
        /// The requests of the future and the conditions of each; those no geostone told of yet are unknown.
        /// </summary>
        public void DrawAnalysis(CustomSpriteBatch g, Vector2 Position, float Scroll, float BarShare, bool IsActive, VillageAnalysis Analysis, VillageStock Stock,
            string UnknownText)
        {
            if (GeoramaSheet == null || Position.X < -300f)
            {
                return;
            }

            Rectangle[] ArrayTitleStrip = ArrayStrip;
            if (IsActive)
            {
                ArrayTitleStrip = ArrayActiveStrip;
            }

            Interface.BeginMenu(g, false, Rectangle.Empty);
            DrawBoard(g, Position + new Vector2(3f), AnalysisHead, AnalysisBody, AnalysisBodyHeight, AnalysisFoot, BrightSkyInterface.GetColor(0, 0, 0, 42));
            DrawBoard(g, Position, AnalysisHead, AnalysisBody, AnalysisBodyHeight, AnalysisFoot, FullColor);
            DrawPiece(g, AnalysisBar, Position.X + 329f, Position.Y + 56f + 192f * BarShare);
            DrawDivided(g, GeoramaSheet, new Rectangle((int)Position.X + 57, (int)Position.Y + 11, 0x73, 0x15), ArrayTitleStrip, true, FullColor);
            DrawPiece(g, AnalysisTitle, Position.X + 67f, Position.Y + 12f);
            g.End();

            int ClipLeft = Math.Max(0, (int)Position.X);
            int ClipRight = (int)Position.X + AnalysisHead.Width;
            if (ClipRight <= ClipLeft)
            {
                return;
            }

            Interface.BeginMenu(g, false, new Rectangle(ClipLeft, (int)Position.Y + 42, ClipRight - ClipLeft, 244));
            float X = Position.X + 54f;
            float Y = Position.Y + 50f - Scroll;
            foreach (VillageRequest ActiveRequest in Analysis.ListRequest)
            {
                Rectangle ButtonSource = UnmetButton;
                bool AreConditionsMet = true;
                foreach (int ConditionIndex in ActiveRequest.ListCondition)
                {
                    AreConditionsMet &= Analysis.ListCondition[ConditionIndex].IsMet;
                }

                if (AreConditionsMet)
                {
                    ButtonSource = MetButton;
                }

                string RequestText = UnknownText;
                if (Stock.HasGeostone(ActiveRequest.Geostone))
                {
                    RequestText = ActiveRequest.Name;
                }

                DrawPiece(g, RequestLine, X - 19f, Y + 17f);
                DrawPiece(g, ButtonSource, X - 30f, Y - 9f);
                DrawText(g, RequestText, X + 4f, Y - 3f);
                Y += RequestHeight;
                foreach (int ConditionIndex in ActiveRequest.ListCondition)
                {
                    Y += DrawCondition(g, Analysis.ListCondition[ConditionIndex], Stock, UnknownText, X + 12f, Y);
                }
            }

            g.End();
        }

        private int DrawCondition(CustomSpriteBatch g, VillageCondition Condition, VillageStock Stock, string UnknownText, float X, float Y)
        {
            string Text = GetConditionText(Condition, Stock, UnknownText);
            int Height = GetConditionHeight(Text);
            DrawDivided(g, GeoramaSheet, new Rectangle((int)X - 20, (int)Y - 4, 0x116, Height + 2), ArrayConditionBox, true, FullColor);
            Rectangle MarkSource = UnmetMark;
            if (Condition.IsMet)
            {
                MarkSource = MetMark;
            }

            DrawPiece(g, MarkSource, X - 14f, Y + 4f);
            string[] ArrayLine = Text.Split('\n');
            for (int L = 0; L < ArrayLine.Length; ++L)
            {
                DrawText(g, ArrayLine[L], X + 4f, Y - 1f + L * LineHeight);
            }

            return Height;
        }

        /// <summary>
        /// The house under the list's cursor: its name, who lives there, then the parts around it.
        /// </summary>
        public void DrawHouse(CustomSpriteBatch g, Vector2 Position, List<string> ListLine, float ShownTop)
        {
            Interface.BeginMenu(g, false, new Rectangle((int)Position.X, (int)Position.Y + 46, 206, 166));
            float Y = Position.Y + 45f - ShownTop * LineHeight;
            for (int L = 0; L < HouseLineCount; ++L)
            {
                float LineTop = Y + L * LineHeight;
                if (LineTop < Position.Y || LineTop > Position.Y + 212f)
                {
                    continue;
                }

                g.Draw(GeoramaSheet, new Rectangle((int)Position.X + 24, (int)LineTop + 19, 0xCC, 6), LineSource, FullColor);
                string Text = string.Empty;
                if (L < ListLine.Count)
                {
                    Text = ListLine[L];
                }

                if (L == 0)
                {
                    DrawText(g, Text, Position.X + 110f - Interface.Font.GetTextWidth(Text) / 2, LineTop - 3f);
                    continue;
                }

                if (L == 1)
                {
                    DrawPiece(g, ResidentSource, Position.X + 21f, LineTop);
                }
                else if (L - 2 < HouseNumberCount)
                {
                    Rectangle NumberSource = HouseNumberSource;
                    NumberSource.X += NumberSource.Width * (L - 2);
                    DrawPiece(g, NumberSource, Position.X + 26f, LineTop);
                }

                DrawText(g, Text, Position.X + 52f, LineTop - 3f);
            }

            g.End();
        }

        /// <summary>
        /// The materials Count of a part or an invention take and what the party lacks of them, then Yes with the count to make and No.
        /// </summary>
        public void DrawMaterials(CustomSpriteBatch g, int Top, List<VillageMaterial> ListMaterial, string TitleText, int Count, int Cursor, PartyBag Bag,
            DarkCloud2ItemTable ItemTable)
        {
            if (MaterialSheet == null)
            {
                return;
            }

            BlinkTick = (BlinkTick + 1) % BlinkTicks;
            int BoardWidth = MinimumBoardWidth;
            foreach (VillageMaterial ActiveMaterial in ListMaterial)
            {
                BoardWidth = Math.Max(BoardWidth, Interface.Font.GetTextWidth(ItemTable.GetInfo(ActiveMaterial.ItemNumber).Name) + 40);
            }

            BoardWidth += 40;
            int Left = (BrightSky2Interface.ScreenWidth - BoardWidth) / 2 - 18;
            Interface.BeginMenu(g, false, Rectangle.Empty);
            Interface.FillBox(g, Left + 10, Top + 10, Left + 10 + BoardWidth + 20, Top + 224, BrightSkyInterface.GetColor(0x28, 0x24, 0x23, 128));
            DrawMaterialFrame(g, Left + 6, Top + 6, BoardWidth, BrightSkyInterface.GetColor(0, 0, 0, 46));
            DrawMaterialFrame(g, Left, Top, BoardWidth, FullColor);
            int Center = BrightSky2Interface.ScreenWidth / 2;
            string[] ArrayTitleLine = TitleText.Split('\n');
            for (int L = 0; L < TitleLineCount; ++L)
            {
                DrawText(g, ArrayTitleLine[L], Center - Interface.Font.GetTextWidth(ArrayTitleLine[L]) / 2, Top + 14 + L * LineHeight);
            }

            g.Draw(MaterialSheet, new Rectangle(Left + 16, Top + 66, MaterialTitle.Width, MaterialTitle.Height), MaterialTitle, FullColor);
            for (int M = 0; M < MaterialCount; ++M)
            {
                Rectangle RowPlace = new Rectangle(Left + 20, Top + 88 + M * MaterialRowHeight, BoardWidth + 2, 30);
                if (M < ListMaterial.Count)
                {
                    DrawDivided(g, MaterialSheet, RowPlace, ArrayMaterialRow, true, FullColor);
                    DrawMaterial(g, RowPlace, ListMaterial[M], Count, Bag, ItemTable);
                }
                else
                {
                    DrawDivided(g, MaterialSheet, RowPlace, ArrayEmptyRow, true, FullColor);
                }
            }

            DrawMaterialAnswers(g, Left, Top, BoardWidth, Count, Cursor);
            g.End();
        }

        private void DrawMaterialFrame(CustomSpriteBatch g, int Left, int Top, int BoardWidth, Color FrameColor)
        {
            int Y = Top;
            for (int R = 0; R < ArrayFrameRow.Length; ++R)
            {
                Rectangle Source = ArrayFrameRow[R];
                int Height = ArrayFrameRowHeight[R];
                g.Draw(MaterialSheet, new Rectangle(Left, Y, Source.Width, Height), Source, FrameColor);
                g.Draw(MaterialSheet, new Rectangle(Left + Source.Width, Y, BoardWidth, Height), new Rectangle(23, Source.Y, 1, Source.Height), FrameColor);
                g.Draw(MaterialSheet, new Rectangle(Left + Source.Width + BoardWidth, Y, Source.Width, Height), new Rectangle(24, Source.Y, 22, Source.Height), FrameColor);
                Y += Height;
            }
        }

        private void DrawMaterial(CustomSpriteBatch g, Rectangle RowPlace, VillageMaterial Material, int Count, PartyBag Bag, DarkCloud2ItemTable ItemTable)
        {
            int NeededCount = Material.Count * Count;
            int MissingCount = Math.Max(0, NeededCount - Bag.GetCount(Material.ItemNumber));
            Rectangle ButtonSource = OwnedButton;
            if (MissingCount > 0)
            {
                ButtonSource = MissingButton;
            }

            g.Draw(MaterialSheet, new Rectangle(RowPlace.X - 3, RowPlace.Y, ButtonSource.Width, ButtonSource.Height), ButtonSource, FullColor);
            DrawText(g, ItemTable.GetInfo(Material.ItemNumber).Name, RowPlace.X + 18, RowPlace.Y + 2);
            int Right = RowPlace.Right - 6;
            DrawDigits(g, MaterialSheet, NeededCount, MaterialDigit, Right, RowPlace.Y + 10, 0, false, FullColor);
            int TimesLeft = Right - NeededCount.ToString(System.Globalization.CultureInfo.InvariantCulture).Length * MaterialDigit.Width - 12;
            g.Draw(MaterialSheet, new Rectangle(TimesLeft, RowPlace.Y + 10, MaterialTimes.Width, MaterialTimes.Height), MaterialTimes, FullColor);
            if (MissingCount > 0)
            {
                int Blink = (int)(32f * (float)Math.Sin(MathHelper.TwoPi * BlinkTick / BlinkTicks * 2f));
                Color BlinkColor = BrightSkyInterface.GetColor(128 + Blink, 128 - Blink, 128 - Blink, 128);
                DrawDigits(g, MaterialSheet, MissingCount, MissingDigit, TimesLeft - 2, RowPlace.Y + 10, 0, false, BlinkColor);
                int MinusLeft = TimesLeft - 14 - MissingCount.ToString(System.Globalization.CultureInfo.InvariantCulture).Length * MissingDigit.Width;
                g.Draw(MaterialSheet, new Rectangle(MinusLeft, RowPlace.Y + 10, MaterialMinus.Width, MaterialMinus.Height), MaterialMinus, BlinkColor);
            }
        }

        private void DrawMaterialAnswers(CustomSpriteBatch g, int Left, int Top, int BoardWidth, int Count, int Cursor)
        {
            int AnswerLeft = BrightSky2Interface.ScreenWidth / 2 - BoardWidth / 3;
            ArrayAnswerPlace[0] = new Point(AnswerLeft, Top + 246);
            ArrayAnswerPlace[1] = new Point(AnswerLeft, Top + 274);
            Rectangle[] ArrayAnswerSource = { YesSource, NoSource };
            for (int A = 0; A < ArrayAnswerPlace.Length; ++A)
            {
                Color AnswerColor = FullColor;
                if (A == Cursor)
                {
                    AnswerColor = BrightSkyInterface.GetColor(192, 192, 192, 128);
                }

                g.Draw(MaterialSheet, new Rectangle(ArrayAnswerPlace[A].X, ArrayAnswerPlace[A].Y, ArrayAnswerSource[A].Width, ArrayAnswerSource[A].Height), ArrayAnswerSource[A], AnswerColor);
            }

            int ArrowLeft = Left + 12 + BoardWidth / 2 + BoardWidth / 10;
            int ArrowTop = Top + 250;
            g.Draw(MaterialSheet, new Rectangle(ArrowLeft, ArrowTop, LeftArrow.Width, LeftArrow.Height), LeftArrow, FullColor);
            DrawDivided(g, MaterialSheet, new Rectangle(ArrowLeft + 0x10, ArrowTop, 0x20, 0x16), ArrayCountBox, true, FullColor);
            g.Draw(MaterialSheet, new Rectangle(ArrowLeft + 0x32, ArrowTop, RightArrow.Width, RightArrow.Height), RightArrow, FullColor);
            DrawDigits(g, MaterialSheet, Count, MaterialDigit, ArrowLeft + 0x10 + 0x15, ArrowTop + 5, 0, true, FullColor);
        }
    }
}
