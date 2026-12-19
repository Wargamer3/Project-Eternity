using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Graphics
{
    // A glTF accessor a TreeGlbWriter lists: positions carry their bounds, as glTF requires.
    public sealed class TreeGlbAccessor
    {
        public readonly int View;
        public readonly int ComponentType;
        public readonly int Count;
        public readonly string Type;
        public readonly bool HasBounds;
        public readonly Vector3 Minimum;
        public readonly Vector3 Maximum;

        public TreeGlbAccessor(int View, int ComponentType, int Count, string Type)
        {
            this.View = View;
            this.ComponentType = ComponentType;
            this.Count = Count;
            this.Type = Type;
            HasBounds = false;
        }

        public TreeGlbAccessor(int View, int Count, Vector3 Minimum, Vector3 Maximum)
        {
            this.View = View;
            ComponentType = TreeGlbWriter.FloatComponent;
            this.Count = Count;
            Type = "VEC3";
            HasBounds = true;
            this.Minimum = Minimum;
            this.Maximum = Maximum;
        }
    }
}
