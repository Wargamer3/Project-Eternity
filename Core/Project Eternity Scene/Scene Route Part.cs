namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// The frames of a played scene that follow one timeline: the scene as written, one of its boxes, or an answer the player chose.
    /// </summary>
    public sealed class SceneRoutePart
    {
        public readonly CinematicScene Timeline;
        // The timeline's own frame the part starts on. A box and an answer start on their first one; a timeline that goes on after an answer starts on the one after its dialogue.
        public readonly int TimelineFrame;
        // The timeline's own frame on which everything still is where the part before left it: the one before the part starts, or the first one of an answer.
        public readonly int StartFrame;
        // The frame of the played scene it starts on.
        public readonly int Frame;

        public SceneRoutePart(CinematicScene Timeline, int TimelineFrame, int StartFrame, int Frame)
        {
            this.Timeline = Timeline;
            this.TimelineFrame = TimelineFrame;
            this.StartFrame = StartFrame;
            this.Frame = Frame;
        }

        public int GetTimelineFrame(int RouteFrame)
        {
            return TimelineFrame + RouteFrame - Frame;
        }
    }
}
