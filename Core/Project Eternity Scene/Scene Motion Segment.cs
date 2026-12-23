using System.Collections.Generic;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// One stretch of a scene's motion: the scene's own timeline up to a dialogue or after it, one of its boxes, the timeline of one dialogue page, or what an answer shows.
    /// </summary>
    public sealed class SceneMotionSegment
    {
        // The keys that move the stage during this segment.
        public readonly CinematicScene Timeline;
        // The scene, box, page or answer whose frames the segment counts. The segments of one timeline are cut by its dialogues.
        public readonly CinematicScene Clock;
        public readonly SceneKeyIndex KeyIndex;
        // The page this segment plays; null for the scene's own timeline, for a box and for an answer.
        public readonly SceneDialoguePage Page;
        // Whether the segment is the first of its timeline. Its first frame is its own; a timeline that goes on after a dialogue leaves the frame it goes on from to what played before.
        public readonly bool StartsTimeline;
        // The scene frame the segment starts from. A page holds the scene on it.
        public readonly int SceneFrame;
        // The frames of its own timeline the segment starts from and stops on.
        public readonly int TimelineFrame;
        public readonly int LastTimelineFrame;
        // The frame of its own timeline its first movements leave from.
        public readonly int StartFrame;
        public readonly int StoryStart;
        // Frames until the last key, sound or clip end of a page.
        public readonly int Length;
        // Where the objects and cameras asked for so far are when the segment starts, by name.
        private readonly Dictionary<SceneKeyIndex.VectorTracks, Dictionary<string, SceneMotionStart>> DicVectorStartByTrack;
        private readonly Dictionary<SceneKeyIndex.CameraValues, Dictionary<string, SceneMotionStart>> DicCameraValueStartByValue;
        public readonly Dictionary<string, SceneMotionStart> DicRotationStart;

        private SceneMotionSegment(CinematicScene Timeline, CinematicScene Clock)
        {
            this.Timeline = Timeline;
            this.Clock = Clock;
            KeyIndex = new SceneKeyIndex(Timeline);
            DicVectorStartByTrack = new Dictionary<SceneKeyIndex.VectorTracks, Dictionary<string, SceneMotionStart>>();
            DicCameraValueStartByValue = new Dictionary<SceneKeyIndex.CameraValues, Dictionary<string, SceneMotionStart>>();
            DicRotationStart = new Dictionary<string, SceneMotionStart>();
        }

        /// <summary>
        /// The timeline of a dialogue page.
        /// </summary>
        public SceneMotionSegment(SceneDialoguePage Page, int SceneFrame, int StoryStart)
            : this(Page.Motion, Page.Motion)
        {
            this.Page = Page;
            StartsTimeline = true;
            this.SceneFrame = SceneFrame;
            this.StoryStart = StoryStart;
            Length = Page.Motion.GetMotionLength();
            LastTimelineFrame = Length;
        }

        /// <summary>
        /// The scene, a box or an answer, from its start.
        /// </summary>
        public SceneMotionSegment(SceneRoutePart StartingPart, int StoryStart, int LastTimelineFrame)
            : this(StartingPart.Timeline, StartingPart.Timeline)
        {
            StartsTimeline = true;
            SceneFrame = StartingPart.Frame;
            StartFrame = StartingPart.StartFrame;
            this.StoryStart = StoryStart;
            this.LastTimelineFrame = LastTimelineFrame;
        }

        /// <summary>
        /// The scene, a box or an answer, from one of its frames that a dialogue held.
        /// </summary>
        public SceneMotionSegment(CinematicScene Clock, int SceneFrame, int StoryStart, int TimelineFrame, int LastTimelineFrame)
            : this(Clock.CreateMotionAfter(TimelineFrame), Clock)
        {
            this.SceneFrame = SceneFrame;
            this.StoryStart = StoryStart;
            this.TimelineFrame = TimelineFrame;
            this.LastTimelineFrame = LastTimelineFrame;
            StartFrame = TimelineFrame;
        }

        public Dictionary<string, SceneMotionStart> GetVectorStarts(SceneKeyIndex.VectorTracks Track)
        {
            Dictionary<string, SceneMotionStart> DicObjectStart;
            if (!DicVectorStartByTrack.TryGetValue(Track, out DicObjectStart))
            {
                DicObjectStart = new Dictionary<string, SceneMotionStart>();
                DicVectorStartByTrack.Add(Track, DicObjectStart);
            }

            return DicObjectStart;
        }

        public Dictionary<string, SceneMotionStart> GetCameraValueStarts(SceneKeyIndex.CameraValues Value)
        {
            Dictionary<string, SceneMotionStart> DicCameraStart;
            if (!DicCameraValueStartByValue.TryGetValue(Value, out DicCameraStart))
            {
                DicCameraStart = new Dictionary<string, SceneMotionStart>();
                DicCameraValueStartByValue.Add(Value, DicCameraStart);
            }

            return DicCameraStart;
        }
    }
}
