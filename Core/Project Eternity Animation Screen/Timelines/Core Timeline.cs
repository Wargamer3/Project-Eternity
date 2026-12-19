using System.IO;

namespace ProjectEternity.GameScreens.AnimationScreen
{
    public abstract class CoreTimeline : VisibleTimeline
    {
        protected CoreTimeline(string TimelineType, string Name, bool HasSceneRendering = false, bool QueuesWorldModels = false)
            : base(TimelineType, Name, HasSceneRendering, QueuesWorldModels)
        {
        }

        public CoreTimeline(BinaryReader BR, string TimelineType, bool HasSceneRendering = false, bool QueuesWorldModels = false)
            : base(BR, TimelineType, HasSceneRendering, QueuesWorldModels)
        {
        }

        public CoreTimeline(CoreTimeline Clone)
            : base(Clone)
        {
        }
    }
}
