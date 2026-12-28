using System.Collections.Generic;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.Editors.SceneEditor
{
    /// <summary>
    /// What goes on above each box. Above those the shown path leaves out, it is what the path would play once they are selected: selecting one changes nothing above it.
    /// An answer that plays over the scene only shows its own.
    /// </summary>
    public sealed class SceneBandCues
    {
        private readonly SceneShownPath ShownPath;
        private readonly SceneSoundLengths SoundLengths;
        private readonly SceneLastingCues ShownCues;
        // Those of the path that goes to the boxes left out, by the timeline that holds them.
        private readonly Dictionary<CinematicScene, SceneLastingCues> DicOtherCues;

        public SceneBandCues(SceneShownPath ShownPath, SceneSoundLengths SoundLengths)
        {
            this.ShownPath = ShownPath;
            this.SoundLengths = SoundLengths;
            ShownCues = new SceneLastingCues(ShownPath, ShownPath.Route, SoundLengths);
            DicOtherCues = new Dictionary<CinematicScene, SceneLastingCues>();
        }

        public SceneLastingCues GetCues(CinematicScene Holder, SceneBox Box)
        {
            if (ShownCues.GoesThrough(Box))
            {
                return ShownCues;
            }

            SceneLastingCues OtherCues;
            if (!DicOtherCues.TryGetValue(Holder, out OtherCues) || !OtherCues.GoesThrough(Box))
            {
                CinematicScene CueRoute = ShownPath.GetRouteTo(Box);
                SceneLayer BoxLayer = SceneShownPath.GetLayer(CueRoute, ShownPath.GetAnswer(Holder));
                if (BoxLayer != null)
                {
                    CueRoute = BoxLayer.Timeline;
                }

                OtherCues = new SceneLastingCues(ShownPath, CueRoute, SoundLengths);
                DicOtherCues[Holder] = OtherCues;
            }

            return OtherCues;
        }
    }
}
