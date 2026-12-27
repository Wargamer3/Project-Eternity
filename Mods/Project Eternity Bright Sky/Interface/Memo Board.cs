using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A memo the party keeps (CMenuQuestView, MenuNPCQuestViewDraw): its board with a line for each entry, and the window of what is written about one.
    /// </summary>
    public abstract class MemoBoard
    {
        private enum Steps { Closed, List, Detail, Closing }

        private const int SoundCursor = 0;
        private const int SoundDecide = 1;
        private const int SoundCancel = 5;
        private const int MessageDetails = 0xDAC;
        private const int MessageReturn = 0xDAD;

        private const int ShownCount = 7;
        private const int RowHeight = 34;
        private const int ListTop = 82;
        private const float MoveRate = 4f;
        private const float FadeStep = 1f / 40f;
        private const float TileStep = 0.5f;
        private static readonly Rectangle ListClip = new Rectangle(0, 82, BrightSky2Interface.ScreenWidth, 240);
        private static readonly Rectangle TileSource = new Rectangle(0x180, 0, 128, 128);
        private static readonly Rectangle BoardSource = new Rectangle(0, 0xBA, 0x184, 0x146);
        private static readonly Vector2 BoardPlace = new Vector2(60f, 54f);
        private const int BoardShadow = 6;
        private static readonly Rectangle LineSource = new Rectangle(0, 0xB4, 0x138, 6);
        private const int LineLeft = 118;
        private const int LineRise = 2;
        private static readonly Rectangle WantedSource = new Rectangle(0x3A, 0x30, 14, 14);
        private static readonly Rectangle PlainSource = new Rectangle(0x48, 0x30, 14, 14);
        private const int MarkLeft = 124;
        private const int MarkDrop = 11;
        private static readonly Rectangle TakenSource = new Rectangle(0x3A, 0, 28, 24);
        private static readonly Rectangle LackingSource = new Rectangle(0x3A, 0x18, 28, 24);
        private const int CameraLeft = 376;
        private const int CameraDrop = 5;
        private static readonly Rectangle TitleSource = new Rectangle(0x56, 0, 0x92, 0x18);
        private static readonly Vector2 TitlePlace = new Vector2(26f, 22f);
        private const int TextLeft = 0x90;
        private const int TextDrop = 8;
        private static readonly Rectangle SlideSource = new Rectangle(0x1F4, 0x104, 12, 0xFC);
        private static readonly Vector2 SlidePlace = new Vector2(412f, 75f);
        private static readonly Rectangle KnobTopSource = new Rectangle(0x3A, 0x3E, 8, 10);
        private static readonly Rectangle KnobMiddleSource = new Rectangle(0x3A, 0x48, 8, 10);
        private static readonly Rectangle KnobBottomSource = new Rectangle(0x3A, 0x52, 8, 10);
        private const int KnobLeft = 0x19E;
        private const int KnobTop = 77;
        private const int KnobReach = 248;
        private const int CursorLeft = 82;
        private const int CursorDrop = 3;

        /// <summary>
        /// The window of an entry's text, in bands of three pieces: the corners, the name's row and its rule.
        /// </summary>
        private const int DetailLeft = 58;
        private const int DetailTop = 120;
        private const int DetailWidth = 396;
        private const int DetailShade = 0x30;
        private const int DetailInset = 6;
        private const int DetailBack = 0x56;
        private const int DetailNameTop = 134;
        private const int DetailTextTop = 168;
        private static readonly Rectangle[] ArrayBandSource = { new Rectangle(0, 0, 26, 26), new Rectangle(0, 26, 26, 4), new Rectangle(0, 30, 26, 14),
            new Rectangle(0, 44, 26, 4), new Rectangle(0, 48, 26, 14), new Rectangle(0, 62, 26, 4), new Rectangle(0, 66, 26, 26) };
        private const int BandMiddleLeft = 26;
        private const int BandMiddleWidth = 6;
        private const int BandRightLeft = 32;
        private const int HelpRise = 80;
        private const int HelpMargin = 16;
        private const int FullAlpha = 128;
        private const string ConfirmKeyName = "X";
        private const string UnknownText = "???";
        private static readonly Color InkColor = new Color(0x33, 0x23, 0x13);

        protected readonly BrightSky2Interface Interface;
        private readonly MessageWindow Window;
        private readonly MenuMessageBank Messages;
        private readonly Texture2D Sheet;
        private Steps Step;
        private int UpdateCount;
        private int Cursor;
        private int TopRow;
        private float ScrolledRow;
        private float CursorRow;
        private float TileShift;
        private float Opacity;

        /// <summary>
        /// The system's sounds the update asks for.
        /// </summary>
        public readonly List<int> ListSound;

        protected MemoBoard(GraphicsDevice Device, BrightSky2Interface Interface, MessageWindow Window, MenuMessageBank Messages, string PictureName,
            List<string> ListLoadError)
        {
            this.Interface = Interface;
            this.Window = Window;
            this.Messages = Messages;
            Sheet = BrightSky2Interface.LoadSheet(Device, BrightSky2Content.GetTexturePath(BrightSky2Content.MenuTextureFolder, PictureName), ListLoadError);
            ListSound = new List<int>();
            Step = Steps.Closed;
            UpdateCount = 0;
            Cursor = 0;
            TopRow = 0;
            ScrolledRow = 0f;
            CursorRow = 0f;
            TileShift = 0f;
            Opacity = 0f;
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

        protected abstract int GetEntryCount();

        protected abstract string GetEntryName(int Entry);

        /// <summary>
        /// Whether the party knows the entry; the others show no name.
        /// </summary>
        protected abstract bool IsEntryKnown(int Entry);

        protected abstract bool IsEntryDone(int Entry);

        /// <summary>
        /// Whether the picture at the end of the line is the one of something found.
        /// </summary>
        protected virtual bool IsEntryFound(int Entry)
        {
            return IsEntryDone(Entry);
        }

        /// <summary>
        /// What else the line of the entry shows, at the top of the line.
        /// </summary>
        protected virtual void DrawEntryStamp(CustomSpriteBatch g, int Entry, int Y)
        {
        }

        /// <summary>
        /// The heights of the bands of the window that tells about the entry, 0 for one it does without.
        /// </summary>
        protected abstract int[] GetBandHeights(int Entry);

        protected abstract void DrawEntryText(CustomSpriteBatch g, int Entry);

        public void Open()
        {
            Step = Steps.List;
            Cursor = 0;
            TopRow = 0;
            ScrolledRow = 0f;
            CursorRow = 0f;
            Opacity = 0f;
        }

        public void Update(VillageMenuPad Pad)
        {
            ListSound.Clear();
            ++UpdateCount;
            TileShift = (TileShift + TileStep) % TileSource.Width;
            ScrolledRow += (TopRow - ScrolledRow) / MoveRate;
            CursorRow += (Cursor - TopRow - CursorRow) / MoveRate;
            switch (Step)
            {
                case Steps.List:
                    Opacity = Math.Min(1f, Opacity + FadeStep);
                    if (Opacity >= 1f)
                    {
                        UpdateList(Pad);
                    }
                    break;

                case Steps.Detail:
                    if (Pad.IsConfirmPressed || Pad.IsCancelPressed)
                    {
                        ListSound.Add(SoundCancel);
                        Step = Steps.List;
                    }
                    break;

                case Steps.Closing:
                    Opacity -= FadeStep;
                    if (Opacity <= 0f)
                    {
                        Step = Steps.Closed;
                    }
                    break;
            }
        }

        private void UpdateList(VillageMenuPad Pad)
        {
            int OldCursor = Cursor;
            Cursor = Math.Max(0, Math.Min(GetEntryCount() - 1, Cursor + Pad.GetLineStep(ShownCount)));
            TopRow = Math.Max(Math.Min(TopRow, Cursor), Cursor - ShownCount + 1);
            if (Cursor != OldCursor)
            {
                ListSound.Add(SoundCursor);
            }

            if (Pad.IsConfirmPressed && IsEntryKnown(Cursor))
            {
                ListSound.Add(SoundDecide);
                Step = Steps.Detail;
            }
            else if (Pad.IsCancelPressed)
            {
                ListSound.Add(SoundCancel);
                Step = Steps.Closing;
            }
        }

        public void Draw(CustomSpriteBatch g)
        {
            Interface.BeginMenu(g, false, Rectangle.Empty);
            for (int X = 0; X <= BrightSky2Interface.ScreenWidth / TileSource.Width; ++X)
            {
                for (int Y = 0; Y <= BrightSky2Interface.MenuHeight / TileSource.Height + 1; ++Y)
                {
                    int TileLeft = (int)TileShift + (X - 1) * TileSource.Width;
                    int TileTop = (int)TileShift + (Y - 1) * TileSource.Height;
                    g.Draw(Sheet, new Rectangle(TileLeft, TileTop, TileSource.Width, TileSource.Height), TileSource, Color.White);
                    g.Draw(Sheet, new Rectangle(TileLeft + BrightSky2Interface.ScreenWidth, TileTop, TileSource.Width, TileSource.Height), TileSource, Color.White);
                }
            }

            DrawPiece(g, BoardSource, (int)BoardPlace.X + BoardShadow, (int)BoardPlace.Y + BoardShadow, BrightSkyInterface.GetColor(0, 0, 0, DetailShade));
            DrawPiece(g, BoardSource, (int)BoardPlace.X, (int)BoardPlace.Y, Color.White);
            g.End();
            Interface.BeginMenu(g, false, ListClip);
            int FirstRow = Math.Max(0, (int)ScrolledRow - 1);
            int LastRow = Math.Min(GetEntryCount(), (int)ScrolledRow + ShownCount + 2);
            for (int E = FirstRow; E <= LastRow; ++E)
            {
                int Y = (int)(ListTop + (E - ScrolledRow) * RowHeight);
                DrawPiece(g, LineSource, LineLeft, Y - LineRise, Color.White);
                if (E < GetEntryCount())
                {
                    DrawEntry(g, E, Y);
                }
            }

            g.End();
            Interface.BeginMenu(g, false, Rectangle.Empty);
            DrawKnob(g);
            string HelpText = Messages.GetText(MessageDetails);
            if (Step == Steps.Detail)
            {
                HelpText = Messages.GetText(MessageReturn);
                DrawDetail(g);
            }
            else
            {
                Window.DrawSelectCursor(g, CursorLeft, (int)(ListTop + CursorDrop + CursorRow * RowHeight), UpdateCount, FullAlpha);
            }

            DrawPiece(g, TitleSource, (int)TitlePlace.X, (int)TitlePlace.Y, Color.White);
            HelpText = ConfirmKeyName + HelpText;
            int HelpLeft = (BrightSky2Interface.ScreenWidth - Interface.Font.GetTextWidth(HelpText)) / 2;
            Interface.Font.DrawText(g, HelpText, HelpLeft, BrightSky2Interface.MenuHeight - HelpRise + HelpMargin, 0x80, 0x80, 0x80, FullAlpha);
            Interface.FillBox(g, 0, 0, BrightSky2Interface.ScreenWidth, BrightSky2Interface.MenuHeight, Color.Black * (1f - Opacity));
            g.End();
        }

        protected void DrawPiece(CustomSpriteBatch g, Rectangle Source, int X, int Y, Color PieceColor)
        {
            g.Draw(Sheet, new Rectangle(X, Y, Source.Width, Source.Height), Source, PieceColor);
        }

        private void DrawEntry(CustomSpriteBatch g, int Entry, int Y)
        {
            Rectangle MarkSource = PlainSource;
            if (IsEntryKnown(Entry) && !IsEntryDone(Entry))
            {
                MarkSource = WantedSource;
            }

            Rectangle CameraSource = LackingSource;
            if (IsEntryFound(Entry))
            {
                CameraSource = TakenSource;
            }

            DrawPiece(g, MarkSource, MarkLeft, Y + MarkDrop, Color.White);
            DrawPiece(g, CameraSource, CameraLeft, Y + CameraDrop, Color.White);
            DrawEntryStamp(g, Entry, Y);
            string EntryName = UnknownText;
            if (IsEntryKnown(Entry))
            {
                EntryName = GetEntryName(Entry);
            }

            Interface.Font.DrawPlainText(g, EntryName, TextLeft, Y + TextDrop, InkColor.R, InkColor.G, InkColor.B, FullAlpha);
        }

        private void DrawKnob(CustomSpriteBatch g)
        {
            DrawPiece(g, SlideSource, (int)SlidePlace.X, (int)SlidePlace.Y, Color.White);
            int KnobHeight = ShownCount * (KnobReach / GetEntryCount());
            int Y = (int)(KnobTop + (KnobReach - KnobHeight) * ScrolledRow / (GetEntryCount() - ShownCount));
            int MiddleHeight = KnobHeight - KnobTopSource.Height - KnobBottomSource.Height;
            DrawPiece(g, KnobTopSource, KnobLeft, Y, Color.White);
            g.Draw(Sheet, new Rectangle(KnobLeft, Y + KnobTopSource.Height, KnobMiddleSource.Width, MiddleHeight), KnobMiddleSource, Color.White);
            DrawPiece(g, KnobBottomSource, KnobLeft, Y + KnobTopSource.Height + MiddleHeight, Color.White);
        }

        private void DrawDetail(CustomSpriteBatch g)
        {
            Interface.FillBox(g, 0, 0, BrightSky2Interface.ScreenWidth, BrightSky2Interface.MenuHeight, BrightSkyInterface.GetColor(0, 0, 0, DetailShade));
            int[] ArrayBandHeight = GetBandHeights(Cursor);
            int DetailHeight = 0;
            foreach (int BandHeight in ArrayBandHeight)
            {
                DetailHeight += BandHeight;
            }

            Interface.FillBox(g, DetailLeft + DetailInset, DetailTop + DetailInset, DetailWidth - DetailInset * 2, DetailHeight - DetailInset * 2,
                BrightSkyInterface.GetColor(0, 0, 0, DetailBack));
            int Y = DetailTop;
            for (int B = 0; B < ArrayBandSource.Length; ++B)
            {
                Rectangle LeftSource = ArrayBandSource[B];
                Rectangle MiddleSource = new Rectangle(BandMiddleLeft, LeftSource.Y, BandMiddleWidth, LeftSource.Height);
                Rectangle RightSource = new Rectangle(BandRightLeft, LeftSource.Y, LeftSource.Width, LeftSource.Height);
                int Height = ArrayBandHeight[B];
                g.Draw(Sheet, new Rectangle(DetailLeft, Y, LeftSource.Width, Height), LeftSource, Color.White);
                g.Draw(Sheet, new Rectangle(DetailLeft + LeftSource.Width, Y, DetailWidth - LeftSource.Width * 2, Height), MiddleSource, Color.White);
                g.Draw(Sheet, new Rectangle(DetailLeft + DetailWidth - LeftSource.Width, Y, LeftSource.Width, Height), RightSource, Color.White);
                Y += Height;
            }

            DrawCenteredText(g, GetEntryName(Cursor), DetailNameTop);
            DrawEntryText(g, Cursor);
        }

        protected void DrawCenteredText(CustomSpriteBatch g, string Text, int Top)
        {
            Interface.Font.DrawText(g, Text, (BrightSky2Interface.ScreenWidth - Interface.Font.GetTextWidth(Text)) / 2, Top, 0x80, 0x80, 0x80, FullAlpha);
        }

        /// <summary>
        /// What is written about the entry under its name: its longest line in the middle of the window, the others from where that one starts.
        /// </summary>
        protected void DrawDescription(CustomSpriteBatch g, string Text)
        {
            string[] ArrayLine = Text.Split('\n');
            int Width = 0;
            foreach (string ActiveLine in ArrayLine)
            {
                Width = Math.Max(Width, Interface.Font.GetTextWidth(ActiveLine));
            }

            for (int L = 0; L < ArrayLine.Length; ++L)
            {
                Interface.Font.DrawText(g, ArrayLine[L], (BrightSky2Interface.ScreenWidth - Width) / 2, DetailTextTop + L * MessageFont.LineHeight, 0x80, 0x80, 0x80,
                    FullAlpha);
            }
        }
    }
}
