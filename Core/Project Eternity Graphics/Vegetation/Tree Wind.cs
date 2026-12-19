namespace ProjectEternity.Core.Graphics
{
    // The vertex attribute that tells a tree's wind which limb and which leaf card each vertex belongs to, as a VEC4 of floats:
    // x is the vertex's distance from where its limb meets the trunk, 0 on the trunk; y is the limb's phase, in turns; z is the
    // vertex's distance from its leaf card's center, 0 on bark; w is the card's phase, in turns. Distances are in mesh units.
    // glTF lets an application name its own attributes with a leading underscore.
    public static class TreeWind
    {
        public const string AttributeName = "_TREE_WIND";
    }
}
