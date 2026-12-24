using System.Drawing;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.Editors.SceneEditor
{
    /// <summary>
    /// A sound, a music or a line that goes on for some time along a path. Its frames are those of the story: the frames of the dialogue pages count too.
    /// </summary>
    public sealed class SceneLastingCue
    {
        // What is selected for it: itself, or the dialogue whose page plays it.
        public readonly SceneEvent Entry;
        // The box it belongs to: the one it starts in.
        public readonly SceneBox Box;
        public readonly string Name;
        public readonly Color Color;
        public readonly int Start;
        // The first frame without it.
        public int End;
        // The box it ends in.
        public SceneBox LastBox;

        public SceneLastingCue(SceneEvent Entry, SceneBox Box, string Name, Color Color, int Start, int End)
        {
            this.Entry = Entry;
            this.Box = Box;
            this.Name = Name;
            this.Color = Color;
            this.Start = Start;
            this.End = End;
            LastBox = Box;
        }
    }
}
