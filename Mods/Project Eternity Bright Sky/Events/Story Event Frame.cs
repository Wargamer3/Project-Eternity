using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A frame of a character's model a story event turns by itself (_EOH_SYNC_CHROBJ), such as the wheel on Halloween's back.
    /// </summary>
    public class StoryEventFrame : StoryEventObject
    {
        private readonly StoryEventObject Owner;
        private readonly string NodeName;

        public StoryEventFrame(StoryEventObject Owner, string NodeName)
        {
            this.Owner = Owner;
            this.NodeName = NodeName;
        }

        /// <summary>
        /// The frame a handle holds is shown whatever frame the script names.
        /// </summary>
        public override void SetNodeShown(string ShownNodeName, bool IsNodeShown)
        {
            Owner.SetNodeShown(NodeName, IsNodeShown);
        }

        public override void SetRotation(Vector3 NewRotation)
        {
            base.SetRotation(NewRotation);
            Owner.TurnNode(NodeName, NewRotation);
        }
    }
}
