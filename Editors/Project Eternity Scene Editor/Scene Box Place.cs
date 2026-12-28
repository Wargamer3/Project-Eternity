using System.Collections.Generic;
using System.Drawing;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.Editors.SceneEditor
{
    /// <summary>
    /// One thing drawn on the main timeline: a box, the heading of an answer before its boxes, or what the answer leads to after them.
    /// </summary>
    public sealed class SceneBoxPlace
    {
        // The timeline of the scene or of the answer it is part of, and where a box put there would go among its boxes.
        public readonly CinematicScene Holder;
        public readonly int BoxIndex;
        // The frame of that timeline a box starts on.
        public int StartFrame;
        // The box; null for any other place.
        public readonly SceneBox Box;
        // The dialogue or the signal that has the box for itself.
        public readonly SceneEvent Stop;
        // The answer a heading is that of; null for any other place.
        public readonly SceneAnswer Answer;
        // The other scene an answer leads to; empty for any other place.
        public string ScenePath;
        public Color Color;
        // The bottom of a box, that shows its frames under the mouse.
        public Color StripColor;
        public string Title;
        public string Detail;
        public string Duration;
        // When an answer is offered, or taken by itself; empty for one always offered.
        public string Condition;
        public int AnswerCount;
        // The buttons the player has to press during the box.
        public int ButtonCount;
        // What starts in the box and is still playing at its end, without the sounds and the lines.
        public readonly List<string> ListRunningCue;
        // Whether the shown path goes through another answer.
        public bool LeftOut;
        public Rectangle Bounds;
        // The height of the bars above its row.
        public int BandHeight;

        public SceneBoxPlace(CinematicScene Holder, int BoxIndex, SceneBox Box, SceneEvent Stop, SceneAnswer Answer)
        {
            this.Holder = Holder;
            this.BoxIndex = BoxIndex;
            this.Box = Box;
            this.Stop = Stop;
            this.Answer = Answer;
            ScenePath = string.Empty;
            Title = string.Empty;
            Detail = string.Empty;
            Duration = string.Empty;
            Condition = string.Empty;
            ListRunningCue = new List<string>();
        }
    }
}
