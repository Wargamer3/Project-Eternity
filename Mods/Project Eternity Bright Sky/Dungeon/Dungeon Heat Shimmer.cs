using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The heat above the fires (CDungeonMap::DrawRaster, CFireOmni::DrawRaster, blendTextuerTest). Before the flames are drawn, each fire of a cell
    /// near Toan and the camera copies the picture above it: the upper half of a 15 by 32 square 3 above the fire, in strips of two field lines
    /// (four lines of the game's 448), each read from the side by a wave. The wave's eight steps (one turn of a sine) start at the shared raster
    /// phase; the first eight strips do not move, then each next eight take a new reach of 0 to 1.3, scaled by the GS depth of the square divided
    /// by 160000 (near squares sway more). The copy goes back over the picture through the soft mask alpha01.
    /// The picture is drawn into a target of its own so it can be read: BeginScene binds it, Draw copies it and lays the strips over it, and
    /// EndScene puts it where the device drew before.
    /// </summary>
    public class DungeonHeatShimmer
    {
        public const float ShimmerLift = 3f;
        public const float ShimmerWidth = 15f;
        public const float ShimmerHeight = 32f;
        public const int CellReach = 4;
        public const float CameraReach = 240f;
        public const int WaveSteps = 8;
        public const int StripsPerGroup = 8;
        public const int GameScreenWidth = 640;
        public const int GameScreenLines = 448;
        public const int StripLines = 4;

        /// <summary>
        /// How many points of each pixel the edges of the models are smoothed over, which the game itself does not do.
        /// </summary>
        public const int EdgeSampleCount = 4;

        /// <summary>
        /// The dungeon's MGSetRenderInfo(800, 1, 65535): the GS depth is DepthOffset + DepthScale / depth, from 16700000 at the near plane.
        /// </summary>
        public const float DepthScale = 65535f * 16699999f / 65534f;
        public const float DepthOffset = -(16700000f - 65535f) / 65534f;
        public const float DepthDivisor = 10000f;
        private const int DepthShift = 4;
        private const int SubpixelSteps = 16;

        /// <summary>
        /// The mask is grey at half (128), which DualTextureEffect doubles; this brings 2 x 128 / 255 back to 1.
        /// </summary>
        private const float MaskGreyCorrection = 255f / 256f;
        private const int MaskGrey = 128;

        private static readonly float[] ArrayWave;

        private readonly DungeonFireAnimation Animation;
        private readonly Texture2D Mask;
        private readonly DualTextureEffect StripEffect;
        private readonly SpriteBatch CopyBatch;
        private readonly BlendState CopyColorOnly;
        private readonly List<ShimmerVertex> ListVertex;
        private RenderTarget2D SceneTarget;
        private RenderTarget2D CopyTarget;
        private RenderTargetBinding[] ArrayOldTarget;
        private Viewport OldViewport;

        static DungeonHeatShimmer()
        {
            ArrayWave = new float[WaveSteps];
            for (int W = 0; W < WaveSteps; ++W)
            {
                ArrayWave[W] = (float)Math.Sin(Math.PI * (360.0 / WaveSteps * W) / 180.0);
            }
        }

        /// <summary>
        /// Loads the mask the import wrote. A missing one is added to ListLoadError.
        /// </summary>
        public DungeonHeatShimmer(GraphicsDevice g, DungeonFireAnimation Animation, List<string> ListLoadError)
        {
            this.Animation = Animation;
            Mask = LoadMask(g, ListLoadError);
            StripEffect = new DualTextureEffect(g);
            StripEffect.DiffuseColor = new Vector3(MaskGreyCorrection);
            StripEffect.World = Matrix.Identity;
            StripEffect.View = Matrix.Identity;
            CopyBatch = new SpriteBatch(g);
            CopyColorOnly = new BlendState();
            CopyColorOnly.ColorSourceBlend = Blend.One;
            CopyColorOnly.ColorDestinationBlend = Blend.Zero;
            CopyColorOnly.ColorWriteChannels = ColorWriteChannels.Red | ColorWriteChannels.Green | ColorWriteChannels.Blue;
            ListVertex = new List<ShimmerVertex>();
            SceneTarget = null;
            CopyTarget = null;
            ArrayOldTarget = null;
        }

        /// <summary>
        /// The fires DrawRaster goes through: on a random floor, those of the cells within four of Toan's (four before, three after, from the
        /// cell his position falls in) whose corner is within 240 of the camera, measured flat. The game also asks that the cell be drawn.
        /// </summary>
        public static List<DungeonFirePoint> GetShimmeringFires(List<DungeonFirePoint> ListFire, Vector3 PlayerPosition, Vector3 CameraPosition)
        {
            List<DungeonFirePoint> ListShimmeringFire = new List<DungeonFirePoint>();
            int PlayerColumn = (int)(PlayerPosition.X / DungeonFloorLayout.CellSize);
            int PlayerRow = (int)(PlayerPosition.Z / DungeonFloorLayout.CellSize);

            foreach (DungeonFirePoint ActiveFire in ListFire)
            {
                int Column = (int)Math.Round(ActiveFire.CellCenter.X / DungeonFloorLayout.CellSize);
                int Row = (int)Math.Round(ActiveFire.CellCenter.Z / DungeonFloorLayout.CellSize);
                if (Column < PlayerColumn - CellReach || Column >= PlayerColumn + CellReach || Row < PlayerRow - CellReach || Row >= PlayerRow + CellReach)
                {
                    continue;
                }

                Vector2 FlatDistance = new Vector2(ActiveFire.CellCenter.X - CameraPosition.X, ActiveFire.CellCenter.Z - CameraPosition.Z);
                if (FlatDistance.Length() <= CameraReach)
                {
                    ListShimmeringFire.Add(ActiveFire);
                }
            }

            return ListShimmeringFire;
        }

        /// <summary>
        /// The GS depth of a point Depth in front of the camera, a 16th of it as the game shifts it, over 10000.
        /// </summary>
        public static float GetDepthFactor(float Depth)
        {
            int GsDepth = (int)(DepthOffset + DepthScale / Depth);
            return (GsDepth >> DepthShift) / DepthDivisor;
        }

        /// <summary>
        /// How far each strip reads from the side, in pixels of the game's 640, in 16ths as the GS takes them.
        /// </summary>
        public static float[] GetStripOffsets(int StripCount, float DepthFactor, float RasterPhase, DungeonFireAnimation Animation)
        {
            float[] ArrayOffset = new float[StripCount];
            float Amplitude = 0f;
            int Count = 0;

            for (int S = 0; S < StripCount; ++S)
            {
                int WaveIndex = Count + (int)RasterPhase;
                if (WaveIndex >= WaveSteps)
                {
                    WaveIndex -= WaveSteps;
                }

                ArrayOffset[S] = (int)(SubpixelSteps * (DepthFactor * (Amplitude * ArrayWave[WaveIndex]))) / (float)SubpixelSteps;
                ++Count;
                if (Count >= StripsPerGroup)
                {
                    Amplitude = Animation.GetRasterAmplitude();
                    Count = 0;
                }
            }

            return ArrayOffset;
        }

        /// <summary>
        /// The picture is drawn into the shimmer's own target from here, the size of the device's viewport.
        /// </summary>
        public void BeginScene(GraphicsDevice g)
        {
            ArrayOldTarget = g.GetRenderTargets();
            OldViewport = g.Viewport;
            int Width = OldViewport.Width;
            int Height = OldViewport.Height;

            if (SceneTarget == null || SceneTarget.Width != Width || SceneTarget.Height != Height)
            {
                if (SceneTarget != null)
                {
                    SceneTarget.Dispose();
                    CopyTarget.Dispose();
                }

                SceneTarget = new RenderTarget2D(g, Width, Height, false, SurfaceFormat.Color, DepthFormat.Depth24Stencil8, EdgeSampleCount,
                    RenderTargetUsage.PreserveContents);
                CopyTarget = new RenderTarget2D(g, Width, Height, false, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
            }

            g.SetRenderTarget(SceneTarget);
        }

        /// <summary>
        /// Copies the picture and lays each fire's strips over it. Without a mask or a fire, nothing happens. The picture is the target the device
        /// draws into: the shimmer's own, or the one a scene of the scene editor draws its stage in.
        /// </summary>
        public void Draw(GraphicsDevice g, List<DungeonFirePoint> ListShimmeringFire, Matrix View, Matrix Projection)
        {
            if (Mask == null || ListShimmeringFire.Count == 0)
            {
                return;
            }

            RenderTarget2D ShownTarget = GetShownTarget(g);
            int Width = ShownTarget.Width;
            int Height = ShownTarget.Height;
            ListVertex.Clear();
            foreach (DungeonFirePoint ActiveFire in ListShimmeringFire)
            {
                AddStrips(ActiveFire.Position + new Vector3(0f, ShimmerLift, 0f), View, Projection, Width, Height);
            }

            if (ListVertex.Count == 0)
            {
                return;
            }

            BlendState OldBlend = g.BlendState;
            DepthStencilState OldDepth = g.DepthStencilState;
            RasterizerState OldRasterizer = g.RasterizerState;
            SamplerState OldSampler = g.SamplerStates[0];

            g.SetRenderTarget(CopyTarget);
            g.Clear(Color.Black);
            CopyBatch.Begin(SpriteSortMode.Immediate, CopyColorOnly, SamplerState.PointClamp, DepthStencilState.None, RasterizerState.CullNone);
            CopyBatch.Draw(ShownTarget, new Rectangle(0, 0, Width, Height), Color.White);
            CopyBatch.End();
            g.SetRenderTarget(ShownTarget);

            g.BlendState = BlendState.NonPremultiplied;
            g.DepthStencilState = DepthStencilState.None;
            g.RasterizerState = RasterizerState.CullNone;
            g.SamplerStates[0] = SamplerState.LinearClamp;
            g.SamplerStates[1] = SamplerState.LinearClamp;
            StripEffect.Texture = CopyTarget;
            StripEffect.Texture2 = Mask;
            StripEffect.Projection = Matrix.CreateOrthographicOffCenter(0f, Width, Height, 0f, 0f, 1f);
            ShimmerVertex[] ArrayVertex = ListVertex.ToArray();
            foreach (EffectPass ActivePass in StripEffect.CurrentTechnique.Passes)
            {
                ActivePass.Apply();
                g.DrawUserPrimitives(PrimitiveType.TriangleList, ArrayVertex, 0, ArrayVertex.Length / 3);
            }

            g.BlendState = OldBlend;
            g.DepthStencilState = OldDepth;
            g.RasterizerState = OldRasterizer;
            g.SamplerStates[0] = OldSampler;
        }

        /// <summary>
        /// The picture drawn so far, copied for a town's water to show through (MGMoveImage into water_buff before DrawWaterSurface); the
        /// drawing goes on into the picture, its depth kept. The device's states are given back.
        /// </summary>
        public Texture2D CopyScene(GraphicsDevice g)
        {
            if (SceneTarget == null)
            {
                return null;
            }

            BlendState OldBlend = g.BlendState;
            DepthStencilState OldDepth = g.DepthStencilState;
            RasterizerState OldRasterizer = g.RasterizerState;
            SamplerState OldSampler = g.SamplerStates[0];
            RenderTarget2D ShownTarget = GetShownTarget(g);
            g.SetRenderTarget(CopyTarget);
            g.Clear(Color.Black);
            CopyBatch.Begin(SpriteSortMode.Immediate, CopyColorOnly, SamplerState.PointClamp, DepthStencilState.None, RasterizerState.CullNone);
            CopyBatch.Draw(ShownTarget, new Rectangle(0, 0, ShownTarget.Width, ShownTarget.Height), Color.White);
            CopyBatch.End();
            g.SetRenderTarget(ShownTarget);
            g.BlendState = OldBlend;
            g.DepthStencilState = OldDepth;
            g.RasterizerState = OldRasterizer;
            g.SamplerStates[0] = OldSampler;
            return CopyTarget;
        }

        private static RenderTarget2D GetShownTarget(GraphicsDevice g)
        {
            return (RenderTarget2D)g.GetRenderTargets()[0].RenderTarget;
        }

        /// <summary>
        /// The picture of the last frame, whole once EndScene is past, or null before the first.
        /// </summary>
        public Texture2D Picture
        {
            get
            {
                return SceneTarget;
            }
        }

        /// <summary>
        /// The picture goes where the device drew before BeginScene.
        /// </summary>
        public void EndScene(GraphicsDevice g)
        {
            g.SetRenderTargets(ArrayOldTarget);
            g.Viewport = OldViewport;
            CopyBatch.Begin(SpriteSortMode.Immediate, BlendState.Opaque, SamplerState.PointClamp, DepthStencilState.None, RasterizerState.CullNone);
            CopyBatch.Draw(SceneTarget, new Rectangle(0, 0, SceneTarget.Width, SceneTarget.Height), Color.White);
            CopyBatch.End();
        }

        /// <summary>
        /// One fire's strips: the upper half of the square, cut to the picture, read through the mask stretched over what is left of it.
        /// A square behind the camera is left out.
        /// </summary>
        private void AddStrips(Vector3 Center, Matrix View, Matrix Projection, int Width, int Height)
        {
            float Depth = -Vector3.Transform(Center, View).Z;
            if (Depth <= DungeonCamera.NearPlane)
            {
                return;
            }

            Vector4 Clip = Vector4.Transform(new Vector4(Center, 1f), View * Projection);
            float ScreenX = (Clip.X / Clip.W + 1f) / 2f * Width;
            float ScreenY = (1f - Clip.Y / Clip.W) / 2f * Height;
            float PixelsPerUnitX = Projection.M11 * Width / 2f / Depth;
            float PixelsPerUnitY = Projection.M22 * Height / 2f / Depth;

            float Left = ScreenX - ShimmerWidth / 2f * PixelsPerUnitX;
            float Right = ScreenX + ShimmerWidth / 2f * PixelsPerUnitX;
            float Top = ScreenY - ShimmerHeight / 2f * PixelsPerUnitY;
            float Bottom = ScreenY;
            Left = Math.Max(0f, Left);
            Right = Math.Min(Width, Right);
            Top = Math.Max(0f, Top);
            Bottom = Math.Min(Height, Bottom);
            if (Right <= Left || Bottom <= Top)
            {
                return;
            }

            float StripHeight = Height * StripLines / (float)GameScreenLines;
            int StripCount = (int)Math.Ceiling((Bottom - Top) / StripHeight);
            float[] ArrayOffset = GetStripOffsets(StripCount, GetDepthFactor(Depth), Animation.RasterPhase, Animation);
            float PixelScale = Width / (float)GameScreenWidth;

            for (int S = 0; S < StripCount; ++S)
            {
                float StripTop = Top + S * StripHeight;
                float StripBottom = Math.Min(Bottom, StripTop + StripHeight);
                float Shift = ArrayOffset[S] * PixelScale;
                float MaskTop = (StripTop - Top) / (Bottom - Top);
                float MaskBottom = (StripBottom - Top) / (Bottom - Top);

                ShimmerVertex TopLeft = new ShimmerVertex(new Vector3(Left, StripTop, 0f), new Vector2((Left + Shift) / Width, StripTop / Height), new Vector2(0f, MaskTop));
                ShimmerVertex TopRight = new ShimmerVertex(new Vector3(Right, StripTop, 0f), new Vector2((Right + Shift) / Width, StripTop / Height), new Vector2(1f, MaskTop));
                ShimmerVertex BottomLeft = new ShimmerVertex(new Vector3(Left, StripBottom, 0f), new Vector2((Left + Shift) / Width, StripBottom / Height),
                    new Vector2(0f, MaskBottom));
                ShimmerVertex BottomRight = new ShimmerVertex(new Vector3(Right, StripBottom, 0f), new Vector2((Right + Shift) / Width, StripBottom / Height),
                    new Vector2(1f, MaskBottom));
                ListVertex.Add(TopLeft);
                ListVertex.Add(TopRight);
                ListVertex.Add(BottomLeft);
                ListVertex.Add(BottomLeft);
                ListVertex.Add(TopRight);
                ListVertex.Add(BottomRight);
            }
        }

        /// <summary>
        /// alpha01 keeps its alpha, its colour set to half grey for DualTextureEffect.
        /// </summary>
        private static Texture2D LoadMask(GraphicsDevice g, List<string> ListLoadError)
        {
            string MaskPath = BrightSkyContent.InterfacePath + "alpha01" + BrightSkyContent.InterfaceExtension;
            if (!File.Exists(MaskPath))
            {
                ListLoadError.Add("Missing " + MaskPath);
                return null;
            }

            FileStream MaskStream = new FileStream(MaskPath, FileMode.Open, FileAccess.Read);
            Texture2D LoadedMask = Texture2D.FromStream(g, MaskStream);
            MaskStream.Close();

            Color[] ArrayTexel = new Color[LoadedMask.Width * LoadedMask.Height];
            LoadedMask.GetData(ArrayTexel);
            for (int T = 0; T < ArrayTexel.Length; ++T)
            {
                ArrayTexel[T] = new Color(MaskGrey, MaskGrey, MaskGrey, (int)ArrayTexel[T].A);
            }

            LoadedMask.SetData(ArrayTexel);
            return LoadedMask;
        }
    }
}
