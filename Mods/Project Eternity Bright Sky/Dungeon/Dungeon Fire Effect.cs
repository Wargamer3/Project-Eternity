using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The fires of the floor as CFireOmni draws them. Each picture, FireCreate makes the flame (the game's blender texture, 128 by 128): the
    /// colours of d01e03 under the flame shape of d01e02, as Cd x As + Cs, which keeps the shape's alpha. Then each fire, 4.6 above its point:
    /// a torch draws an 18-unit square of the glow (lightling) and of the flame, and every fire a glow of 45 units times the flicker, whose depth
    /// is taken 15 units nearer the camera so the torch's own wall does not cut it. All of them add to what is behind them, tested against the
    /// depth without writing it. The textures keep their own colours (they are not premultiplied), which the flame's blend needs.
    /// </summary>
    public class DungeonFireEffect
    {
        public const int FlameTextureSize = 128;
        public const float FireLift = 4.6f;
        public const float FlameSize = 18f;
        public const float GlowSize = 45f;
        public const float GlowDepthPull = 15f;

        /// <summary>
        /// The wide halo of the Light halos option, faint and well in front of the wall its fire hangs on.
        /// </summary>
        private const float HaloSize = 110f;
        private const float HaloDepthPull = 30f;
        private const float HaloBrightness = 0.22f;

        private const int GlowTexels = 64;
        private const int FlameBorder = 2;

        public readonly DungeonFireAnimation Animation;

        private readonly Texture2D FlameShapeSheet;
        private readonly Texture2D FlameColorSheet;
        private readonly Texture2D GlowSheet;
        private readonly RenderTarget2D FlameTexture;
        private readonly SpriteBatch FlameBatch;
        private readonly BlendState FlameShapeBlend;

        public bool IsLoaded
        {
            get
            {
                return FlameShapeSheet != null && FlameColorSheet != null && GlowSheet != null;
            }
        }

        /// <summary>
        /// Loads the fire textures the import wrote. A missing one is added to ListLoadError and the fires are not drawn.
        /// </summary>
        public DungeonFireEffect(GraphicsDevice g, DungeonFireAnimation Animation, List<string> ListLoadError)
        {
            this.Animation = Animation;
            FlameShapeSheet = LoadTexture(g, "d01e02", ListLoadError);
            FlameColorSheet = LoadTexture(g, "d01e03", ListLoadError);
            GlowSheet = LoadTexture(g, "lightling", ListLoadError);
            FlameTexture = new RenderTarget2D(g, FlameTextureSize, FlameTextureSize, false, SurfaceFormat.Color, DepthFormat.None);
            FlameBatch = new SpriteBatch(g);

            FlameShapeBlend = new BlendState();
            FlameShapeBlend.ColorSourceBlend = Blend.One;
            FlameShapeBlend.ColorDestinationBlend = Blend.SourceAlpha;
            FlameShapeBlend.AlphaSourceBlend = Blend.One;
            FlameShapeBlend.AlphaDestinationBlend = Blend.Zero;
        }

        /// <summary>
        /// FireCreate: the flame of this tick, made before the picture is drawn. Whatever the device drew into is set back, with its viewport.
        /// </summary>
        public void CreateFlame(GraphicsDevice g)
        {
            if (!IsLoaded)
            {
                return;
            }

            RenderTargetBinding[] ArrayOldTarget = g.GetRenderTargets();
            Viewport OldViewport = g.Viewport;
            Rectangle Whole = new Rectangle(0, 0, FlameTextureSize, FlameTextureSize);

            g.SetRenderTarget(FlameTexture);
            FlameBatch.Begin(SpriteSortMode.Immediate, BlendState.Opaque, SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone);
            FlameBatch.Draw(FlameColorSheet, Whole, Animation.GetColorWindow(FlameColorSheet.Width), Color.White);
            FlameBatch.End();
            FlameBatch.Begin(SpriteSortMode.Immediate, FlameShapeBlend, SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone);
            FlameBatch.Draw(FlameShapeSheet, Whole, Animation.GetFlameCell(), Color.White);
            FlameBatch.End();

            g.SetRenderTargets(ArrayOldTarget);
            g.Viewport = OldViewport;
        }

        /// <summary>
        /// DrawFire for each fire. A random floor draws the fires of the cells it draws; a fixed map draws them all. Each glow drawn counts
        /// towards the flicker.
        /// </summary>
        public void Draw(GraphicsDevice g, BillboardSprite Billboard, Matrix View, Matrix Projection, List<DungeonFirePoint> ListFire, bool IsEveryCellDrawn,
            Vector3 ViewCenter, bool HasHalo)
        {
            if (!IsLoaded)
            {
                return;
            }

            Rectangle GlowSource = new Rectangle(0, 0, GlowTexels, GlowTexels);
            Rectangle FlameSource = new Rectangle(FlameBorder, FlameBorder, FlameTextureSize - FlameBorder * 2, FlameTextureSize - FlameBorder * 2);

            foreach (DungeonFirePoint ActiveFire in ListFire)
            {
                Vector3 Difference = ActiveFire.CellCenter - ViewCenter;
                if (!IsEveryCellDrawn && Difference.X * Difference.X + Difference.Z * Difference.Z > DungeonFloor.DrawDistance * DungeonFloor.DrawDistance)
                {
                    continue;
                }

                Vector3 Center = ActiveFire.Position + new Vector3(0f, FireLift, 0f);
                if (ActiveFire.HasLayer(DungeonFirePoint.FlameLayer))
                {
                    Billboard.Draw(g, View, Projection, Center, FlameSize * ActiveFire.Scale, GlowSheet, GlowSource, false);
                    Billboard.Draw(g, View, Projection, Center, FlameSize * ActiveFire.Scale, FlameTexture, FlameSource, false);
                }

                if (ActiveFire.HasLayer(DungeonFirePoint.GlowLayer))
                {
                    float GlowWidth = GlowSize * Animation.CountGlow() * ActiveFire.Scale;
                    Vector3 GlowCenter;
                    float PulledWidth;
                    PullTowardCamera(View, Center, GlowWidth, GlowDepthPull, out GlowCenter, out PulledWidth);
                    Billboard.Draw(g, View, Projection, GlowCenter, PulledWidth, GlowSheet, GlowSource, false);
                    if (HasHalo)
                    {
                        PullTowardCamera(View, Center, HaloSize * GlowWidth / GlowSize, HaloDepthPull, out GlowCenter, out PulledWidth);
                        Billboard.Draw(g, View, Projection, GlowCenter, PulledWidth, GlowSheet, GlowSource, false, HaloBrightness);
                    }
                }
            }
        }

        /// <summary>
        /// The same square seen from the camera, but Pull units nearer in depth: moved along the line to the eye and shrunk with it, so it covers
        /// the same pixels. Too near the camera for that, it stays where it is.
        /// </summary>
        public static void PullTowardCamera(Matrix View, Vector3 Center, float Width, float Pull, out Vector3 PulledCenter, out float PulledWidth)
        {
            PulledCenter = Center;
            PulledWidth = Width;

            float Depth = -Vector3.Transform(Center, View).Z;
            if (Depth - Pull <= DungeonCamera.NearPlane)
            {
                return;
            }

            float Ratio = (Depth - Pull) / Depth;
            Vector3 Eye = Matrix.Invert(View).Translation;
            PulledCenter = Eye + (Center - Eye) * Ratio;
            PulledWidth = Width * Ratio;
        }

        private static Texture2D LoadTexture(GraphicsDevice g, string TextureName, List<string> ListLoadError)
        {
            string TexturePath = BrightSkyContent.InterfacePath + TextureName + BrightSkyContent.InterfaceExtension;
            if (!File.Exists(TexturePath))
            {
                ListLoadError.Add("Missing " + TexturePath);
                return null;
            }

            FileStream TextureStream = new FileStream(TexturePath, FileMode.Open, FileAccess.Read);
            Texture2D LoadedTexture = Texture2D.FromStream(g, TextureStream);
            TextureStream.Close();
            return LoadedTexture;
        }
    }
}
