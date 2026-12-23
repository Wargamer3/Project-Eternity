using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The photos of the invention menu (PictureDraw): each in its border, whose colour comes and goes for an idea, and the light bulbs beside their names.
    /// </summary>
    public class PhotoPainter
    {
        /// <summary>
        /// A photo's place on a board, and its size in it.
        /// </summary>
        public const int Width = 80;
        public const int Height = 64;
        public const float BoardScale = 0.7f;
        public const float LargeScale = 1.3f;
        public const int IdeaIconSize = 34;

        private const string IdeaIconPicture = "ネタアイコン";
        private const int PulseFrames = 60;
        private const float PulseBase = 128f;
        private const float PulseReach = 64f;
        private const float IdeaBlue = 128f;
        private const float ScoopBlue = 64f;
        private const float NewMarkLeft = 35f;
        private const float NewMarkTop = 44.8f;
        private const int BulbWidth = 16;
        private const int BulbRise = 2;
        private static readonly Rectangle NewMarkSource = new Rectangle(74, 342, 34, 14);
        private static readonly Rectangle IdeaBulbSource = new Rectangle(224, 144, 16, 22);
        private static readonly Rectangle ScoopBulbSource = new Rectangle(240, 144, 16, 22);
        private static readonly Color ShadowColor = new Color(32, 32, 32);
        private static readonly Color EdgeColor = new Color(10, 10, 10);
        private static readonly Color PlainBorderColor = new Color(0xCD, 0xCD, 0xCD);

        private readonly GraphicsDevice Device;
        private readonly BrightSky2Interface Interface;
        private readonly MenuFormPainter Painter;
        private readonly Texture2D GaijiSheet;
        private int PulseFrame;

        public PhotoPainter(GraphicsDevice Device, BrightSky2Interface Interface, MenuFormPainter Painter, Texture2D GaijiSheet)
        {
            this.Device = Device;
            this.Interface = Interface;
            this.Painter = Painter;
            this.GaijiSheet = GaijiSheet;
            PulseFrame = 0;
        }

        public void Step()
        {
            PulseFrame = (PulseFrame + 1) % PulseFrames;
        }

        private Color GetBorderColor(Photo DrawnPhoto)
        {
            if (!DrawnPhoto.Subject.HasIdea())
            {
                return PlainBorderColor;
            }

            float Shade = PulseBase + PulseReach * (float)Math.Sin(MathHelper.Pi * PulseFrame / PulseFrames);
            float Blue = IdeaBlue;
            if (DrawnPhoto.Subject.IsScoop())
            {
                Blue = ScoopBlue;
            }

            return new Color((int)Shade, (int)Shade, (int)Blue);
        }

        /// <summary>
        /// The photo in the middle of its place at Position.
        /// </summary>
        public void DrawPhoto(CustomSpriteBatch g, Photo DrawnPhoto, Vector2 Position, float Scale, float Opacity)
        {
            int PictureWidth = (int)(Width * Scale);
            int PictureHeight = (int)(Height * Scale);
            int Left = (int)(Position.X + (Width - Width * Scale) / 2f);
            int Top = (int)(Position.Y + (Height - Height * Scale) / 2f);
            int Right = Left + PictureWidth;
            int Bottom = Top + PictureHeight;
            Interface.FillBox(g, Left + 1, Top + 1, Right + 5, Bottom + 5, ShadowColor * (Opacity * 2f / 3f));
            Interface.FillBox(g, Left - 4, Top - 4, Right + 3, Bottom + 3, EdgeColor * Opacity);
            Interface.FillBox(g, Left - 2, Top - 3, Right + 1, Bottom + 1, GetBorderColor(DrawnPhoto) * Opacity);
            g.Draw(DrawnPhoto.GetPicture(Device), new Rectangle(Left, Top, PictureWidth, PictureHeight), Color.White * Opacity);
        }

        /// <summary>
        /// The mark of a photo the menu did not open yet.
        /// </summary>
        public void DrawNewMark(CustomSpriteBatch g, Vector2 Position, float Opacity)
        {
            Rectangle Place = new Rectangle((int)(Position.X + NewMarkLeft), (int)(Position.Y + NewMarkTop), NewMarkSource.Width, NewMarkSource.Height);
            g.Draw(Painter.GetSheet(BrightSky2Content.InventionPictureName), Place, NewMarkSource, Color.White * Opacity);
        }

        public void DrawIdeaIcon(CustomSpriteBatch g, Vector2 Position, float Opacity)
        {
            Rectangle Source;
            Texture2D Sheet = Painter.GetPicture(IdeaIconPicture, out Source);
            g.Draw(Sheet, new Rectangle((int)Position.X, (int)Position.Y, Source.Width, Source.Height), Source, Color.White * Opacity);
        }

        /// <summary>
        /// The light bulb of an idea or a scoop, before its name. The place where the name starts.
        /// </summary>
        public int DrawBulb(CustomSpriteBatch g, bool IsScoop, int X, int Y)
        {
            Rectangle Source = IdeaBulbSource;
            if (IsScoop)
            {
                Source = ScoopBulbSource;
            }

            g.Draw(GaijiSheet, new Rectangle(X, Y - BulbRise, Source.Width, Source.Height), Source, Color.White);
            return X + BulbWidth;
        }

        /// <summary>
        /// MakeMsgNetaName: a photo's name in the middle, its light bulb before it when it is an idea.
        /// </summary>
        public void DrawTitle(CustomSpriteBatch g, Photo NamedPhoto, string Name, int Center, int Y)
        {
            int X = Center - Interface.Font.GetTextWidth(Name) / 2;
            if (NamedPhoto.Subject.HasIdea())
            {
                X = DrawBulb(g, NamedPhoto.Subject.IsScoop(), X - BulbWidth / 2, Y);
            }

            Interface.Font.DrawText(g, Name, X, Y, 0x80, 0x80, 0x80, 0x80);
        }
    }
}
