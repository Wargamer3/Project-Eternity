using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Where one copy of a model's part stands: the three columns of its world matrix, whose last values are its position. Then its share
    /// of the light of the world, and the light volume of its house, or -1. Then the number of its house, for the windows that shine at night.
    /// </summary>
    public struct PlacedCopy : IVertexType
    {
        public static readonly VertexDeclaration Declaration = new VertexDeclaration(
            new VertexElement(0, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 1),
            new VertexElement(16, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 2),
            new VertexElement(32, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 3),
            new VertexElement(48, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 4),
            new VertexElement(64, VertexElementFormat.Single, VertexElementUsage.TextureCoordinate, 5));

        public Vector4 PlaceX;
        public Vector4 PlaceY;
        public Vector4 PlaceZ;
        public Vector4 ShareAndVolume;
        public float HouseNumber;

        public PlacedCopy(Matrix World, Vector3 LightShare, float Volume, float HouseNumber)
        {
            PlaceX = new Vector4(World.M11, World.M21, World.M31, World.M41);
            PlaceY = new Vector4(World.M12, World.M22, World.M32, World.M42);
            PlaceZ = new Vector4(World.M13, World.M23, World.M33, World.M43);
            ShareAndVolume = new Vector4(LightShare, Volume);
            this.HouseNumber = HouseNumber;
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
