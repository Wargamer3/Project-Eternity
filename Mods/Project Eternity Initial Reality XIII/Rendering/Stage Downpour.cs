using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.InitialRealityXIIIScreen
{
    /// <summary>
    /// Draws the rain that falls around the camera and the drops it leaves on the lens. Both only depend on the frame, so that a scene looks the same each time it is played.
    /// </summary>
    public sealed class StageDownpour
    {
        private const float FramesPerSecond = 60;
        private const int TrailCount = 6000;
        private const int LensDropCount = 14;
        // The size of the block of rain that follows the camera. The drops that leave it on one side come back on the other.
        private static readonly Vector3 RainBlock = new Vector3(24, 14, 24);
        private const float FallSpeed = 9;
        private const float TrailLength = 1.1f;
        private const float TrailWidth = 0.003f;
        // A trail is never thinner than this part of the height of the screen.
        private const float ThinnestTrail = 0.0022f;
        private static readonly Vector4 RainColor = new Vector4(0.72f, 0.8f, 0.84f, 1);

        // Where each kind of drop is in the picture of the drops: its corner, then its size. The first two are the big ones.
        private static readonly Vector4[] ArrayDropPicture = new Vector4[]
        {
            new Vector4(0.08f, 0.06f, 0.38f, 0.42f),
            new Vector4(0.62f, 0.56f, 0.3f, 0.34f),
            new Vector4(0.7f, 0.06f, 0.1f, 0.1f),
            new Vector4(0.17f, 0.72f, 0.14f, 0.13f),
        };

        private readonly GraphicsDevice Device;
        private readonly StageEffect RainEffect;
        private readonly VertexBuffer TrailVertexBuffer;
        private readonly IndexBuffer TrailIndexBuffer;
        private readonly StageRainVertex[] ArrayDropVertex;
        private readonly short[] ArrayDropIndex;

        public StageDownpour(GraphicsDevice Device, ContentManager Content)
        {
            this.Device = Device;
            RainEffect = new StageEffect(Device, Content, "StageDownpour");
            TrailVertexBuffer = new VertexBuffer(Device, StageRainVertex.Declaration, TrailCount * 4, BufferUsage.WriteOnly);
            TrailVertexBuffer.SetData(CreateTrails());
            TrailIndexBuffer = new IndexBuffer(Device, IndexElementSize.SixteenBits, TrailCount * 6, BufferUsage.WriteOnly);
            TrailIndexBuffer.SetData(CreateIndices(TrailCount));
            ArrayDropVertex = new StageRainVertex[LensDropCount * 4];
            ArrayDropIndex = CreateIndices(LensDropCount);
        }

        private static StageRainVertex[] CreateTrails()
        {
            // Always the same rain.
            Random Lot = new Random(37);
            StageRainVertex[] ArrayVertex = new StageRainVertex[TrailCount * 4];
            for (int T = 0; T < TrailCount; T++)
            {
                Vector3 Place = new Vector3((float)Lot.NextDouble(), (float)Lot.NextDouble(), (float)Lot.NextDouble());
                float FirstLot = (float)Lot.NextDouble();
                float SecondLot = (float)Lot.NextDouble();
                for (int C = 0; C < 4; C++)
                {
                    ArrayVertex[T * 4 + C] = new StageRainVertex(Place, new Vector4(C % 2 * 2 - 1, C / 2, FirstLot, SecondLot));
                }
            }

            return ArrayVertex;
        }

        private static short[] CreateIndices(int QuadCount)
        {
            short[] ArrayIndex = new short[QuadCount * 6];
            for (int Q = 0; Q < QuadCount; Q++)
            {
                int FirstVertex = Q * 4;
                ArrayIndex[Q * 6] = (short)FirstVertex;
                ArrayIndex[Q * 6 + 1] = (short)(FirstVertex + 1);
                ArrayIndex[Q * 6 + 2] = (short)(FirstVertex + 2);
                ArrayIndex[Q * 6 + 3] = (short)(FirstVertex + 1);
                ArrayIndex[Q * 6 + 4] = (short)(FirstVertex + 3);
                ArrayIndex[Q * 6 + 5] = (short)(FirstVertex + 2);
            }

            return ArrayIndex;
        }

        /// <summary>
        /// Draws the rain over the scene, behind what is nearer than its drops.
        /// </summary>
        /// <param name="Flash">How bright the lightning is, zero without any.</param>
        public void Draw(StageWeather Weather, int Frame, Matrix View, Matrix Projection, Vector3 CameraPosition, float DrawnLight, float Flash)
        {
            RainEffect.SetValue("ViewProjection", View * Projection);
            RainEffect.SetValue("CameraPosition", new Vector4(CameraPosition, 1));
            RainEffect.SetValue("RainBlock", new Vector4(RainBlock, GetFallDistance(Frame)));
            RainEffect.SetValue("Fall", new Vector4(0, -1, 0, TrailLength));
            RainEffect.SetValue("Trail", new Vector4(TrailWidth, ThinnestTrail / Projection.M22, Weather.RainStrength * (1 + Flash), 0));
            RainEffect.SetValue("RainColor", RainColor);
            RainEffect.SetValue("RoofPlace", Weather.RoofPlace);
            RainEffect.SetValue("RoofHeight", Weather.RoofHeight);
            RainEffect.SetValue("DrawnLight", new Vector4(DrawnLight, 0, 0, 0));
            RainEffect.SetPicture("RoofPicture", Weather.Roofs);
            RainEffect.SetPicture("DropPicture", Weather.Drops);

            Device.BlendState = StageVfxPainter.Over;
            Device.DepthStencilState = DepthStencilState.DepthRead;
            Device.RasterizerState = RasterizerState.CullNone;
            RainEffect.ApplyTechnique("Rain");
            Device.SetVertexBuffer(TrailVertexBuffer);
            Device.Indices = TrailIndexBuffer;
            Device.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, 0, TrailCount * 2);

            Device.DepthStencilState = DepthStencilState.None;
            RainEffect.ApplyTechnique("LensDrop");
            PlaceLensDrops(Frame, Weather.LensStrength);
            Device.DrawUserIndexedPrimitives(PrimitiveType.TriangleList, ArrayDropVertex, 0, ArrayDropVertex.Length, ArrayDropIndex, 0, LensDropCount * 2, StageRainVertex.Declaration);
        }

        // It starts over before it gets too big to be exact. The speeds of the drops are quarters of each other, so four blocks later they are all where they were.
        private static float GetFallDistance(int Frame)
        {
            return Frame / FramesPerSecond * FallSpeed % (RainBlock.Y * 4);
        }

        /// <summary>
        /// Each drop stays a moment on the lens, slides a little and goes away; another one comes somewhere else.
        /// </summary>
        private void PlaceLensDrops(int Frame, float Strength)
        {
            float ScreenRatio = Device.Viewport.AspectRatio;
            for (int D = 0; D < LensDropCount; D++)
            {
                int Life = 50 + (int)(DrawLot(D, 0, 0) * 90);
                int Age = Frame + (int)(DrawLot(D, 0, 1) * Life);
                int LifeNumber = Age / Life + 1;
                float LifeShare = Age % Life / (float)Life;
                Vector4 Picture = ArrayDropPicture[(int)(DrawLot(D, LifeNumber, 0) * ArrayDropPicture.Length)];
                float Size = 0.012f + 0.022f * DrawLot(D, LifeNumber, 1);
                float PlaceX = DrawLot(D, LifeNumber, 2) * 2 - 1;
                float PlaceY = DrawLot(D, LifeNumber, 3) * 2 - 1 - LifeShare * LifeShare * 0.12f;
                float Alpha = Strength * Math.Min(1, LifeShare * 12) * Math.Min(1, (1 - LifeShare) * 3);
                for (int C = 0; C < 4; C++)
                {
                    int Side = C % 2;
                    int Level = C / 2;
                    float CornerX = PlaceX + (Side * 2 - 1) * Size * Picture.Z / Picture.W / ScreenRatio;
                    float CornerY = PlaceY + (1 - Level * 2) * Size;
                    ArrayDropVertex[D * 4 + C] = new StageRainVertex(new Vector3(CornerX, CornerY, Alpha), new Vector4(Picture.X + Side * Picture.Z, Picture.Y + Level * Picture.W, 0, 0));
                }
            }
        }

        // From 0 to 1, always the same number for the same drop, life and use.
        private static float DrawLot(int DropIndex, int LifeNumber, int UseNumber)
        {
            uint Mixed = (uint)(DropIndex * 374761393 + LifeNumber * 668265263 + UseNumber * 1274126177);
            Mixed = (Mixed ^ (Mixed >> 13)) * 1274126177;
            Mixed ^= Mixed >> 16;
            return (Mixed & 0xFFFFFF) / 16777216f;
        }

        public void Dispose()
        {
            RainEffect.Dispose();
            TrailVertexBuffer.Dispose();
            TrailIndexBuffer.Dispose();
        }
    }
}
