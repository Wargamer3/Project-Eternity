using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// An explosion in the village (CBombEffect, game/title/bombeffect.cpp): five balls of fire then three of dust, each starting three ticks after
    /// the one before, that burst, bloom, linger and go.
    /// </summary>
    public class OpeningExplosion
    {
        private enum Phases { Burst, Bloom, Linger, Dissipate, Gone }

        private const int CloudCount = 8;
        private const int FireCount = 5;
        private const int StartDelay = 3;
        private const float FullAlpha = 128f;
        private const float DustAlpha = 32f;
        private const float CloudGap = 7f;

        private static readonly int[] ArrayPhaseTicks = { 3, 4, 20, 80 };
        private static readonly float[] ArrayFireGrowth = { 8f, 1f, 0.3f, -0.1f };
        private static readonly float[] ArrayFireAlphaStep = { 4f, 8f, -3f, -2f };
        private static readonly float[] ArrayDustGrowth = { 16f, 8f, 0.3f, -0.1f };
        private static readonly float[] ArrayDustAlphaStep = { 0f, 0f, 0f, -2f };
        private static readonly Rectangle CloudSource = new Rectangle(0, 0, 128, 128);

        private readonly Phases[] ArrayPhase;
        private readonly int[] ArrayTicks;
        private readonly float[] ArrayAlpha;
        private readonly float[] ArraySize;
        private Vector3 Position;

        public OpeningExplosion()
        {
            ArrayPhase = new Phases[CloudCount];
            ArrayTicks = new int[CloudCount];
            ArrayAlpha = new float[CloudCount];
            ArraySize = new float[CloudCount];
            Position = Vector3.Zero;
            for (int C = 0; C < CloudCount; ++C)
            {
                ArrayPhase[C] = Phases.Gone;
            }
        }

        public void Start(Vector3 NewPosition, float Size)
        {
            Position = NewPosition;
            for (int C = 0; C < CloudCount; ++C)
            {
                ArrayPhase[C] = Phases.Burst;
                ArrayTicks[C] = -C * StartDelay;
                ArraySize[C] = Size;
                ArrayAlpha[C] = FullAlpha;
                if (C >= FireCount)
                {
                    ArrayAlpha[C] = DustAlpha;
                }
            }

            ArrayPhase[0] = Phases.Linger;
            ArrayPhase[1] = Phases.Bloom;
        }

        public void Step()
        {
            for (int C = 0; C < CloudCount; ++C)
            {
                if (ArrayPhase[C] == Phases.Gone)
                {
                    continue;
                }

                int Phase = (int)ArrayPhase[C];
                ++ArrayTicks[C];
                if (C < FireCount)
                {
                    ArraySize[C] += ArrayFireGrowth[Phase];
                    ArrayAlpha[C] += ArrayFireAlphaStep[Phase];
                }
                else
                {
                    ArraySize[C] += ArrayDustGrowth[Phase];
                    ArrayAlpha[C] += ArrayDustAlphaStep[Phase];
                }

                if (ArrayTicks[C] >= ArrayPhaseTicks[Phase])
                {
                    ArrayTicks[C] = 0;
                    ++ArrayPhase[C];
                }
            }
        }

        /// <summary>
        /// The clouds, each a little nearer the camera than the one before. One whose alpha went under 0 shows nothing (fptoui gives 0).
        /// </summary>
        public void Draw(OpeningStage Stage, Texture2D FireSheet, Texture2D DustSheet, bool IsDustOnly)
        {
            for (int C = 0; C < CloudCount; ++C)
            {
                if (ArrayPhase[C] == Phases.Gone || ArrayTicks[C] < 0 || (IsDustOnly && C < FireCount))
                {
                    continue;
                }

                Texture2D Sheet = DustSheet;
                if (C < FireCount)
                {
                    Sheet = FireSheet;
                }

                if (Sheet == null)
                {
                    continue;
                }

                Vector3 Way = new Vector3(Stage.Camera.Eye.X - Position.X, 0f, Stage.Camera.Eye.Z - Position.Z);
                if (Way.LengthSquared() > 0f)
                {
                    Way.Normalize();
                }

                Vector3 Place = Position + Way * (CloudGap * C + (int)ArrayPhase[C]);
                float Brightness = ArrayAlpha[C] / FullAlpha;
                while (Brightness > 0f)
                {
                    Stage.Billboard.Draw(Stage.Device, Stage.View, Stage.Projection, Place, ArraySize[C], Sheet, CloudSource, true, MathHelper.Min(Brightness, 1f));
                    Brightness -= 1f;
                }
            }
        }
    }
}
