using System.Collections.Generic;
using System.IO;
using System.Text;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The Notebook (QUEST_VIEW_MODE_QUEST): what the townspeople asked of the party before they join it.
    /// </summary>
    public class QuestMemo
        : MemoBoard
    {
        /// <summary>
        /// The bands of the window, with the one of a second line of Max's thought.
        /// </summary>
        private static readonly int[] ArrayBandHeight = { 26, 8, 14, 72, 14, 8, 26 };
        private static readonly int[] ArrayTallBandHeight = { 26, 8, 14, 72, 14, 32, 26 };
        private const int ThoughtTop = 0xFE;

        private readonly TownspeopleRecord Record;
        private readonly List<QuestNote> ListNote;

        public QuestMemo(GraphicsDevice Device, BrightSky2Interface Interface, MessageWindow Window, MenuMessageBank Messages, TownspeopleRecord Record,
            List<string> ListLoadError)
            : base(Device, Interface, Window, Messages, BrightSky2Content.QuestMemoPictureName, ListLoadError)
        {
            this.Record = Record;
            ListNote = new List<QuestNote>();
            string ListPath = BrightSky2Content.DataPath + BrightSky2Content.MenuDataFolder + BrightSky2Content.QuestNoteName;
            if (!File.Exists(ListPath))
            {
                ListLoadError.Add("Missing " + ListPath);
                return;
            }

            foreach (GridMapStatement ActiveStatement in GridMapStatement.Split(LatinText.Encoding.GetString(File.ReadAllBytes(ListPath))))
            {
                if (ActiveStatement.Tag == "NEW")
                {
                    ListNote.Add(new QuestNote(ActiveStatement.GetText(1)));
                }
                else if (ActiveStatement.Tag == "COMENT")
                {
                    ListNote[ListNote.Count - 1].SetComment(ActiveStatement.GetInteger(0), ActiveStatement.GetText(1));
                }
            }
        }

        protected override int GetEntryCount()
        {
            return ListNote.Count;
        }

        protected override string GetEntryName(int Entry)
        {
            return ListNote[Entry].Name;
        }

        protected override bool IsEntryKnown(int Entry)
        {
            return Record.GetQuest(Entry) != TownspeopleRecord.QuestStates.None;
        }

        protected override bool IsEntryDone(int Entry)
        {
            return Record.GetQuest(Entry) == TownspeopleRecord.QuestStates.Cleared;
        }

        protected override int[] GetBandHeights(int Entry)
        {
            if (ListNote[Entry].GetThought(IsEntryDone(Entry)).Contains("\n"))
            {
                return ArrayTallBandHeight;
            }

            return ArrayBandHeight;
        }

        protected override void DrawEntryText(CustomSpriteBatch g, int Entry)
        {
            DrawDescription(g, ListNote[Entry].GetDescription());
            string[] ArrayLine = ListNote[Entry].GetThought(IsEntryDone(Entry)).Split('\n');
            for (int L = 0; L < ArrayLine.Length; ++L)
            {
                DrawCenteredText(g, ArrayLine[L], ThoughtTop + L * MessageFont.LineHeight);
            }
        }
    }
}
