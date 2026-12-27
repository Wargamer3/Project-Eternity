using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Rendering;

namespace ProjectEternity.Core.Units
{
    public class UnitModel3D
    {
        private readonly string ModelPath;

        private GraphicsDevice GraphicsDevice;
        private Animated3DModel ModelToDraw;
        private AlphaTestEffect ModelEffect;

        public UnitModel3D(string ModelPath)
        {
            this.ModelPath = ModelPath;
        }

        public void LoadContent(GraphicsDevice GraphicsDevice, ContentManager Content)
        {
            if (ModelToDraw != null)
            {
                return;
            }

            this.GraphicsDevice = GraphicsDevice;
            ModelEffect = new AlphaTestEffect(GraphicsDevice);
            ModelToDraw = new Animated3DModel(GraphicsDevice, Content, ContentPaths.GetReadPath(ModelPath));
            ModelToDraw.IsLooping = true;
        }

        public void PlayAnimation(string AnimationName)
        {
            ModelToDraw.PlayAnimation(AnimationName);
        }

        public void Update(GameTime gameTime)
        {
            ModelToDraw.Update(gameTime);
        }

        public void Draw(Matrix View, Matrix Projection, Matrix World)
        {
            ModelToDraw.Draw(GraphicsDevice, null, ModelEffect, View, Projection, World);
        }
    }
}
