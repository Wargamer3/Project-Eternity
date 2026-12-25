using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The light of the hour on a whole board, white in the middle of the day. The scenery takes it through the lighting of its models, so what shines by itself stays bright at night.
    /// </summary>
    public class BoardDaylight
    {
        private readonly BlendState MultiplyBlend;
        public Vector3 Tint;

        public BoardDaylight()
        {
            Tint = Vector3.One;

            MultiplyBlend = new BlendState();
            MultiplyBlend.ColorSourceBlend = Blend.DestinationColor;
            MultiplyBlend.ColorDestinationBlend = Blend.Zero;
            MultiplyBlend.AlphaSourceBlend = Blend.Zero;
            MultiplyBlend.AlphaDestinationBlend = Blend.One;
        }

        /// <summary>
        /// The day and night cycle lays its color over a 2D map. This is what a white surface becomes under it.
        /// </summary>
        public static Vector3 GetTint(Color TimeOfDayColor)
        {
            return new Vector3(1f - TimeOfDayColor.A / 255f) + TimeOfDayColor.ToVector3();
        }

        /// <summary>
        /// What was drawn before without lighting, like the backgrounds, takes this light.
        /// </summary>
        public void DrawLight(CustomSpriteBatch g, Vector3 Light)
        {
            if (Light == Vector3.One)
            {
                return;
            }

            g.End();
            g.Begin(SpriteSortMode.Deferred, MultiplyBlend);
            g.Draw(GameScreen.sprPixel, new Rectangle(0, 0, g.GraphicsDevice.Viewport.Width, g.GraphicsDevice.Viewport.Height), new Color(Light));
            g.End();
            // The models of the board come next and keep the last blend state.
            g.GraphicsDevice.BlendState = BlendState.AlphaBlend;
            g.Begin();
        }
    }
}
