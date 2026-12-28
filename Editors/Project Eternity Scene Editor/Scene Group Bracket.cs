using System.Drawing;

namespace ProjectEternity.Editors.SceneEditor
{
    /// <summary>
    /// The line above the QTEs of a row that are judged together, with the name of their group.
    /// </summary>
    public sealed class SceneGroupBracket
    {
        public readonly string GroupName;
        // Whether the shown path goes through another answer.
        public readonly bool LeftOut;
        public Rectangle Bounds;

        public SceneGroupBracket(string GroupName, Rectangle Bounds, bool LeftOut)
        {
            this.GroupName = GroupName;
            this.Bounds = Bounds;
            this.LeftOut = LeftOut;
        }
    }
}
