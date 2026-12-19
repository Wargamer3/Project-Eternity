using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// A vertex's weight in its terrain layer, drawn as a second vertex stream beside SceneryVertex.
    /// </summary>
    public struct SceneryLayerWeightVertex : IVertexType
    {
        public static readonly VertexDeclaration Declaration;

        public float Weight;

        static SceneryLayerWeightVertex()
        {
            Declaration = new VertexDeclaration(
                new VertexElement(0, VertexElementFormat.Single, VertexElementUsage.BlendWeight, 0));
        }

        VertexDeclaration IVertexType.VertexDeclaration
        {
            get
            {
                return Declaration;
            }
        }
    }
}
