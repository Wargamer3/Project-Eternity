using System.Collections;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A part of a scene with the address it goes by in an outline: a cue, a dialogue, one of its pages or answers, a box, or the whole scene.
    /// </summary>
    public sealed class SceneOutlineEntry
    {
        public readonly string Address;
        // The part of the scene it is in; null for the whole scene.
        public readonly SceneOutlineEntry Holder;
        // What has its settings.
        public readonly object SettingOwner;
        // The list of the scene that keeps it; null for a part that a scene always has.
        public readonly IList ListHolding;
        // The event it is, which starts on a frame of the timeline that holds it; null for anything else.
        public SceneEvent Cue;
        // What plays in it; null for a cue, a dialogue or a page without a timeline.
        public CinematicScene Timeline;
        // The dialogue it is or belongs to, and the page or the answer it is. Null for anything else.
        public SceneDialogue Dialogue;
        public SceneDialoguePage Page;
        public SceneAnswer Answer;

        public SceneOutlineEntry(string Address, SceneOutlineEntry Holder, object SettingOwner, IList ListHolding)
        {
            this.Address = Address;
            this.Holder = Holder;
            this.SettingOwner = SettingOwner;
            this.ListHolding = ListHolding;
        }
    }
}
