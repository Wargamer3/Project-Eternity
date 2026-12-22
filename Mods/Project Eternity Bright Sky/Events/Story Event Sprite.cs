using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A picture a story event shows over the scene (CEventSprite), centred on its position and sized by its scale. One that was given no picture is a box
    /// of its colour.
    /// </summary>
    public class StoryEventSprite : StoryEventObject
    {
        /// <summary>
        /// _SPRITE_SET_POS: the scripts count from the 416 lines of the menus, 32 lines under the top of the 480 of the screen.
        /// </summary>
        private const float ScreenTop = 32f;

        /// <summary>
        /// The brightest of an unpictured box's colours; a picture's are full at 128.
        /// </summary>
        private const float FullBoxColor = 255f;

        public Texture2D Picture;

        /// <summary>
        /// _SPRITE_SET_TEXTURE: the sprite shows a picture, even one that is missing.
        /// </summary>
        public bool HasPicture;
        public Vector2 PutSize;
        public Rectangle Source;

        public StoryEventSprite()
        {
            Picture = null;
            HasPicture = false;
            PutSize = Vector2.Zero;
            Source = Rectangle.Empty;
            IsShown = false;
        }

        public void Draw(CustomSpriteBatch g, BrightSky2Interface Interface)
        {
            if (!IsShown || (HasPicture && Picture == null) || Color.W <= 0f)
            {
                return;
            }

            Vector3 Center = GetPosition();
            Center.Y += ScreenTop;
            float Width = PutSize.X * Scale.X;
            float Height = PutSize.Y * Scale.Y;
            if (!HasPicture)
            {
                Color BoxColor = new Color(Color.X / FullBoxColor, Color.Y / FullBoxColor, Color.Z / FullBoxColor) * MathHelper.Min(1f, Color.W / CharacterModel.FullIntensity);
                Interface.FillBox(g, (int)(Center.X - Width / 2f), (int)(Center.Y - Height / 2f), (int)(Center.X + Width / 2f), (int)(Center.Y + Height / 2f), BoxColor);
                return;
            }

            Color Tint = new Color(Color / CharacterModel.FullIntensity);
            Interface.DrawStretch(g, Picture, (int)(Center.X - Width / 2f), (int)(Center.Y - Height / 2f), (int)Width, (int)Height, Source.X, Source.Y,
                Source.Width, Source.Height, Tint);
        }
    }
}
