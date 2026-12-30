using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A town's depth of field (DepthOfField of effectmacro.cpp): the map made half as wide and high is laid back at half strength over everything past
    /// the near distance, then the same made half as wide again past the far one. The edges of the 40 and 20 columns they are drawn in stand at the
    /// distance and a little further in turn, so that no straight cut shows. With a haze, as Muska Racka's, the far one is laid whole and its edges wander.
    /// </summary>
    public class TownDepthBlur
    {
        private const int FrameWidth = 640;
        private const int FrameHeight = 448;
        private const int NearWidth = FrameWidth / 2;
        private const int FarWidth = NearWidth / 2;
        private const int BlurHeight = FrameHeight / 2;
        private const int NearColumnCount = 40;
        private const int FarColumnCount = 20;
        private const int FarRowCount = 14;
        private const float NearEdgeDepth = 30f;
        private const float FarEdgeDepth = 20f;
        private const int CellVertexCount = 6;

        /// <summary>
        /// The haze moves an edge at random by a tenth of its reach at most a picture, to the left, in 16ths of a pixel of the game's screen.
        /// </summary>
        private const float HazeStep = 0.2f;
        private const float SubpixelSteps = 16f;
        private const int FarLevel = 2;

        private readonly Random Randomizer;
        private readonly RenderTarget2D NearTarget;
        private readonly RenderTarget2D FarTarget;
        private readonly BasicEffect Effect;
        private readonly BlendState CopyBlend;
        private readonly BlendState LayBlend;
        private readonly VertexPositionTexture[] ArrayFullVertex;
        private readonly VertexPositionTexture[] ArrayNearVertex;
        private readonly VertexPositionTexture[] ArrayFarVertex;
        private readonly float[] ArrayHaze;
        private RenderTarget2D ReducedTarget;

        public TownDepthBlur(GraphicsDevice g)
        {
            Randomizer = new Random();
            NearTarget = CreateTarget(g, NearWidth, BlurHeight);
            FarTarget = CreateTarget(g, FarWidth, BlurHeight);
            Effect = new BasicEffect(g);
            Effect.TextureEnabled = true;
            Effect.World = Matrix.Identity;
            Effect.View = Matrix.Identity;
            Effect.Projection = Matrix.Identity;
            CopyBlend = CreateBlend(Blend.One, Blend.Zero);
            LayBlend = CreateBlend(Blend.BlendFactor, Blend.InverseBlendFactor);
            ArrayFullVertex = new VertexPositionTexture[CellVertexCount];
            SetCell(ArrayFullVertex, 0, new Rectangle(0, 0, 1, 1), 1f, 1f, 0f, 0f, 0f, 0f, 0f, 0f);
            ArrayNearVertex = new VertexPositionTexture[NearColumnCount * CellVertexCount];
            ArrayFarVertex = new VertexPositionTexture[FarColumnCount * FarRowCount * CellVertexCount];
            ArrayHaze = new float[(FarColumnCount + 1) * (FarRowCount + 1)];
            ReducedTarget = null;
        }

        private static RenderTarget2D CreateTarget(GraphicsDevice g, int Width, int Height)
        {
            return new RenderTarget2D(g, Width, Height, false, SurfaceFormat.Color, DepthFormat.None);
        }

        private static BlendState CreateBlend(Blend Source, Blend Destination)
        {
            BlendState NewBlend = new BlendState();
            NewBlend.ColorSourceBlend = Source;
            NewBlend.ColorDestinationBlend = Destination;
            NewBlend.AlphaSourceBlend = Blend.One;
            NewBlend.AlphaDestinationBlend = Blend.Zero;
            NewBlend.ColorWriteChannels = ColorWriteChannels.Red | ColorWriteChannels.Green | ColorWriteChannels.Blue;
            return NewBlend;
        }

        /// <summary>
        /// The screen depth of a point that far before the camera.
        /// </summary>
        public static float GetDepth(Matrix Projection, float Distance)
        {
            return (Projection.M43 - Distance * Projection.M33) / Distance;
        }

        /// <summary>
        /// Lays the blur over the target the device draws into, whose picture so far is Picture. Nothing for a map whose level is below 0.
        /// </summary>
        public void Draw(GraphicsDevice g, Texture2D Picture, Matrix Projection, DungeonDepthOfField Setting)
        {
            if (Picture == null || !Setting.IsDrawn)
            {
                return;
            }

            BlendState OldBlend = g.BlendState;
            DepthStencilState OldDepth = g.DepthStencilState;
            RasterizerState OldRasterizer = g.RasterizerState;
            SamplerState OldSampler = g.SamplerStates[0];
            RenderTargetBinding[] ArrayShownTarget = g.GetRenderTargets();
            g.RasterizerState = RasterizerState.CullNone;
            g.SamplerStates[0] = SamplerState.LinearClamp;
            g.BlendState = CopyBlend;
            g.DepthStencilState = DepthStencilState.None;
            PrepareReducedTarget(g, Picture);
            Reduce(g, Picture, ReducedTarget);
            Reduce(g, ReducedTarget, NearTarget);
            Reduce(g, NearTarget, FarTarget);

            g.SetRenderTargets(ArrayShownTarget);
            g.DepthStencilState = DepthStencilState.DepthRead;
            float FirstDepth = GetDepth(Projection, Setting.NearDistance);
            float SecondDepth = GetDepth(Projection, Setting.NearDistance + NearEdgeDepth);
            for (int C = 0; C < NearColumnCount; ++C)
            {
                float LeftDepth = FirstDepth;
                float RightDepth = SecondDepth;
                if (C % 2 != 0)
                {
                    LeftDepth = SecondDepth;
                    RightDepth = FirstDepth;
                }

                SetCell(ArrayNearVertex, C * CellVertexCount, new Rectangle(C, 0, 1, 1), NearColumnCount, 1f, LeftDepth, RightDepth, 0f, 0f, 0f, 0f);
            }

            Lay(g, NearTarget, ArrayNearVertex, Setting.Strength);
            if (Setting.Level >= FarLevel)
            {
                LayFar(g, Projection, Setting);
            }

            g.BlendState = OldBlend;
            g.DepthStencilState = OldDepth;
            g.RasterizerState = OldRasterizer;
            g.SamplerStates[0] = OldSampler;
        }

        private void LayFar(GraphicsDevice g, Matrix Projection, DungeonDepthOfField Setting)
        {
            float Strength = Setting.Strength;
            if (Setting.Haze > 0)
            {
                StepHaze(Setting.Haze);
                Strength = 1f;
            }

            float FirstDepth = GetDepth(Projection, Setting.FarDistance);
            float SecondDepth = GetDepth(Projection, Setting.FarDistance + FarEdgeDepth);
            for (int R = 0; R < FarRowCount; ++R)
            {
                for (int C = 0; C < FarColumnCount; ++C)
                {
                    float LeftDepth = FirstDepth;
                    float RightDepth = SecondDepth;
                    if (C % 2 != 0)
                    {
                        LeftDepth = SecondDepth;
                        RightDepth = FirstDepth;
                    }

                    SetCell(ArrayFarVertex, (C + R * FarColumnCount) * CellVertexCount, new Rectangle(C, R, 1, 1), FarColumnCount, FarRowCount, LeftDepth, RightDepth,
                        GetHaze(Setting, C, R), GetHaze(Setting, C + 1, R), GetHaze(Setting, C, R + 1), GetHaze(Setting, C + 1, R + 1));
                }
            }

            Lay(g, FarTarget, ArrayFarVertex, Strength);
        }

        private void StepHaze(int Reach)
        {
            for (int H = 0; H < ArrayHaze.Length; ++H)
            {
                float Moved = ArrayHaze[H] + HazeStep * Reach * ((float)Randomizer.NextDouble() - 0.5f);
                ArrayHaze[H] = MathHelper.Clamp(Moved, 0f, Reach);
            }
        }

        /// <summary>
        /// How far left an edge stands, as a share of the picture's width.
        /// </summary>
        private float GetHaze(DungeonDepthOfField Setting, int Column, int Row)
        {
            if (Setting.Haze <= 0)
            {
                return 0f;
            }

            return ArrayHaze[Column + Row * (FarColumnCount + 1)] / SubpixelSteps / FrameWidth;
        }

        /// <summary>
        /// A first reduction from a screen larger than the game's, without which the small pictures would flicker.
        /// </summary>
        private void PrepareReducedTarget(GraphicsDevice g, Texture2D Picture)
        {
            int Width = Math.Max(FrameWidth, Picture.Width / 2);
            int Height = Math.Max(FrameHeight, Picture.Height / 2);
            if (ReducedTarget != null)
            {
                if (ReducedTarget.Width == Width && ReducedTarget.Height == Height)
                {
                    return;
                }

                ReducedTarget.Dispose();
            }

            ReducedTarget = CreateTarget(g, Width, Height);
        }

        private void Reduce(GraphicsDevice g, Texture2D Source, RenderTarget2D Destination)
        {
            g.SetRenderTarget(Destination);
            Effect.Texture = Source;
            Effect.CurrentTechnique.Passes[0].Apply();
            g.DrawUserPrimitives(PrimitiveType.TriangleList, ArrayFullVertex, 0, ArrayFullVertex.Length / 3);
        }

        private void Lay(GraphicsDevice g, Texture2D Source, VertexPositionTexture[] ArrayVertex, float Strength)
        {
            g.BlendState = LayBlend;
            g.BlendFactor = new Color(Strength, Strength, Strength, Strength);
            Effect.Texture = Source;
            Effect.CurrentTechnique.Passes[0].Apply();
            g.DrawUserPrimitives(PrimitiveType.TriangleList, ArrayVertex, 0, ArrayVertex.Length / 3);
        }

        /// <summary>
        /// The two triangles of a cell of the picture, its left and right edges at their depths and its corners moved left.
        /// </summary>
        private static void SetCell(VertexPositionTexture[] ArrayVertex, int Start, Rectangle Cell, float ColumnCount, float RowCount, float LeftDepth, float RightDepth,
            float TopLeftShift, float TopRightShift, float BottomLeftShift, float BottomRightShift)
        {
            float Left = Cell.X / ColumnCount;
            float Right = (Cell.X + 1) / ColumnCount;
            float Top = Cell.Y / RowCount;
            float Bottom = (Cell.Y + 1) / RowCount;
            SetVertex(ArrayVertex, Start, Left, Top, LeftDepth, TopLeftShift);
            SetVertex(ArrayVertex, Start + 1, Right, Top, RightDepth, TopRightShift);
            SetVertex(ArrayVertex, Start + 2, Left, Bottom, LeftDepth, BottomLeftShift);
            ArrayVertex[Start + 3] = ArrayVertex[Start + 2];
            ArrayVertex[Start + 4] = ArrayVertex[Start + 1];
            SetVertex(ArrayVertex, Start + 5, Right, Bottom, RightDepth, BottomRightShift);
        }

        private static void SetVertex(VertexPositionTexture[] ArrayVertex, int Vertex, float X, float Y, float Depth, float Shift)
        {
            ArrayVertex[Vertex] = new VertexPositionTexture(new Vector3((X - Shift) * 2f - 1f, 1f - Y * 2f, Depth), new Vector2(X, Y));
        }

        public void Dispose()
        {
            if (ReducedTarget != null)
            {
                ReducedTarget.Dispose();
            }

            NearTarget.Dispose();
            FarTarget.Dispose();
            Effect.Dispose();
            CopyBlend.Dispose();
            LayBlend.Dispose();
        }
    }
}
