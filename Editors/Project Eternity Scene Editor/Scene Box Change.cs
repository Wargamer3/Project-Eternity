using System.Collections.Generic;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.Editors.SceneEditor
{
    /// <summary>
    /// What a box does to the objects and cameras since the boxes changed places, and didn't do before.
    /// </summary>
    public sealed class SceneBoxChange
    {
        public readonly SceneBox Box;
        // The objects that are suddenly elsewhere on its first frame.
        public readonly SortedSet<string> SetJumpingName;
        // What it moves from another place.
        public readonly SortedSet<string> SetMovedName;

        public SceneBoxChange(SceneBox Box)
        {
            this.Box = Box;
            SetJumpingName = new SortedSet<string>();
            SetMovedName = new SortedSet<string>();
        }

        public string Describe(string BoxTitle)
        {
            List<string> ListPart = new List<string>();
            if (SetJumpingName.Count > 0)
            {
                ListPart.Add(DescribeNames(SetJumpingName, " jumps", " jump") + " at the start of " + BoxTitle + ".");
            }

            if (SetMovedName.Count > 0)
            {
                ListPart.Add(DescribeNames(SetMovedName, " now starts", " now start") + " from another place in " + BoxTitle + ".");
            }

            return string.Join(" ", ListPart);
        }

        private static string DescribeNames(SortedSet<string> SetName, string VerbForOne, string VerbForSeveral)
        {
            const int NamedCount = 3;
            List<string> ListName = new List<string>(SetName);
            if (ListName.Count == 1)
            {
                return ListName[0] + VerbForOne;
            }

            if (ListName.Count > NamedCount)
            {
                return string.Join(", ", ListName.GetRange(0, NamedCount)) + " and " + (ListName.Count - NamedCount) + " more" + VerbForSeveral;
            }

            return string.Join(", ", ListName.GetRange(0, ListName.Count - 1)) + " and " + ListName[ListName.Count - 1] + VerbForSeveral;
        }
    }
}
