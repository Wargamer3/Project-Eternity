using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The hot air above some fires (CFireRaster): wisps that rise and wave, each showing what is behind it a little larger. The same wisps rise
    /// above every fire.
    /// </summary>
    public class GridFireHaze
    {
        private const int WispCount = 20;
        private const int WispLife = 30;
        private const float WispSize = 13f;
        private const float WispShrink = 0.1f;
        private const float WispRise = 1.2f;
        private const float WispReach = 10f;
        private const float SideWave = 10f;
        private const float DepthWave = 8f;
        private const int WaveShift = 10;
        private const float FireRise = 10f;
        private const float NearestFire = 40f;
        private const float FarthestFire = 400f;

        /// <summary>
        /// A quarter of the picture behind, which is taken two pixels and a half further in on the game's screen of 512 by 416.
        /// </summary>
        private const float WispAlpha = 0.25f;
        private const float InnerPixels = 2.5f;
        private const float GameWidth = 512f;
        private const float GameHeight = 416f;
        private const int VertexCountPerWisp = 6;

        private readonly Vector3[] ArrayWispPosition;
        private readonly float[] ArrayWispSize;
        private readonly int[] ArrayWispTick;

        /// <summary>
        /// Whether the wisp rises now.
        /// </summary>
        private readonly bool[] ArrayWispAlive;
        private readonly List<Vector3> ListFirePosition;
        private readonly List<Vector3> ListFireScale;
        private readonly WaterPicture Picture;
        private readonly BasicEffect Effect;
        private readonly VertexPositionTexture[] ArrayVertex;
        private readonly Random Dice;

        public GridFireHaze(GraphicsDevice g)
        {
            ArrayWispPosition = new Vector3[WispCount];
            ArrayWispSize = new float[WispCount];
            ArrayWispTick = new int[WispCount];
            ArrayWispAlive = new bool[WispCount];
            ListFirePosition = new List<Vector3>();
            ListFireScale = new List<Vector3>();
            Picture = new WaterPicture(g);
            Effect = new BasicEffect(g);
            Effect.TextureEnabled = true;
            Effect.Alpha = WispAlpha;
            ArrayVertex = new VertexPositionTexture[VertexCountPerWisp];
            Dice = new Random();
        }

        /// <summary>
        /// CFireRaster::Step: the wisps rise, and one that ended starts again at its foot, somewhere along its life.
        /// </summary>
        public void Step()
        {
            int FreeWisp = -1;
            for (int W = 0; W < WispCount; ++W)
            {
                if (!ArrayWispAlive[W])
                {
                    FreeWisp = W;
                }
                else if (ArrayWispTick[W] >= WispLife)
                {
                    ArrayWispAlive[W] = false;
                }
                else
                {
                    int Phase = ArrayWispTick[W] + W * 2;
                    ArrayWispPosition[W].X = WispReach * (float)Math.Sin(MathHelper.Pi * Phase / SideWave);
                    ArrayWispPosition[W].Y += WispRise;
                    ArrayWispPosition[W].Z = WispReach * (float)Math.Sin(MathHelper.Pi * (Phase + WaveShift) / DepthWave);
                    ArrayWispSize[W] -= WispShrink;
                    ++ArrayWispTick[W];
                }
            }

            if (FreeWisp >= 0)
            {
                ArrayWispPosition[FreeWisp] = Vector3.Zero;
                ArrayWispSize[FreeWisp] = WispSize;
                ArrayWispTick[FreeWisp] = Dice.Next(WispCount);
                ArrayWispAlive[FreeWisp] = true;
            }
        }

        public void Start()
        {
            ListFirePosition.Clear();
            ListFireScale.Clear();
        }

        /// <summary>
        /// DrawFireRaster: a fire neither too near the camera nor too far from it.
        /// </summary>
        public void Add(Vector3 FirePosition, Vector3 FireScale, Vector3 CameraPosition)
        {
            Vector3 Position = FirePosition + new Vector3(0f, FireRise * FireScale.Y, 0f);
            float Distance = Vector3.Distance(Position, CameraPosition);
            if (Distance >= NearestFire && Distance <= FarthestFire)
            {
                ListFirePosition.Add(Position);
                ListFireScale.Add(FireScale);
            }
        }

        public void Draw(GraphicsDevice g, Matrix View, Matrix Projection, RenderTarget2D ScreenPicture)
        {
            if (ListFirePosition.Count == 0 || ScreenPicture == null)
            {
                return;
            }

            Picture.Copy(g, ScreenPicture);
            BlendState OldBlend = g.BlendState;
            DepthStencilState OldDepth = g.DepthStencilState;
            SamplerState OldSampler = g.SamplerStates[0];
            g.BlendState = BlendState.AlphaBlend;
            g.DepthStencilState = DepthStencilState.DepthRead;
            g.SamplerStates[0] = SamplerState.LinearClamp;
            Effect.View = View;
            Effect.Projection = Projection;
            Effect.Texture = Picture.Picture;
            Matrix CameraWorld = Matrix.Invert(View);
            Matrix ViewProjection = View * Projection;
            for (int F = 0; F < ListFirePosition.Count; ++F)
            {
                for (int W = 0; W < WispCount; ++W)
                {
                    if (ArrayWispAlive[W])
                    {
                        Vector3 Right = CameraWorld.Right * (ArrayWispSize[W] * ListFireScale[F].X / 2f);
                        Vector3 Up = CameraWorld.Up * (ArrayWispSize[W] * ListFireScale[F].Y / 2f);
                        DrawWisp(g, ListFirePosition[F] + ArrayWispPosition[W], Right, Up, ViewProjection);
                    }
                }
            }

            g.BlendState = OldBlend;
            g.DepthStencilState = OldDepth;
            g.SamplerStates[0] = OldSampler;
        }

        private void DrawWisp(GraphicsDevice g, Vector3 Center, Vector3 Right, Vector3 Up, Matrix ViewProjection)
        {
            if (Vector4.Transform(Center, ViewProjection).W < 1f)
            {
                return;
            }

            Vector2 InnerStep = new Vector2(InnerPixels / GameWidth, InnerPixels / GameHeight);
            Vector2 TopLeft = GetPicturePlace(Center - Right + Up, ViewProjection) + InnerStep;
            Vector2 BottomRight = GetPicturePlace(Center + Right - Up, ViewProjection) - InnerStep;
            ArrayVertex[0] = new VertexPositionTexture(Center - Right + Up, TopLeft);
            ArrayVertex[1] = new VertexPositionTexture(Center + Right + Up, new Vector2(BottomRight.X, TopLeft.Y));
            ArrayVertex[2] = new VertexPositionTexture(Center - Right - Up, new Vector2(TopLeft.X, BottomRight.Y));
            ArrayVertex[3] = ArrayVertex[2];
            ArrayVertex[4] = ArrayVertex[1];
            ArrayVertex[5] = new VertexPositionTexture(Center + Right - Up, BottomRight);
            foreach (EffectPass ActivePass in Effect.CurrentTechnique.Passes)
            {
                ActivePass.Apply();
                g.DrawUserPrimitives(PrimitiveType.TriangleList, ArrayVertex, 0, VertexCountPerWisp / 3);
            }
        }

        private static Vector2 GetPicturePlace(Vector3 Position, Matrix ViewProjection)
        {
            Vector4 Projected = Vector4.Transform(Position, ViewProjection);
            return new Vector2(0.5f + 0.5f * Projected.X / Projected.W, 0.5f - 0.5f * Projected.Y / Projected.W);
        }
    }
}
