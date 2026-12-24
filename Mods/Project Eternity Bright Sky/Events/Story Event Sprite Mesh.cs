using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The pictures of an event that stand in the map (EVENT_SPRITE2_TYPE_WORLD, mgTransWorldPrim3DSprite): each faces the camera, its size in the map's
    /// units, and is tested against the depth without writing it. The pictures' colours are already multiplied by their alpha.
    /// </summary>
    public class StoryEventSpriteMesh
    {
        private readonly GraphicsDevice Device;
        private readonly BasicEffect SpriteEffect;
        private readonly VertexPositionColorTexture[] ArrayVertex;
        private Vector3 Right;
        private Vector3 Up;
        private BlendState OldBlend;
        private DepthStencilState OldDepth;
        private SamplerState OldSampler;

        public StoryEventSpriteMesh(GraphicsDevice Device)
        {
            this.Device = Device;
            SpriteEffect = new BasicEffect(Device);
            SpriteEffect.VertexColorEnabled = true;
            SpriteEffect.LightingEnabled = false;
            SpriteEffect.TextureEnabled = true;
            SpriteEffect.World = Matrix.Identity;
            ArrayVertex = new VertexPositionColorTexture[4];
        }

        public void Begin(Matrix View, Matrix Projection)
        {
            Matrix CameraWorld = Matrix.Invert(View);
            Right = CameraWorld.Right;
            Up = CameraWorld.Up;
            SpriteEffect.View = View;
            SpriteEffect.Projection = Projection;
            OldBlend = Device.BlendState;
            OldDepth = Device.DepthStencilState;
            OldSampler = Device.SamplerStates[0];
            Device.BlendState = BlendState.AlphaBlend;
            Device.DepthStencilState = DepthStencilState.DepthRead;
            Device.SamplerStates[0] = SamplerState.PointClamp;
        }

        /// <summary>
        /// Offset is how far to the right of Position the middle of the picture is. An added picture only gives its colours, no alpha.
        /// </summary>
        public void Draw(Texture2D Picture, Rectangle Source, Vector3 Position, float Offset, Vector2 Size, Color Tint)
        {
            Vector3 Center = Position + Right * Offset;
            Vector3 HalfRight = Right * (Size.X / 2f);
            Vector3 HalfUp = Up * (Size.Y / 2f);
            float LeftU = Source.Left / (float)Picture.Width;
            float RightU = Source.Right / (float)Picture.Width;
            float TopV = Source.Top / (float)Picture.Height;
            float BottomV = Source.Bottom / (float)Picture.Height;
            ArrayVertex[0] = new VertexPositionColorTexture(Center - HalfRight + HalfUp, Tint, new Vector2(LeftU, TopV));
            ArrayVertex[1] = new VertexPositionColorTexture(Center + HalfRight + HalfUp, Tint, new Vector2(RightU, TopV));
            ArrayVertex[2] = new VertexPositionColorTexture(Center - HalfRight - HalfUp, Tint, new Vector2(LeftU, BottomV));
            ArrayVertex[3] = new VertexPositionColorTexture(Center + HalfRight - HalfUp, Tint, new Vector2(RightU, BottomV));
            SpriteEffect.Texture = Picture;
            foreach (EffectPass ActivePass in SpriteEffect.CurrentTechnique.Passes)
            {
                ActivePass.Apply();
                Device.DrawUserPrimitives(PrimitiveType.TriangleStrip, ArrayVertex, 0, 2);
            }
        }

        public void End()
        {
            Device.BlendState = OldBlend;
            Device.DepthStencilState = OldDepth;
            Device.SamplerStates[0] = OldSampler;
        }
    }
}
