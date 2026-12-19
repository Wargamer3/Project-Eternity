using System.Collections.Generic;

namespace ProjectEternity.Core.Graphics
{
    // A kitbashed tree's lighter levels after its full one: the trunk and limbs of the tree's own lighter levels, and each spray of
    // leaves and twigs drawn as quads that show the spray's picture from the atlas. The quads take a copy of the leaf material that
    // reads the atlas.
    public sealed class TreeCardLevels
    {
        public readonly List<TreeMaterialMesh>[] ArrayLevelMeshes;
        public readonly byte[] ArrayAtlasPng;
        public readonly string LeafMaterialName;
        public readonly string CardMaterialName;

        public TreeCardLevels(List<TreeMaterialMesh>[] ArrayLevelMeshes, byte[] ArrayAtlasPng, string LeafMaterialName, string CardMaterialName)
        {
            this.ArrayLevelMeshes = ArrayLevelMeshes;
            this.ArrayAtlasPng = ArrayAtlasPng;
            this.LeafMaterialName = LeafMaterialName;
            this.CardMaterialName = CardMaterialName;
        }
    }
}
