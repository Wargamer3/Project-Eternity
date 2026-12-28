using System.Drawing;

namespace ProjectEternity.Editors.SceneEditor
{
    /// <summary>
    /// The name written on an entry of a track, or on its right when it is too short.
    /// </summary>
    public sealed class SceneEntryName
    {
        public readonly string Name;
        public readonly Rectangle EntryBounds;
        // Whether the scene plays it under the shown box.
        public readonly bool IsUnder;

        public SceneEntryName(string Name, Rectangle EntryBounds, bool IsUnder)
        {
            this.Name = Name;
            this.EntryBounds = EntryBounds;
            this.IsUnder = IsUnder;
        }

        public static int CompareStarts(SceneEntryName FirstName, SceneEntryName SecondName)
        {
            return FirstName.EntryBounds.X.CompareTo(SecondName.EntryBounds.X);
        }
    }
}
