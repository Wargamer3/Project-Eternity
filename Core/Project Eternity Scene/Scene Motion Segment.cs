namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// One stretch of a scene's motion: the scene's own timeline up to a dialogue or after it, or the timeline of one dialogue page.
    /// </summary>
    public sealed class SceneMotionSegment
    {
        // The scene or page whose keys move the stage during this segment.
        public readonly CinematicScene Timeline;
        public readonly SceneKeyIndex KeyIndex;
        // The page this segment plays; null for the scene's own timeline.
        public readonly SceneDialoguePage Page;
        // The scene frame the segment starts from. A page holds the scene on it.
        public readonly int SceneFrame;
        public readonly int StoryStart;
        // Frames until the last key, sound or clip end of a page.
        public readonly int Length;

        public SceneMotionSegment(CinematicScene Timeline, SceneDialoguePage Page, int SceneFrame, int StoryStart, int Length)
        {
            this.Timeline = Timeline;
            this.Page = Page;
            this.SceneFrame = SceneFrame;
            this.StoryStart = StoryStart;
            this.Length = Length;
            KeyIndex = new SceneKeyIndex(Timeline);
        }
    }
}
