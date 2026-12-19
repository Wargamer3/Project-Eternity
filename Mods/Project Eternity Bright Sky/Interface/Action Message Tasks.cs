using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The dungeon's message queue (MessageTaskManager with DngMess): each message waits its turn by priority (lower first, in order of arrival
    /// among equals), then shows for its time in ticks. DngMess is a window without a frame (MES_WIN_BOTTOM, the thick outline, colour
    /// 0x6B 0x6A 0x68), set at a bubble place of the screen (its slot, 8 for the bottom centre).
    /// </summary>
    public class ActionMessageTasks
    {
        /// <summary>
        /// MESSAGE_TASK_MAX.
        /// </summary>
        public const int TaskCount = 6;

        /// <summary>
        /// GetPos_AbsPosSet's anchors, by slot from 1.
        /// </summary>
        private static readonly Vector2[] ArrayAnchor =
        {
            new Vector2(0.17f, 0.17f), new Vector2(0.5f, 0.17f), new Vector2(0.83f, 0.17f), new Vector2(0.17f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0.83f, 0.5f), new Vector2(0.17f, 0.83f), new Vector2(0.5f, 0.83f), new Vector2(0.83f, 0.83f), new Vector2(0f, 0f),
            new Vector2(0.5f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, 1f), new Vector2(0.5f, 1f),
            new Vector2(1f, 1f), new Vector2(0.5f, 0.42f), new Vector2(0.5f, 0.375f),
        };

        private const int TextRed = 0x6B;
        private const int TextGreen = 0x6A;
        private const int TextBlue = 0x68;
        private const int TextAlpha = 0x80;

        private readonly List<ActionMessageTask> ListTask;

        /// <summary>
        /// The message shown now, or null.
        /// </summary>
        public string ShownText
        {
            get
            {
                if (ListTask.Count == 0)
                {
                    return null;
                }

                return ListTask[0].Text;
            }
        }

        public ActionMessageTasks()
        {
            ListTask = new List<ActionMessageTask>();
        }

        /// <summary>
        /// MessageTaskManager::Print: queued after every message of its priority or lower, unless all six places are taken.
        /// </summary>
        public void Print(string Text, int Time, int Slot, int Priority)
        {
            if (ListTask.Count >= TaskCount)
            {
                return;
            }

            int Place = ListTask.Count;
            for (int T = 0; T < ListTask.Count; ++T)
            {
                if (Priority < ListTask[T].Priority)
                {
                    Place = T;
                    break;
                }
            }

            ListTask.Insert(Place, new ActionMessageTask(Text, Time, Slot, Priority));
        }

        /// <summary>
        /// MessageTaskManager::Step: the first message counts down and goes once its time is out.
        /// </summary>
        public void Step()
        {
            if (ListTask.Count == 0)
            {
                return;
            }

            ActionMessageTask Shown = ListTask[0];
            ++Shown.Count;
            --Shown.Time;
            if (Shown.Time <= 0)
            {
                ListTask.RemoveAt(0);
            }
        }

        public void Clear()
        {
            ListTask.Clear();
        }

        /// <summary>
        /// MessageTaskManager::Draw: the first message's lines, outlined, centred together on its bubble place.
        /// </summary>
        public void Draw(CustomSpriteBatch g, BrightSky2Interface Interface)
        {
            if (ListTask.Count == 0 || Interface.Font == null)
            {
                return;
            }

            ActionMessageTask Shown = ListTask[0];
            int Slot = Shown.Slot;
            if (Slot < 1 || Slot > ArrayAnchor.Length)
            {
                Slot = 8;
            }

            string[] ArrayLine = Shown.Text.Split('\n');
            int Width = 0;
            for (int L = 0; L < ArrayLine.Length; ++L)
            {
                Width = Math.Max(Width, Interface.Font.GetTextWidth(ArrayLine[L]));
            }

            int Height = ArrayLine.Length * MessageFont.LineHeight;
            Point Corner = MessageWindow.GetBubblePlace(Width, Height, ArrayAnchor[Slot - 1].X, ArrayAnchor[Slot - 1].Y);
            Interface.BeginMenu(g, false, Rectangle.Empty);
            for (int L = 0; L < ArrayLine.Length; ++L)
            {
                Interface.Font.DrawText(g, ArrayLine[L], Corner.X, Corner.Y + L * MessageFont.LineHeight, TextRed, TextGreen, TextBlue, TextAlpha);
            }

            g.End();
        }
    }

    /// <summary>
    /// MESSAGE_TASK: a queued message.
    /// </summary>
    public class ActionMessageTask
    {
        public readonly string Text;
        public readonly int Slot;
        public readonly int Priority;
        public int Time;
        public int Count;

        public ActionMessageTask(string Text, int Time, int Slot, int Priority)
        {
            this.Text = Text;
            this.Time = Time;
            this.Slot = Slot;
            this.Priority = Priority;
            Count = 0;
        }
    }
}
