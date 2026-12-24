using System.Drawing;

namespace ProjectEternity.Editors.SceneEditor
{
    /// <summary>
    /// A bar above a row of boxes: the part of a sound, a music or a line that plays during them.
    /// </summary>
    public sealed class SceneCueBar
    {
        public readonly SceneLastingCue Cue;
        public readonly Rectangle Bounds;
        // Whether the cue starts on this row, and not on one before.
        public readonly bool HoldsStart;
        // Whether it stands above boxes the shown path can't go through.
        public readonly bool LeftOut;

        public SceneCueBar(SceneLastingCue Cue, Rectangle Bounds, bool HoldsStart, bool LeftOut)
        {
            this.Cue = Cue;
            this.Bounds = Bounds;
            this.HoldsStart = HoldsStart;
            this.LeftOut = LeftOut;
        }
    }
}
