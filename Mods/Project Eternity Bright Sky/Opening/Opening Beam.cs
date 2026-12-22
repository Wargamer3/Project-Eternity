using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A beam the Dark Genie shoots at the village (CMajinBeem, game/title/majinbeem.cpp): a straight run of lights, each following the one before
    /// it, and the glow it leaves where it came from.
    /// </summary>
    public class OpeningBeam
    {
        private const int LightCount = 59;
        private const int StepsPerTick = 3;
        private const float FullAlpha = 128f;
        private const float FirstSize = 20f;
        private const int FullSizeLights = 10;
        private const float SmallestSize = 8f;
        private const float HeadFade = 1f;
        private const float HeadShrink = 0.25f;

        private static readonly Rectangle LightSource = new Rectangle(0, 0, 128, 128);

        private readonly Vector3[] ArrayPosition;
        private readonly int[] ArrayAge;
        private bool IsFired;
        private bool IsAimed;
        private Vector3 Target;
        private float Speed;
        private Vector3 Move;
        private float HeadAlpha;
        private float HeadSize;

        public OpeningBeam()
        {
            ArrayPosition = new Vector3[LightCount];
            ArrayAge = new int[LightCount];
            IsFired = false;
            IsAimed = false;
            Target = Vector3.Zero;
            Speed = 0f;
            Move = Vector3.Zero;
            HeadAlpha = 0f;
            HeadSize = 0f;
        }

        /// <summary>
        /// Starts it over: Speed units a tick, from Start toward NewTarget and past it. NewHeadSize is its glow's, 0 for none.
        /// </summary>
        public void Fire(Vector3 Start, Vector3 NewTarget, float NewSpeed, float NewHeadSize)
        {
            IsFired = true;
            IsAimed = false;
            Target = NewTarget;
            Speed = NewSpeed;
            HeadAlpha = FullAlpha;
            HeadSize = NewHeadSize;
            for (int L = 0; L < LightCount; ++L)
            {
                ArrayPosition[L] = Start;
                ArrayAge[L] = -L;
            }
        }

        /// <summary>
        /// The first tick takes both angles to the target, which it keeps: from above for the height, from its side for the rest.
        /// </summary>
        public void Step()
        {
            if (!IsFired)
            {
                return;
            }

            if (!IsAimed)
            {
                Vector3 Way = Target - ArrayPosition[0];
                double Pitch = Math.Atan2(Way.X, Way.Y);
                double Yaw = Math.Atan2(Way.X, Way.Z);
                Move = new Vector3((float)Math.Sin(Yaw), (float)Math.Cos(Pitch), (float)Math.Cos(Yaw)) * (Speed / StepsPerTick);
                IsAimed = true;
                return;
            }

            for (int S = 0; S < StepsPerTick; ++S)
            {
                for (int L = LightCount - 1; L > 0; --L)
                {
                    ArrayPosition[L] = ArrayPosition[L - 1];
                    ++ArrayAge[L - 1];
                }

                ArrayPosition[0] += Move;
            }
        }

        /// <summary>
        /// A tick of the glow at the genie's body.
        /// </summary>
        public void StepHead()
        {
            if (HeadAlpha > 0f)
            {
                HeadAlpha -= HeadFade;
                HeadSize -= HeadShrink;
            }
        }

        public void Draw(OpeningStage Stage, Texture2D Sheet)
        {
            if (!IsFired || Sheet == null)
            {
                return;
            }

            for (int L = 0; L < LightCount; ++L)
            {
                if (ArrayAge[L] < 0)
                {
                    continue;
                }

                float Size = FirstSize;
                if (L >= FullSizeLights)
                {
                    Size = Math.Max(FirstSize - L / 3, SmallestSize);
                }

                Stage.Billboard.Draw(Stage.Device, Stage.View, Stage.Projection, ArrayPosition[L], Size, Sheet, LightSource, true,
                    (FullAlpha - 2 * L) / FullAlpha);
            }
        }

        public void DrawHead(OpeningStage Stage, Texture2D Sheet, Vector3 Place)
        {
            if (HeadAlpha > 0f && HeadSize > 0f && Sheet != null)
            {
                Stage.Billboard.Draw(Stage.Device, Stage.View, Stage.Projection, Place, HeadSize, Sheet, LightSource, true, HeadAlpha / FullAlpha);
            }
        }
    }
}
