using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The Inside Scoop Memo (QUEST_VIEW_MODE_SCOOP): the scoops Donny heard of, those the party photographed, and what he tells about each.
    /// </summary>
    public class ScoopMemo
        : MemoBoard
    {
        private static readonly Rectangle StampSource = new Rectangle(0x56, 0x18, 40, 30);
        private const int StampLeft = 370;
        private const int StampDrop = 3;
        private static readonly int[] ArrayStamp = { 0, 1, 2, 3, 1, 3, 2, 1, 0, 3, 0, 1, 3, 2, 1, 0, 2, 0, 3, 1 };
        private static readonly int[] ArrayBandHeight = { 26, 8, 14, 64, 0, 0, 26 };

        private readonly PhotoRecord Record;
        private readonly InventionTables Tables;

        public ScoopMemo(GraphicsDevice Device, BrightSky2Interface Interface, MessageWindow Window, MenuMessageBank Messages, PhotoRecord Record,
            InventionTables Tables, List<string> ListLoadError)
            : base(Device, Interface, Window, Messages, BrightSky2Content.ScoopMemoPictureName, ListLoadError)
        {
            this.Record = Record;
            this.Tables = Tables;
        }

        protected override int GetEntryCount()
        {
            return Tables.ListScoop.Count;
        }

        protected override string GetEntryName(int Entry)
        {
            return Tables.GetIdea(Tables.ListScoop[Entry].Number).Name;
        }

        protected override bool IsEntryKnown(int Entry)
        {
            return Record.ListKnownScoop.Contains(Tables.ListScoop[Entry].Number);
        }

        protected override bool IsEntryDone(int Entry)
        {
            return Record.ListObtainedScoop.Contains(Tables.ListScoop[Entry].Number);
        }

        protected override bool IsEntryFound(int Entry)
        {
            return IsEntryDone(Entry) || Record.HasIdea(Tables.ListScoop[Entry].Number);
        }

        protected override void DrawEntryStamp(CustomSpriteBatch g, int Entry, int Y)
        {
            if (IsEntryDone(Entry))
            {
                Rectangle Stamp = StampSource;
                Stamp.X += ArrayStamp[Entry % ArrayStamp.Length] * StampSource.Width;
                DrawPiece(g, Stamp, StampLeft, Y + StampDrop, Color.White);
            }
        }

        protected override int[] GetBandHeights(int Entry)
        {
            return ArrayBandHeight;
        }

        protected override void DrawEntryText(CustomSpriteBatch g, int Entry)
        {
            DrawDescription(g, Tables.ListScoop[Entry].Text);
        }
    }
}
