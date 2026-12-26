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
        // The game has two rains: the one near the camera, then the one behind it.
        private const int RainCount = 2;
        // One index has two bytes: this is how many trails can be drawn at once.
        private const int BatchTrailCount = 16000;
        // How big the box of the world that a rain fills is beside its end: whichever way the camera looks, all that it sees is in the box.
        private const float BoxRatio = 1.2f;
        private const int LensDropCount = 14;
        // How many trails there are at once in a cubic metre, then where each rain begins and ends in front of the camera.
        private static readonly Vector3[] ArrayRainPlace = new Vector3[]
        {
            new Vector3(6, 1, 8),
            new Vector3(3, 3, 19),
        };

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
        private readonly int[] ArrayTrailCount;
        private readonly StageRainVertex[] ArrayDropVertex;
        private readonly short[] ArrayDropIndex;

        public StageDownpour(GraphicsDevice Device, ContentManager Content)
        {
            this.Device = Device;
            RainEffect = new StageEffect(Device, Content, "StageDownpour");
            ArrayTrailCount = new int[RainCount];
            for (int R = 0; R < RainCount; R++)
            {
                float BoxSize = ArrayRainPlace[R].Z * BoxRatio;
                ArrayTrailCount[R] = Convert.ToInt32(BoxSize * BoxSize * BoxSize * ArrayRainPlace[R].X);
            }

            int MostTrailCount = Math.Max(ArrayTrailCount[0], ArrayTrailCount[1]);
            TrailVertexBuffer = new VertexBuffer(Device, StageRainVertex.Declaration, MostTrailCount * 4, BufferUsage.WriteOnly);
            TrailVertexBuffer.SetData(CreateTrails(MostTrailCount));
            TrailIndexBuffer = new IndexBuffer(Device, IndexElementSize.SixteenBits, BatchTrailCount * 6, BufferUsage.WriteOnly);
            TrailIndexBuffer.SetData(CreateIndices(BatchTrailCount));
            ArrayDropVertex = new StageRainVertex[LensDropCount * 4];
            ArrayDropIndex = CreateIndices(LensDropCount);
        }

        private static StageRainVertex[] CreateTrails(int TrailCount)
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
                    ArrayVertex[T * 4 + C] = new StageRainVertex(Place, new Vector4(C % 2, C / 2, FirstLot, SecondLot));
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
        /// Draws the rain over the scene, behind what is nearer than its drops. Each trail has its own place in the world: the camera turns and moves among them. As in the game, it
        /// only shows for a few frames and another one comes somewhere else.
        /// </summary>
        public void Draw(StageWeather Weather, int Frame, Matrix View, Matrix Projection, float DrawnLight)
        {
            float HalfWidth = 1 / Projection.M11;
            float HalfHeight = 1 / Projection.M22;
            RainEffect.SetValue("ViewProjection", View * Projection);
            Matrix CameraWorld = Matrix.Invert(View);
            RainEffect.SetValue("CameraPlace", new Vector4(CameraWorld.Translation, 0));
            RainEffect.SetValue("CameraAhead", new Vector4(CameraWorld.Forward, 0));
            RainEffect.SetValue("RainTime", new Vector4(Frame, Weather.RainStrength, 0, 0));
            RainEffect.SetValue("RoofPlace", Weather.RoofPlace);
            RainEffect.SetValue("RoofHeight", Weather.RoofHeight);
            RainEffect.SetValue("DrawnLight", new Vector4(DrawnLight, 0, 0, 0));
            RainEffect.SetPicture("RoofPicture", Weather.Roofs);
            RainEffect.SetPicture("DropPicture", Weather.Drops);
            RainEffect.SetPicture("TrailPicture", Weather.Trails);
            RainEffect.SetPicture("TrailNoisePicture", Weather.TrailNoise);

            Device.BlendState = StageVfxPainter.Over;
            Device.DepthStencilState = DepthStencilState.DepthRead;
            Device.RasterizerState = RasterizerState.CullNone;
            Device.SetVertexBuffer(TrailVertexBuffer);
            Device.Indices = TrailIndexBuffer;
            for (int R = 0; R < RainCount; R++)
            {
                Vector3 RainPlace = ArrayRainPlace[R];
                RainEffect.SetValue("RainPlace", new Vector4(RainPlace.Y, RainPlace.Z, R, 0));
                RainEffect.SetValue("RainBox", GetRainBox(CameraWorld, HalfWidth, HalfHeight, RainPlace.Z));
                RainEffect.ApplyTechnique("Rain");
                for (int FirstTrail = 0; FirstTrail < ArrayTrailCount[R]; FirstTrail += BatchTrailCount)
                {
                    int TrailCount = Math.Min(BatchTrailCount, ArrayTrailCount[R] - FirstTrail);
                    Device.DrawIndexedPrimitives(PrimitiveType.TriangleList, FirstTrail * 4, 0, TrailCount * 2);
                }
            }

            Device.DepthStencilState = DepthStencilState.None;
            RainEffect.ApplyTechnique("LensDrop");
            PlaceLensDrops(Frame, Weather.LensStrength);
            Device.DrawUserIndexedPrimitives(PrimitiveType.TriangleList, ArrayDropVertex, 0, ArrayDropVertex.Length, ArrayDropIndex, 0, LensDropCount * 2, StageRainVertex.Declaration);
        }

        /// <summary>
        /// The box of the world that a rain fills: its lowest corner, then its size. It goes with what the camera sees; a trail that leaves it on one side comes back on the other
        /// one, out of sight, so that all the others stay where they are.
        /// </summary>
        private static Vector4 GetRainBox(Matrix CameraWorld, float HalfWidth, float HalfHeight, float RainEnd)
        {
            Vector3 CameraPosition = CameraWorld.Translation;
            Vector3 Lowest = CameraPosition;
            Vector3 Highest = CameraPosition;
            for (int C = 0; C < 4; C++)
            {
                Vector3 SeenCorner = new Vector3((C % 2 * 2 - 1) * HalfWidth, (C / 2 * 2 - 1) * HalfHeight, -1) * RainEnd;
                Vector3 Corner = Vector3.Transform(SeenCorner, CameraWorld);
                Lowest = Vector3.Min(Lowest, Corner);
                Highest = Vector3.Max(Highest, Corner);
            }

            // A very wide view does not fit in the box: the rain is then missing far on the sides, never near the camera.
            float BoxSize = RainEnd * BoxRatio;
            Vector3 HalfBox = new Vector3(BoxSize / 2);
            Vector3 Middle = Vector3.Clamp((Lowest + Highest) / 2, CameraPosition - HalfBox, CameraPosition + HalfBox);
            return new Vector4(Middle - HalfBox, BoxSize);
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
