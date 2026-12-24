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

        /// <summary>
        /// _SPRITE_SET_TYPE: the picture stands in the map instead of on the screen, and _SPRITE_SET_ALPHAB: it is added to what is behind it.
        /// </summary>
        public bool IsInWorld;
        public bool IsAdditive;

        public StoryEventSprite()
        {
            Picture = null;
            HasPicture = false;
            PutSize = Vector2.Zero;
            Source = Rectangle.Empty;
            IsInWorld = false;
            IsAdditive = false;
            IsShown = false;
        }

        public void Draw(CustomSpriteBatch g, BrightSky2Interface Interface)
        {
            if (!IsShown || IsInWorld || (HasPicture && Picture == null) || Color.W <= 0f)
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

            Interface.DrawStretch(g, Picture, (int)(Center.X - Width / 2f), (int)(Center.Y - Height / 2f), (int)Width, (int)Height, Source.X, Source.Y,
                Source.Width, Source.Height, GetTint());
        }

        public void DrawInWorld(StoryEventSpriteMesh SpriteMesh)
        {
            if (IsShown && IsInWorld && Picture != null && Color.W > 0f)
            {
                SpriteMesh.Draw(Picture, Source, GetPosition(), 0f, new Vector2(PutSize.X * Scale.X, PutSize.Y * Scale.Y), GetTint());
            }
        }

        /// <summary>
        /// The colour a picture is multiplied by, its own colours being already multiplied by their alpha. An added one covers nothing.
        /// </summary>
        private Color GetTint()
        {
            Vector4 Tint = Vector4.Clamp(Color / CharacterModel.FullIntensity, Vector4.Zero, Vector4.One);
            float Cover = Tint.W;
            if (IsAdditive)
            {
                Cover = 0f;
            }

            return new Color(Tint.X * Tint.W, Tint.Y * Tint.W, Tint.Z * Tint.W, Cover);
        }
    }
}
