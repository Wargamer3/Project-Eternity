using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The embers that fall over Heim Rada and its station while Mount Gundor burns (InitFirePowder, StepFirePowder, DrawFirePowder): one box of embers,
    /// repeated around the camera.
    /// </summary>
    public class EmberRain
    {
        private const int EmberCount = 256;
        private const float EmberSize = 5f;
        private const float EmberBrightness = 50f / 128f;
        private const float CameraReach = 200f;

        /// <summary>
        /// The embers' own fog, which darkens them until they are gone.
        /// </summary>
        private const float FogNear = 50f;
        private const float FogFar = 400f;

        /// <summary>
        /// Half the box; the next one starts where it ends.
        /// </summary>
        private static readonly Vector3 HalfBox = new Vector3(200f, 300f, 200f);

        /// <summary>
        /// The four kinds of embers of the picture.
        /// </summary>
        private static readonly Rectangle[] ArraySource = { new Rectangle(0, 0, 32, 32), new Rectangle(32, 0, 32, 32), new Rectangle(0, 32, 32, 32),
            new Rectangle(32, 32, 32, 32) };

        private readonly GlowSpriteMesh Mesh;
        private readonly Vector3[] ArrayPosition;
        private readonly float[] ArrayPhase;
        private readonly float[] ArrayPhaseSpeed;
        private readonly float[] ArraySway;
        private readonly float[] ArrayFallSpeed;

        public EmberRain(GraphicsDevice g, Texture2D Sheet)
        {
            Random EmberRandom = new Random();
            Mesh = new GlowSpriteMesh(g, Sheet);
            ArrayPosition = new Vector3[EmberCount];
            ArrayPhase = new float[EmberCount];
            ArrayPhaseSpeed = new float[EmberCount];
            ArraySway = new float[EmberCount];
            ArrayFallSpeed = new float[EmberCount];
            for (int E = 0; E < EmberCount; ++E)
            {
                ArrayPosition[E] = HalfBox * new Vector3(GetSpread(EmberRandom), GetSpread(EmberRandom), GetSpread(EmberRandom));
                ArrayPhase[E] = 0f;
                ArrayPhaseSpeed[E] = 0.1f + 0.1f * (float)EmberRandom.NextDouble();
                ArraySway[E] = 2f * GetSpread(EmberRandom);
                ArrayFallSpeed[E] = -(0.1f + 0.5f * (float)EmberRandom.NextDouble());
            }
        }

        private static float GetSpread(Random EmberRandom)
        {
            return 2f * (float)EmberRandom.NextDouble() - 1f;
        }

        public void Step()
        {
            for (int E = 0; E < EmberCount; ++E)
            {
                ArrayPosition[E].Y += ArrayFallSpeed[E];
                if (ArrayPosition[E].Y < -HalfBox.Y)
                {
                    ArrayPosition[E].Y = HalfBox.Y;
                }

                ArrayPhase[E] = MathHelper.WrapAngle(ArrayPhase[E] + ArrayPhaseSpeed[E]);
            }
        }

        public void Draw(GraphicsDevice g, Matrix View, Matrix Projection, Vector3 CameraPosition, Vector3 CameraTarget)
        {
            Vector3 Focus = CameraPosition + Vector3.Normalize(CameraTarget - CameraPosition) * CameraReach;
            Vector3 Center = new Vector3(GetCenter(Focus.X, HalfBox.X), GetCenter(Focus.Y, HalfBox.Y), GetCenter(Focus.Z, HalfBox.Z));
            Mesh.Begin(View);
            for (int X = -1; X <= 1; ++X)
            {
                for (int Z = -1; Z <= 1; ++Z)
                {
                    for (int Y = -1; Y <= 1; ++Y)
                    {
                        AddBox(Center + 2f * HalfBox * new Vector3(X, Y, Z));
                    }
                }
            }

            Mesh.End(g, Projection);
        }

        private static float GetCenter(float Position, float HalfSize)
        {
            int Cell = (int)(Position / HalfSize);
            if (Cell >= 0)
            {
                ++Cell;
            }
            else
            {
                --Cell;
            }

            return Cell / 2 * HalfSize * 2f;
        }

        private void AddBox(Vector3 Center)
        {
            for (int E = 0; E < EmberCount; ++E)
            {
                float Sway = ArraySway[E] * (float)Math.Sin(ArrayPhase[E]);
                Vector3 Position = Center + ArrayPosition[E] + new Vector3(Sway, 0f, Sway);
                float Depth = Mesh.GetDepth(Position);
                if (Depth > 0f && Depth < FogFar)
                {
                    float Clearness = Math.Min(1f, (FogFar - Depth) / (FogFar - FogNear));
                    Mesh.Add(Position, EmberSize, ArraySource[E % ArraySource.Length], EmberBrightness * Clearness);
                }
            }
        }

        public void Dispose()
        {
            Mesh.Dispose();
        }
    }
}
