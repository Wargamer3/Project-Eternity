using System.Collections.Generic;
using SharpGLTF.Schema2;

namespace ProjectEternity.Core.Graphics
{
    /// <summary>
    /// The data a primitive takes from its file, kept while the primitive is empty.
    /// </summary>
    internal sealed class GltfPrimitiveAccessors
    {
        private readonly MeshPrimitive SourcePrimitive;
        private readonly Accessor IndexAccessor;
        private readonly Dictionary<string, Accessor> DicVertexAccessor;
        private readonly List<Dictionary<string, Accessor>> ListDicTargetAccessor;

        public GltfPrimitiveAccessors(MeshPrimitive SourcePrimitive)
        {
            this.SourcePrimitive = SourcePrimitive;
            IndexAccessor = SourcePrimitive.IndexAccessor;
            DicVertexAccessor = new Dictionary<string, Accessor>(SourcePrimitive.VertexAccessors);
            ListDicTargetAccessor = new List<Dictionary<string, Accessor>>();
            for (int T = 0; T < SourcePrimitive.MorphTargetsCount; T++)
            {
                ListDicTargetAccessor.Add(new Dictionary<string, Accessor>(SourcePrimitive.GetMorphTargetAccessors(T)));
            }
        }

        public void EmptyPrimitive()
        {
            // A morph target can't have no data at all, so it keeps some under a name nothing reads.
            Dictionary<string, Accessor> DicUnreadAccessor = new Dictionary<string, Accessor>();
            DicUnreadAccessor.Add("_UNREAD", DicVertexAccessor["POSITION"]);
            for (int T = 0; T < ListDicTargetAccessor.Count; T++)
            {
                SourcePrimitive.SetMorphTargetAccessors(T, DicUnreadAccessor);
            }

            foreach (string AttributeName in DicVertexAccessor.Keys)
            {
                SourcePrimitive.SetVertexAccessor(AttributeName, null);
            }

            SourcePrimitive.SetIndexAccessor(null);
        }

        public void RestorePrimitive()
        {
            SourcePrimitive.SetIndexAccessor(IndexAccessor);
            foreach (KeyValuePair<string, Accessor> VertexAccessor in DicVertexAccessor)
            {
                SourcePrimitive.SetVertexAccessor(VertexAccessor.Key, VertexAccessor.Value);
            }

            for (int T = 0; T < ListDicTargetAccessor.Count; T++)
            {
                SourcePrimitive.SetMorphTargetAccessors(T, ListDicTargetAccessor[T]);
            }
        }
    }
}
