using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The board of a floor on the dungeon's map (DrawDngRoomInfo): what it asks for its medals and what the party did there, and the list of the
    /// materials for the villages its boxes may hold (DrawGeoramaMateria).
    /// </summary>
    public class DarkCloud2FloorBoard
    {
        private const string BoardPictureName = "dngfibrd";
        private const int UnlistedMessage = 2;
        private const int ClearedMessage = 40;
        private const int NotClearedMessage = 41;
        private const int GeostoneFoundMessage = 0x46;
        private const int GeostoneMessage = 0x47;
        private const int WholeMinutesMessage = 90;
        private const int MinutesMessage = 91;
        private const int WeaponTaskMessage = 0x65;
        private const int HealTaskMessage = 0x6C;
        private const int FishMessage = 0x78;
        private const int BestTimeMessage = 150;
        private const int SphedaMessage = 153;
        private const int TimeLimitMessage = 154;
        private const int KillMessage = 155;
        private const int TitleMessageStep = 1000;
        private const int TimeUnitsPerSecond = 60;
        private const int SecondsPerMinute = 60;

        private const int BoardWidth = 0x1D6;
        private const int BoardHeight = 0xFA;
        private const int BoardTop = 92;
        private const int RowHeight = 22;
        private const int RowDrop = 14;
        private const int GeostoneHeight = 32;
        private const int GeostoneDrop = 20;
        private const int UpperHeight = 0x46;
        private const int MarkLeft = 20;
        private const int MarkTop = 68;
        private const int TextLeft = 48;
        private const int TextTop = 70;
        private const int TitleTop = 0x26;
        private const int LabelTop = 10;
        private const int RightMargin = 16;
        private const int KillMargin = 26;
        private const int TimeMargin = 14;
        private const int LastLineRise = 4;
        private const int GeostoneTextDrop = 0x24;
        private const int SealRight = 56;
        private const int SealTop = 35;
        private const float SealStep = 0.034906585f;
        private const int FadeInStep = 6;
        private const int FadeOutStep = 8;
        private const int FullAlpha = 128;

        private const int MaterialWidth = 0x1AE;
        private const int MaterialHeight = 0x118;
        private const int MaterialTop = 94;
        private const int MaterialListTop = 0x47;
        private const int MaterialRowHeight = 24;
        private const int MaterialsPerPage = 14;
        private const int PageLeft = 0x186;
        private const int PageTop = 0xEF;

        /// <summary>
        /// The frame in three bands of a left end, a middle that is stretched and a right end; the lowest band has two shapes.
        /// </summary>
        private static readonly Rectangle[] ArrayUpperSource = { new Rectangle(0, 0, 24, 70), new Rectangle(24, 0, 8, 70), new Rectangle(32, 0, 24, 70) };
        private static readonly Rectangle[] ArrayMiddleSource = { new Rectangle(58, 2, 24, 4), new Rectangle(82, 2, 8, 4), new Rectangle(90, 2, 24, 4) };
        private static readonly Rectangle[] ArrayGeostoneSource = { new Rectangle(58, 6, 24, 50), new Rectangle(82, 6, 8, 50), new Rectangle(90, 6, 24, 50) };
        private static readonly Rectangle[] ArrayLowerSource = { new Rectangle(58, 22, 24, 36), new Rectangle(82, 22, 8, 36), new Rectangle(90, 22, 24, 36) };
        private static readonly Rectangle LabelSource = new Rectangle(0, 238, 256, 18);
        private static readonly Rectangle EmptyMarkSource = new Rectangle(0x7C, 0, 22, 22);
        private static readonly Rectangle TimeMarkSource = new Rectangle(168, 0, 22, 22);
        private static readonly Rectangle FishMarkSource = new Rectangle(212, 0, 22, 22);
        private static readonly Rectangle SphedaMarkSource = new Rectangle(234, 0, 22, 22);
        private static readonly Rectangle TaskMarkSource = new Rectangle(146, 0, 22, 22);
        private static readonly Rectangle SealSource = new Rectangle(216, 166, 40, 24);

        private readonly GraphicsDevice Device;
        private readonly BrightSky2Interface Interface;
        private readonly MenuMessageBank Messages;
        private readonly DarkCloud2ItemTable ItemTable;
        private readonly List<string> ListLoadError;
        private Texture2D Sheet;
        private int DungeonNumber;
        private GridDungeonDefinition Definition;
        private GridFloorDefinition Floor;
        private ActionFloorRecord Record;
        private bool IsFishingOpen;
        private bool IsSphedaOpen;
        private bool IsGeostoneFound;
        private float SealPhase;
        private int Page;

        /// <summary>
        /// The materials the boxes of the floor may hold.
        /// </summary>
        public readonly List<int> ListMaterial;
        public bool IsShown;
        public bool IsListShown;
        public int Opacity;

        public DarkCloud2FloorBoard(GraphicsDevice Device, BrightSky2Interface Interface, MenuMessageBank Messages, DarkCloud2ItemTable ItemTable,
            List<string> ListLoadError)
        {
            this.Device = Device;
            this.Interface = Interface;
            this.Messages = Messages;
            this.ItemTable = ItemTable;
            this.ListLoadError = ListLoadError;
            ListMaterial = new List<int>();
            Sheet = null;
            Definition = null;
            Floor = null;
            Record = null;
            IsShown = false;
            IsListShown = false;
            Opacity = 0;
            SealPhase = 0f;
            Page = 0;
        }

        /// <summary>
        /// The dungeon of the map, its board and what the party may already do there.
        /// </summary>
        public void SetDungeon(int DungeonNumber, GridDungeonDefinition Definition, bool IsFishingOpen, bool IsSphedaOpen)
        {
            this.DungeonNumber = DungeonNumber;
            this.Definition = Definition;
            this.IsFishingOpen = IsFishingOpen;
            this.IsSphedaOpen = IsSphedaOpen;
            Sheet = BrightSky2Interface.LoadSheet(Device, BrightSky2Content.GetTexturePath(
                BrightSky2Content.GetFloorMapTextureFolder(DungeonNumber - GridDungeon.FirstDungeon), BoardPictureName), ListLoadError);
            IsShown = false;
            IsListShown = false;
            Opacity = 0;
        }

        public void SetFloor(ActionFloorRecord ShownRecord, bool IsStoneFound)
        {
            Record = ShownRecord;
            Floor = Definition.GetFloor(ShownRecord.FloorNumber);
            IsGeostoneFound = IsStoneFound;
            ListMaterial.Clear();
            if (Floor == null || !Record.IsCleared)
            {
                return;
            }

            foreach (int GroupNumber in Floor.ListTreasureGroupNumber)
            {
                foreach (DarkCloud2TreasureItem ActiveItem in Definition.GetTreasureGroup(GroupNumber).ListItem)
                {
                    if ((ItemTable.GetInfo(ActiveItem.ItemNumber).Attribute & DarkCloud2ItemInfo.AttributeMaterial) != 0)
                    {
                        ListMaterial.Add(ActiveItem.ItemNumber);
                    }
                }
            }
        }

        public void OpenList()
        {
            IsShown = false;
            IsListShown = true;
            Opacity = 0;
            Page = 0;
        }

        /// <summary>
        /// The next page of the materials, or the board again after the last one.
        /// </summary>
        public void TurnPage()
        {
            if ((Page + 1) * MaterialsPerPage < ListMaterial.Count)
            {
                ++Page;
                return;
            }

            IsShown = true;
            IsListShown = false;
            Opacity = FullAlpha;
        }

        public void Step()
        {
            SealPhase = (SealPhase + SealStep) % MathHelper.Pi;
            if (IsShown)
            {
                Opacity = Math.Min(FullAlpha, Opacity + FadeInStep);
            }
            else
            {
                Opacity = Math.Max(0, Opacity - FadeOutStep);
            }
        }

        public string GetTitle(int FloorNumber)
        {
            return Messages.GetText(DungeonNumber * TitleMessageStep + FloorNumber);
        }

        public void Draw(CustomSpriteBatch g)
        {
            if (IsListShown)
            {
                DrawMaterials(g);
            }
            else if (Opacity > 0 && Floor != null)
            {
                DrawFloor(g);
            }
        }

        private void DrawFrame(CustomSpriteBatch g, int X, int Y, int Width, int Height, Rectangle[] ArrayBottomSource, int Alpha)
        {
            Interface.FillBox(g, X + 6, Y + 6, X + Width - 2, Y + Height - 2, BrightSkyInterface.GetPlainColor(12, 12, 12, Alpha * 7 / 10));
            DrawBand(g, ArrayUpperSource, X, Y, Width, UpperHeight, Alpha);
            DrawBand(g, ArrayMiddleSource, X, Y + UpperHeight, Width, Height - UpperHeight - ArrayBottomSource[0].Height, Alpha);
            DrawBand(g, ArrayBottomSource, X, Y + Height - ArrayBottomSource[0].Height, Width, ArrayBottomSource[0].Height, Alpha);
            g.Draw(Sheet, new Rectangle((BrightSky2Interface.ScreenWidth - LabelSource.Width) / 2 - 1, Y + LabelTop, LabelSource.Width, LabelSource.Height),
                LabelSource, BrightSkyInterface.GetAlpha(Alpha));
        }

        /// <summary>
        /// Menu3DivideTextureDraw.
        /// </summary>
        private void DrawBand(CustomSpriteBatch g, Rectangle[] ArraySource, int X, int Y, int Width, int Height, int Alpha)
        {
            Color BandColor = BrightSkyInterface.GetAlpha(Alpha);
            int RightX = X + Width - ArraySource[2].Width;
            g.Draw(Sheet, new Rectangle(X, Y, ArraySource[0].Width, Height), ArraySource[0], BandColor);
            g.Draw(Sheet, new Rectangle(X + ArraySource[0].Width, Y, RightX - X - ArraySource[0].Width, Height), ArraySource[1], BandColor);
            g.Draw(Sheet, new Rectangle(RightX, Y, ArraySource[2].Width, Height), ArraySource[2], BandColor);
        }

        private void DrawFloor(CustomSpriteBatch g)
        {
            int Height = BoardHeight;
            int Top = BoardTop;
            Rectangle[] ArrayBottomSource = ArrayGeostoneSource;
            if (Record.TaskType == ActionFloorRecord.TaskTypes.NoHeal)
            {
                Height -= RowHeight;
            }

            if (!Floor.HasGeostone)
            {
                ArrayBottomSource = ArrayLowerSource;
                Height -= GeostoneHeight;
                Top += GeostoneDrop;
            }

            if (!Floor.HasSpheda)
            {
                Height -= RowHeight;
                Top += RowDrop;
            }

            if (!Floor.HasFishing)
            {
                Height -= RowHeight;
                Top += RowDrop;
            }

            int Left = (BrightSky2Interface.ScreenWidth - BoardWidth) / 2;
            int Right = Left + BoardWidth;
            DrawFrame(g, Left, Top, BoardWidth, Height, ArrayBottomSource, Opacity);
            string Title = GetTitle(Record.FloorNumber);
            DrawLine(g, Title, (BrightSky2Interface.ScreenWidth - Interface.Font.GetTextWidth(Title)) / 2, Top + TitleTop);
            if (Floor.SealType != GridFloorDefinition.SealTypes.None && !Record.IsSealBroken)
            {
                Rectangle Source = SealSource;
                Source.Y += ((int)Floor.SealType - 1) * SealSource.Height;
                g.Draw(Sheet, new Rectangle(Right - SealRight, Top + SealTop, Source.Width, Source.Height), Source,
                    BrightSkyInterface.GetAlpha((int)(Opacity * (float)Math.Sin(SealPhase))));
            }

            int MarkY = Top + MarkTop;
            int TextY = Top + TextTop;
            DrawMark(g, TimeMarkSource, Left + MarkLeft, MarkY, Record.BestTime > 0);
            DrawRow(g, GetTimeText(), Left + TextLeft, Right - TimeMargin, TextY);
            MarkY += RowHeight;
            TextY += RowHeight;
            if (Floor.HasFishing)
            {
                DrawMark(g, FishMarkSource, Left + MarkLeft, MarkY, Record.IsFishingDone);
                string FishText = Messages.GetText(UnlistedMessage);
                if (IsFishingOpen)
                {
                    FishText = ActionCommandWindow.Fill(Messages.GetText(FishMessage), string.Empty, Floor.FishingRecord);
                }

                DrawRow(g, FishText, Left + TextLeft, Right - RightMargin, TextY);
                MarkY += RowHeight;
                TextY += RowHeight;
            }

            if (Floor.HasSpheda)
            {
                DrawMark(g, SphedaMarkSource, Left + MarkLeft, MarkY, Record.SphedaClearCount > 0);
                string SphedaText = Messages.GetText(UnlistedMessage);
                if (IsSphedaOpen)
                {
                    SphedaText = ActionCommandWindow.Fill(Messages.GetText(SphedaMessage), GetDoneText(Record.SphedaClearCount > 0), 0);
                }

                DrawRow(g, SphedaText, Left + TextLeft, Right - RightMargin, TextY);
                MarkY += RowHeight;
                TextY += RowHeight;
            }

            DrawMark(g, TaskMarkSource, Left + MarkLeft, MarkY, Record.IsTaskDone);
            TextY = DrawTask(g, Left + TextLeft, Right - RightMargin, TextY);
            DrawRow(g, ActionCommandWindow.Fill(Messages.GetText(KillMessage), string.Empty, Record.KillCount), Left + TextLeft, Right - KillMargin, TextY);
            if (Floor.HasGeostone)
            {
                string StoneText = Messages.GetText(GeostoneMessage);
                if (IsGeostoneFound)
                {
                    StoneText = Messages.GetText(GeostoneFoundMessage);
                }

                DrawLine(g, StoneText, (BrightSky2Interface.ScreenWidth - Interface.Font.GetTextWidth(StoneText)) / 2, TextY + GeostoneTextDrop);
            }
        }

        /// <summary>
        /// The task in its two rows and what became of it, or in one row for the one without healing.
        /// </summary>
        private int DrawTask(CustomSpriteBatch g, int X, int Right, int Y)
        {
            string[] ArrayLine = GetTaskText().Split('\n');
            DrawLine(g, ArrayLine[0], X, Y);
            if (Record.TaskType == ActionFloorRecord.TaskTypes.NoHeal)
            {
                DrawLine(g, ArrayLine[1], Right - Interface.Font.GetTextWidth(ArrayLine[1]), Y);
                return Y + RowHeight;
            }

            DrawLine(g, ArrayLine[1], X, Y + RowHeight);
            if (ArrayLine.Length > 2)
            {
                DrawLine(g, ArrayLine[2], Right - Interface.Font.GetTextWidth(ArrayLine[2]), Y + RowHeight - LastLineRise);
            }

            return Y + RowHeight * 2;
        }

        private string GetTaskText()
        {
            string DoneText = GetDoneText(Record.IsTaskDone);
            if (Record.TaskType == ActionFloorRecord.TaskTypes.NoHeal)
            {
                return ActionCommandWindow.Fill(Messages.GetText(HealTaskMessage), DoneText, 0);
            }

            if (Record.TaskType != ActionFloorRecord.TaskTypes.Time)
            {
                return ActionCommandWindow.Fill(Messages.GetText(WeaponTaskMessage + Record.TaskParameter), DoneText, 0);
            }

            int Seconds = Record.TaskParameter / TimeUnitsPerSecond;
            int TaskMessage = MinutesMessage;
            if (Seconds % SecondsPerMinute == 0)
            {
                TaskMessage = WholeMinutesMessage;
            }

            return ActionCommandWindow.Fill(Messages.GetText(TaskMessage), DoneText, string.Empty, Seconds / SecondsPerMinute, Seconds % SecondsPerMinute);
        }

        private string GetDoneText(bool IsDone)
        {
            if (IsDone)
            {
                return Messages.GetText(ClearedMessage);
            }

            return Messages.GetText(NotClearedMessage);
        }

        /// <summary>
        /// The time to beat, or the party's own once it did.
        /// </summary>
        private string GetTimeText()
        {
            int Seconds = Record.ClearTime / TimeUnitsPerSecond;
            int TimeMessage = TimeLimitMessage;
            if (Record.BestTime > 0)
            {
                Seconds = Record.BestTime / TimeUnitsPerSecond;
                TimeMessage = BestTimeMessage;
            }

            string TimeText = (Seconds / SecondsPerMinute).ToString("00") + ":" + (Seconds % SecondsPerMinute).ToString("00");
            return ActionCommandWindow.Fill(Messages.GetText(TimeMessage), TimeText, 0);
        }

        private void DrawMark(CustomSpriteBatch g, Rectangle DoneSource, int X, int Y, bool IsDone)
        {
            Rectangle Source = EmptyMarkSource;
            if (IsDone)
            {
                Source = DoneSource;
            }

            g.Draw(Sheet, new Rectangle(X, Y, Source.Width, Source.Height), Source, BrightSkyInterface.GetAlpha(Opacity));
        }

        /// <summary>
        /// A text's first line from the left and its second one up to the right.
        /// </summary>
        private void DrawRow(CustomSpriteBatch g, string Text, int Left, int Right, int Y)
        {
            string[] ArrayLine = Text.Split('\n');
            DrawLine(g, ArrayLine[0], Left, Y);
            if (ArrayLine.Length > 1)
            {
                DrawLine(g, ArrayLine[1], Right - Interface.Font.GetTextWidth(ArrayLine[1]), Y);
            }
        }

        private void DrawLine(CustomSpriteBatch g, string Text, int X, int Y)
        {
            Interface.Font.DrawText(g, Text, X, Y, FullAlpha, FullAlpha, FullAlpha, Opacity);
        }

        private void DrawMaterials(CustomSpriteBatch g)
        {
            int Left = (BrightSky2Interface.ScreenWidth - MaterialWidth) / 2;
            DrawFrame(g, Left, MaterialTop, MaterialWidth, MaterialHeight, ArrayLowerSource, FullAlpha);
            DrawCentered(g, GetTitle(Record.FloorNumber), BrightSky2Interface.ScreenWidth / 2, MaterialTop + TitleTop);
            int FirstMaterial = Page * MaterialsPerPage;
            int MaterialCount = Math.Min(MaterialsPerPage, ListMaterial.Count - FirstMaterial);
            for (int M = 0; M < MaterialCount; ++M)
            {
                int Middle = (1 + M % 2) * BrightSky2Interface.ScreenWidth / 3;
                DrawCentered(g, ItemTable.GetInfo(ListMaterial[FirstMaterial + M]).Name, Middle, MaterialTop + MaterialListTop + M / 2 * MaterialRowHeight);
            }

            int PageCount = (ListMaterial.Count - 1) / MaterialsPerPage + 1;
            Interface.Font.DrawText(g, (Page + 1) + "/" + PageCount, Left + PageLeft, MaterialTop + PageTop, FullAlpha, FullAlpha, FullAlpha, FullAlpha);
        }

        private void DrawCentered(CustomSpriteBatch g, string Text, int Middle, int Y)
        {
            Interface.Font.DrawText(g, Text, Middle - Interface.Font.GetTextWidth(Text) / 2, Y, FullAlpha, FullAlpha, FullAlpha, FullAlpha);
        }
    }
}
