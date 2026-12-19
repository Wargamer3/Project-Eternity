using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// A vertex's sample of a vertex light map, its three directional coefficients as stored, drawn as a second vertex stream beside SceneryVertex.
    /// </summary>
    public struct SceneryLightMapVertex : IVertexType
    {
        public static readonly VertexDeclaration Declaration;

        public Color FirstCoefficient;
        public Color SecondCoefficient;
        public Color ThirdCoefficient;

        static SceneryLightMapVertex()
        {
            Declaration = new VertexDeclaration(
                new VertexElement(0, VertexElementFormat.Color, VertexElementUsage.Color, 0),
                new VertexElement(4, VertexElementFormat.Color, VertexElementUsage.Color, 1),
                new VertexElement(8, VertexElementFormat.Color, VertexElementUsage.Color, 2));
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
