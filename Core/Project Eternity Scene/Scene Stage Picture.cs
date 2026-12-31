using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// The stage drawn as a picture of its own, to blur it, change its colors or make it look like a film before it reaches the screen. Begin has the stage drawn into that picture;
    /// End puts the previous targets back and lays the finished picture over the viewport. Nothing is made for a scene that doesn't use it.
    /// </summary>
    public sealed class SceneStagePicture : IDisposable
    {
        // Its strength is the one the device is given. What the picture keeps as its own transparency doesn't count.
        private static readonly BlendState LaidOver = new BlendState()
        {
            ColorSourceBlend = Blend.BlendFactor,
            ColorDestinationBlend = Blend.InverseBlendFactor,
            AlphaSourceBlend = Blend.Zero,
            AlphaDestinationBlend = Blend.One,
        };

        private readonly GraphicsDevice Device;
        private readonly SceneFocusBlur FocusBlur;
        private readonly SceneColorFilter ColorFilter;
        private readonly SceneFilmFilter FilmFilter;
        private RenderTarget2D StageTarget;
        private RenderTargetBinding[] ArrayPreviousTarget;
        private Viewport PreviousViewport;

        /// <param name="ContentFolder">Where the paths of the color tables start.</param>
        public SceneStagePicture(GraphicsDevice Device, string ContentFolder)
        {
            this.Device = Device;
            FocusBlur = new SceneFocusBlur(Device);
            ColorFilter = new SceneColorFilter(Device, ContentFolder);
            FilmFilter = new SceneFilmFilter(Device);
        }

        /// <summary>
        /// Goes through an empty stage while the scene loads: the graphics driver takes several frames to get the shaders and the targets ready, which would show when a cue starts.
        /// </summary>
        public void Prepare(bool UsesFocus, bool UsesColors, bool UsesFilm)
        {
            Begin();
            RestoreTargets();
            if (UsesFocus)
            {
                SceneFocus LoadingFocus = new SceneFocus();
                LoadingFocus.Blur = 1;
                FocusBlur.Blur(StageTarget, LoadingFocus, Matrix.CreatePerspectiveFieldOfView(1, 1, 1, 2));
            }

            if (UsesColors)
            {
                ColorFilter.Filter(StageTarget, new SceneColors());
            }

            if (UsesFilm)
            {
                SceneFilm LoadingFilm = new SceneFilm();
                LoadingFilm.Glow = 1;
                FilmFilter.Filter(StageTarget, LoadingFilm, 0);
            }
        }

        /// <summary>
        /// Reads a color table before a cue asks for it.
        /// </summary>
        public void PrepareTable(string TablePath)
        {
            ColorFilter.LoadTable(TablePath);
        }

        /// <summary>
        /// Has the stage drawn into the picture, as large as the current viewport.
        /// </summary>
        public void Begin()
        {
            ArrayPreviousTarget = Device.GetRenderTargets();
            PreviousViewport = Device.Viewport;
            if (StageTarget == null || StageTarget.Width != PreviousViewport.Width || StageTarget.Height != PreviousViewport.Height)
            {
                DisposeTarget();
                // With the smooth edges of the screen, so they don't change when a cue starts.
                StageTarget = RenderTarget2D.CreateReadableDepth(Device, PreviousViewport.Width, PreviousViewport.Height, SurfaceFormat.Color, DepthFormat.Depth24Stencil8,
                    Device.PresentationParameters.MultiSampleCount, RenderTargetUsage.PreserveContents);
            }

            Device.SetRenderTarget(StageTarget);
            Device.Clear(ClearOptions.Target | ClearOptions.DepthBuffer | ClearOptions.Stencil, Color.Black, 1, 0);
        }

        /// <summary>
        /// Ends the drawing of the stage and lays it over the previous target. The projection is the one the stage was drawn with. Seconds: the time the grain of the film moves with.
        /// </summary>
        public void End(CustomSpriteBatch g, SceneFocus Focus, SceneColors Colors, SceneFilm Film, Matrix Projection, double Seconds)
        {
            RestoreTargets();
            RenderTarget2D Picture = StageTarget;
            if (Focus.Blur > 0)
            {
                Picture = FocusBlur.Blur(Picture, Focus, Projection);
            }

            if (!Colors.ChangeNothing())
            {
                Picture = ColorFilter.Filter(Picture, Colors);
            }

            if (!Film.ChangeNothing())
            {
                Picture = FilmFilter.Filter(Picture, Film, Seconds);
            }

            g.Begin(SpriteSortMode.Deferred, BlendState.Opaque, SamplerState.PointClamp, DepthStencilState.None, RasterizerState.CullNone);
            g.Draw(Picture, new Rectangle(0, 0, PreviousViewport.Width, PreviousViewport.Height), Color.White);
            g.End();
        }

        /// <summary>
        /// Ends the drawing of the stage without showing it: it is laid later, as often as wanted, until the next one begins.
        /// </summary>
        public void Keep()
        {
            RestoreTargets();
        }

        /// <summary>
        /// Whether the picture is as large as the current viewport.
        /// </summary>
        public bool FitsViewport()
        {
            return StageTarget != null && StageTarget.Width == Device.Viewport.Width && StageTarget.Height == Device.Viewport.Height;
        }

        /// <summary>
        /// Lays the kept picture over the viewport. The sprite batch must be ended.
        /// </summary>
        public void Lay(CustomSpriteBatch g, float Opacity)
        {
            // In this mode the sprites are drawn at once, with the strength set after the states of the batch.
            g.Begin(SpriteSortMode.Immediate, LaidOver, SamplerState.PointClamp, DepthStencilState.None, RasterizerState.CullNone);
            Device.BlendFactor = new Color(Opacity, Opacity, Opacity, Opacity);
            g.Draw(StageTarget, new Rectangle(0, 0, Device.Viewport.Width, Device.Viewport.Height), Color.White);
            g.End();
        }

        private void RestoreTargets()
        {
            Device.SetRenderTargets(ArrayPreviousTarget);
            // A clear reaches outside of the viewport, where another player of a split screen has their picture. The finished one covers this viewport.
            Device.Clear(ClearOptions.DepthBuffer | ClearOptions.Stencil, Color.Black, 1, 0);
            Device.Viewport = PreviousViewport;
        }

        private void DisposeTarget()
        {
            if (StageTarget != null)
            {
                StageTarget.Dispose();
                StageTarget = null;
            }
        }

        public void Dispose()
        {
            DisposeTarget();
            FocusBlur.Dispose();
            ColorFilter.Dispose();
            FilmFilter.Dispose();
        }
    }
}
