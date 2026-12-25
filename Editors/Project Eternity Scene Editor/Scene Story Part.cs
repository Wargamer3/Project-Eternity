using ProjectEternity.Core.Scene;

namespace ProjectEternity.Editors.SceneEditor
{
    /// <summary>
    /// A stretch of frames a path plays of a box, on the clock of the story: the whole box, or what comes before or after an answer given in the middle of it.
    /// </summary>
    public sealed class SceneStoryPart
    {
        public readonly SceneBox Box;
        // The frames of the box it plays: the first one, and the one after its last.
        public readonly int FirstFrame;
        public readonly int EndFrame;
        // The story frame it starts on, and the first one after it.
        public readonly int Start;
        public int End;

        public SceneStoryPart(SceneBox Box, int FirstFrame, int EndFrame, int Start)
        {
            this.Box = Box;
            this.FirstFrame = FirstFrame;
            this.EndFrame = EndFrame;
            this.Start = Start;
            End = Start;
        }
    }
}
