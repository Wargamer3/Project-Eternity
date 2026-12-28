using ProjectEternity.Core.Scene;

namespace ProjectEternity.Editors.SceneEditor
{
    /// <summary>
    /// The frames of a route that show one timeline: a box of the scene, or one of an answer that plays while the scene goes on, over the others.
    /// </summary>
    public sealed class SceneShownPart
    {
        // Its frames count along the route.
        public readonly SceneRoutePart Part;
        // The first frame of the route after it.
        public readonly int EndFrame;

        public SceneShownPart(SceneRoutePart Part, int EndFrame)
        {
            this.Part = Part;
            this.EndFrame = EndFrame;
        }
    }
}
