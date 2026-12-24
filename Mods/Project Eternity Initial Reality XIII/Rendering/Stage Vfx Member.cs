using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.InitialRealityXIIIScreen
{
    /// <summary>
    /// One copy of the drawing of a flock, for the graphics card.
    /// </summary>
    public struct StageVfxMember : IVertexType
    {
        public static readonly VertexDeclaration Declaration = new VertexDeclaration(
            new VertexElement(0, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 1),
            new VertexElement(16, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 2),
            new VertexElement(32, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 3),
            new VertexElement(48, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 4),
            new VertexElement(64, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 5),
            new VertexElement(80, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 6),
            new VertexElement(96, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 7),
            new VertexElement(112, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 8));

        // What gives each number of its place in the scene.
        public Vector4 PlaceX;
        public Vector4 PlaceY;
        public Vector4 PlaceZ;
        // What gives each number of its slope, then where its picture starts.
        public Vector4 SlopeX;
        public Vector4 SlopeY;
        public Vector4 SlopeZ;
        public Vector4 Color;
        // How far its picture goes across, then down.
        public Vector4 PictureWays;

        VertexDeclaration IVertexType.VertexDeclaration => Declaration;

        public StageVfxMember(Matrix World, Matrix NormalWorld, Vector4 Color, Vector2 PictureStart, Vector2 PictureAcross, Vector2 PictureDown)
        {
            PlaceX = new Vector4(World.M11, World.M21, World.M31, World.M41);
            PlaceY = new Vector4(World.M12, World.M22, World.M32, World.M42);
            PlaceZ = new Vector4(World.M13, World.M23, World.M33, World.M43);
            SlopeX = new Vector4(NormalWorld.M11, NormalWorld.M21, NormalWorld.M31, PictureStart.X);
            SlopeY = new Vector4(NormalWorld.M12, NormalWorld.M22, NormalWorld.M32, PictureStart.Y);
            SlopeZ = new Vector4(NormalWorld.M13, NormalWorld.M23, NormalWorld.M33, 0);
            this.Color = Color;
            PictureWays = new Vector4(PictureAcross, PictureDown.X, PictureDown.Y);
        }
    }
}
