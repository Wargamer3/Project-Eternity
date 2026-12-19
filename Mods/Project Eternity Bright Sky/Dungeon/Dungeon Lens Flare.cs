using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A town's lens flare (EdDrawLensFlare, LensFlare): from 6 AM to 6 PM (clock 10 to 4) the sun of the clock's three hours throws eight
    /// "lensfler" pictures along the line from it to the middle of the screen, and the whole screen is washed in the hour's colour, the more
    /// the nearer the sun is to the middle. It shows only while the sun is on the 640 by 448 frame and nothing drawn stands in front of it
    /// (the game reads the depth under the sun, here an occlusion query on one pixel's square at the sun's depth).
    /// </summary>
    public class DungeonLensFlare
    {
        public const string PictureName = "lensfler";
        public const float StartClock = 10f;
        public const float EndClock = 4f;
        public const float FrameWidth = 640f;
        public const float FrameHeight = 448f;
        private const float FrameMiddleX = 320f;
        private const float FrameMiddleY = 224f;
        private const int PictureSize = 0x40;
        private const float LevelScale = 2.7f;
        private const float NearestDepth = 1f;
        private const float FarthestDepth = 0.9999f;
        private const int HoursPerDay = 12;
        private const int ColorChannelCount = 3;

        /// <summary>
        /// Where each picture stands on the line from the sun (0) to the middle of the screen (1), and its size in 64 pixels.
        /// </summary>
        private static readonly float[] ArrayFlareOffset = { 0.1f, 0.2f, 0.4f, 0.5f, 0.8f, 0.9f, 1f, 1.3f };
        private static readonly float[] ArrayFlareSize = { 0.1f, 0.2f, 1f, 0.3f, 2f, 0.5f, 3.8f, 0.5f };

        /// <summary>
        /// The wash's colour at each of the clock's hours, blended to the next one: orange from 3 to 6 (4 PM to 10 PM), white otherwise.
        /// </summary>
        private static readonly float[] ArrayHourColor =
        {
            255f, 255f, 255f,
            255f, 255f, 255f,
            255f, 255f, 255f,
            255f, 128f, 0f,
            255f, 128f, 0f,
            255f, 128f, 0f,
            255f, 255f, 255f,
            255f, 255f, 255f,
            255f, 255f, 255f,
            255f, 255f, 255f,
            255f, 255f, 255f,
            255f, 255f, 255f,
        };

        private readonly OcclusionQuery Query;
        private readonly BasicEffect QueryEffect;
        private readonly VertexPositionColor[] ArrayQueryVertex;
        private readonly BlendState NoColorBlend;
        private bool IsQueryRunning;
        private bool IsSunUnhidden;

        public DungeonLensFlare(GraphicsDevice g)
        {
            Query = new OcclusionQuery(g);
            QueryEffect = new BasicEffect(g);
            QueryEffect.World = Matrix.Identity;
            QueryEffect.View = Matrix.Identity;
            QueryEffect.Projection = Matrix.Identity;
            QueryEffect.VertexColorEnabled = false;
            QueryEffect.LightingEnabled = false;
            QueryEffect.TextureEnabled = false;
            QueryEffect.FogEnabled = false;
            ArrayQueryVertex = new VertexPositionColor[6];
            NoColorBlend = new BlendState();
            NoColorBlend.ColorWriteChannels = ColorWriteChannels.None;
            IsQueryRunning = false;
            IsSunUnhidden = false;
        }

        /// <summary>
        /// Whether the last finished query saw the sun.
        /// </summary>
        public bool IsUnhidden
        {
            get { return IsSunUnhidden; }
        }

        /// <summary>
        /// EdCheckTime(time, 10, 4): the flare's hours, across midnight on the clock.
        /// </summary>
        public static bool IsShownAt(float Clock)
        {
            return DungeonSceneFunction.CheckTime(Clock, StartClock, EndClock);
        }

        /// <summary>
        /// The wash's colour (0 to 255) at the clock, between its hour's colour and the next one's.
        /// </summary>
        public static Vector3 GetColor(float Clock)
        {
            int Hour = (int)Clock;
            if (Hour < 0)
            {
                Hour = 0;
            }

            if (Hour >= HoursPerDay)
            {
                Hour = HoursPerDay - 1;
            }

            int NextHour = Hour + 1;
            if (NextHour >= HoursPerDay)
            {
                NextHour = 0;
            }

            float Fraction = Clock - Hour;
            float Inverse = 1f - Fraction;
            float Red = ArrayHourColor[Hour * ColorChannelCount] * Inverse + ArrayHourColor[NextHour * ColorChannelCount] * Fraction;
            float Green = ArrayHourColor[Hour * ColorChannelCount + 1] * Inverse + ArrayHourColor[NextHour * ColorChannelCount + 1] * Fraction;
            float Blue = ArrayHourColor[Hour * ColorChannelCount + 2] * Inverse + ArrayHourColor[NextHour * ColorChannelCount + 2] * Fraction;
            return new Vector3((int)Red, (int)Green, (int)Blue);
        }

        /// <summary>
        /// MGRotTransPers2D: the light's place on the 640 by 448 frame; false when it is behind the camera's nearest unit.
        /// </summary>
        public static bool GetScreenPlace(Vector3 Light, Matrix View, Matrix Projection, out Vector2 Place)
        {
            Place = Vector2.Zero;
            Vector4 Clip = Vector4.Transform(new Vector4(Light, 1f), View * Projection);
            if (Clip.W < NearestDepth)
            {
                return false;
            }

            Place = new Vector2((Clip.X / Clip.W + 1f) * FrameMiddleX, (1f - Clip.Y / Clip.W) * FrameMiddleY);
            return true;
        }

        /// <summary>
        /// Whether the flare is drawn for the light's place: inside the frame.
        /// </summary>
        public static bool IsOnFrame(Vector2 Place)
        {
            return Place.X >= 0f && Place.X < FrameWidth && Place.Y >= 0f && Place.Y < FrameHeight;
        }

        /// <summary>
        /// The wash's alpha on the PS2 scale: half the light's distance to the nearest edges, folded over the middle, over 2.7.
        /// </summary>
        public static int GetLevel(Vector2 Place)
        {
            int ScreenX = (int)Place.X;
            int ScreenY = (int)Place.Y;
            int CenterX = ScreenX;
            if (ScreenX >= (int)FrameMiddleX)
            {
                CenterX = (int)FrameMiddleX - (ScreenX - (int)FrameMiddleX);
            }

            int CenterY = ScreenY;
            if (ScreenY >= (int)FrameMiddleY)
            {
                CenterY = (int)FrameMiddleY - (ScreenY - (int)FrameMiddleY);
            }

            return (int)(((CenterX + CenterY) >> 1) / LevelScale);
        }

        /// <summary>
        /// The frame rectangle of the flare's picture F: its size of 64 times its scale, centred its share of the way to the middle.
        /// </summary>
        public static Rectangle GetFlareRectangle(int F, Vector2 Place)
        {
            int ScreenX = (int)Place.X;
            int ScreenY = (int)Place.Y;
            int Size = (int)(PictureSize * ArrayFlareSize[F]);
            int X = (int)((FrameMiddleX - ScreenX) * ArrayFlareOffset[F]) + ScreenX - (Size >> 1);
            int Y = (int)((FrameMiddleY - ScreenY) * ArrayFlareOffset[F]) + ScreenY - (Size >> 1);
            return new Rectangle(X, Y, Size, Size);
        }

        public static int FlareCount
        {
            get { return ArrayFlareOffset.Length; }
        }

        /// <summary>
        /// Collects the last query's answer, then asks again for the square of about one pixel at the light, at its depth (just inside the far
        /// plane when it is past it), tested against what has been drawn.
        /// </summary>
        public void Measure(GraphicsDevice g, Matrix View, Matrix Projection, Vector3 Light)
        {
            if (IsQueryRunning)
            {
                if (!Query.IsComplete)
                {
                    return;
                }

                IsSunUnhidden = Query.PixelCount > 0;
                IsQueryRunning = false;
            }

            Vector4 Clip = Vector4.Transform(new Vector4(Light, 1f), View * Projection);
            if (Clip.W < NearestDepth)
            {
                IsSunUnhidden = false;
                return;
            }

            float X = Clip.X / Clip.W;
            float Y = Clip.Y / Clip.W;
            float Depth = MathHelper.Clamp(Clip.Z / Clip.W, 0f, FarthestDepth);
            float HalfWidth = 1f / g.Viewport.Width;
            float HalfHeight = 1f / g.Viewport.Height;
            ArrayQueryVertex[0] = new VertexPositionColor(new Vector3(X - HalfWidth, Y - HalfHeight, Depth), Color.White);
            ArrayQueryVertex[1] = new VertexPositionColor(new Vector3(X + HalfWidth, Y - HalfHeight, Depth), Color.White);
            ArrayQueryVertex[2] = new VertexPositionColor(new Vector3(X + HalfWidth, Y + HalfHeight, Depth), Color.White);
            ArrayQueryVertex[3] = new VertexPositionColor(new Vector3(X - HalfWidth, Y - HalfHeight, Depth), Color.White);
            ArrayQueryVertex[4] = new VertexPositionColor(new Vector3(X + HalfWidth, Y + HalfHeight, Depth), Color.White);
            ArrayQueryVertex[5] = new VertexPositionColor(new Vector3(X - HalfWidth, Y + HalfHeight, Depth), Color.White);

            BlendState OldBlend = g.BlendState;
            DepthStencilState OldDepth = g.DepthStencilState;
            RasterizerState OldRasterizer = g.RasterizerState;
            g.BlendState = NoColorBlend;
            g.DepthStencilState = DepthStencilState.DepthRead;
            g.RasterizerState = RasterizerState.CullNone;
            Query.Begin();
            QueryEffect.CurrentTechnique.Passes[0].Apply();
            g.DrawUserPrimitives(PrimitiveType.TriangleList, ArrayQueryVertex, 0, 2);
            Query.End();
            IsQueryRunning = true;
            g.BlendState = OldBlend;
            g.DepthStencilState = OldDepth;
            g.RasterizerState = OldRasterizer;
        }

        /// <summary>
        /// The eight pictures (full brightness, bilinear) and the wash over the whole screen, the frame's lines stretched to the screen's.
        /// </summary>
        public void Draw(CustomSpriteBatch g, BrightSkyInterface Interface, Texture2D Picture, Vector2 Place, float Clock)
        {
            float LineScale = BrightSkyInterface.ScreenHeight / FrameHeight;
            if (Picture != null)
            {
                for (int F = 0; F < FlareCount; ++F)
                {
                    Rectangle FrameRectangle = GetFlareRectangle(F, Place);
                    Rectangle ScreenRectangle = new Rectangle(FrameRectangle.X, (int)(FrameRectangle.Y * LineScale), FrameRectangle.Width,
                        (int)(FrameRectangle.Height * LineScale));
                    Interface.DrawStretchedSprite(g, Picture, ScreenRectangle, 0, 0, PictureSize, PictureSize, Color.White);
                }
            }

            Vector3 WashColor = GetColor(Clock);
            Color Wash = BrightSkyInterface.GetColor((int)WashColor.X / 2, (int)WashColor.Y / 2, (int)WashColor.Z / 2, GetLevel(Place));
            Interface.FillBox(g, 0, 0, BrightSkyInterface.ScreenWidth, BrightSkyInterface.ScreenHeight, Wash);
        }

        public void Dispose()
        {
            Query.Dispose();
            QueryEffect.Dispose();
            NoColorBlend.Dispose();
        }
    }
}
